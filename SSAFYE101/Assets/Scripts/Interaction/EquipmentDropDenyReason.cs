namespace GetOut.Interaction
{
    // 가위 자발적 드롭의 거부 사유.
    public enum EquipmentDropDenyReason
    {
        None = 0,
        NotCarrying,        // 가위를 들고 있지 않다
        ActorIncapacitated, // 수면·테이저 행동 불가·기절 중
        ActorRestrained,    // "자유로운 도둑"만 내려놓을 수 있다 — 속박 중 불가
        NoValidGround,      // 내려놓을 유효 바닥이 없다 (돈보따리와 같은 문법)
    }
}
