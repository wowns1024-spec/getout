namespace GetOut.Interaction
{
    // 1단계 추측 기록 한 줄. 기획서 6-2: "추측 기록 UI 필수" + 기록은 도둑팀 공유로 유지 —
    // 교대한 다음 조작자가 이 목록을 이어받아 추리한다.
    public readonly struct SafeDialGuessRecord
    {
        public readonly string Guess;
        public readonly int Strikes;
        public readonly int Balls;

        public SafeDialGuessRecord(string guess, int strikes, int balls)
        {
            Guess = guess;
            Strikes = strikes;
            Balls = balls;
        }
    }
}
