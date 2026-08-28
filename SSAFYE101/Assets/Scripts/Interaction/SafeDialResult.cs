namespace GetOut.Interaction
{
    // 1단계 추측 한 번의 판정 결과. BeepEmitted는 소음 티커 신호로,
    // 실제 재생·전파는 바깥(추후 Network/Audio) 책임이다.
    public readonly struct SafeDialResult
    {
        public readonly int Strikes;
        public readonly int Balls;
        public readonly bool Solved;
        public readonly bool BeepEmitted;

        public SafeDialResult(int strikes, int balls, bool solved, bool beepEmitted)
        {
            Strikes = strikes;
            Balls = balls;
            Solved = solved;
            BeepEmitted = beepEmitted;
        }
    }
}
