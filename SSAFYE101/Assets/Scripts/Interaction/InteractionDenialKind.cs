namespace GetOut.Interaction
{
    // 거부·취소 통지의 "어느 판정인가". 함께 실리는 코드는 그 판정의 사유 enum 값이다 —
    // 판정마다 사유 enum이 따로 있어(HoldDenyReason·CarBoardingDenyReason…) 하나로 합치면
    // 값 충돌을 걱정해야 한다. 종류 1바이트 + 사유 1바이트가 그대로 UI 전달 계약이고,
    // 문구 변환은 UI 책임이다(enum 그대로 전달 원칙).
    //
    // 값이 네트워크로 나간다 — 추가는 맨 뒤 append, 기존 순서 보존.
    public enum InteractionDenialKind : byte
    {
        None = 0,
        Input,                 // 릴레이 단계 무응답 — InputDenyReason
        HoldBegin,             // 홀드 시작 거부 — HoldDenyReason
        HoldCanceled,          // 진행 중 홀드 취소 — HoldCancelReason
        CarBoarding,           // CarBoardingDenyReason
        DoorOperation,         // DoorOperationDenyReason
        EquipmentPickup,       // EquipmentPickupDenyReason
        EquipmentDrop,         // EquipmentDropDenyReason
        MoneyBagPickup,        // MoneyBagPickupDenyReason
        MoneyBagDrop,          // MoneyBagDropDenyReason
        SafeOperation,         // SafeOperationDenyReason
        TrapPlacement,         // 설치 시작 거부 — HoldDenyReason
        TrapPlacementCanceled, // 설치 진행 중 취소 — HoldCancelReason
        WeaponUse,             // 무기 사용(공격) 시작 거부 — WeaponUseDenyReason
        CarDisembark,          // 자발 하차(Q) 거부 — CarBoardingDenyReason(탑승과 같은 사유 어휘)
    }
}
