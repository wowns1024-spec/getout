using System;
using System.Collections.Generic;
using Fusion;
using Fusion.Sockets;

namespace GetOut.Network
{
    /// <summary>
    /// <see cref="INetworkRunnerCallbacks"/> 중 우리가 쓰는 넷만 델리게이트로 넘기는 중계기.
    ///
    /// 인터페이스가 19개를 요구하는데 그중 넷만 필요하다.
    /// <see cref="NetworkServices"/> 에 직접 구현하면 빈 메서드 열다섯 개가 섞여
    /// "얇은 래퍼" 라는 그 파일의 목적이 흐려진다. 그래서 여기로 뺐다.
    ///
    /// 러너에는 <c>runner.AddCallbacks(relay)</c> 로 등록한다.
    /// </summary>
    public sealed class RunnerCallbackRelay : INetworkRunnerCallbacks
    {
        /// <summary>
        /// 누가 들어왔다. Host 에서만 의미가 있다.
        ///
        /// <see cref="FusionLobbyBackend"/> 도 <c>IPlayerJoined</c> 로 같은 것을 받는다.
        /// 둘 다 살려두는 이유는 Fusion 이 그 인터페이스를 자동 호출하는지 아직 확인하지 못했기 때문이다.
        /// 두 경로가 겹쳐 두 번 불려도 코어가 중복을 무시하므로 안전하다.
        /// </summary>
        public Action<PlayerRef> PlayerJoined;

        /// <summary>누가 나갔다. 위와 같은 이유로 이중 경로다.</summary>
        public Action<PlayerRef> PlayerLeft;

        /// <summary>서버가 사라졌다. Host 이탈로 본다.</summary>
        public Action HostLost;

        /// <summary>그 밖의 연결 실패. 정상 종료는 여기로 오지 않는다.</summary>
        public Action Disconnected;

        public void OnPlayerJoined(NetworkRunner runner, PlayerRef player) => PlayerJoined?.Invoke(player);

        public void OnPlayerLeft(NetworkRunner runner, PlayerRef player) => PlayerLeft?.Invoke(player);

        public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason) => HostLost?.Invoke();

        public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason)
            => Disconnected?.Invoke();

        /// <summary>
        /// 러너가 멈췄다.
        ///
        /// <see cref="ShutdownReason.Ok"/> 는 우리가 <c>LeaveSession</c> 으로 끈 경우다.
        /// 그때는 코어가 이미 SelfLeft 로 퇴장을 확정했으므로 다시 알리지 않는다.
        /// </summary>
        public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason)
        {
            if (shutdownReason == ShutdownReason.Ok) { return; }

            Disconnected?.Invoke();
        }

        // ────────────────────────────────────────────────────────────
        //  쓰지 않는 콜백 — 인터페이스가 요구해서 비워둔다
        // ────────────────────────────────────────────────────────────

        public void OnConnectRequest(
            NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }

        public void OnConnectedToServer(NetworkRunner runner) { }

        public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }

        public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }

        public void OnInput(NetworkRunner runner, NetworkInput input) { }

        public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }

        public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }

        public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }

        public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }

        public void OnReliableDataReceived(
            NetworkRunner runner, PlayerRef player, ReliableKey key, ReadOnlySpan<byte> data) { }

        public void OnSceneLoadDone(NetworkRunner runner) { }

        public void OnSceneLoadStart(NetworkRunner runner) { }

        public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) { }

        // SimulationMessagePtr 는 폐기 예정으로 표시돼 있지만 인터페이스가 아직 요구한다.
        // 우리가 쓰지 않는 콜백이라 경고만 좁게 끈다.
#pragma warning disable CS0618
        public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
#pragma warning restore CS0618
    }
}
