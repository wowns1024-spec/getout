namespace GetOut.Network
{
    /// <summary>
    /// 결과가 끝내 올라오지 않았다는 진단. <b>알림과 조회가 같은 값을 낸다.</b>
    ///
    /// <para>
    /// <b>이것은 패배 판정이 아니다.</b> 자동 이탈도, 게시 재시도 중단도 아니다 —
    /// 「결과가 나왔어야 하는데 아직 못 받았다」는 뜻이다. 제공이 열려 있는 동안
    /// 늦게라도 게시가 성공하면 <b>이 상태는 비워지고 정상 결과로 복구된다.</b>
    /// </para>
    ///
    /// <para>
    /// <b>실패 판정이 핸들을 해제하지 않는다</b> — 해제 시점 넷(게시 성공 · 경기 변경 ·
    /// 제공 종료 · 세션 종료)에 실패가 없다. 그래서 조립기 쪽 재시도가 그대로 살아 있다.
    /// </para>
    /// </summary>
    public readonly struct MatchResultPublishFailure
    {
        /// <summary>
        /// 어느 경기의 실패인가. <b>이 값으로 지난 경기 것과 갈린다.</b>
        /// </summary>
        public MatchId MatchId { get; }

        /// <summary>어디까지 갔다가 멈췄나.</summary>
        public MatchResultPublishFailureKind Kind { get; }

        /// <summary>
        /// 마지막 거절 사유. <b><see cref="Kind"/> 가
        /// <see cref="MatchResultPublishFailureKind.RepeatedlyRejected"/> 일 때만 뜻이 있다.</b>
        ///
        /// <para>
        /// 다른 <see cref="Kind"/> 에서는 거절 자체가 없었으므로 기본값이 들어 있다.
        /// <b>그 값을 사유로 읽으면 안 된다</b> — 기본값이
        /// <c>MatchResultRejected.Incomplete</c> 라서 「완전성에 걸렸다」로 보인다.
        /// 정적 생성자들이 그 조합만 만들 수 있게 막고 있다.
        /// </para>
        /// </summary>
        public MatchResultRejected LastRejection { get; }

        /// <summary>
        /// 게시를 몇 번 시도했나. <b>등록·재등록 횟수가 아니다.</b>
        ///
        /// <para>
        /// <see cref="MatchResultPublishFailureKind.NeverRegistered"/> 와
        /// <see cref="MatchResultPublishFailureKind.NeverPublished"/> 에서는 0 이다.
        /// </para>
        /// </summary>
        public int AttemptCount { get; }

        private MatchResultPublishFailure(
            MatchId matchId,
            MatchResultPublishFailureKind kind,
            MatchResultRejected lastRejection,
            int attemptCount)
        {
            MatchId = matchId;
            Kind = kind;
            LastRejection = lastRejection;
            AttemptCount = attemptCount;
        }

        /// <summary>
        /// 조립기가 등록조차 하지 않았다.
        ///
        /// <para>
        /// <b>이 갈래가 있어서 대기 시계를 Network 가 센다.</b> 조립기가 아무것도
        /// 안 했으면 조립기 쪽에는 셀 사람이 없다.
        /// </para>
        /// </summary>
        public static MatchResultPublishFailure NeverRegistered(MatchId matchId)
            => new MatchResultPublishFailure(
                matchId, MatchResultPublishFailureKind.NeverRegistered, default, 0);

        /// <summary>등록은 됐는데 게시를 한 번도 시도하지 않았다.</summary>
        public static MatchResultPublishFailure NeverPublished(MatchId matchId)
            => new MatchResultPublishFailure(
                matchId, MatchResultPublishFailureKind.NeverPublished, default, 0);

        /// <summary>
        /// 게시를 시도했지만 계속 거절됐다.
        ///
        /// <para>
        /// <b>생성자를 갈라 둔 이유가 이 갈래다.</b> 하나로 두면 <see cref="LastRejection"/>
        /// 이 뜻 없는 값으로 채워진 실패를 만들 수 있고, 읽는 쪽은 그것을 구분할 방법이
        /// 없다 — <c>MatchPhaseSnapshot</c> 이 「시계는 없는데 42초 남았다」를 만들 수
        /// 없게 한 것과 같은 이유다.
        /// </para>
        /// </summary>
        public static MatchResultPublishFailure RepeatedlyRejected(
            MatchId matchId, MatchResultRejected lastRejection, int attemptCount)
            => new MatchResultPublishFailure(
                matchId, MatchResultPublishFailureKind.RepeatedlyRejected, lastRejection, attemptCount);

        public override string ToString()
            => Kind == MatchResultPublishFailureKind.RepeatedlyRejected
                ? $"게시실패({MatchId}, {Kind}, 마지막사유={LastRejection}, 시도={AttemptCount})"
                : $"게시실패({MatchId}, {Kind})";
    }
}
