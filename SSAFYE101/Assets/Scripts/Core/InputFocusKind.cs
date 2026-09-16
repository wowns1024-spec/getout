namespace GetOut.Core
{
    /// UI 포커스 등급. 값이 작을수록 강하고, 한 씬에 여럿이면 가장 강한 것 하나만 적용된다
    /// (Modal > Panel > Overlay). J3 확정(09-16): 금고 조작 중 휠은 무시 → Panel이 Overlay를 덮는다.
    /// 등급별로 무엇이 0이 되는지는 Player의 InputFocusMask가 정본이다.
    public enum InputFocusKind
    {
        /// 전부 잠금 — 이동·시점·모든 버튼이 0. 로비·설정 같은 전체 화면 UI
        Modal = 0,

        /// 제자리에 서서 조작. 이동·시선·Sprint·Fire·Drop·Slot1~4·TrapWheel 0,
        /// Jump(미니게임 키)·AltFire(조작 이탈)·Interact(빠루) 통과. 금고 키패드 (-407)
        Panel = 1,

        /// 움직이면서 고른다. 시선·Fire·AltFire·Interact·Drop·Slot1~4·TrapWheel 0,
        /// 이동·Sprint·Jump 통과. 함정 휠 — 커서로 부채꼴을 고르므로 시선만 막는다 (-407)
        Overlay = 2,
    }
}