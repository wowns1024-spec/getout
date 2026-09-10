using System;

namespace GetOut.Interaction
{
    // 거부·취소 통지 한 건 — 어느 판정(Kind)의 어떤 사유(Code)인가. Code는 Kind가 가리키는
    // 사유 enum의 값이고, 읽는 쪽은 Kind로 갈라 ReasonAs<T>로 되돌린다.
    //
    // 생성은 아래 정적 팩토리로만 한다 — Kind와 사유 enum의 짝이 여기 한 곳에 고정된다.
    public readonly struct InteractionDenial
    {
        public readonly InteractionDenialKind Kind;
        public readonly byte Code;

        public InteractionDenial(InteractionDenialKind kind, byte code)
        {
            Kind = kind;
            Code = code;
        }

        public static InteractionDenial Input(InputDenyReason reason) => new InteractionDenial(InteractionDenialKind.Input, (byte)reason);
        public static InteractionDenial HoldBegin(HoldDenyReason reason) => new InteractionDenial(InteractionDenialKind.HoldBegin, (byte)reason);
        public static InteractionDenial HoldCanceled(HoldCancelReason reason) => new InteractionDenial(InteractionDenialKind.HoldCanceled, (byte)reason);
        public static InteractionDenial CarBoarding(CarBoardingDenyReason reason) => new InteractionDenial(InteractionDenialKind.CarBoarding, (byte)reason);
        public static InteractionDenial CarDisembark(CarBoardingDenyReason reason) => new InteractionDenial(InteractionDenialKind.CarDisembark, (byte)reason);
        public static InteractionDenial DoorOperation(DoorOperationDenyReason reason) => new InteractionDenial(InteractionDenialKind.DoorOperation, (byte)reason);
        public static InteractionDenial EquipmentPickup(EquipmentPickupDenyReason reason) => new InteractionDenial(InteractionDenialKind.EquipmentPickup, (byte)reason);
        public static InteractionDenial EquipmentDrop(EquipmentDropDenyReason reason) => new InteractionDenial(InteractionDenialKind.EquipmentDrop, (byte)reason);
        public static InteractionDenial MoneyBagPickup(MoneyBagPickupDenyReason reason) => new InteractionDenial(InteractionDenialKind.MoneyBagPickup, (byte)reason);
        public static InteractionDenial MoneyBagDrop(MoneyBagDropDenyReason reason) => new InteractionDenial(InteractionDenialKind.MoneyBagDrop, (byte)reason);
        public static InteractionDenial SafeOperation(SafeOperationDenyReason reason) => new InteractionDenial(InteractionDenialKind.SafeOperation, (byte)reason);
        public static InteractionDenial TrapPlacement(HoldDenyReason reason) => new InteractionDenial(InteractionDenialKind.TrapPlacement, (byte)reason);
        public static InteractionDenial TrapPlacementCanceled(HoldCancelReason reason) => new InteractionDenial(InteractionDenialKind.TrapPlacementCanceled, (byte)reason);
        public static InteractionDenial WeaponUse(WeaponUseDenyReason reason) => new InteractionDenial(InteractionDenialKind.WeaponUse, (byte)reason);

        // Kind에 맞는 사유 enum으로 되돌린다. 짝은 InteractionDenialKind 주석이 정한다.
        public T ReasonAs<T>() where T : struct, Enum => (T)Enum.ToObject(typeof(T), Code);

        public override string ToString() => Kind + ":" + Code;
    }
}
