namespace GetOut.Interaction
{
    // 가위 전달의 거부 사유. 주는 쪽과 받는 쪽의 사유를 갈라 담는다 — UI 문구가 다르다.
    public enum EquipmentTransferDenyReason
    {
        None = 0,
        NotCarrying,           // 주는 쪽이 가위를 들고 있지 않다
        GiverIncapacitated,    // 주는 쪽이 수면·행동 불가·기절 중
        GiverRestrained,       // 주는 쪽이 속박 중 — "자유로운 도둑"만 건넬 수 있다
        ReceiverIsSelf,        // 자기 자신에게 전달 — 배선 실수 방어
        ReceiverNotThief,      // "다른 자유로운 도둑에게" — 집주인은 받을 수 없다
        ReceiverIncapacitated, // 받는 쪽이 수면·행동 불가·기절 중
        ReceiverRestrained,    // 받는 쪽이 속박 중
        ReceiverInventoryFull, // 받는 쪽 일반 칸에 빈 자리가 없다
        TooFar,                // 두 도둑 사이 유효 거리 초과
    }
}
