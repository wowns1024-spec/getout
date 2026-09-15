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
    }
}