namespace GetOut.Interaction
{
    // 2단계 타이밍 시도 한 번의 판정 결과. 미스는 매회 삑(기획서 6-2)이라
    // BeepEmitted == !hit 이지만, 호출부가 규칙을 다시 알 필요 없도록 결과에 담는다.
    public readonly struct SafeLockResult
    {
        public readonly int Streak;
        public readonly bool Unlocked;
        public readonly bool BeepEmitted;

        public SafeLockResult(int streak, bool unlocked, bool beepEmitted)
        {
            Streak = streak;
            Unlocked = unlocked;
            BeepEmitted = beepEmitted;
        }
    }
}
