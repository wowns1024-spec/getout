namespace GetOut.UI
{
    /// <summary>
    /// 1단계 다이얼(숫자야구)의 형식 규칙 — <b>공급자 값을 UI가 임시로 들고 있는 유일한 자리다.</b>
    ///
    /// <para>
    /// 출처는 <c>Interaction/Network/NetworkSafeAuthority.cs:35~38</c>의 인스펙터 기본값이다
    /// (<c>_dialDigitCount</c> 4 · <c>_dialPoolMin</c> 1 · <c>_dialPoolMax</c> 9 · <c>_dialMissesPerBeep</c> 3 ·
    /// <c>_lockRequiredStreak</c> 4 — 2단계 연속 점 개수도 여기서만 든다).
    /// 판정값은 <c>SafeCrackingSettings</c>에 있지만 <c>_crackingSettings</c>가 private 이라
    /// 읽을 길이 없어, 「금고 미니게임 UI 문서 v1」 §9의 안내대로 UI가 상수로 든다.
    /// </para>
    ///
    /// <para>
    /// <b>한곳에 모아 둔 이유가 있다.</b> Host 는 형식 불량 제출을 <b>통지 없이 버린다</b> —
    /// 값이 어긋나면 화면에는 「제출했는데 아무 반응이 없음」으로만 나타나고 로그도 예외도 없다.
    /// 조용히 틀리는 종류라 출처를 한 줄에 붙들어 둔다. 공급자가 이 값을
    /// <c>SafeMinigameState</c> 에 실어 주면 이 클래스를 지우고 피드 값으로 바꾼다.
    /// </para>
    /// </summary>
    public static class SafeDialRules
    {
        /// 자릿수. <c>_dialDigitCount</c> = 4
        public const int DigitCount = 4;

        /// 허용 숫자의 하한. <c>_dialPoolMin</c> = 1 — <b>0 은 없다.</b>
        public const int DigitMin = 1;

        /// 허용 숫자의 상한. <c>_dialPoolMax</c> = 9
        public const int DigitMax = 9;

        /// 누적 미스 몇 회마다 삑이 나는가. <c>_dialMissesPerBeep</c> = 3
        public const int MissesPerBeep = 3;

        /// 2단계 해금에 필요한 연속 성공 수. <c>_lockRequiredStreak</c> = 4 — 피드의 <c>LockStreak</c> 는 0~3 만 온다.
        /// 점 개수 표시에만 쓴다. <b>UI 가 이 값으로 해금을 판정하지 않는다</b>(Stage 전이는 공급자가 정한다).
        public const int LockRequiredStreak = 4;

        /// <summary>이 숫자를 키패드에 띄우는가. 풀 밖의 값은 버튼 자체를 만들지 않는다.</summary>
        public static bool IsAllowedDigit(int digit) => digit >= DigitMin && digit <= DigitMax;

        /// <summary>
        /// 제출 가능한 형식인가. <b>Host 와 같은 조건으로 UI 가 먼저 거른다</b> —
        /// 거르지 않고 보내면 조용히 버려져 사용자에게는 무반응으로 보인다.
        /// </summary>
        public static bool IsSubmittable(string guess)
        {
            if (guess == null || guess.Length != DigitCount) return false;
            int seen = 0;
            for (int i = 0; i < guess.Length; i++)
            {
                int digit = guess[i] - '0';
                if (!IsAllowedDigit(digit)) return false;
                int bit = 1 << digit;
                if ((seen & bit) != 0) return false;   // 중복 없음
                seen |= bit;
            }
            return true;
        }

        /// <summary>
        /// 다음 삑까지 남은 미스 수. 누적 미스가 <see cref="MissesPerBeep"/> 의 배수가 될 때 삑이 난다.
        /// 방금 삑이 난 직후(배수)에는 다시 최대값으로 돌아간다.
        /// </summary>
        public static int MissesUntilBeep(int missCount)
        {
            if (MissesPerBeep <= 0) return 0;
            int remainder = missCount % MissesPerBeep;
            return remainder == 0 ? MissesPerBeep : MissesPerBeep - remainder;
        }
    }
}
