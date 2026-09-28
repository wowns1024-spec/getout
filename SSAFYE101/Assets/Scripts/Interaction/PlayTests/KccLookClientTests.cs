using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Fusion;
using Fusion.Addons.KCC;
using Fusion.Sockets;
using GetOut.Core;
using GetOut.Interaction.Network;
using GetOut.Network;
using GetOut.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GetOut.PlayTests
{
    // <b>클라이언트 시선 떨림 재현</b>(2026-09-28 "마우스가 떨린다"). 원시 클라 러너가 절대 시선을 일정 속도로 돌리는 입력을 넣고,
    // 클라 아바타 카메라의 월드 요를 프레임마다 재서 <b>거꾸로 가는 프레임</b>(마우스는 한 방향인데 화면이 반대로 튐)과
    // 큰 점프를 센다. 결과는 Library/KccLook.txt.
    public class KccLookClientTests
    {
        private const string LogFile = "../Library/KccLook.txt";
        private const float YawSpeed = 40f;   // deg/s

        private sealed class ClientLook : MonoBehaviour, INetworkRunnerCallbacks
        {
            public float Yaw;
            public float Pitch = 10f;
            public bool Turning;
            public NetworkRunner Runner;

            public void OnInput(NetworkRunner runner, NetworkInput input)
            {
                if (Turning) Yaw += YawSpeed * runner.DeltaTime;
                var data = new PlayerInputData { LookYaw = Yaw, LookPitch = Pitch, AbsoluteLook = true };
                input.Set(data);
            }

            public void OnPlayerJoined(NetworkRunner runner, PlayerRef player) { }
            public void OnPlayerLeft(NetworkRunner runner, PlayerRef player) { }
            public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
            public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason) { }
            public void OnConnectedToServer(NetworkRunner runner) { }
            public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason) { }
            public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
            public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason) { }
            public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
            public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) { }
            public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
            public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
            public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ReadOnlySpan<byte> data) { }
            public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
            public void OnSceneLoadDone(NetworkRunner runner) { }
            public void OnSceneLoadStart(NetworkRunner runner) { }
            public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
            public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
        }

        private StringBuilder _log;
        private string _logPath;
        private List<string> _failures;

        private void Note(string s) { _log.AppendLine(Time.realtimeSinceStartup.ToString("F1") + " " + s); File.WriteAllText(_logPath, _log.ToString()); }
        private void Check(bool ok, string what) { Note((ok ? "PASS " : "FAIL ") + what); if (!ok) _failures.Add(what); }

        private IEnumerator WaitUntil(Func<bool> condition, float seconds, string what)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until)
            {
                bool ok; try { ok = condition(); } catch (Exception e) { Note("wait '" + what + "' threw " + e.Message); ok = false; }
                if (ok) yield break;
                yield return null;
            }
            Check(false, "timeout: " + what);
        }

        private static NetworkRunner FindRunner(GameMode mode)
        {
            foreach (NetworkRunner r in UnityEngine.Object.FindObjectsByType<NetworkRunner>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) if (r.GameMode == mode) return r;
            return null;
        }

        private static float DeltaAngle(float a, float b) => Mathf.DeltaAngle(a, b);

        [UnityTest, Timeout(600000)]
        public IEnumerator 클라이언트_시선_회전이_거꾸로_가지_않는다()
        {
            _logPath = Path.Combine(Application.dataPath, LogFile);
            _log = new StringBuilder(); _failures = new List<string>();
            Application.runInBackground = true;
            Note("start");
            SceneManager.LoadScene(0);
            yield return WaitUntil(() => NetworkServices.Instance != null && NetworkServices.Instance.Session != null && NetworkServices.Instance.Session.CanCreateRoom, 90f, "lobby ready");
            NetworkServices services = NetworkServices.Instance;
            services.Session.RequestCreateRoom();
            yield return WaitUntil(() => services.Session.IsInLobby, 40f, "in lobby");
            NetworkRunner host = null;
            yield return WaitUntil(() => (host = FindRunner(GameMode.Host)) != null && host.SessionInfo != null && host.SessionInfo.IsValid, 20f, "host session");
            var go = new GameObject("RawClientRunner");
            UnityEngine.Object.DontDestroyOnLoad(go);
            NetworkRunner client = go.AddComponent<NetworkRunner>();
            client.ProvideInput = true;
            ClientLook look = go.AddComponent<ClientLook>();
            look.Runner = client;
            client.AddCallbacks(look);
            var sm = go.AddComponent<NetworkSceneManagerDefault>();
            client.StartGame(new StartGameArgs { GameMode = GameMode.Client, SessionName = host.SessionInfo.Name, SceneManager = sm, Scene = SceneRef.FromIndex(1) });
            yield return WaitUntil(() => services.Lobby != null && services.Lobby.Players.Count >= 2 && client.IsRunning && client.LocalPlayer != PlayerRef.None, 90f, "client joined");
            ILobbyService lobby = services.Lobby;
            var coord = lobby as LobbyCoordinator;
            lobby.RequestChangePreferredRole(RolePreference.Homeowner);
            lobby.RequestSetReady(true);
            var clientId = new PlayerId(client.LocalPlayer.RawEncoded);
            coord.HandleRequest(clientId, LobbyRequestKind.ChangePreferredRole, RolePreference.Thief, false);
            coord.HandleRequest(clientId, LobbyRequestKind.SetReady, RolePreference.Thief, true);
            yield return WaitUntil(() => lobby.Permissions.CanStartGame, 20f, "can start");
            lobby.RequestStartGame();
            NetworkObject thiefClient = null, thiefHost = null;
            yield return WaitUntil(() =>
            {
                if (services.Lobby != null) return false;
                if (!client.TryGetPlayerObject(client.LocalPlayer, out thiefClient) || thiefClient == null) return false;
                foreach (PlayerRef p in host.ActivePlayers) if (p != host.LocalPlayer && host.TryGetPlayerObject(p, out thiefHost)) { }
                return thiefHost != null;
            }, 120f, "match ready");
            if (thiefClient == null) { NUnit.Framework.Assert.Fail(string.Join("\n", _failures)); yield break; }
            yield return new WaitForSeconds(2f);

            Camera cam = thiefClient.GetComponentInChildren<Camera>(true);
            Transform camT = cam != null ? cam.transform : thiefClient.transform;
            KCC kccClient = thiefClient.GetComponent<KCC>();
            Note("client thief=" + thiefClient.transform.position.ToString("F2") + " cam=" + (cam != null) + " hostYaw=" + thiefHost.transform.eulerAngles.y.ToString("F1"));

            // 1. 정지: 시선을 고정한 채 3초 — 화면이 저절로 움직이면 안 된다
            look.Yaw = thiefClient.transform.eulerAngles.y; look.Turning = false;
            yield return new WaitForSeconds(1f);
            float prevYaw = camT.eulerAngles.y; float maxStillStep = 0f; int stillFrames = 0;
            for (float t0 = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t0 < 3f;)
            {
                yield return null; stillFrames++;
                float y = camT.eulerAngles.y; maxStillStep = Mathf.Max(maxStillStep, Mathf.Abs(DeltaAngle(prevYaw, y))); prevYaw = y;
            }
            Note("still: frames=" + stillFrames + " maxStep=" + maxStillStep.ToString("F3") + "deg");
            Check(maxStillStep < 0.05f, "정지 중 화면 요가 움직이지 않는다 (max " + maxStillStep.ToString("F3") + "°)");

            // 2. 회전: 40도/초로 8초 — 거꾸로 가는 프레임·큰 점프·멈춘 프레임을 센다
            look.Turning = true;
            yield return null; yield return null;
            prevYaw = camT.eulerAngles.y;
            int frames = 0, backward = 0, stalls = 0, jumps = 0; float maxBackward = 0f, maxJump = 0f, sumStep = 0f;
            var samples = new List<string>();
            float tStart = Time.realtimeSinceStartup, lastT = tStart;
            while (Time.realtimeSinceStartup - tStart < 8f)
            {
                yield return null;
                float now = Time.realtimeSinceStartup; float dt = now - lastT; lastT = now;
                float y = camT.eulerAngles.y; float step = DeltaAngle(prevYaw, y); prevYaw = y; frames++;
                float expected = YawSpeed * dt;
                sumStep += step;
                if (step < -0.05f) { backward++; maxBackward = Mathf.Max(maxBackward, -step); }
                if (Mathf.Abs(step) < 0.01f && dt > 0.004f) stalls++;
                if (step > expected * 2.5f + 0.5f) { jumps++; maxJump = Mathf.Max(maxJump, step); }
                if (samples.Count < 400) samples.Add(string.Format("{0:F3}:{1:F2}/{2:F2}", now - tStart, step, expected));
            }
            look.Turning = false;
            float seconds = Time.realtimeSinceStartup - tStart;
            Note("turn: frames=" + frames + " avgFps=" + (frames / seconds).ToString("F0") + " total=" + sumStep.ToString("F1") + "deg (expected " + (YawSpeed * seconds).ToString("F1") + ") backward=" + backward + " maxBackward=" + maxBackward.ToString("F2") + " stalls=" + stalls + " jumps=" + jumps + " maxJump=" + maxJump.ToString("F2") + " kccRenderYaw=" + (kccClient != null ? kccClient.RenderData.LookYaw.ToString("F1") : "-") + " inputYaw=" + look.Yaw.ToString("F1") + " hostYaw=" + thiefHost.transform.eulerAngles.y.ToString("F1"));
            Note("samples(t:step/expected): " + string.Join(" ", samples.GetRange(0, Math.Min(120, samples.Count))));
            Check(backward == 0, "회전 중 거꾸로 가는 프레임이 없다 (" + backward + ", max " + maxBackward.ToString("F2") + "°)");
            Check(jumps <= 2, "회전 중 큰 점프가 없다 (" + jumps + ", max " + maxJump.ToString("F2") + "°)");
            Check(stalls < frames / 10, "회전 중 멈춘 프레임이 10% 미만 (" + stalls + "/" + frames + ")");
            Check(Mathf.Abs(sumStep - YawSpeed * seconds) < YawSpeed * 0.5f, "회전량이 입력과 맞는다");
            Check(Mathf.Abs(DeltaAngle(thiefHost.transform.eulerAngles.y, look.Yaw)) < 5f, "호스트 요가 입력을 따라온다");

            Note("done, failures=" + _failures.Count);
            client.Shutdown();
            NUnit.Framework.Assert.That(_failures, Is.Empty, string.Join("\n", _failures));
        }
    }
}
