namespace GetOut.Interaction
{
    // 3단계 연타 누적의 결과. 3단계는 실수 없는 게임이라 삑이 없다 (기획서 6-2).
    public readonly struct SafeOpenResult
    {
        public readonly float Progress01;
        public readonly bool Opened;

        public SafeOpenResult(float progress01, bool opened)
        {
            Progress01 = progress01;
            Opened = opened;
        }
    }
}
