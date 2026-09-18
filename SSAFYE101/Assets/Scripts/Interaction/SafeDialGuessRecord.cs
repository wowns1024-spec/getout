namespace GetOut.Interaction
{
    // 1단계 추측 기록 한 줄. 기록 UI의 원천 데이터이고 도둑팀 공유로 유지된다 —
    // 교대한 다음 조작자가 이 목록을 이어받아 추리한다.
    public readonly struct SafeDialGuessRecord
    {
        public readonly string Guess;
        public readonly int Strikes;
        public readonly int Balls;

        /// <summary>
        /// 자리별 스트라이크 — <b>비트 i 가 켜져 있으면 i번째 자리가 스트라이크</b>다.
        ///
        /// <para>
        /// 개수(<see cref="Strikes"/>)만으로는 <b>어느 자리</b>가 맞았는지 알 수 없고, UI 가 그것을
        /// 스스로 알아내서도 안 된다 — 정답은 비공개다. 그래서 판정한 Host 가 자리까지 실어 준다
        /// (UI 요청 2026-09-18: 입력한 숫자 자리마다 스트라이크는 초록, 볼은 연노랑을 1초 보여준다).
        /// </para>
        ///
        /// <para>
        /// ⚠️ <b>정답이 새지 않는다.</b> 실리는 것은 「몇 번째 자리가 맞았나」이지 「그 자리의 숫자가
        /// 무엇인가」가 아니다 — 그 숫자는 추측한 본인이 이미 아는 값이다.
        /// </para>
        /// </summary>
        public readonly int StrikeMask;

        /// <summary>자리별 볼 — 비트 i 가 켜져 있으면 i번째 자리가 볼이다. 나머지는 <see cref="StrikeMask"/> 와 같다.</summary>
        public readonly int BallMask;

        // 마스크를 모르는 호출자(복제 해제·옛 기록)를 위한 생성자. 개수만 살아 있고 자리는 0 이다 —
        // UI 는 마스크가 0 이면 색을 입히지 않고 개수만 쓰면 된다.
        public SafeDialGuessRecord(string guess, int strikes, int balls)
            : this(guess, strikes, balls, 0, 0)
        {
        }

        public SafeDialGuessRecord(string guess, int strikes, int balls, int strikeMask, int ballMask)
        {
            Guess = guess;
            Strikes = strikes;
            Balls = balls;
            StrikeMask = strikeMask;
            BallMask = ballMask;
        }

        /// <summary>자리 i 의 판정. 마스크가 비어 있으면 <see cref="SafeDialDigitVerdict.None"/> 이다.</summary>
        public SafeDialDigitVerdict VerdictAt(int index)
        {
            if (index < 0)
            {
                return SafeDialDigitVerdict.None;
            }
            int bit = 1 << index;
            if ((StrikeMask & bit) != 0)
            {
                return SafeDialDigitVerdict.Strike;
            }
            return (BallMask & bit) != 0 ? SafeDialDigitVerdict.Ball : SafeDialDigitVerdict.None;
        }
    }

    /// <summary>한 자리의 판정. UI 는 이 값으로 색만 고른다(초록·연노랑·색 없음).</summary>
    public enum SafeDialDigitVerdict
    {
        None,
        Ball,
        Strike,
    }
}
