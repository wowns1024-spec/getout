using GetOut.Core;
using GetOut.Network;
using UnityEngine;

namespace GetOut.Player
{
    /// UI 포커스 등급별로 보낼 입력을 지운다. 로컬 InputAction은 건드리지 않는다 — 구조체만 (-407)
    public static class InputFocusMask
    {
        public static PlayerInputData Apply(PlayerInputData data, InputFocusKind kind)
        {
            switch (kind)
            {
                case InputFocusKind.Modal:
                    return default;

                case InputFocusKind.Panel:
                    data.MoveDirection = Vector2.zero;
                    data.LookDelta = Vector2.zero;
                    data.AbsoluteLook = false;   // absolute look is masked with the delta (host keeps the current look)
                    Clear(ref data, PlayerInputButton.Sprint, PlayerInputButton.Fire, PlayerInputButton.Drop,
                          PlayerInputButton.TrapWheel);
                    ClearSlots(ref data);
                    return data;

                case InputFocusKind.Overlay:
                    data.LookDelta = Vector2.zero;
                    data.AbsoluteLook = false;
                    Clear(ref data, PlayerInputButton.Fire, PlayerInputButton.AltFire, PlayerInputButton.Interact,
                          PlayerInputButton.Drop, PlayerInputButton.TrapWheel);
                    ClearSlots(ref data);
                    return data;

                default:
                    return data;
            }
        }

        private static void Clear(ref PlayerInputData data, params PlayerInputButton[] buttons)
        {
            foreach (var b in buttons) data.Buttons.Set((int)b, false);
        }

        private static void ClearSlots(ref PlayerInputData data)
        {
            for (int i = 0; i < 4; i++) data.Buttons.Set((int)PlayerInputButton.Slot1 + i, false);
        }
    }
}