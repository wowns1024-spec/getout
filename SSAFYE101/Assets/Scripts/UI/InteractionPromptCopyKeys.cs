using GetOut.Interaction;

namespace GetOut.UI
{
    /// <summary>
    /// 바닥 장비 안내의 번역 키 표.
    ///
    /// <para>
    /// 조준 후보가 종류까지 싣게 되면서(<see cref="AimState.InteractableEquipment"/>) 프롬프트가
    /// 「· 장비」 대신 실제 이름을 그린다. 그 이름과 둘째 줄 용도 안내가 어떤 키를 쓰는지는 여기 한 곳이다 —
    /// 표시 층(<see cref="InteractionPromptSource"/>)과 번역 테이블 생성기(Editor)가 같은 표를 본다.
    /// </para>
    ///
    /// <para>
    /// 키만 낸다. 문구는 번역 테이블이 가지고, 없는 키는 호출부가 종류 단위 안내로 되돌린다.
    /// </para>
    /// </summary>
    public static class InteractionPromptCopyKeys
    {
        /// <summary>장비 이름 키. 새 종류가 생기면 여기와 번역 테이블에 같이 는다.</summary>
        public static string Equipment(EquipmentKind kind) => kind switch
        {
            EquipmentKind.TranquilizerGun => "equipment-tranquilizer-gun",
            EquipmentKind.TaserGun => "equipment-taser-gun",
            EquipmentKind.Scissors => "equipment-scissors",
            EquipmentKind.Crowbar => "equipment-crowbar",
            EquipmentKind.Lockpick => "equipment-lockpick",
            EquipmentKind.FryingPan => "equipment-frying-pan",
            EquipmentKind.BaseballBat => "equipment-baseball-bat",
            EquipmentKind.CableTie => "equipment-cable-tie",
            _ => null
        };

        /// <summary>
        /// 둘째 줄 용도 안내 키. <b>없는 종류가 있는 것이 정상이다</b> — 문안이 확정된 5종만 있고
        /// (2026-09-20 사용자 확정) 나머지는 이름만 뜬다. 빈 줄을 그리지 않으려고 null 로 구분한다.
        /// </summary>
        public static string EquipmentHint(EquipmentKind kind) => kind switch
        {
            EquipmentKind.Scissors => "equipment-hint-scissors",
            EquipmentKind.Crowbar => "equipment-hint-crowbar",
            EquipmentKind.FryingPan => "equipment-hint-frying-pan",
            EquipmentKind.BaseballBat => "equipment-hint-baseball-bat",
            EquipmentKind.CableTie => "equipment-hint-cable-tie",
            _ => null
        };
    }
}
