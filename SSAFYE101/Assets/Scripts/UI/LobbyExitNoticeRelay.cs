using GetOut.Network;
using UnityEngine;

namespace GetOut.UI
{
    /// <summary>로비 UI가 없는 경기 중에도 종료 사유를 받아 다음 로비 화면으로 넘긴다.</summary>
    [DisallowMultipleComponent]
    public sealed class LobbyExitNoticeRelay : MonoBehaviour
    {
        private NetworkServices _services;
        private ILobbyService _lobby;

        public static void Ensure(NetworkServices services)
        {
            if (services == null) return;
            var relay = services.GetComponent<LobbyExitNoticeRelay>();
            if (relay == null) relay = services.gameObject.AddComponent<LobbyExitNoticeRelay>();
            relay.Initialize(services);
        }
        private void Initialize(NetworkServices services)
        {
            if (_services != null) return;
            // NetworkServices의 기존 DontDestroyOnLoad 수명을 따른다. 별도 전역 객체는 만들지 않는다.
            _services = services;
            _services.LobbyAvailable += AttachLobby;
            _services.LobbyRebuilt += AttachLobby;
            AttachLobby();
        }
        private void AttachLobby()
        {
            var next = _services.Lobby;
            // 본게임에서는 공개 Lobby가 null이지만 기존 코디네이터가 종료 이벤트를 계속 제공한다.
            if (next == null || ReferenceEquals(next, _lobby)) return;
            DetachLobby();
            LobbyExitNoticeStore.Clear(_services);
            _lobby = next;
            _lobby.LobbyExited += Exited;
        }
        private void Exited(LobbyExitReason reason)
        {
            LobbyExitNoticeStore.Publish(_services, reason);
            DetachLobby();
        }
        private void DetachLobby()
        {
            if (_lobby != null) _lobby.LobbyExited -= Exited;
            _lobby = null;
        }
        private void OnDestroy()
        {
            if (_services != null)
            {
                _services.LobbyAvailable -= AttachLobby;
                _services.LobbyRebuilt -= AttachLobby;
                LobbyExitNoticeStore.Clear(_services);
            }
            DetachLobby(); _services = null;
        }
    }
}
