using GetOut.Core;

namespace GetOut.Interaction
{
    // 우리 어휘(EquipmentKind·TrapKind) → 표시 어휘(Core의 HeldItemKind) 변환.
    //
    // Core는 아무것도 참조하지 않으므로 조회 계약이 우리 enum을 돌려줄 수 없다. Player에게는
    // "어떤 모델을 붙일까" 하나만 필요하므로 표시용 값을 Core에 따로 두고 여기서 접는다.
    //
    // 종류가 늘면 이 표와 HeldItemKind 목록이 어긋날 수 있다 — 정합 테스트(HeldItemMappingTests)가
    // 모든 값에 대응이 있는지 확인한다. default로 흘리지 않고 명시적으로 다 적는 이유가 그것이다.
    public static class HeldItemMapping
    {
        public static HeldItemKind FromEquipment(EquipmentKind kind)
        {
            switch (kind)
            {
                case EquipmentKind.TranquilizerGun: return HeldItemKind.TranquilizerGun;
                case EquipmentKind.TaserGun: return HeldItemKind.TaserGun;
                case EquipmentKind.Scissors: return HeldItemKind.Scissors;
                case EquipmentKind.Crowbar: return HeldItemKind.Crowbar;
                case EquipmentKind.Lockpick: return HeldItemKind.Lockpick;
                case EquipmentKind.FryingPan: return HeldItemKind.FryingPan;
                case EquipmentKind.BaseballBat: return HeldItemKind.BaseballBat;
                case EquipmentKind.CableTie: return HeldItemKind.CableTie;
                default: return HeldItemKind.None;
            }
        }

        // 표시 어휘 → 우리 어휘(장비만). 복제된 표시값에서 규칙 설정을 되찾을 때 쓴다 — 공격 승인 신호의
        // AttackWeapon(HeldItemKind)으로 그 무기의 재사용 대기를 조회하는 자리가 그것이다.
        // 맨손·함정은 장비가 아니므로 거짓이다. 위 표의 역이라 왕복 정합을 테스트가 고정한다.
        public static bool TryToEquipment(HeldItemKind kind, out EquipmentKind equipment)
        {
            switch (kind)
            {
                case HeldItemKind.TranquilizerGun: equipment = EquipmentKind.TranquilizerGun; return true;
                case HeldItemKind.TaserGun: equipment = EquipmentKind.TaserGun; return true;
                case HeldItemKind.Scissors: equipment = EquipmentKind.Scissors; return true;
                case HeldItemKind.Crowbar: equipment = EquipmentKind.Crowbar; return true;
                case HeldItemKind.Lockpick: equipment = EquipmentKind.Lockpick; return true;
                case HeldItemKind.FryingPan: equipment = EquipmentKind.FryingPan; return true;
                case HeldItemKind.BaseballBat: equipment = EquipmentKind.BaseballBat; return true;
                case HeldItemKind.CableTie: equipment = EquipmentKind.CableTie; return true;
                default: equipment = default; return false;
            }
        }

        // TrapKind.None은 "손에 함정이 없다"는 뜻이라 맨손으로 떨어진다.
        public static HeldItemKind FromTrap(TrapKind kind)
        {
            switch (kind)
            {
                case TrapKind.Lego: return HeldItemKind.TrapLego;
                case TrapKind.Banana: return HeldItemKind.TrapBanana;
                case TrapKind.Slime: return HeldItemKind.TrapSlime;
                case TrapKind.Punch: return HeldItemKind.TrapPunch;
                case TrapKind.Collapse: return HeldItemKind.TrapCollapse;
                case TrapKind.Flour: return HeldItemKind.TrapFlour;
                case TrapKind.Bounce: return HeldItemKind.TrapBounce;
                default: return HeldItemKind.None;
            }
        }
    }
}
