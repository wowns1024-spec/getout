namespace GetOut.Interaction
{
    // 1단계 추측 기록 한 줄. 기록 UI의 원천 데이터이고 도둑팀 공유로 유지된다 —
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
