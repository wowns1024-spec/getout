using System;
using System.Collections.Generic;
using Fusion;
using Fusion.Sockets;

namespace GetOut.Network
{
    /// <summary>
    /// <see cref="INetworkRunnerCallbacks"/> 중 우리가 쓰는 것만 델리게이트로 넘기는 중계기.
    ///
    /// 인터페이스가 19개를 요구하는데 몸을 채운 것은 아홉이고 나머지 열은 비어 있다.
    /// <see cref="NetworkServices"/> 에 직접 구현하면 그 빈 메서드들이 섞여
    /// "얇은 래퍼" 라는 그 파일의 목적이 흐려진다. 그래서 여기로 뺐다.
    ///
    /// <b>이 개수는 콜백을 채우거나 비울 때마다 어긋난다.</b> 실제로 「넷 · 열다섯」으로
    /// 적혀 있다가 2026-09-14 에 세어 고쳤고, 「여덟 · 열하나」였던 것을 2026-09-18 에
    /// 또 고쳤다 — 그때마다 콜백을 채우면서 이 줄을 안 봤다.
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

        /// <summary>
        /// 네트워크 씬 전환이 <b>시작됐다.</b> 모든 피어에서 불린다.
        ///
        /// <para>
        /// <b>완료가 아니라 시작이어야 하는 자리가 있다.</b> 결과 제공을 완료에서
        /// 닫으면 전환 시작과 완료 사이가 뚫린다 — 그 구간에 조회가 오면
        /// 다음 씬으로 가는 중인데도 지난 경기 결과가 현재 값으로 나간다.
        /// </para>
        ///
        /// <para>
        /// <b>목적지를 같이 넘긴다.</b> 2026-09-14 실측에서 이 시점의
        /// <c>runner.SceneInfo</c> 가 <b>이미 목적지</b>였다 — 출발지가 아니다.
        /// 받는 쪽이 그 값으로 「어디로 가는 전환인가」를 가린다.
        /// </para>
        ///
        /// <para>
        /// 씬 개수도 같이 넘긴다. 우리 전이는 단일 로드이므로 <b>1 이 아니면 우리가
        /// 모르는 경로</b>이고, 받는 쪽이 그것을 로그로 남길 수 있어야 한다.
        /// </para>
        ///
        /// <para>
        /// <b>세션의 첫 씬 로드에는 오지 않는다</b> — Fusion 이 그 로드에는 콜백을
        /// 내지 않는다(2026-09-09 측정). 돌고 있는 러너에 <c>LoadScene</c> 을 부를
        /// 때만 온다.
        /// </para>
        ///
        /// <para>
        /// <b>⚠️ 함께 넘기는 <c>int</c> 는 열려 있는 씬의 수가 아니다.</b>
        /// <c>SceneInfo.SceneCount</c> — Fusion 이 이 세션에 싣는 씬의 개수이고,
        /// 바로 아래에서 <c>Scenes</c> 배열의 길이로도 쓰고 있다. 받는 쪽 로그는
        /// 그래서 칸 이름을 <c>싣는씬개수</c> 로 적는다 (S15P21E101-467).
        /// </para>
        /// </summary>
        public Action<SceneRef, int> SceneLoadStarting;

        public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
        {
            PlayerJoined?.Invoke(player);
        }

        public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
        {
            LastInputCache.Forget(runner, player);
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
            LastInputCache.Clear(runner);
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
            if (ProvideInput != null)
            {
                LastInputCache.FeedingRunner = runner;
                ProvideInput.Invoke(input);
            }
        }

        public void OnSceneLoadDone(NetworkRunner runner) => SceneLoadDone?.Invoke();

        /// <summary>
        /// 씬 전환이 시작됐다. <b>목적지를 읽어 넘긴다.</b>
        ///
        /// <para>
        /// <b>이 자리는 원래 빈 몸이었다.</b> 2026-09-14 실측으로 이 시점의
        /// <c>SceneInfo</c> 가 <b>이미 목적지</b>임을 확인하고 채웠다 — 출발지였다면
        /// 여기서는 「어디로 가는가」를 알 수 없어 다른 훅을 써야 했다.
        /// </para>
        ///
        /// <para>
        /// <b>판정하지 않고 값만 넘긴다.</b> 「이 목적지가 결과 제공을 닫을 대상인가」는
        /// 로비 씬이 무엇인지 아는 쪽의 일이고, 이 중계기는 그것을 모른다.
        /// </para>
        ///
        /// <para>
        /// <b>개수가 0 이어도 부른다.</b> 목적지가 없는 전환은 우리 경로에 없지만,
        /// 여기서 조용히 삼키면 <b>받는 쪽이 「전환이 있었다」는 사실조차 못 본다</b> —
        /// 결과 제공이 열린 채 남는 쪽이 더 위험하다.
        /// </para>
        /// </summary>
        public void OnSceneLoadStart(NetworkRunner runner)
        {
            if (runner == null) { return; }

            var info = runner.SceneInfo;
            var destination = info.SceneCount > 0 ? info.Scenes[0] : default;

            SceneLoadStarting?.Invoke(destination, info.SceneCount);
        }

        /// <summary>
        /// <b>지금 새 접속을 받아도 되는지 묻는다</b> (S15P21E101-459).
        /// 비워두면 전부 받는다 — 로비 밖에서 세션을 쓰는 경로를 막지 않기 위해서다.
        /// </summary>
        public Func<bool> ShouldAcceptConnection;

        /// <summary>
        /// 누가 접속을 요청했다. <b>Host 에서만 온다.</b>
        ///
        /// <para>
        /// <b>이 콜백은 명부에 넣기 전에 온다</b> — 이 자리와 Fusion 의
        /// <c>adding player</c> 로그 사이가 1ms 였고 이쪽이 먼저였다(2026-09-18 실측).
        /// 그래서 여기서 거절하면 <b>들어온 사람을 내보내는 것이 아니라 안 들이는 것</b>이
        /// 되고, 거절당한 쪽은 참가 실패로 끝난다.
        /// </para>
        ///
        /// <para>
        /// <b>왜 이 자리가 필요한가.</b> 카운트다운이 시작될 때 신규 접수를 닫지만,
        /// 그것은 Photon 클라우드 쪽 문이다. <b>닫기 직전에 승인을 받은 접속은 그 문을
        /// 이미 지나 있어</b> 그 뒤에 호스트로 도착한다. 간격 사다리로 그 구간을 쟀다 —
        /// 참가 뒤 승인까지 ~800ms, 호스트 도착까지 ~1.3초. 그 사이에 방이 닫히면
        /// 여기가 유일한 관문이다.
        /// </para>
        ///
        /// <para>
        /// <b>거절하면 <c>ShutdownReason.ConnectionRefused</c> 가 간다</b> (실측).
        /// 클라우드가 막은 <c>GameClosed</c> 와 사유가 다르므로, 세션 쪽 변환이
        /// 둘 다 같은 결과로 옮긴다 — 같은 원인인데 안내 문구가 갈리면 안 된다.
        /// </para>
        ///
        /// <para>
        /// <b>받는 쪽도 명시적으로 부른다.</b> 예전에는 빈 몸이었고 그래도 접속이 됐다 —
        /// 아무것도 안 부르면 받는 쪽이 기본이라는 뜻이다. 그래도 <c>Accept</c> 를 부르는
        /// 이유는, 기본값이 바뀌는 날 <b>받는 판에서 먼저 드러나게</b> 하기 위해서다.
        /// </para>
        /// </summary>
        public void OnConnectRequest(
            NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token)
        {
            if (ShouldAcceptConnection == null || ShouldAcceptConnection())
            {
                request.Accept();
                return;
            }

            request.Refuse();
        }

        // ────────────────────────────────────────────────────────────
        //  쓰지 않는 콜백 — 인터페이스가 요구해서 비워둔다
        // ────────────────────────────────────────────────────────────

        public void OnConnectedToServer(NetworkRunner runner) { }

        public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }

        public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }

        /// <summary>
        /// 이 틱까지 그 플레이어의 입력이 안 왔다 — <b>직전 입력을 이어 쓴다.</b>
        ///
        /// <para>
        /// 비워 두면 Host 는 그 틱을 입력 없음(제자리)으로 돌리고, 한 걸음 예측한 클라이언트는 스냅샷에
        /// 되감겨 뒤로 잡아당겨진다(실기 2026-09-23, Host 본인은 안 겪는다). 입력은 대개 직전 틱과 같으니
        /// 이어 쓰는 쪽이 제자리보다 진실에 가깝다. 시선 변화량만 0 으로 둔다 — 회전은 누적값이라 같은
        /// 틱을 두 번 돌리면 한 번 더 돈다. 버튼은 그대로 둔다: 눌림 판정은 직전 틱과의 차이(에지)라
        /// 같은 값이 이어지면 다시 눌린 것으로 읽히지 않는다.
        /// </para>
        /// </summary>
        public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input)
        {
            LastInputCache.MissingTicks++;
            if (!LastInputCache.TryGet(runner, player, out PlayerInputData last))
            {
                return;
            }
            last.LookDelta = UnityEngine.Vector2.zero;
            input.Set(last);
        }

        public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }

        public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }

        public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }

        public void OnReliableDataReceived(
            NetworkRunner runner, PlayerRef player, ReliableKey key, ReadOnlySpan<byte> data) { }

        public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) { }

        // SimulationMessagePtr 는 폐기 예정으로 표시돼 있지만 인터페이스가 아직 요구한다.
        // 우리가 쓰지 않는 콜백이라 경고만 좁게 끈다.
#pragma warning disable CS0618
        public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
#pragma warning restore CS0618
    }
}
