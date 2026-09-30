using System;
using System.Collections.Generic;
using GetOut.Core;

namespace GetOut.Network
{
    /// <summary>
    /// 도둑 한 명의 개인 결과 한 줄.
    ///
    /// <para>
    /// <b>집주인은 여기 들어오지 않는다.</b> 완전성 조건이 그것을 검사한다 —
    /// 결과 항목에 집주인이 있으면 게시가 거절된다.
    /// </para>
    /// </summary>
    public readonly struct ThiefOutcome
    {
        /// <summary>누구인가. 명부의 <c>MatchParticipant.Id</c> 와 같은 값이다.</summary>
        public PlayerId Id { get; }

        /// <summary>
        /// 확정된 개인 결과.
        ///
        /// <para>
        /// <b><see cref="PersonalOutcome.Undetermined"/> 는 게시되지 않는다.</b>
        /// 완전성 조건에서 거절한다 — 「아직 맵에 남아 있다」는 결과가 아니라
        /// 결과가 없다는 뜻이라, 그것을 결과 화면에 올리면 미확정을 확정으로 그린다.
        /// </para>
        /// </summary>
        public PersonalOutcome Outcome { get; }

        public ThiefOutcome(PlayerId id, PersonalOutcome outcome)
        {
            Id = id;
            Outcome = outcome;
        }

        public override string ToString() => $"{Id} → {Outcome}";
    }

    /// <summary>
    /// 경기 한 판의 확정 결과. <b>조립기가 올리고, 화면이 조회로 받는 그릇이다.</b>
    ///
    /// <para>
    /// <b>이 값이 조회로 나왔다는 것 자체가 「확정됐다」는 뜻이다.</b> 미확정·부분
    /// 결과는 조회로 나오지 않고 사유와 함께 실패한다 — 그래서
    /// <c>IsSettled</c> 같은 필드를 두지 않았다. <b>필드로 두면 소비자가 그 값을
    /// 검사할지 말지 고르게 되고, 검사를 잊은 화면이 미확정 결과를 그린다.</b>
    /// </para>
    ///
    /// <para>
    /// <b>Fusion 타입을 담지 않는다</b> — 계약 v1 불변조건 3.
    /// </para>
    /// </summary>
    public readonly struct MatchResultSnapshot
    {
        /// <summary>
        /// 어느 경기의 결과인가. <b>조립·게시·조회가 모두 이 값으로 대조한다.</b>
        /// </summary>
        public MatchId MatchId { get; }

        /// <summary>경기가 끝난 이유. <c>None</c> 은 완전성 조건에서 거절된다.</summary>
        public MatchEndReason EndReason { get; }

        /// <summary>
        /// 집주인이 이겼는가.
        ///
        /// <para>
        /// <b>도둑 결과에서 계산하지 않는다.</b> 승패 판정은 Interaction 의 규칙이고
        /// (<c>GAME_RULES</c>: 돈보따리 반출 여부 하나로 갈린다), 여기는 그 판정을
        /// 나르기만 한다. 받는 쪽에서 다시 계산하면 규칙이 두 곳이 된다.
        /// </para>
        /// </summary>
        public bool HomeownerWins { get; }

        /// <summary>
        /// 그 경기의 참가자 전원. <b><c>null</c> 이 아니다</b> — 생성자가 보장한다.
        ///
        /// <para>
        /// 이름·본인·방장·역할이 여기 있어서 화면이 따로 묻지 않아도 된다.
        /// <c>MatchParticipant.IsSelf</c> 는 <b>이 스냅샷을 만든 피어 기준</b>이라,
        /// 조립이 각 피어 로컬에서 돈다는 전제가 깨지면 이 값이 조용히 틀려진다.
        /// </para>
        /// </summary>
        public IReadOnlyList<MatchParticipant> Participants { get; }

        /// <summary>
        /// 도둑들의 개인 결과. <b><c>null</c> 이 아니다</b> — 생성자가 보장한다.
        ///
        /// <para>
        /// <b>도둑 수만큼 정확히 하나씩</b> 있어야 게시가 통과한다. 누락도 중복도
        /// 완전성 조건에서 거절된다.
        /// </para>
        /// </summary>
        public IReadOnlyList<ThiefOutcome> ThiefOutcomes { get; }

        /// <summary>통계를 제공하지 않는 기존 공급자는 null. 불변 값이므로 종료 후 원천 없이 읽을 수 있다.</summary>
        public MatchRestraintStatistics RestraintStatistics { get; }

        /// <summary>
        /// <b>목록을 그 자리에서 복사한다.</b> 넘긴 쪽은 자기 목록을 마음대로 재사용해도 된다.
        ///
        /// <para>
        /// <b>왜 여기서 복사하나.</b> <c>IReadOnlyList</c> 는 <b>읽기 전용 창일 뿐
        /// 불변이 아니다.</b> 조립기가 넘긴 뒤에도 그 목록을 계속 고치면
        /// <b>이미 건네진 스냅샷의 내용이 바뀐다</b> — 화면이 그리는 도중에 값이
        /// 달라지고, 그 시점에는 누가 고쳤는지 알 방법이 없다.
        /// </para>
        ///
        /// <para>
        /// 계약에는 「Network 가 받는 즉시 복사한다」로 적었는데 <b>생성자로 올렸다.</b>
        /// 약속(받아간 뒤 내용이 안 변한다 · 넘긴 목록은 재사용해도 된다)은 그대로이고
        /// <b>복사가 더 이른 시점에 일어나 빈틈이 없어진다.</b> 5인 경기라 비용은 없다.
        /// </para>
        ///
        /// <para>
        /// <b><c>null</c> 은 빈 목록으로 누른다.</b> 빈 목록은 완전성 조건이 거절하지만,
        /// <c>null</c> 은 그 검사에 닿기 전에 터진다 —
        /// <c>MatchParticipant</c> 가 <c>DisplayName</c> 을 누르는 것과 같은 이유다.
        /// </para>
        /// </summary>
        public MatchResultSnapshot(
            MatchId matchId,
            MatchEndReason endReason,
            bool homeownerWins,
            IReadOnlyList<MatchParticipant> participants,
            IReadOnlyList<ThiefOutcome> thiefOutcomes)
            : this(matchId, endReason, homeownerWins, participants, thiefOutcomes, null)
        {
        }

        public MatchResultSnapshot(
            MatchId matchId,
            MatchEndReason endReason,
            bool homeownerWins,
            IReadOnlyList<MatchParticipant> participants,
            IReadOnlyList<ThiefOutcome> thiefOutcomes,
            MatchRestraintStatistics restraintStatistics)
        {
            MatchId = matchId;
            EndReason = endReason;
            HomeownerWins = homeownerWins;
            Participants = CopyOf(participants);
            ThiefOutcomes = CopyOf(thiefOutcomes);
            RestraintStatistics = restraintStatistics;
        }

        /// <summary>
        /// 읽기 전용 창을 우리 배열로 옮겨 담는다. <b><c>null</c> 과 빈 목록은 같게 다룬다.</b>
        /// </summary>
        private static IReadOnlyList<T> CopyOf<T>(IReadOnlyList<T> source)
        {
            if (source == null || source.Count == 0) { return Array.Empty<T>(); }

            var copy = new T[source.Count];

            for (var i = 0; i < source.Count; i++)
            {
                copy[i] = source[i];
            }

            return copy;
        }

        /// <summary>
        /// 조회가 실패했을 때 내주는 값. <b>목록이 비어 있을 뿐 <c>null</c> 이 아니다.</b>
        ///
        /// <para>
        /// <b><c>default</c> 를 그대로 내보내면 안 된다.</b> 구조체 기본값은 생성자를
        /// 지나지 않아 <see cref="Participants"/> 와 <see cref="ThiefOutcomes"/> 가
        /// <c>null</c> 이고, 위 주석이 약속한 「<c>null</c> 이 아니다」가 그 자리에서 깨진다.
        /// </para>
        ///
        /// <para>
        /// <b>실패한 조회의 값을 만지지 않는 것이 맞지만</b>, 방어적으로 <c>Count</c> 를
        /// 읽거나 로그에 통째로 찍는 경로가 실제로 있다 — <see cref="ToString"/> 도
        /// <c>Count</c> 를 쓴다. 조회 실패는 경기 중 내내 나오는 정상 흐름이라
        /// 그 경로가 자주 지나간다.
        /// </para>
        /// </summary>
        public static MatchResultSnapshot Empty { get; }
            = new MatchResultSnapshot(MatchId.None, MatchEndReason.None, false, null, null);

        public override string ToString()
            => $"MatchResult({MatchId}, {EndReason}, 집주인승리={HomeownerWins}, " +
               $"참가자={Participants?.Count ?? 0}, 도둑결과={ThiefOutcomes?.Count ?? 0})";
    }
}
