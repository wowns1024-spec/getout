namespace GetOut.Interaction
{
    // 돈보따리 획득 요청이 거부된 사유.
    // 획득은 홀드가 아니라 즉시 처리라 HoldDenyReason과 별도로 둔다 —
    // "바닥의 돈보따리는 상호작용 키를 한 번 눌러 즉시 획득한다".
    public enum MoneyBagPickupDenyReason
    {
        None = 0,
        StillInSafe,        // 금고가 아직 열리지 않았다
        AlreadyCarried,     // 누군가 들고 있다 — 빼앗을 수 없다
        AlreadyExtracted,   // 이미 반출됐다
        TooFar,             // 유효 거리 밖
        ActorIncapacitated, // 수면·행동불가·기절 — 상호작용 자체가 막힌다
        ActorRestrained,    // 속박된 도둑은 상호작용할 수 없다
        RepickupBlocked,    // 자발적으로 내려놓은 본인의 0.5초 재획득 금지
    }
}
