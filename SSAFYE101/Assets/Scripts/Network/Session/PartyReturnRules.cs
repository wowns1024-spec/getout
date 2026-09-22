namespace GetOut.Network
{
    /// <summary>
    /// 전원 파티 로비 복귀를 받아들일지 판정하는 규칙. 상태를 들고 있지 않은 순수 함수다.
    ///
    /// <para>
    /// <b>씬 없이 검증하려고 뺐다.</b> 이 판정이 <see cref="NetworkServices"/> 안에
    /// 흩어져 있으면 EditMode 에서 닿을 수 있는 갈래가 <b>러너가 없는 것 하나뿐</b>이다 —
    /// <c>AddComponent</c> 가 <c>Awake</c> 를 부르지 않아 세션이 서지 않는다.
    /// 갈래마다 상태를 넣고 답을 읽는 표가 안 만들어진다
    /// (<see cref="MatchRosterRules"/> 를 뺀 것과 같은 이유다).
    /// </para>
    ///
    /// <para>
    /// <b>가드가 다섯이라 한 곳에 모았다.</b> 흩어 두면 한 곳만 고치고 다 고쳤다고
    /// 쓰게 된다. 늘릴 때도 여기와 <c>PartyReturnRulesTests</c> 의 표만 본다.
    /// </para>
    /// </summary>
    public static class PartyReturnRules
    {
        /// <summary>
        /// 지금 전원 복귀를 시작해도 되는가.
        ///
        /// <para>
        /// <b>호출할 때 인자에 이름을 붙인다.</b> 참·거짓이 넷이라 순서를 바꿔 넣어도
        /// 컴파일되고, 대부분의 조합에서 답까지 같다 — 조용히 틀리는 종류다.
        /// </para>
        ///
        /// <para>
        /// <b>상태를 바꾸기 전에 묻는다.</b> 복귀는 역할 스냅샷을 지우고 경기 백엔드를
        /// 놓는 것으로 시작하는데, 그 뒤에 물으면 이미 놓은 뒤다.
        /// </para>
        /// </summary>
        /// <param name="isServer">
        /// <b>러너가 살아 있고 이 피어가 Host 인가.</b> 두 조건을 호출부가 합쳐 넣는다 —
        /// 러너 존재를 따로 받았더니 「그쪽이 막아 주겠지」라며 호출부의 null 검사를
        /// 지우게 되는 모양이었다. <b>인자는 호출 전에 모두 평가되므로</b> 그러면 이
        /// 함수에 들어오기도 전에 터진다.
        ///
        /// 복귀를 Host 로 한정하는 이유는 씬 전파가 Host 권한이라서다. 클라이언트가
        /// 불러 봤자 전파가 안 되면서 자기 상태만 흐트러진다.
        /// </param>
        /// <param name="returnInFlight">
        /// 이미 복귀를 보냈는가. 두 번 누르면 전파가 두 번 나가고 세운 로비가 다시 사라진다.
        /// </param>
        /// <param name="preGameSceneValid">
        /// 되돌아갈 씬을 찍어 뒀는가. 경기에 간 적이 없으면 무효다.
        /// <b>이 값만으로는 경기 중을 못 가른다</b> — 경기 중에도 참이다. 그래서
        /// <paramref name="phase"/> 를 따로 받는다.
        /// </param>
        /// <param name="matchPhaseReady">
        /// 경기 국면을 물을 수 있는 상태인가. 거짓이면 <paramref name="phase"/> 는
        /// <b>기본값이지 관측값이 아니다</b> — 그 값으로 판정하면 안 된다.
        /// </param>
        /// <param name="phase">경기 국면.</param>
        public static bool CanReturn(
            bool isServer,
            bool returnInFlight,
            bool preGameSceneValid,
            bool matchPhaseReady,
            MatchPhase phase)
        {
            if (isServer == false) { return false; }
            if (returnInFlight) { return false; }
            if (preGameSceneValid == false) { return false; }

            // 국면을 못 읽는 상태에서는 거절한다. 못 읽을 때 돌려주는 기본값이
            // 「준비」라서 아래 검사만으로도 걸리지만, 「기본값에 기대고 있다」가
            // 조용한 의존이 된다. 기본값이 언젠가 바뀌면 그때 이 함수가 틀린다.
            if (matchPhaseReady == false) { return false; }

            // 종료된 경기만 복귀한다. 「진행 중이 아니다」로 묻지 않는다 —
            // 국면이 늘어나면 새 국면이 자동으로 허용 쪽에 들어간다.
            return phase == MatchPhase.Ended;
        }
    }
}
