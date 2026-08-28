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
        /// <b>입퇴장 통보는 이 릴레이 한 곳으로만 받는다.</b>
        /// <c>NetworkBehaviour</c> 에 <c>IPlayerJoined</c> 를 붙여도 Fusion 이 자동으로 부르지만
        /// (2026-08-27 2피어로 확인), 그쪽은 로비 백엔드 안에만 있어 로비 밖에서는 쓸 수 없다.
        /// 호스트 이탈·연결 끊김과 같은 자리에 모아두는 편이 경계가 하나로 설명된다.
        /// </summary>
        public Action<PlayerRef> PlayerJoined;

        /// <summary>누가 나갔다. 위와 같은 이유로 여기 하나만 쓴다.</summary>
        public Action<PlayerRef> PlayerLeft;

        /// <summary>서버가 사라졌다. Host 이탈로 본다.</summary>
        public Action HostLost;

        /// <summary>그 밖의 연결 실패. 정상 종료는 여기로 오지 않는다.</summary>
        public Action Disconnected;

        /// <summary>
        /// 이번 틱에 보낼 입력을 채워 줄 사람. <b>채우는 것은 Player 담당이다.</b>
        ///
        /// <para>
        /// 비워두면 입력을 보내지 않는다. 그 상태에서는 Fusion 이
        /// <c>could not add input to buffer</c> 경고를 계속 남긴다.
        /// </para>
        ///
        /// <b>이 델리게이트는 매 틱 불린다. 프레임마다가 아니다.</b>
        /// 틱은 프레임보다 드물게 오므로, 여기서 마우스 delta 를 그때그때 읽으면
        /// 틱과 틱 사이의 움직임이 버려진다. 프레임마다 쌓아두고
        /// 여기서 쌓인 값을 넘긴 뒤 비우는 방식이어야 한다.
        ///
        /// <para>
        /// <b><see cref="PlayerInputData"/> 가 아니라 <see cref="NetworkInput"/> 을 넘긴다.</b>
        /// 받는 쪽이 <c>input.Set(data)</c> 까지 한다. Player 담당의
        /// <c>PlayerInputAdapter.CollectInput(NetworkInput)</c> 이 이미 그 모양이고,
        /// <c>GetOut.Network</c> 는 <c>GetOut.Player</c> 를 참조할 수 없어
        /// 이쪽에서 그 타입을 알 방법이 없다 (2026-08-28 J2 와 맞춤).
        /// </para>
        ///
        /// <see cref="NetworkServices.SetInputProvider"/> 로 등록한다.
        /// </summary>
        public Action<NetworkInput> ProvideInput;

        /// <summary>
        /// 네트워크 씬을 다 읽었다. <b>모든 피어에서 불린다.</b>
        ///
        /// 플레이어를 세울 수 있게 되는 시점이다. 세션이 시작될 때 한 번 불리고,
        /// 그 뒤 <c>Runner.LoadScene</c> 으로 씬을 바꿀 때마다 다시 불린다.
        ///
        /// <b>씬이 바뀌면 그 전에 스폰한 오브젝트는 사라진다</b>
        /// (<c>NetworkSpawnFlags.DontDestroyOnLoad</c> 를 주지 않는 한).
        /// 그래서 여기서 다시 세워야 한다.
        /// </summary>
        public Action SceneLoadDone;

        public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
        {
            PlayerJoined?.Invoke(player);
        }

        public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
        {
            PlayerLeft?.Invoke(player);
        }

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

        /// <summary>
        /// Fusion 이 "이번 틱 입력을 내놔라" 하고 부른다.
        ///
        /// <b>등록된 사람이 없으면 아무것도 넣지 않는다.</b>
        /// 빈 <see cref="PlayerInputData"/> 라도 넣으면 안 된다.
        /// 그러면 입력이 없는 상태와 "가만히 있으라는 입력" 이 구분되지 않아,
        /// 나중에 입력이 끊긴 것을 알아챌 방법이 없어진다.
        /// </summary>
        public void OnInput(NetworkRunner runner, NetworkInput input)
        {
            ProvideInput?.Invoke(input);
        }

        public void OnSceneLoadDone(NetworkRunner runner) => SceneLoadDone?.Invoke();

        // ────────────────────────────────────────────────────────────
        //  쓰지 않는 콜백 — 인터페이스가 요구해서 비워둔다
        // ────────────────────────────────────────────────────────────

        public void OnConnectRequest(
            NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }

        public void OnConnectedToServer(NetworkRunner runner) { }

        public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }

        public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }

        public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }

        public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }

        public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }

        public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }

        public void OnReliableDataReceived(
            NetworkRunner runner, PlayerRef player, ReliableKey key, ReadOnlySpan<byte> data) { }

        public void OnSceneLoadStart(NetworkRunner runner) { }

        public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) { }

        // SimulationMessagePtr 는 폐기 예정으로 표시돼 있지만 인터페이스가 아직 요구한다.
        // 우리가 쓰지 않는 콜백이라 경고만 좁게 끈다.
#pragma warning disable CS0618
        public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
#pragma warning restore CS0618
    }
}
