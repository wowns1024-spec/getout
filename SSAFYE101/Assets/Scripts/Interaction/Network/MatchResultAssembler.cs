using System.Collections.Generic;
using GetOut.Core;
using GetOut.Network;

namespace GetOut.Interaction.Network
{
    // 경기 결과 조립·게시 — 명부와 개인 결과를 읽어 Network 의 게시 표면에 올린다. 각 피어가 로컬로 돈다.
    //
    // 왜 피어마다 조립하나. 명부의 IsSelf 는 읽는 피어 기준이라 Host 가 채운 값은 나머지 넷에게 전부 틀리다.
    // 값은 전부 복제된 것이라 어느 피어가 읽어도 같고, 다른 것은 「나」뿐이다.
    //
    // 조립 네 단계 — 명부와 결과가 같은 경기에서 나왔음을 이 순서가 보장한다.
    //   ① 결과에 붙은 번호를 읽는다          현재 번호가 아니라 명부 옆에 복제된 번호다
    //   ② 명부와 결과를 읽는다              명부는 Network 에 그 번호로 묻는다
    //   ③ ①을 다시 읽어 같은지 본다         읽는 도중 갈렸으면 버리고 다음 틱에 다시 한다
    //   ④ ①이 Network 의 현재 번호와 같은지  시작 전부터 서로 다른 경기였으면 중단한다
    //
    // 완전성 판정은 여기서 하지 않는다 — Network 가 판정하고 사유를 돌려준다. 이 조각은 거절 사유대로
    // 다음 행동만 고른다. 다시 시도할지(Incomplete·MatchIdNotSet), 재등록할지(NotRegistered), 그만둘지(나머지).
    //
    // 재시도에 간격을 둔다. 종료 직후 복제가 덜 온 몇 틱 동안 매 프레임 올리면 Network 가 거절마다 남기는
    // 경고 로그가 수백 줄 쌓인다. 간격은 부르는 쪽이 정한다.
    //
    // 핸들은 게시가 성공하거나 이 조각이 놓일 때(씬 전환·파괴) 놓는다. 경기가 끝났다는 것만으로는 놓지 않는다 —
    // 종료 직후에는 결과 복제가 덜 와 있을 수 있어 그때 놓으면 재시도가 끊긴다.
    public sealed class MatchResultAssembler
    {
        public enum Phase
        {
            Pending = 0,   // 등록·조립·게시를 아직 돌리는 중
            Published,     // 게시 성공 — 핸들을 놓았다
            Aborted,       // 중단 — 이유는 AbortReason
        }

        private readonly IMatchResultSource _source;
        private readonly IMatchResultSurface _surface;
        private readonly double _retryIntervalSeconds;
        private readonly List<ThiefOutcome> _outcomeBuffer = new List<ThiefOutcome>(4);
        private readonly List<MatchRestraintStatistics.ThiefEntry> _statisticsBuffer = new List<MatchRestraintStatistics.ThiefEntry>(4);

        private IMatchResultPublisher _publisher;
        private double _nextAttemptAt = double.NegativeInfinity;

        public Phase State { get; private set; } = Phase.Pending;

        // 중단 이유 — 사람이 읽는 문장. 로그용이다.
        public string AbortReason { get; private set; } = string.Empty;

        // 게시를 몇 번 올렸나(성공 포함). 등록 횟수가 아니다.
        public int PublishAttempts { get; private set; }

        // 등록을 몇 번 했나 — NotRegistered 재등록이 실제로 도는지 보는 값.
        public int RegisterCount { get; private set; }

        public MatchResultAssembler(IMatchResultSource source, IMatchResultSurface surface, double retryIntervalSeconds)
        {
            _source = source ?? throw new System.ArgumentNullException(nameof(source));
            _surface = surface ?? throw new System.ArgumentNullException(nameof(surface));
            _retryIntervalSeconds = retryIntervalSeconds < 0d ? 0d : retryIntervalSeconds;
        }

        // 한 걸음 — 부르는 쪽이 매 프레임 부른다. 종료 전(EndReason == None)에는 아무것도 하지 않는다.
        // now 는 초 단위 단조 시계(Time.unscaledTimeAsDouble). 간격 안이면 그냥 돌아간다.
        public void Tick(double now)
        {
            if (State != Phase.Pending || now < _nextAttemptAt)
            {
                return;
            }
            if (_source.EndReason == MatchEndReason.None)
            {
                return; // 아직 끝나지 않았다 — 등록도 미룬다. 실패 시계는 Network 가 종료 국면부터 센다
            }
            _nextAttemptAt = now + _retryIntervalSeconds;

            if (_publisher == null && !TryRegister())
            {
                return;
            }
            if (!TryAssemble(out MatchResultSnapshot snapshot))
            {
                return;
            }
            Publish(in snapshot);
        }

        // 놓는다 — 씬 전환·파괴. 게시 상태는 그대로 두고 핸들만 놓는다. 여러 번 불러도 된다.
        public void Release()
        {
            _publisher?.Release();
            _publisher = null;
        }

        private bool TryRegister()
        {
            if (_surface.TryRegisterPublisher(out _publisher, out MatchResultRegisterRejected rejection))
            {
                RegisterCount++;
                return true;
            }
            _publisher = null;
            switch (rejection)
            {
                case MatchResultRegisterRejected.MatchIdNotSet:
                    return false; // 번호가 아직 없다 — 다음 간격에 다시
                default:
                    Abort($"등록 거절 {rejection}");
                    return false;
            }
        }

        private bool TryAssemble(out MatchResultSnapshot snapshot)
        {
            snapshot = MatchResultSnapshot.Empty;

            // ① 결과에 붙은 번호
            if (!_source.TryGetMatchId(out int stamped))
            {
                return false; // 명부에 번호가 아직 안 찍혔다 — 다음 간격에 다시
            }
            MatchId matchId = MatchId.FromNetworkValue(stamped);

            // ② 명부와 결과
            if (!_surface.TryGetParticipants(matchId, out IReadOnlyList<MatchParticipant> participants))
            {
                // 명부를 못 받는 이유는 둘 — 번호가 현재 경기 것이 아니거나, 현재 번호를 지금 못 읽거나.
                // 앞엣것이면 ④와 같은 판정이라 여기서 바로 중단하고, 뒤엣것은 기다린다.
                if (_surface.TryGetCurrentMatchId(out MatchId current) && current != matchId)
                {
                    Abort($"명부 번호 {matchId} 가 현재 경기 {current} 와 다르다");
                }
                return false;
            }
            _outcomeBuffer.Clear();
            _statisticsBuffer.Clear();
            var statisticsSource = _source as IMatchRestraintStatisticsSource;
            int count = _source.ThiefCount;
            for (int i = 0; i < count; i++)
            {
                if (!_source.TryGetThiefActorId(i, out int actorId))
                {
                    return false; // 명부가 읽는 도중 줄었다 — 다시
                }
                // 미확정(Undetermined)도 그대로 싣는다 — 완전성 판정은 Network 몫이고, 거절되면 Incomplete 로 돌아와 재시도한다.
                PersonalOutcome outcome = _source.TryGetOutcome(actorId, out PersonalOutcome found) ? found : PersonalOutcome.Undetermined;
                _outcomeBuffer.Add(new ThiefOutcome(new PlayerId(actorId), outcome));
                if (statisticsSource != null)
                {
                    if (!statisticsSource.TryGetRestraintStatistics(actorId, out int restrained, out int rescued, out bool atEnd))
                    {
                        return false; // 공급자는 있으나 기록이 아직 안 읽힌다. 누락을 0회로 게시하지 않는다.
                    }
                    _statisticsBuffer.Add(new MatchRestraintStatistics.ThiefEntry(new PlayerId(actorId), restrained, rescued, atEnd));
                }
            }
            MatchEndReason endReason = _source.EndReason;
            bool homeownerWon = _source.HomeownerWon;
            var statistics = statisticsSource == null ? null
                : new MatchRestraintStatistics(statisticsSource.HomeownerRestrainCount, _statisticsBuffer);

            // ③ 번호를 다시 읽어 같은지
            if (!_source.TryGetMatchId(out int again) || again != stamped)
            {
                return false; // 읽는 도중 갈렸다 — 버리고 다음 간격에 다시
            }

            // ④ 현재 번호와 같은지
            if (!_surface.TryGetCurrentMatchId(out MatchId now))
            {
                return false; // 현재 번호를 지금 못 읽는다 — 「다른 경기」가 아니라 「모름」이다. 기다린다
            }
            if (now != matchId)
            {
                Abort($"결과 번호 {matchId} 가 현재 경기 {now} 와 다르다");
                return false;
            }

            // 생성자가 목록을 그 자리에서 복사한다 — 버퍼는 다음 조립에 다시 쓴다.
            snapshot = new MatchResultSnapshot(matchId, endReason, homeownerWon, participants, _outcomeBuffer, statistics);
            return true;
        }

        private void Publish(in MatchResultSnapshot snapshot)
        {
            PublishAttempts++;
            if (_publisher.TryPublish(in snapshot, out MatchResultRejected rejection))
            {
                State = Phase.Published;
                Release();
                return;
            }
            switch (rejection)
            {
                case MatchResultRejected.Incomplete:
                case MatchResultRejected.MatchIdNotSet:
                    return; // 복제가 덜 왔을 수 있다 — 다음 간격에 다시
                case MatchResultRejected.NotRegistered:
                    _publisher = null; // 핸들이 죽었다 — 다음 간격에 재등록. 닫힌 구간이면 등록 쪽이 ProvisionClosed 로 막는다
                    return;
                default:
                    Abort($"게시 거절 {rejection}");
                    return;
            }
        }

        private void Abort(string reason)
        {
            State = Phase.Aborted;
            AbortReason = reason;
            Release();
        }
    }
}
