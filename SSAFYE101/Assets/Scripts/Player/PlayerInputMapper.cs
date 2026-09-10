using Fusion;
using GetOut.Core;
using GetOut.Network;

namespace GetOut.Player
{
    /// <summary>
    /// Network input을 순수 계산 계층에서 사용하는 의도로 변환한다.
    /// 입력 축과 버튼 에지 규약을 한 곳에서 검증할 수 있도록 한다.
    /// </summary>
    public static class PlayerInputMapper
    {
        public static MoveIntent ToMoveIntent(PlayerInputData data, NetworkButtons previousButtons)
        {
            NetworkButtons pressed = data.Buttons.GetPressed(previousButtons);

            return ToMoveIntent(
                data,
                data.Buttons.IsSet((int)PlayerInputButton.Sprint),
                pressed.IsSet((int)PlayerInputButton.Jump));
        }

        public static MoveIntent ToMoveIntent(PlayerInputData data)
            => ToMoveIntent(data, false, false);

        public static MoveIntent ToMoveIntent(PlayerInputData data, bool sprintHeld, bool jumpPressed)
        {
            return new MoveIntent
            {
                moveX = data.MoveDirection.x,
                moveZ = data.MoveDirection.y,
                sprintHeld = sprintHeld,
                jumpPressed = jumpPressed
            };
        }

        public static LookIntent ToLookIntent(PlayerInputData data)
            => new LookIntent(data.LookDelta.x, data.LookDelta.y);
    }
}
