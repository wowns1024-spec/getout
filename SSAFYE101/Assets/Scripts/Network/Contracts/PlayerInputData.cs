using Fusion;
using UnityEngine;

namespace GetOut.Network
{
    /// <summary>
    /// 플레이어가 매 틱 서버로 보내는 입력.
    ///
    /// 필드 구성은 Player 담당이 정한 것이고 여기서는 선언만 한다.
    /// 바꿔야 하면 Player 담당의 요청으로만 바꾼다.
    ///
    /// 선언 위치가 GetOut.Network 인 이유는 어셈블리 순환 참조 때문이다.
    /// GetOut.Player 가 GetOut.Network 를 참조하므로 반대 방향은 만들 수 없다.
    /// 이 어셈블리는 AssembliesToWeave 에 이미 등록돼 있어 추가 설정도 필요 없다.
    ///
    /// 다른 Contracts 타입과 달리 readonly struct 가 아니고 프로퍼티도 쓰지 않는다.
    /// Fusion 이 수신 측에서 필드에 직접 값을 채우기 때문에 쓰기 가능한 public 필드여야 한다.
    ///
    /// 보내지 않기로 한 것과 이유:
    ///   - 마우스 감도: 클라이언트 로컬 설정이다. 곱한 결과만 보내면 된다
    ///   - 스태미나: 서버가 계산한다. 클라이언트가 보내면 조작할 수 있다
    ///   - 시선의 절대 각도: <see cref="LookDelta"/> 참고
    /// </summary>
    public struct PlayerInputData : INetworkInput
    {
        /// <summary>WASD 이동 입력. x 는 좌우, y 는 앞뒤이며 각 축은 -1~1 이다.</summary>
        public Vector2 MoveDirection;

        /// <summary>
        /// 이번 틱의 시선 회전량. 절대 각도가 아니라 변화량이다.
        /// 마우스 감도가 이미 곱해진 값이 온다.
        ///
        /// 절대 각도를 받지 않는 이유는 상하 한계각을 서버가 강제하기 위한 것이다.
        /// 서버가 변화량을 누적해 각도를 들고 있어야 범위 밖 값을 거를 수 있다.
        /// 절대 각도를 그대로 받으면 클라이언트가 한계 밖 값을 보낼 수 있다.
        /// </summary>
        public Vector2 LookDelta;

        /// <summary>
        /// 눌린 버튼. 비트 하나가 버튼 하나다.
        /// bool 을 따로 두는 것보다 작아서 매 틱 나가는 입력에 유리하다.
        /// 자리 번호는 <see cref="PlayerInputButton"/> 을 쓴다.
        /// </summary>
        public NetworkButtons Buttons;
    }

    /// <summary>
    /// 버튼 자리 번호. 값이 그대로 비트 위치가 되어 네트워크로 나간다.
    ///
    /// 숫자를 명시해 둔 이유는 순서가 바뀌면 송신과 수신이 어긋나기 때문이다.
    /// 버튼을 추가할 때는 반드시 맨 뒤에 붙이고 기존 숫자는 건드리지 않는다.
    /// 가운데에 끼워 넣으면 예전 빌드와 새 빌드가 서로 다른 버튼을 누른 것으로 읽는다.
    /// </summary>
    public enum PlayerInputButton
    {
        Jump = 0,
        Sprint = 1,
        Interact = 2
    }
}
