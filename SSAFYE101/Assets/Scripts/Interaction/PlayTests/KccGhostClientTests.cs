using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using Fusion;
using Fusion.Addons.KCC;
using Fusion.Sockets;
using GetOut.Core;
using GetOut.Interaction;
using GetOut.Interaction.Network;
using GetOut.Network;
using GetOut.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GetOut.PlayTests
{
    // <b>클라이언트 집주인의 설치 고스트를 본다</b>(feat/kcc-trial, 2026-09-28, 사용자 실기: "고스트랑 안 맞다·초록인데 설치 거부·
    // 가만있는데 고스트가 떨린다"). 호스트는 도둑, 원시 클라 러너가 집주인이다. 클라 쪽 미리보기(Preview)와 호스트 쪽 실측
    // (TryMeasureAimed + 타일 힌트)을 매 프레임 나란히 적고, 실제 Fire 입력으로 설치해 스폰 위치와 고스트 위치를 비교한다.
    // 결과는 Library/KccGhost.txt.
    public class KccGhostClientTests
    {
        private const string LogFile = "../Library/KccGhost.txt";
        private static readonly Vector3 Hall = new Vector3(-106f, 0.12f, -47.5f);
        private const BindingFlags Priv = BindingFlags.NonPublic | BindingFlags.Instance;

        private sealed class ClientInput : MonoBehaviour, INetworkRunnerCallbacks
        {
            public NetworkObject Avatar;
            public Vector3? Target;
            public bool FireOnce;
            public int FiresSent;

            public void OnInput(NetworkRunner runner, NetworkInput input)
            {
                var data = new PlayerInputData();
                if (Avatar != null && Target.HasValue)
                {
                    Vector3 to = Target.Value - Avatar.transform.position; to.y = 0f;
                    if (to.magnitude > 0.15f)
                    {
                        KCC kcc = Avatar.GetComponent<KCC>();
                        Quaternion rot = kcc != null ? kcc.FixedData.TransformRotation : Avatar.transform.rotation;
                        Vector3 local = Quaternion.Inverse(rot) * to.normalized;
                        data.MoveDirection = new Vector2(local.x, local.z) * 0.5f;   // 천천히
                    }
                }
                if (FireOnce) { data.Buttons.Set((int)PlayerInputButton.Fire, true); FireOnce = false; FiresSent++; }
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
        private NetworkRunner _host;
        private NetworkRunner _client;
        private ClientInput _input;
        private InteractionLedgerContext _ctx;
        private NetworkObject _owner;        // 호스트 시뮬레이션의 집주인(클라 아바타)
        private NetworkObject _ownerClient;  // 클라 시뮬레이션의 집주인
        private PlayerRef _ownerRef;
        private int _ownerId;
        private readonly List<string> _workResults = new List<string>();
        private readonly List<string> _denials = new List<string>();

        private void Note(string s)
        {
            _log.AppendLine(Time.realtimeSinceStartup.ToString("F1") + " " + s);
            File.WriteAllText(_logPath, _log.ToString());
        }

        private void Check(bool ok, string what)
        {
            Note((ok ? "PASS " : "FAIL ") + what);
            if (!ok) _failures.Add(what);
        }

        private IEnumerator WaitUntil(Func<bool> condition, float seconds, string what)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until)
            {
                bool ok;
                try { ok = condition(); }
                catch (Exception e) { Note("wait '" + what + "' threw " + e.GetType().Name + ": " + e.Message); ok = false; }
                if (ok) { yield break; }
                yield return null;
            }
            Check(false, "timeout: " + what);
        }

        private static NetworkRunner FindRunner(GameMode mode)
        {
            foreach (NetworkRunner r in UnityEngine.Object.FindObjectsByType<NetworkRunner>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (r.GameMode == mode) return r;
            }
            return null;
        }

        private static void SetLook(NetworkObject avatar, float pitch, float yaw)
        {
            PlayerLookController look = avatar.GetComponent<PlayerLookController>();
            typeof(PlayerLookController).GetProperty("Pitch", Priv).SetValue(look, pitch);
            typeof(PlayerLookController).GetProperty("Yaw", Priv).SetValue(look, yaw);
            if (avatar.HasInputAuthority) PlayerInputAdapter.SeedLook(yaw, pitch);   // absolute look: the local adapter is authoritative
            KCC kcc = avatar.GetComponent<KCC>();
            if (kcc != null) kcc.SetLookRotation(pitch, yaw);
        }

        private static void Teleport(NetworkObject avatar, Vector3 position)
        {
            KCC kcc = avatar.GetComponent<KCC>();
            if (kcc == null) { avatar.transform.position = position; return; }
            KCCData d = kcc.FixedData;
            d.BasePosition = position; d.DesiredPosition = position; d.TargetPosition = position;
            d.HasTeleported = true; d.IsSteppingUp = false; d.IsSnappingToGround = false;
            kcc.SetPosition(position, true);
        }

        private static object Field(object target, string field)
        {
            FieldInfo f = target.GetType().GetField(field, Priv);
            if (f == null) throw new MissingFieldException(target.GetType().Name, field);
            return f.GetValue(target);
        }

        private static string Dump(object o)
        {
            if (o == null) return "null";
            var sb = new StringBuilder();
            foreach (FieldInfo f in o.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance)) sb.Append(f.Name).Append('=').Append(f.GetValue(o)).Append(' ');
            foreach (PropertyInfo p in o.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance)) { try { sb.Append(p.Name).Append('=').Append(p.GetValue(o)).Append(' '); } catch { } }
            return sb.ToString();
        }

        private bool HostMeasure(TrapKind kind, out TrapSiteMeasurement m)
        {
            NetworkTrapPlacementAuthority p = _owner.GetComponent<NetworkTrapPlacementAuthority>();
            MethodInfo mi = typeof(NetworkTrapPlacementAuthority).GetMethod("TryMeasureAimed", Priv);
            object[] args = { kind, null };
            bool ok = (bool)mi.Invoke(p, args);
            m = ok ? (TrapSiteMeasurement)args[1] : default;
            return ok;
        }

        private static string V(Vector3 v) => v.ToString("F2");

        private IEnumerator SampleStill(string label, TrapKind kind, float seconds)
        {
            NetworkTrapPlacementAuthority pc = _ownerClient.GetComponent<NetworkTrapPlacementAuthority>();
            AimProbe aimClient = _ownerClient.GetComponent<AimProbe>() ?? AimProbe.GetOrAttach(_ownerClient.gameObject);
            AimProbe aimHost = _owner.GetComponent<AimProbe>() ?? AimProbe.GetOrAttach(_owner.gameObject);
            PlayerLookController lookClient = _ownerClient.GetComponent<PlayerLookController>();
            KCC kccClient = _ownerClient.GetComponent<KCC>();
            var positions = new List<Vector3>();
            int validFlips = 0, posJumps = 0, shownFrames = 0, validFrames = 0; bool? lastValid = null; Vector3 lastPos = Vector3.zero; bool hasLast = false;
            float maxHostClientPreviewGap = 0f, maxAvatarGap = 0f, maxCamJitter = 0f, maxAvatarJitter = 0f, maxCorrection = 0f;
            Vector3 cam0 = aimClient.Origin, av0 = _ownerClient.transform.position;
            float t0 = Time.realtimeSinceStartup, nextSample = 0f;
            while (Time.realtimeSinceStartup - t0 < seconds)
            {
                float t = Time.realtimeSinceStartup - t0;
                TrapPlacementPreview pv = pc.Preview;
                if (pv.IsShown)
                {
                    shownFrames++;
                    if (pv.IsValid) validFrames++;
                    if (lastValid.HasValue && lastValid.Value != pv.IsValid) validFlips++;
                    lastValid = pv.IsValid;
                    if (hasLast && Vector3.Distance(lastPos, pv.Position) > 0.15f) posJumps++;
                    lastPos = pv.Position; hasLast = true;
                    positions.Add(pv.Position);
                }
                HostMeasure(kind, out TrapSiteMeasurement hm);
                float gap = pv.IsShown && hm.HasSite ? Vector3.Distance(pv.Position, hm.Point) : 0f;
                maxHostClientPreviewGap = Mathf.Max(maxHostClientPreviewGap, gap);
                maxAvatarGap = Mathf.Max(maxAvatarGap, Vector3.Distance(_owner.transform.position, _ownerClient.transform.position));
                maxCamJitter = Mathf.Max(maxCamJitter, Vector3.Distance(cam0, aimClient.Origin));
                maxAvatarJitter = Mathf.Max(maxAvatarJitter, Vector3.Distance(av0, _ownerClient.transform.position));
                Vector3 corr = (Vector3)Field(lookClient, "correctionOffset");
                maxCorrection = Mathf.Max(maxCorrection, corr.magnitude);
                if (t >= nextSample)
                {
                    nextSample = t + 0.25f;
                    Note(string.Format("  [{0}] t={1:F2} client preview shown={2} valid={3} reason={4} pos={5} | host site={6} pos={7} tile={8} | clientAvatar={9} hostAvatar={10} cam={11} camDir={12} corr={13} err={14:F3} grounded={15}",
                        label, t, pv.IsShown, pv.IsValid, pv.Reason, V(pv.Position), hm.HasSite, V(hm.Point), hm.HasTile ? V(hm.TileBounds.center) : "-",
                        V(_ownerClient.transform.position), V(_owner.transform.position), V(aimClient.Origin), V(aimClient.Direction), V(corr),
                        kccClient != null ? kccClient.PredictionError.magnitude : 0f, kccClient != null && kccClient.RenderData.IsGrounded));
                }
                yield return null;
            }
            // 흩어짐: 중앙값 위치에서 최대 거리
            float maxDev = 0f;
            if (positions.Count > 0)
            {
                Vector3 mean = Vector3.zero; foreach (Vector3 p in positions) mean += p; mean /= positions.Count;
                foreach (Vector3 p in positions) maxDev = Mathf.Max(maxDev, Vector3.Distance(p, mean));
            }
            Note("[" + label + "] frames=" + shownFrames + " valid=" + validFrames + " validFlips=" + validFlips + " posJumps(>0.15m)=" + posJumps + " maxDevFromMean=" + maxDev.ToString("F3")
                + " maxHostClientGap=" + maxHostClientPreviewGap.ToString("F3") + " maxAvatarGap=" + maxAvatarGap.ToString("F3") + " camJitter=" + maxCamJitter.ToString("F3") + " avatarJitter=" + maxAvatarJitter.ToString("F3") + " maxCorrection=" + maxCorrection.ToString("F3"));
            Check(shownFrames > 0, label + ": 고스트가 보인다");
            Check(validFlips <= 2, label + ": 정지 중 초록/빨강이 깜빡이지 않는다 (flips=" + validFlips + ")");
            Check(posJumps == 0, label + ": 정지 중 고스트가 튀지 않는다 (jumps=" + posJumps + ")");
            Check(maxDev < 0.05f, label + ": 정지 중 고스트 흩어짐 5cm 미만 (" + maxDev.ToString("F3") + ")");
            Check(maxHostClientPreviewGap < 0.3f, label + ": 클라 고스트와 호스트 실측이 30cm 안에서 맞는다 (" + maxHostClientPreviewGap.ToString("F3") + ")");
        }

        private IEnumerator TryPlaceViaInput(string label, TrapKind kind, Action<string> onDone)
        {
            NetworkTrapPlacementAuthority pc = _ownerClient.GetComponent<NetworkTrapPlacementAuthority>();
            TrapPlacementPreview pv = pc.Preview;
            HostMeasure(kind, out TrapSiteMeasurement hm);
            var known = new HashSet<NetworkPlacedTrapAuthority>(NetworkPlacedTrapAuthority.Live);
            int works = _workResults.Count, denials = _denials.Count;
            Note("[" + label + "] press Fire: client preview valid=" + pv.IsValid + " reason=" + pv.Reason + " pos=" + V(pv.Position) + " | host site=" + hm.HasSite + " pos=" + V(hm.Point) + " gap=" + (hm.HasSite ? Vector3.Distance(pv.Position, hm.Point).ToString("F3") : "-"));
            _input.FireOnce = true;
            float hold = _ctx.TrapPlacementSettings.PlaceHoldSeconds;
            yield return WaitUntil(() => _workResults.Count > works || _denials.Count > denials, hold + 3f, label + " work result");
            yield return new WaitForSeconds(0.4f);
            string outcome = _workResults.Count > works ? _workResults[_workResults.Count - 1] : (_denials.Count > denials ? _denials[_denials.Count - 1] : "none");
            NetworkPlacedTrapAuthority trap = null;
            foreach (NetworkPlacedTrapAuthority t in NetworkPlacedTrapAuthority.Live)
            {
                if (t != null && t.gameObject.scene == _host.SimulationUnityScene && t.Kind == kind && !known.Contains(t)) trap = t;
            }
            float spawnGap = trap != null ? Vector3.Distance(trap.transform.position, pv.Position) : -1f;
            Note("[" + label + "] outcome=" + outcome + " spawned=" + (trap != null ? V(trap.transform.position) : "none") + " gapToGhost=" + spawnGap.ToString("F3"));
            if (pv.IsValid)
            {
                Check(trap != null, label + ": 초록 고스트에서 누르면 설치된다 (" + outcome + ")");
                if (trap != null) Check(spawnGap < 0.3f, label + ": 스폰 위치가 고스트와 30cm 안 (" + spawnGap.ToString("F2") + ")");
            }
            else
            {
                Note("[" + label + "] preview was red (" + pv.Reason + ") — 설치 시도는 참고용");
            }
            onDone(outcome);
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator 클라이언트_집주인_고스트_검사()
        {
            _logPath = Path.Combine(Application.dataPath, LogFile);
            _log = new StringBuilder();
            _failures = new List<string>();
            Application.runInBackground = true;
            Note("start");
            TrapWorkFeed.Completed += OnWork;
            InteractionDenialFeed.Denied += OnDenied;

            SceneManager.LoadScene(0);
            yield return WaitUntil(() => NetworkServices.Instance != null && NetworkServices.Instance.Session != null && NetworkServices.Instance.Session.CanCreateRoom, 90f, "lobby ready");
            NetworkServices services = NetworkServices.Instance;
            services.Session.RequestCreateRoom();
            yield return WaitUntil(() => services.Session.IsInLobby, 40f, "in lobby");
            yield return WaitUntil(() => (_host = FindRunner(GameMode.Host)) != null && _host.SessionInfo != null && _host.SessionInfo.IsValid, 20f, "host session");
            var go = new GameObject("RawClientRunner");
            UnityEngine.Object.DontDestroyOnLoad(go);
            _client = go.AddComponent<NetworkRunner>();
            _client.ProvideInput = true;
            _input = go.AddComponent<ClientInput>();
            _client.AddCallbacks(_input);
            var sm = go.AddComponent<NetworkSceneManagerDefault>();
            _client.StartGame(new StartGameArgs { GameMode = GameMode.Client, SessionName = _host.SessionInfo.Name, SceneManager = sm, Scene = SceneRef.FromIndex(1) });
            yield return WaitUntil(() => services.Lobby != null && services.Lobby.Players.Count >= 2 && _client.IsRunning && _client.LocalPlayer != PlayerRef.None, 90f, "client joined");
            ILobbyService lobby = services.Lobby;
            var coord = lobby as LobbyCoordinator;
            lobby.RequestChangePreferredRole(RolePreference.Thief);        // 호스트 = 도둑
            lobby.RequestSetReady(true);
            var clientId = new PlayerId(_client.LocalPlayer.RawEncoded);
            coord.HandleRequest(clientId, LobbyRequestKind.ChangePreferredRole, RolePreference.Homeowner, false);   // 클라 = 집주인
            coord.HandleRequest(clientId, LobbyRequestKind.SetReady, RolePreference.Homeowner, true);
            yield return WaitUntil(() => lobby.Permissions.CanStartGame, 20f, "can start");
            lobby.RequestStartGame();
            yield return WaitUntil(() =>
            {
                if (services.Lobby != null) return false;
                _ctx = null;
                foreach (InteractionLedgerContext c in UnityEngine.Object.FindObjectsByType<InteractionLedgerContext>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                {
                    if (c.gameObject.scene == _host.SimulationUnityScene) _ctx = c;
                }
                if (_ctx == null) return false;
                int n = 0;
                foreach (PlayerRef p in _host.ActivePlayers)
                {
                    if (_host.TryGetPlayerObject(p, out NetworkObject av) && av != null && av.gameObject.scene == _host.SimulationUnityScene)
                    {
                        n++;
                        if (p != _host.LocalPlayer) { _owner = av; _ownerRef = p; }
                    }
                }
                if (n < 2 || _owner == null) return false;
                return _client.TryGetPlayerObject(_client.LocalPlayer, out _ownerClient) && _ownerClient != null;
            }, 120f, "match ready");
            if (_owner == null || _ownerClient == null) { NUnit.Framework.Assert.Fail(string.Join("\n", _failures)); yield break; }
            _ownerId = ActorIds.From(_ownerRef);
            _input.Avatar = _ownerClient;
            _ctx.TryGetRole(_ownerId, out PlayerRole ownerRole);
            Note("match phase=" + services.CurrentMatchPhase + " owner role=" + ownerRole + " host owner=" + V(_owner.transform.position) + " client owner=" + V(_ownerClient.transform.position));
            Check(ownerRole == PlayerRole.Homeowner, "클라가 집주인이다");
            yield return new WaitForSeconds(2f);

            // 준비 국면에서 검사한다 — 집주인 설치는 준비 국면이 본업이다
            Teleport(_owner, Hall + new Vector3(0f, 0f, -2f));
            SetLook(_owner, 45f, 0f);
            yield return new WaitForSeconds(1.5f);
            _ctx.TrapInventory.Grant(_ownerId, TrapKind.Collapse, 6);
            _ctx.TrapInventory.Grant(_ownerId, TrapKind.Lego, 4);
            InteractionInputRelay relayClient = _ownerClient.GetComponent<InteractionInputRelay>();
            relayClient.RequestHoldTrap(TrapKind.Collapse);
            yield return WaitUntil(() => _ownerClient.GetComponent<NetworkTrapPlacementAuthority>().Preview.IsShown, 5f, "client preview shown (collapse)");
            Note("held(client)=" + relayClient.HeldTrapKind + " client avatar=" + V(_ownerClient.transform.position) + " host avatar=" + V(_owner.transform.position));

            // 1. 정지 중 고스트 — 바닥붕괴
            yield return SampleStill("still-collapse-45", TrapKind.Collapse, 4f);
            SetLook(_owner, 30f, 20f);
            yield return new WaitForSeconds(0.8f);
            yield return SampleStill("still-collapse-30", TrapKind.Collapse, 3f);

            // 2. 실제 입력으로 설치 — 여러 자리
            var outcomes = new List<string>();
            float[] pitches = { 45f, 35f, 50f, 40f, 45f, 38f };
            for (int i = 0; i < 6; i++)
            {
                Vector3 spot = Hall + new Vector3((i % 2 == 0) ? 0f : 0.8f, 0f, -2f + 2.4f * i);
                _input.Target = spot;
                yield return WaitUntil(() => Vector3.Distance(new Vector3(_ownerClient.transform.position.x, 0f, _ownerClient.transform.position.z), new Vector3(spot.x, 0f, spot.z)) < 0.25f, 12f, "walk to spot " + i);
                _input.Target = null;
                yield return new WaitForSeconds(0.6f);
                SetLook(_owner, pitches[i], 0f);
                yield return new WaitForSeconds(0.6f);
                string result = null;
                yield return TryPlaceViaInput("place-collapse-" + i, TrapKind.Collapse, r => result = r);
                outcomes.Add(result);
                yield return new WaitForSeconds(0.5f);
            }

            // 3. 걸으면서 조준 중 누르기 — 이동 중 고스트/실측 차이(참고)
            relayClient.RequestHoldTrap(TrapKind.Lego);
            yield return WaitUntil(() => relayClient.HeldTrapKind == TrapKind.Lego, 5f, "hold lego (client)");
            Vector3 far = Hall + new Vector3(0f, 0f, 14f);
            _input.Target = far;
            SetLook(_owner, 45f, 0f);
            yield return new WaitForSeconds(1.0f);
            yield return TryPlaceViaInput("place-lego-walking", TrapKind.Lego, r => { });
            _input.Target = null;
            yield return new WaitForSeconds(0.8f);
            yield return SampleStill("still-lego", TrapKind.Lego, 2f);
            yield return TryPlaceViaInput("place-lego-still", TrapKind.Lego, r => { });

            Note("work results: " + string.Join(" | ", _workResults));
            Note("denials: " + string.Join(" | ", _denials));
            Note("done, failures=" + _failures.Count);
            TrapWorkFeed.Completed -= OnWork;
            InteractionDenialFeed.Denied -= OnDenied;
            if (_client != null) { _client.Shutdown(); }
            NUnit.Framework.Assert.That(_failures, Is.Empty, string.Join("\n", _failures));
        }

        private void OnWork(int scene, TrapWorkResult result)
        {
            string s = "scene" + scene + ":" + Dump(result);
            _workResults.Add(s);
            Note("  work: " + s);
        }

        private void OnDenied(int scene, InteractionDenial denial)
        {
            string s = "scene" + scene + ":" + denial.Kind + "/" + denial.Code;
            _denials.Add(s);
            Note("  denied: " + s);
        }
    }
}
