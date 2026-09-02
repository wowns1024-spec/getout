namespace GetOut.Network
{
    /// <summary>
    /// 경과 시간 계산. 상태를 들고 있지 않은 순수 함수다.
    ///
    /// <para>
    /// <b>초를 복제하지 않고 시작 Tick 하나만 복제한다.</b> 전 피어가 같은 <c>Tick</c> 과
    /// 같은 <c>DeltaTime</c> 을 보므로 각자 계산해도 같은 값이 나온다. 매 프레임 초를
    /// 실어 보내면 대역폭도 쓰고, 늦게 받은 피어가 잠깐 다른 값을 본다.
    /// </para>
    ///
    /// <para>
    /// <b>로컬 시계를 쓰면 안 된다.</b> "탈출은 Host 가 기록한 완료 시각이 6분과 같거나
    /// 빠를 때만 성공한다"(GAME_RULES 150행). 각자 로컬 시간을 재면 경계가 피어마다
    /// 어긋나 도둑 화면은 5:59 라 "탈출 가능" 인데 호스트는 6:01 이라 거절하게 된다.
    /// </para>
    ///
    /// <para>
    /// <b>Fusion 없이 검증하려고 뺐다.</b> <c>NetworkBehaviour</c> 안에 두면 값을 눈으로
    /// 짚는 수밖에 없다 — <see cref="MatchPhaseRules"/> 를 뺀 것과 같은 이유다.
    /// </para>
    /// </summary>
    public static class MatchClock
    {
        /// <summary>
        /// 시작 Tick 이 아직 안 찍혔음을 뜻하는 값.
        ///
        /// <para>
        /// 0 을 쓰지 않는다. <c>Runner.Tick</c> 은 0 부터 시작하므로 0 을 "없음" 으로 쓰면
        /// 세션 첫 틱에 스폰된 백엔드가 영원히 "시계 없음" 이 된다.
        /// </para>
        /// </summary>
        public const int NoTick = -1;

        /// <summary>시작 Tick 이 찍혔는가.</summary>
        public static bool HasStarted(int startTick) => startTick != NoTick;

        /// <summary>
        /// 복제 필드에 담을 값. <b>Fusion 의 <c>[Networked]</c> 기본값 0 이 「없음」이 되도록
        /// 1 을 더해 둔다.</b>
        ///
        /// <para>
        /// 그냥 Tick 을 담고 0 을 「없음」으로 쓰면 세션 첫 틱에 스폰된 백엔드가 영원히
        /// 시계 없음이 된다. 반대로 -1 을 「없음」으로 쓰려 해도 복제 기본값이 0 이라
        /// 아무도 -1 을 넣지 않는다 — 가드가 있는 척만 하게 된다 (2026-09-02 리뷰 지적).
        /// </para>
        ///
        /// <para>1 을 더해 두면 <b>「안 찍힘」이 기본값 그 자체</b>라 빠뜨릴 수가 없다.</para>
        /// </summary>
        public static int ToStored(int tick) => tick + 1;

        /// <summary>복제 필드에서 읽은 값을 Tick 으로 되돌린다. 0(기본값)이면 <see cref="NoTick"/> 이다.</summary>
        public static int FromStored(int storedValue) => storedValue - 1;

        /// <summary>
        /// 시작 Tick 부터 흐른 초.
        ///
        /// <para>
        /// 아직 안 찍혔으면 0 이다. 음수를 돌려주면 준비 시간과 구분이 안 된다 —
        /// 본게임 경과는 준비 중에 음수이기 때문이다.
        /// </para>
        ///
        /// <para>
        /// 현재 Tick 이 시작보다 앞설 수 있다. 리시뮬레이션에서 지난 Tick 을 다시 도는
        /// 경우가 그렇다. 그때 음수를 그대로 돌려주면 국면이 되돌아가려 하므로 0 으로 막는다.
        /// </para>
        /// </summary>
        public static float ElapsedSeconds(int currentTick, int startTick, float deltaSeconds)
        {
            if (HasStarted(startTick) == false) { return 0f; }

            var elapsedTicks = currentTick - startTick;

            if (elapsedTicks <= 0) { return 0f; }

            return elapsedTicks * deltaSeconds;
        }
    }
}
