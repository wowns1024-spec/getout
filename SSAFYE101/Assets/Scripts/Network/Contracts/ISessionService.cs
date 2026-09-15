using System;

namespace GetOut.Network
{
    /// <summary>
    /// 방 생성과 참가를 담당한다. 시작 화면과 방 참가 화면이 사용한다.
    ///
    /// 메서드 이름이 Request로 시작하는 것은 의도적이다.
    /// 호출은 요청이며 확정이 아니다. 결과는 이벤트로 전달된다
    /// (요구사항 문서 269행).
    ///
    /// 구독은 UI가 서비스 주입을 받은 뒤 시작하고 OnDisable에서 반드시 해제한다.
    /// 해제하지 않으면 Scene 언로드 후 파괴된 객체를 호출해 예외가 발생한다.
    /// </summary>
    public interface ISessionService
    {
        /// <summary>
        /// 방 만들기 버튼 활성화 기준. Network 관점의 가능 여부다.
        ///
        /// 고정값이 아니다. 네트워크 초기화가 끝나기 전에는 false이고,
        /// 연결이 끊기면 false로, 복구되면 다시 true로 바뀔 수 있다.
        /// 변경은 SessionAvailabilityChanged로 통지한다.
        /// </summary>
        bool CanCreateRoom { get; }

        /// <summary>
        /// Network가 지금 참가 요청을 받을 수 있는 상태인지.
        /// 초기화 완료 여부와 진행 중인 요청 유무만 반영한다.
        ///
        /// 방 코드 입력값은 UI 내부 상태이므로 Network가 알지 못한다.
        /// 빈 코드나 형식 검증은 UI가 담당하며, 참가 버튼 활성화는
        /// 이 값과 UI의 입력값 검증을 함께 판단해 결정한다.
        ///
        /// CanCreateRoom과 마찬가지로 고정값이 아니다.
        /// 변경은 SessionAvailabilityChanged로 통지한다.
        /// </summary>
        bool CanRequestJoin { get; }

        AsyncOperationState CreateRoomState { get; }

        AsyncOperationState JoinRoomState { get; }

        /// <summary>
        /// 마지막 방 생성 실패 사유 (계약 v1.1).
        ///
        /// CreateRoomState 가 Error 일 때만 None 이 아니다. UI 는 CreateRoomStateChanged(Error)
        /// 를 받은 자리에서 이 값을 읽는다. 구현은 사유를 먼저 확정한 뒤 상태 변경을
        /// 알리므로, 이벤트 처리 중에 확정된 값을 볼 수 있다.
        ///
        /// 새 생성 요청을 시작하거나 로비에서 나오면 None 으로 돌아간다.
        /// </summary>
        CreateRoomFailure LastCreateRoomFailure { get; }

        /// <summary>
        /// CanCreateRoom 또는 CanRequestJoin이 변경됐을 때 발생한다.
        /// 변경된 값을 인자로 전달하지 않으므로 UI가 두 속성을 다시 읽는다.
        ///
        /// 두 값을 하나의 이벤트로 묶은 이유는 변경 원인이 같기 때문이다.
        /// 네트워크 초기화 완료, 연결 해제, 연결 복구가 두 값을 함께 바꾼다.
        /// PlayerListChanged와 동일한 "이벤트로 알리고 값은 다시 읽는" 방식이다.
        /// </summary>
        event Action SessionAvailabilityChanged;

        event Action<AsyncOperationState> CreateRoomStateChanged;

        event Action<AsyncOperationState> JoinRoomStateChanged;

        /// <summary>
        /// 참가 시도가 끝났을 때. 성공 여부는 JoinRoomResult.IsSuccess로 판단한다.
        /// </summary>
        event Action<JoinRoomResult> JoinRoomCompleted;

        /// <summary>
        /// 지금 로비 안인가. <b><c>LobbyEntered</c> 의 현재값 짝이다.</b>
        ///
        /// <para>
        /// <b>왜 값이 따로 있어야 하나.</b> 늦게 켜진 화면은 그 이벤트를 이미 놓쳤을 수
        /// 있다. 값이 없으면 「구독하고 지금 값으로 한 번 채운다」를 할 수 없어
        /// <b>기본 화면에 머문다.</b> 이 계약의 다른 이벤트에는 그 짝이 다 있는데
        /// (<see cref="CanCreateRoom"/> · <c>CreateRoomState</c> · <c>JoinRoomState</c>)
        /// 이것만 없었다.
        /// </para>
        ///
        /// <para>
        /// <b>파티 로비 복귀에서 실제로 걸렸다.</b> 복귀는 로비 씬을 다시 로드하므로
        /// 그 씬의 화면이 새 인스턴스로 기본 상태에 서는데, 세션은 로비를 떠난 적이
        /// 없어 <c>LobbyEntered</c> 가 다시 나지 않는다. 2피어 실측에서 화면이
        /// 메인 메뉴에 머무는 것을 봤다 (S15P21E101-259, 2026-09-09).
        /// </para>
        /// </summary>
        bool IsInLobby { get; }

        /// <summary>방 생성 또는 참가로 로비에 진입했을 때. UI 화면 전환 신호.</summary>
        event Action LobbyEntered;

        /// <summary>비공개 방 생성을 요청한다.</summary>
        void RequestCreateRoom();

        /// <summary>
        /// 방 코드로 참가를 요청한다. 재시도도 같은 코드로 이 메서드를 다시 호출한다.
        /// 방 코드 형식 검증 규칙은 기획 확정 전까지 교체 가능한 형태로 유지한다.
        /// </summary>
        void RequestJoinRoom(string roomCode);
    }
}
