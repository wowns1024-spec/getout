namespace GetOut.Core
{
    /// UI 포커스 등급. 겹치면 Modal이 이긴다.
    public enum InputFocusKind
    {
        /// 전부 잠금 — 이동·시점·모든 버튼이 0. 로비·설정 같은 전체 화면 UI
        Modal = 0,

        /// 게임플레이 키는 산다 — 이동·시점·Slot1~4만 0.
        /// 금고 키패드·함정 휠처럼 화면 일부만 덮는 UI (J3 요청, -407)
        Panel = 1,
        /// 움직이면서 고른다. 시선·Fire·AltFire·Interact·Drop·Slot1~4·TrapWheel 0,
        /// 이동·Sprint·Jump 통과. 함정 휠 — 커서로 부채꼴을 고르므로 시선만 막는다 (-407)
        Overlay = 2,
    }
}