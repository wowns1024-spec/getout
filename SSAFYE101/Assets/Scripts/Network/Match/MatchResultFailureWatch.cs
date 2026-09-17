namespace GetOut.Network
{
    /// <summary>
    /// 실패 시계가 판정한 결과. <b>부르는 쪽이 이 값으로 로그와 알림을 고른다.</b>
    ///
    /// <para>
    /// 시계가 알림을 직접 내지 않는 이유는 <b>테스트 때문</b>이다. 알림은 유니티
    /// 이벤트이고 로그는 <c>Debug</c> 라, 그 둘을 여기 두면 이 타입이 세션 없이는
    /// 못 도는 물건이 된다 — 그러면 지금 막 넣은 차단 분기가 다시 검사 밖으로 나간다
    /// (UX/UI 리뷰 2026-09-16, S15P21E101-410).
    /// </para>
    /// </summary>
    public enum MatchResultFailureWatchOutcome
    {
        /// <summary>판정할 것이 없다. 시계가 안 켜졌거나 유예 시간 전이다.</summary>
        None = 0,

        /// <summary>실패를 세웠다. <b>알려야 한다.</b></summary>
        Raised,

        /// <summary>
        /// ★ 사유를 믿을 수 없어 <b>아무것도 하지 않았다.</b> 저장도 알림도 없다.
        ///
        /// <para>
        /// <b>이 값이 나오면 앞의 불변이 깨진 것이다</b> — 부르는 쪽은 경보를 낸다.
        /// 자세한 이유는 <see cref="MatchResultFailureWatch.Tick"/> 에 적었다.
        /// </para>
        /// </summary>
        BlockedUntrustedReason,

        /// <summary>
        /// 저장소가 막았다. 이 경기의 확정이 이미 있다.
        /// <b>알리지 않는다</b> — 막고도 알리면 화면에만 거짓 실패가 뜬다.
        /// </summary>
        BlockedBySettled,
    }

    /// <summary>
    /// 국면이 끝난 뒤 <b>결과가 올라오는지 지켜보는 시계</b>다.
    /// 유예 시간이 지나도 결과가 없으면 실패를 세운다.
    ///
    /// <para>
    /// <b>유니티에 의존하지 않는다.</b> 시각을 인자로 받고, 로그도 이벤트도 내지
    /// 않는다. <see cref="MatchResultStore"/> 와 같은 이유다 — 세션을 세우지 않고
    /// 표로 돌릴 수 있어야 한다.
    /// </para>
    ///
    /// <para>
    /// <b>왜 떼어 냈나.</b> 판정이 <c>NetworkServices</c> 안에 있을 때는 그 분기에
    /// 도달하려면 Fusion 세션과 조립기가 다 돌아야 했다 — 그래서 단위 테스트가
    /// 차단 분기를 한 번도 안 지났고, UX/UI 가 리뷰에서 그것을 짚었다
    /// (2026-09-16, S15P21E101-410).
    /// </para>
    /// </summary>
    public sealed class MatchResultFailureWatch
    {
        /// <summary>
        /// 국면이 종료로 바뀌고 이만큼 지나도 게시가 성공하지 않으면 실패로 넘긴다.
        ///
        /// <para>
        /// <b>아직 실측한 값이 아니다.</b> 60Hz 에서 300틱이라는 계산에서 나왔고,
        /// 복제가 도착하고 재시도가 몇 번 돌고도 남는 길이로 잡았다. 실측에서
        /// 짧거나 길면 이 상수만 고친다 — 계약이 그렇게 적혀 있다.
        /// </para>
        ///
        /// <para>
        /// <b>수명이 끝나기를 기다리지 않는 이유</b>는, 결과 화면이 떠 있는 동안
        /// 실패가 손에 들어와야 뜻이 있기 때문이다. 종료 상태에 계속 머무르면
        /// 수명은 영영 안 끝난다.
        /// </para>
        /// </summary>
        public const double DefaultGraceSeconds = 5d;

        private readonly MatchResultStore _store;
        private readonly double _graceSeconds;

        private bool _active;
        private double _startedAt;
        private MatchId _matchId;

        // 해제한 뒤에도 참으로 남는다 — 「등록조차 안 했다」와 「등록했다가 놓았다」는
        // 다른 진단이고, 앞엣것만 NeverRegistered 다.
        private bool _everRegistered;

        private int _publishAttempts;

        private MatchResultRejected _lastRejection;
        private bool _hasLastRejection;

        public MatchResultFailureWatch(MatchResultStore store, double graceSeconds = DefaultGraceSeconds)
        {
            _store = store;
            _graceSeconds = graceSeconds;
        }

        /// <summary>시계가 돌고 있나.</summary>
        public bool IsActive => _active;

        /// <summary>
        /// 이 시계가 실제로 기다리는 시간. <b>진단 문구는 이 값을 쓴다.</b>
        ///
        /// <para>
        /// <see cref="DefaultGraceSeconds"/> 를 대신 찍으면, 생성자에 다른 값을 주는
        /// 순간 로그가 거짓말을 한다 — 그리고 로그를 보고 시간을 재는 사람이 그
        /// 차이를 잘못 센다 (/code-review 2026-09-16).
        /// </para>
        /// </summary>
        public double GraceSeconds => _graceSeconds;

        /// <summary>지켜보는 경기. 시계가 꺼져 있으면 지난 값이다.</summary>
        public MatchId WatchedMatchId => _matchId;

        /// <summary>이 경기에서 센 게시 시도 횟수. <b>진단 문구가 쓴다.</b></summary>
        public int PublishAttempts => _publishAttempts;

        /// <summary>거절 기록이 있나. <b>사유를 믿을 수 있나가 여기서 갈린다.</b></summary>
        public bool HasLastRejection => _hasLastRejection;

        /// <summary>
        /// 새 경기가 섰다. <b>지난 판의 추적을 전부 비운다.</b>
        ///
        /// <para>
        /// 안 비우면 지난 판의 시도 횟수·거절 사유가 새 판의 실패에 실려 나간다 —
        /// 하지 않은 재시도를 찾게 만든다.
        /// </para>
        /// </summary>
        public void ResetForNewMatch()
        {
            _active = false;
            _everRegistered = false;
            _publishAttempts = 0;
            _hasLastRejection = false;
            _lastRejection = default;
        }

        /// <summary>조립기가 게시 핸들을 등록했다.</summary>
        public void NoteRegistered() => _everRegistered = true;

        /// <summary>
        /// 게시를 한 번 시도한 결과를 넣는다.
        ///
        /// <para>
        /// <b>「이 경기에 대한 시도」만 센다.</b> 아래 둘은 호출 자체가 이 판의 것이
        /// 아니라는 뜻이라, 세면 지난 경기 핸들이 남기고 간 호출이 새 판의 진단에
        /// 섞인다 — 실제로 하지 않은 재시도를 찾게 만든다.
        /// </para>
        /// </summary>
        public void NotePublishResult(bool accepted, MatchResultRejected rejection)
        {
            if (accepted
                || (rejection != MatchResultRejected.MatchIdMismatch
                    && rejection != MatchResultRejected.NotRegistered))
            {
                _publishAttempts++;
            }

            if (accepted)
            {
                // 늦게라도 성공했으면 시계를 멈춘다. 실패 상태를 비우는 것은
                // MatchResultStore.Settle 쪽이고, 동일 내용 재게시처럼 Settle 을
                // 안 지나는 경로도 있어서 여기서 따로 비운다.
                Stop();

                _store.ClearFailure();
                _hasLastRejection = false;

                return;
            }

            _lastRejection = rejection;
            _hasLastRejection = true;
        }

        /// <summary>
        /// 시계를 켠다. <b>국면이 끝났을 때 한 번 부른다.</b>
        ///
        /// <para>
        /// 켜지 않는 경우가 넷이다. 그중 마지막이 S15P21E101-410 의 가드다 —
        /// <b>「성공했으면 시계가 그때 멈췄다」를 전제로 두면 안 된다.</b> 멈추는
        /// 것과 켜는 것의 순서가 SDK 알림 도착 순서에 달려 있어서, 조립기 게시가
        /// 국면 종료 알림보다 먼저 오면 이 자리가 성공 뒤에 돈다.
        /// </para>
        /// </summary>
        public void Begin(MatchId matchId, double now)
        {
            if (_active) { return; }

            // 제공이 닫힌 뒤에는 시작하지 않는다. 판정이 제공 구간 안에서만 일어난다는
            // 보장을 「멈추는 쪽」 한 자리에만 걸어 두면, 그 자리가 어긋날 때 보장이
            // 통째로 사라진다 — 여기서도 막아 두 겹으로 만든다.
            if (_store.IsProvisionOpen == false) { return; }

            // 번호가 없으면 셀 수 없다. 실패를 만들어도 어느 경기 것인지 말할 수 없고,
            // 조회하는 쪽이 번호로 가리므로 아무도 못 읽는다.
            if (matchId.IsValid == false) { return; }

            // 이 경기의 결과가 이미 확정돼 있으면 셀 것이 없다 (S15P21E101-410).
            if (_store.HasSettled && _store.SettledMatchId == matchId) { return; }

            _active = true;
            _startedAt = now;
            _matchId = matchId;
        }

        /// <summary>
        /// 시계를 멈춘다. <b>멈추면 아무것도 만들지 않는다</b> — 실패 상태도, 알림도.
        /// </summary>
        public void Stop() => _active = false;

        /// <summary>
        /// 시계를 확인한다. <b>매 프레임 돈다.</b>
        ///
        /// <para>
        /// <b>판정은 언제나 제공이 열린 구간 안에서 일어난다.</b> 시계가 제공 종료로
        /// 멈추기 때문이다 — 그래서 결과값에 따로 한정을 걸 필요가 없다.
        /// </para>
        /// </summary>
        public MatchResultFailureWatchOutcome Tick(double now, out MatchResultPublishFailure failure)
        {
            failure = default;

            if (_active == false) { return MatchResultFailureWatchOutcome.None; }

            if (now - _startedAt < _graceSeconds) { return MatchResultFailureWatchOutcome.None; }

            // 한 번만 판정한다. 여기서 안 내리면 다음 프레임에 또 들어와
            // 같은 실패를 매 프레임 알린다.
            _active = false;

            failure = BuildFailure(_matchId);

            // ⚠️ 사유를 못 믿을 조합이면 아무것도 내보내지 않는다 (S15P21E101-410).
            //
            // MatchResultRejected 의 첫 멤버가 Incomplete = 0 이라 default 와 같다.
            // 그래서 거절 기록이 없는 채 RepeatedlyRejected 가 만들어지면
            // 「마지막사유=Incomplete」가 실려 나가고, 받는 쪽은 그것을 실제 판정으로
            // 읽는다 — 실측 두 벌에서 그 값을 보고 조립기가 불완전한 결과를 올린 줄
            // 알고 남의 모듈을 뒤졌다.
            //
            // 로그로 경고만 남기는 것으로는 부족하다. 조회 표면과 알림은 콘솔을
            // 보지 않으므로, 화면에는 여전히 거짓 사유가 간다 (UX/UI 지적 2026-09-16).
            // 그래서 저장 앞에서 막는다.
            //
            // 이 조합은 도달 불가여야 한다 — _hasLastRejection 이 거짓이 되는 것은
            // 게시가 accepted 됐을 때뿐이고, 그러면 이 경기의 확정이 있어서
            // 위 두 가드(Begin · MatchResultStore.SetFailure)가 먼저 막는다.
            // 그러니 여기 왔다면 그 불변이 깨진 것이라 부르는 쪽이 경보를 낸다.
            if (failure.Kind == MatchResultPublishFailureKind.RepeatedlyRejected
                && _hasLastRejection == false)
            {
                return MatchResultFailureWatchOutcome.BlockedUntrustedReason;
            }

            // 저장소가 막으면 여기서 끝난다 (S15P21E101-410).
            //
            // ⚠️ 막고도 알리면 저장소만 깨끗하고 화면에는 거짓 실패가 뜬다.
            // 사람 눈에 보이는 증상은 저장 상태가 아니라 알림 쪽이다 —
            // 그래서 막는 판정과 알리는 판정을 같은 값으로 묶는다.
            if (_store.SetFailure(failure) == false)
            {
                return MatchResultFailureWatchOutcome.BlockedBySettled;
            }

            return MatchResultFailureWatchOutcome.Raised;
        }

        /// <summary>
        /// 실패 값을 만든다. <b>판정을 하지 않는다</b> — 막는 것은 <see cref="Tick"/> 이다.
        ///
        /// <para>
        /// <b>이 함수는 못 믿을 조합을 만들 수 있다.</b> 값은 바꾸지 않는다 —
        /// <c>LastRejection</c> 은 계약 표면이고 거절 사유 표가 계약 5절·8절에 있어서,
        /// 열거형에 멤버를 더하면 그쪽 문서와 구현이 같이 움직인다.
        /// </para>
        /// </summary>
        private MatchResultPublishFailure BuildFailure(MatchId matchId)
        {
            if (_everRegistered == false)
            {
                return MatchResultPublishFailure.NeverRegistered(matchId);
            }

            if (_publishAttempts == 0)
            {
                return MatchResultPublishFailure.NeverPublished(matchId);
            }

            return MatchResultPublishFailure.RepeatedlyRejected(
                matchId,
                _hasLastRejection ? _lastRejection : default,
                _publishAttempts);
        }
    }
}
