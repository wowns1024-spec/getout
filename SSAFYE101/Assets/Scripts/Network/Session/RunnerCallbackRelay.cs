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

        /// <summary>
        /// 서버와의 연결이 끊겼다.
        ///
        /// <para>
        /// <b>사유를 봐야 한다.</b> 예전에는 무조건 <see cref="HostLost"/> 로 넘겼다.
        /// 그러면 인터넷이 끊긴 사람에게도 "방장이 나갔습니다" 가 뜬다.
        /// </para>
        ///
        /// <code>
        /// ByRemote   상대가 끊었다 — 우리 구조에서 상대는 방을 닫은 Host 다
        /// Timeout    연결 시간 초과 — 진짜 오류다
        /// Requested  우리가 요청했다 — 코어가 이미 SelfLeft 로 확정했다
        /// </code>
        ///
        /// <b>이 콜백은 Host 가 나갈 때 불리지 않았다</b> (2026-09-01 2피어 실측).
        /// 그때는 <see cref="OnShutdown"/> 하나만 온다.
        ///
        /// <para>
        /// <b>Host 본인에게는 <see cref="HostLost"/> 를 보내지 않는다.</b>
        /// Host 도 Photon 서버에 붙어 있어서, 서버가 호스트를 끊으면 여기로 <c>ByRemote</c> 가
        /// 온다. 역할을 안 보면 방장 본인에게 "방장이 나갔습니다" 가 뜬다
        /// (MR !96 리뷰 지적).
        /// </para>
        /// </summary>
        public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason)
        {
            if (reason == NetDisconnectReason.ByRemote && IsClientPeer(runner))
            {
                HostLost?.Invoke();

                return;
            }

            Disconnected?.Invoke();
        }

        public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason)
            => Disconnected?.Invoke();

        /// <summary>
        /// 러너가 멈췄다.
        ///
        /// <see cref="ShutdownReason.Ok"/> 는 우리가 <c>LeaveSession</c> 으로 끈 경우다.
        /// 그때는 코어가 이미 SelfLeft 로 퇴장을 확정했으므로 다시 알리지 않는다.
        ///
        /// <para>
        /// <b>Host 가 나가면 남은 피어는 여기로만 통보를 받는다.</b>
        /// <see cref="OnDisconnectedFromServer"/> 는 불리지 않는다 (2026-09-01 2피어 실측).
        /// 그래서 사유를 여기서 갈라야 한다. 안 가르면 전부 NetworkError 가 되어,
        /// 계약상 HostLeft 를 받아야 할 남은 인원이 "연결 오류" 안내를 본다.
        /// </para>
        /// </summary>
        public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason)
        {
            if (shutdownReason == ShutdownReason.Ok) { return; }

            if (IsRoomClosedByHost(runner, shutdownReason))
            {
                HostLost?.Invoke();

                return;
            }

            Disconnected?.Invoke();
        }

        /// <summary>Host 가 방을 닫아서 세션이 끝난 것인지.</summary>
        /// <remarks>
        /// <b>실측한 값만 넣는다.</b> 통신 오류를 <c>HostLeft</c> 로 덮으면
        /// 진짜 오류가 영영 안 보인다. UI 가 명시적으로 금지한 방향이기도 하다.
        ///
        /// <para>
        /// <c>GameClosed</c> 도 뜻은 맞지만 아직 관측하지 못했다. 문서상
        /// "참가하려는 방이 닫혔다" 로 참가 실패 쪽 값이라 여기 넣지 않았다.
        /// 남은 피어에서 실제로 보이면 그때 추가한다.
        /// </para>
        ///
        /// <para>
        /// <b>Host 본인에게는 성립하지 않는다.</b> "방장이 나갔다" 를 방장에게 알릴 수는 없다.
        /// Photon 이 서버 쪽 사정으로 방을 닫으면(대시보드에서 앱 비활성화, 방 수명 만료,
        /// 점검) Host 피어도 같은 사유를 받는데, 그때는 통신 오류가 맞다.
        /// <b>이 갈래는 관측한 것이 아니라 뜻으로 막았다</b> — 셀프 리뷰에서 나왔다.
        /// </para>
        /// </remarks>
        private static bool IsRoomClosedByHost(NetworkRunner runner, ShutdownReason reason)
            // Host 가 러너를 끄면 Photon 플러그인이 남은 피어를 이 사유로 끊는다
            // (2026-09-01 2피어 실측: peer1 = DisconnectedByPluginLogic).
            => IsClientPeer(runner) && reason == ShutdownReason.DisconnectedByPluginLogic;

        /// <summary>
        /// 이 피어가 Host 가 아닌지. <b>"방장이 나갔다" 는 방장에게 성립하지 않는다.</b>
        /// </summary>
        /// <remarks>
        /// 판정하는 곳이 둘(<see cref="OnShutdown"/> · <see cref="OnDisconnectedFromServer"/>)이라
        /// 한 곳에 모은다. 한쪽에만 붙였다가 다른 쪽에 같은 결함이 남았다 (MR !96 리뷰 지적).
        ///
        /// <para>
        /// <b>파괴된 러너는 <c>==</c> 오버로드로만 알 수 있다.</b> 두 콜백 다 정의상
        /// 정리 중에 오므로 파괴된 참조가 올 수 있고, <c>?.</c> 는 그 오버로드를 안 탄다.
        /// 알 수 없으면 클라이언트로 본다 — 그래야 남은 인원이 안내를 못 받는 일이 없다.
        /// </para>
        /// </remarks>
        private static bool IsClientPeer(NetworkRunner runner)
            => runner == null || runner.IsServer == false;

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

        public void OnSceneLoadDone(NetworkRunner runner)
        {
            // ⚠️ 임시 실측 로그 (S15P21E101-343). 이 자리의 대조군이다 —
            // 완료 시점에는 SceneInfo 가 목적지라는 것이 이미 알려져 있고
            // (NetworkServices.IsPartyLobbyLoaded 가 그 전제로 돈다),
            // 시작 시점과 값이 다르면 「시작에는 아직 옛 씬」이 증명된다.
            // 답을 얻으면 이 줄은 지운다.
            LogSceneInfoProbe(runner, "SceneLoadDone");

            SceneLoadDone?.Invoke();
        }

        /// <summary>
        /// ⚠️ 임시 실측용 (S15P21E101-343). <b>제품 코드가 아니다.</b>
        ///
        /// <para>
        /// 씬 전환 <b>시작</b> 시점에 <c>runner.SceneInfo</c> 가 목적지를 가리키는지
        /// 출발지를 가리키는지를 잰다. 그 답이 결과 제공을 어디서 닫을지를 정한다 —
        /// 목적지면 <c>OnSceneLoadStart</c> 에서 닫고, 출발지면 씬 정보 변경 훅으로
        /// 옮겨야 한다.
        /// </para>
        ///
        /// <para>
        /// <b>값을 그대로 찍고 판단은 사람이 한다.</b> 처음에는 활성 씬과 비교하려고
        /// <c>SceneRef.FromIndex(active.buildIndex)</c> 를 불렀다가
        /// <c>ArgumentOutOfRangeException</c> 으로 <b>제품 흐름을 끊었다</b> —
        /// 활성 씬이 빌드 목록 밖(-1)일 수 있다. <c>NetworkServices.IsPartyLobbyLoaded</c>
        /// 주석이 「로컬 활성 씬을 쓰지 않는다」고 이미 적어 둔 자리다.
        /// </para>
        ///
        /// <para>
        /// <b>통째로 try-catch 로 감싼다.</b> 실측용 코드가 콜백 체인을 끊으면
        /// 그 뒤의 <c>SceneLoadDone</c> 구독자가 돌지 않는다 — 실제로 한 번 그랬다.
        /// </para>
        /// </summary>
        private static void LogSceneInfoProbe(NetworkRunner runner, string where)
        {
            try
            {
                if (runner == null)
                {
                    UnityEngine.Debug.Log($"[343-실측] {where} · runner 가 null 이다");
                    return;
                }

                var info = runner.SceneInfo;
                var active = UnityEngine.SceneManagement.SceneManager.GetActiveScene();

                var scenes = new System.Text.StringBuilder();

                for (var i = 0; i < info.SceneCount; i++)
                {
                    if (i > 0) { scenes.Append(", "); }
                    scenes.Append(info.Scenes[i].ToString());
                }

                UnityEngine.Debug.Log(
                    $"[343-실측] {where} · SceneCount={info.SceneCount} · " +
                    $"Scenes=[{scenes}] · " +
                    $"활성씬 buildIndex={active.buildIndex} 이름={active.name} · " +
                    $"IsServer={runner.IsServer}");
            }
            catch (Exception e)
            {
                UnityEngine.Debug.Log($"[343-실측] {where} · 재다가 던졌다: {e.GetType().Name} {e.Message}");
            }
        }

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

        // ⚠️ 임시 실측 로그 (S15P21E101-343). 원래 빈 몸이었고, 이 자리가
        // 결과 제공을 닫을 후보다. 재는 것이 끝나면 실제 구현으로 덮는다.
        public void OnSceneLoadStart(NetworkRunner runner)
        {
            LogSceneInfoProbe(runner, "SceneLoadStart");
        }

        public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) { }

        // SimulationMessagePtr 는 폐기 예정으로 표시돼 있지만 인터페이스가 아직 요구한다.
        // 우리가 쓰지 않는 콜백이라 경고만 좁게 끈다.
#pragma warning disable CS0618
        public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
#pragma warning restore CS0618
    }
}
