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
    /// <para>
    /// <b>두 Vector2 는 뜻이 다르다. 바꿔 넣어도 컴파일러가 잡지 못한다.</b>
    /// 아래 축 설명을 그대로 따를 것.
    /// </para>
    ///
    /// 보내지 않기로 한 것과 이유:
    ///   - 마우스 감도: 클라이언트 로컬 설정이다. 곱한 결과만 보내면 된다
    ///   - 스태미나: 서버가 계산한다. 클라이언트가 보내면 조작할 수 있다
    ///   - 시선의 절대 각도: <see cref="LookDelta"/> 참고
    /// </summary>
    public struct PlayerInputData : INetworkInput
    {
        /// <summary>
        /// WASD 이동 입력. 각 축은 -1~1 이다.
        ///
        ///   x = 좌우 (오른쪽이 +)
        ///   y = 앞뒤 (앞이 +)
        ///
        /// 월드 방향으로 옮길 때는 <c>(x, 0, y)</c> 다.
        /// <c>(x, y, 0)</c> 으로 쓰면 앞뒤가 위아래가 된다.
        /// </summary>
        public Vector2 MoveDirection;

        /// <summary>
        /// 이번 틱의 시선 회전량. 절대 각도가 아니라 변화량이다.
        /// 마우스 감도가 이미 곱해진 값이 온다.
        ///
        ///   x = 오른쪽이 +
        ///   y = 위쪽이 +
        ///
        /// <b>유니티 좌표계가 아니라 입력 원값 기준이다</b> (Player 담당 결정, 2026-08-26).
        ///
        /// 그래서 적용할 때 pitch 부호를 뒤집어야 한다. 유니티는 X축을 + 로 돌리면
        /// 시선이 아래로 가므로, y 를 그대로 넣으면 위아래가 반대로 움직인다.
        /// 축도 엇갈린다. x 는 Y축(yaw), y 는 X축(pitch)에 대응한다.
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
    /// 버튼 자리 번호.
    ///
    /// <b>이 값은 비트마스크가 아니라 비트의 위치다.</b>
    /// Fusion 의 <c>NetworkButtons.IsSet</c> 이 받는 인자가 "index" 로 문서화돼 있고,
    /// 0 이 0번 비트, 1 이 1번 비트를 뜻한다.
    ///
    /// <para>
    /// <b><c>[System.Flags]</c> 를 붙이지 않는다.</b> 그 특성은 값이 2의 거듭제곱이라는
    /// 관례를 뜻해서, 붙여두면 다음 사람이 관례에 맞춰 1, 2, 4 로 고치게 된다.
    /// 그러면 Fusion 은 1번·2번·4번 비트로 읽어 0번을 비우고 3번을 건너뛴다.
    /// 컴파일도 되고 경고도 없이 자리만 어긋난다.
    /// (Player 담당과 확인함, 2026-08-26)
    /// </para>
    ///
    /// 버튼을 추가할 때는 반드시 맨 뒤에 붙이고 기존 숫자는 건드리지 않는다.
    /// 가운데에 끼워 넣으면 예전 빌드와 새 빌드가 서로 다른 버튼을 누른 것으로 읽는다.
    /// </summary>
    public enum PlayerInputButton
    {
        Jump = 0,
        Sprint = 1,
        Interact = 2,

        // 이하 계약 v1.1 — 맨 뒤 append, 기존 숫자 보존 (S15P21E101-129, Interaction 요청)
        // 셋 다 "눌려 있음" 상태로 전송한다. 즉시형 판정이 필요한 소비자는
        // GetPressed(previousButtons) 로 상승 에지를 검출할 것. IsSet 은 상태다.

        /// <summary>좌클릭. 무기 발사·배치 확정 등 — 해석은 소비자 몫.</summary>
        Fire = 3,

        /// <summary>우클릭. 조준·배치 취소 등 — 해석은 소비자 몫.</summary>
        AltFire = 4,

        /// <summary>들고 있는 아이템 내려놓기.</summary>
        Drop = 5,

        // 이하 계약 v1.2 — 맨 뒤 append, 기존 숫자 보존 (S15P21E101-403, Interaction 요청)
        // 전송은 v1.1과 같이 "눌려 있음" 상태다. Slot1~4는 소비자가
        // GetPressed(previousButtons)로 에지를 검출해 쓰고, TrapWheel은 눌림 자체를 읽는다.
        // 한 틱 펄스(큐)로 보내지 않는 이유: Slot 전환은 Host 확정이라 왕복이 필수인데,
        // 입력이 한 번이라도 유실되면 전환이 통째로 사라진다. 상태로 보내면 누르고 있는
        // 여러 틱 중 하나만 닿아도 에지가 선다 (J3 실측: 짧은 누름 2~6틱은 Host에 자주 못 닿음)
        //
        // 이름이 계약이다. Interaction이 Enum.GetName으로 확인하므로
        // 이름 변경·순서 변경 시 손 전환이 예외 없이 꺼진 채 남는다.

        /// <summary>1~4. 손에 들 슬롯 선택. 소비자가 에지로 판정.</summary>
        Slot1 = 6,
        Slot2 = 7,
        Slot3 = 8,
        Slot4 = 9,

        /// <summary>G. 함정 휠. 누르고 있는 동안 참.</summary>
        TrapWheel = 10,
    }
}
