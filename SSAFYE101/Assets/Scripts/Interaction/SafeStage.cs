namespace GetOut.Interaction
{
    // 금고는 순서 있는 3단계(다이얼 → 자물쇠 → 개방)를 거쳐 열린다 (GAME_RULES 금고 절).
    // Opened는 "한 번 열리면 재잠금 없음"을 상태로 표현한 종단이다.
    public enum SafeStage
    {
        Dial,
        Lock,
        Open,
        Opened,
    }
}
