namespace GetOut.UI
{
    /// <summary>
    /// 금고 1단계에서 <b>아직 피드에 실려 오지 않는 값</b>과, 실려 오기 전의 폴백을 모아 둔 자리.
    ///
    /// <para>
    /// 출처는 <c>Interaction/Network/NetworkSafeAuthority.cs:35~38</c> 의 인스펙터 기본값이다
    /// (<c>_dialDigitCount</c> 4 · <c>_dialPoolMin</c> 1 · <c>_dialPoolMax</c> 9 ·
    /// <c>_dialMissesPerBeep</c> 3 · <c>_lockRequiredStreak</c> 4).
    /// </para>
    ///
    /// <para>
    /// <b>자릿수와 풀은 이제 피드가 준다</b> — S435 로 <c>SafeMinigameState.DialDigitCount</c> ·
    /// <c>DialPoolMin</c> · <c>DialPoolMax</c> 가 실려 온다. 읽는 자리는 <see cref="SafeDialFormat"/> 이고,
    /// 여기 남은 <c>Fallback*</c> 셋은 <b>피드가 0(미발행)을 줄 때만 쓰는 마지막 수단</b>이다.
    /// </para>
    ///
    /// <para>
    /// <b><see cref="MissesPerBeep"/> 와 <see cref="LockRequiredStreak"/> 는 아직 상수다.</b>
    /// 둘은 피드에 없다. 다만 어긋나도 화면 숫자가 어긋날 뿐이라 눈에 보인다 —
    /// 자릿수처럼 조용히 틀리지 않는다. 공급되면 여기서 지운다.
    /// </para>
    /// </summary>
    public static class SafeDialRules
    {
        /// 자릿수 폴백. <c>_dialDigitCount</c> = 4 — <b>피드가 발행하면 그쪽이 이긴다.</b>
        public const int FallbackDigitCount = 4;

        /// 허용 숫자 하한 폴백. <c>_dialPoolMin</c> = 1 — <b>0 은 없다.</b>
        public const int FallbackDigitMin = 1;

        /// 허용 숫자 상한 폴백. <c>_dialPoolMax</c> = 9
        public const int FallbackDigitMax = 9;

        /// 누적 미스 몇 회마다 삑이 나는가. <c>_dialMissesPerBeep</c> = 3 — <b>피드에 없다.</b>
        public const int MissesPerBeep = 3;

        /// 2단계 해금에 필요한 연속 성공 수. <c>_lockRequiredStreak</c> = 4 — 피드의 <c>LockStreak</c> 는 0~3 만 온다.
        /// 점 개수 표시에만 쓴다. <b>UI 가 이 값으로 해금을 판정하지 않는다</b>(Stage 전이는 공급자가 정한다).
        public const int LockRequiredStreak = 4;

        /// <summary>
        /// 다음 삑까지 남은 미스 수. 누적 미스가 <see cref="MissesPerBeep"/> 의 배수가 될 때 삑이 난다.
        /// 방금 삑이 난 직후(배수)에는 다시 최대값으로 돌아간다.
        /// </summary>
        public static int MissesUntilBeep(int missCount)
        {
            if (MissesPerBeep <= 0) { return 0; }
            int remainder = missCount % MissesPerBeep;
            return remainder == 0 ? MissesPerBeep : MissesPerBeep - remainder;
        }
    }
}
