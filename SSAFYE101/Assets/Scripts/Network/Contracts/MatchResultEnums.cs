namespace GetOut.Network
{
    /// <summary>
    /// 결과 조회가 실패한 이유. <b>「없다」와 「아직」과 「지난 것」을 가른다.</b>
    ///
    /// <para>
    /// <b>왜 사유를 내는가.</b> <c>false</c> 하나로는 화면이 다음에 무엇을 할지
    /// 고를 수 없다 — 기다릴지, 다른 화면으로 갈지, 오류를 띄울지가 전부 다르다.
    /// </para>
    /// </summary>
    public enum MatchResultUnavailableReason
    {
        /// <summary>
        /// 경기가 돌고 있거나 아직 확정 전이다. <b>번호가 다 설정돼 있어도 여기다.</b>
        /// </summary>
        NotSettledYet = 0,

        /// <summary>
        /// <b>확정 캐시가 없고</b> 마지막 게시가 완전성 검사에 걸렸다.
        ///
        /// <para>
        /// <b>확정 캐시가 있으면 이 값이 나오지 않는다.</b> 「마지막 게시가 실패했다」가
        /// 멀쩡한 캐시를 조회 불가로 바꾸면 안 된다 — 조회 우선순위가 그것을 막는다.
        /// </para>
        /// </summary>
        Incomplete,

        /// <summary>
        /// 확정은 있는데 <b>현재 결과로 줄 구간이 아니다.</b> 저장은 살아 있다.
        ///
        /// <para>
        /// <b>화면을 바꾸라는 신호가 아니다.</b> 「이 값을 현재 결과로 쓰지 말라」는
        /// 뜻이고, 화면 흐름은 UX/UI 가 정한다.
        /// </para>
        /// </summary>
        ResultClosed,

        /// <summary>저장이 지난 경기 것이다.</summary>
        MatchChanged,

        /// <summary>세션이 없다. 기존 종료 처리와 연결한다.</summary>
        NoSession
    }

    /// <summary>
    /// 게시가 거절된 이유. <b>조립기가 다음 행동을 고를 수 있어야 한다.</b>
    ///
    /// <para>
    /// <c>false</c> 하나로는 셋이 안 갈린다 — 다시 시도할지, 등록을 새로 할지,
    /// 그만둘지.
    /// </para>
    ///
    /// <para>
    /// <b>⚠️ 둘 이상이 동시에 성립할 때 판정 순서가 정해져 있다.</b> 이 열거형의
    /// <b>선언 순서가 아니다.</b>
    /// </para>
    ///
    /// <code>
    /// NoSession &gt; ProvisionClosed &gt; MatchIdMismatch &gt; NotRegistered
    ///           &gt; MatchIdNotSet &gt; Incomplete &gt; AlreadySettled
    /// </code>
    ///
    /// <para>
    /// <b>마지막 둘의 앞뒤는 계약 5절과 같다.</b> 계약이 처음에는
    /// <see cref="AlreadySettled"/> 를 앞에 뒀다가 같은 문서 8절 표와 어긋나는 것이
    /// 드러나 2026-09-14 에 고쳤고, 이 구현이 고친 쪽이다. UX/UI 가 검증 8 에서
    /// 그 동작을 요청했다. 이유는
    /// <c>MatchResultStore.EvaluatePublish</c> 의 해당 검사 자리에 적어 뒀다.
    /// </para>
    ///
    /// <para>
    /// <b>⚠️ 이 블록은 그 검사 순서의 사본이다.</b> 아래 문단이 「표를 따로 두지
    /// 않는다」고 적어 놓고도 여기 한 벌이 더 있었고, 실제로 순서를 뒤집을 때
    /// <b>구현만 고치고 이 줄이 옛 순서로 남았다</b> (코드 리뷰 2026-09-14).
    /// <b>검사를 끼워 넣거나 순서를 바꾸면 이 줄도 같이 고친다.</b>
    /// </para>
    ///
    /// <para>
    /// <b>이 순서를 별도의 판정 표로 만들지 않는다.</b> 게시 경로의 검사 순서가
    /// 그대로 규칙이다 — 판정하는 코드가 두 벌이 되면 검사를 하나 끼워 넣을 때
    /// 한 곳만 고치게 된다. <b>순서를 고정하는 것은 테스트 몫이다.</b>
    /// </para>
    ///
    /// <para>
    /// <b>중단 사유가 앞에 온다.</b> 제공이 닫히면 핸들도 무효가 되어
    /// <see cref="NotRegistered"/> 와 <see cref="ProvisionClosed"/> 가 같이
    /// 성립하는데, 「NotRegistered 면 재등록」을 그대로 따르면
    /// <b>닫힌 구간에서 등록을 반복한다.</b>
    /// </para>
    /// </summary>
    public enum MatchResultRejected
    {
        /// <summary>완전성 조건에 걸렸다. 조립기는 <b>다시 시도한다</b> — 복제가 덜 왔을 수 있다.</summary>
        Incomplete = 0,

        /// <summary>결과에 번호가 아직 안 붙었다. 조립기는 <b>다시 시도한다</b>.</summary>
        MatchIdNotSet,

        /// <summary>붙은 번호가 현재 경기가 아니다. 조립기는 <b>중단한다</b> — 지난 경기 것이다.</summary>
        MatchIdMismatch,

        /// <summary>
        /// 핸들이 무효다 — 해제됐거나 경기가 바뀌었다. 조립기는 <b>재등록한다</b>.
        ///
        /// <para>
        /// <b>재등록의 전제가 있다</b> — 세션이 있고 제공이 열려 있을 때만이다.
        /// 등록 쪽도 같은 상태를 보므로, 전제가 깨진 채 재등록하면
        /// <see cref="MatchResultRegisterRejected.ProvisionClosed"/> 나
        /// <see cref="MatchResultRegisterRejected.NoSession"/> 으로 거절된다.
        /// </para>
        /// </summary>
        NotRegistered,

        /// <summary>
        /// 이미 확정된 결과가 있는데 <b>내용이 다르다</b>. 조립기는 <b>중단한다</b> —
        /// 최초 확정이 남는다.
        ///
        /// <para>
        /// <b>동일 내용 재게시는 이 값이 나오지 않는다</b> — 받아들이되 캐시를
        /// 그대로 두고 알림도 다시 내지 않는다.
        /// </para>
        /// </summary>
        AlreadySettled,

        /// <summary>전환이 시작돼 제공이 닫혔다. 조립기는 <b>중단한다</b>.</summary>
        ProvisionClosed,

        /// <summary>세션이 없다. 조립기는 <b>중단한다</b>.</summary>
        NoSession
    }

    /// <summary>
    /// 등록이 거절된 이유.
    ///
    /// <para>
    /// <b>등록도 실패한다.</b> 핸들을 그냥 돌려주면 실패를 알릴 통로가 없다.
    /// </para>
    ///
    /// <para>
    /// <b><see cref="MatchResultRejected"/> 와 합치지 않는다.</b> 등록에서 날 수 없는
    /// 사유(<c>Incomplete</c>·<c>AlreadySettled</c>)가 섞이면 받는 쪽이
    /// 「이건 등록에서 나올 수 있나」를 매번 판단해야 한다.
    /// </para>
    /// </summary>
    public enum MatchResultRegisterRejected
    {
        /// <summary>번호가 아직 없다. 조립기는 <b>다시 시도한다</b>.</summary>
        MatchIdNotSet = 0,

        /// <summary>
        /// 이미 등록된 조립기가 있다. 조립기는 <b>중단한다</b> — 둘이 겹친다.
        ///
        /// <para>
        /// <b>덮어쓰지 않는다.</b> 나중 등록이 먼저 것을 밀어내면 먼저 등록한 쪽은
        /// 자기 핸들이 죽은 것을 게시할 때에야 안다.
        /// </para>
        /// </summary>
        AlreadyRegistered,

        /// <summary>전환이 시작돼 제공이 닫혔다. 조립기는 <b>중단한다</b>.</summary>
        ProvisionClosed,

        /// <summary>세션이 없다. 조립기는 <b>중단한다</b>.</summary>
        NoSession
    }

    /// <summary>
    /// 결과 게시가 끝내 실패한 모양. <b>어디까지 갔다가 멈췄나를 가른다.</b>
    ///
    /// <para>
    /// <b>이 값은 진단이다.</b> 패배 판정도, 자동 이탈도, 게시 재시도 중단도 아니다 —
    /// 「결과가 나왔어야 하는데 아직 못 받았다」는 뜻이다.
    /// </para>
    /// </summary>
    public enum MatchResultPublishFailureKind
    {
        /// <summary>
        /// 조립기가 <b>등록조차 하지 않았다.</b>
        ///
        /// <para>
        /// <b>이 값이 있어서 대기 시계를 Network 가 센다.</b> 조립기가 아무것도 안 했으면
        /// 조립기 쪽에서는 셀 사람이 없다.
        /// </para>
        /// </summary>
        NeverRegistered = 0,

        /// <summary>등록은 됐는데 게시를 한 번도 시도하지 않았다.</summary>
        NeverPublished,

        /// <summary>
        /// 게시를 시도했지만 계속 거절됐다.
        /// <c>MatchResultPublishFailure.LastRejection</c> 이 마지막 사유다.
        /// </summary>
        RepeatedlyRejected
    }
}
