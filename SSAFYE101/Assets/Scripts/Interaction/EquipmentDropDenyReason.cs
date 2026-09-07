namespace GetOut.Interaction
{
    // 일반 장비 자발적 드롭의 거부 사유.
    public enum EquipmentDropDenyReason
    {
        None = 0,
        NotCarrying,        // 그 장비를 일반 칸에 들고 있지 않다 (기본 무기만 있는 경우 포함)
        ActorIncapacitated, // 수면·테이저 행동 불가·기절 중
        ActorRestrained,    // 속박 중 불가 — 가위는 "자유로운 도둑"만 내려놓을 수 있다
        AboardCar,          // 자동차 탑승 중 — 차 안에서 바닥 드롭은 성립하지 않는다
        NoValidGround,      // 내려놓을 유효 바닥이 없다 (돈보따리와 같은 문법)
    }
}
