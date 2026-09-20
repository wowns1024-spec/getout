#if GETOUT_UI_HEALTH_PEER && DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using GetOut.Core;
using GetOut.Interaction;
using GetOut.Network;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GetOut.UI
{
    /// <summary>명시적인 개발 빌드에서 실제 Player 피해·복제·HUD를 관찰한다. Core 게시판에는 쓰지 않는다.</summary>
    public sealed class CombatHealthPeerProbe : MonoBehaviour
    {
        [Serializable] private sealed class Command { public int sequence; public string action; public int actor; public string label; }
        [Serializable] private sealed class Actor
        {
            public int id; public bool local; public bool authority; public int scene;
            public float health; public string incapacity;
        }
        [Serializable] private sealed class Feed
        {
            public int scene; public bool available; public float current; public float max;
        }
        [Serializable] private sealed class HealthEvent
        {
            public double time; public string kind; public int scene; public float current; public float max;
        }
        [Serializable] private sealed class State
        {
            public int peer; public int pid; public int sequence; public double time; public string phase;
            public int participants; public string role; public int self; public string[] scenes;
            public Actor[] actors; public int runtimes; public bool visible; public float health; public float max;
            public bool published; public float publishedHealth; public float publishedMax;
            public bool cameraReady; public string[] text; public string language; public int width; public int height;
            public string result; public string error; public int errorCount;
            public Feed[] feeds; public int sourceSubscribers; public int clearSubscribers;
            public int runtimeId; public int localScene; public bool phaseReady; public float elapsed;
            public bool inLobby; public bool mainMenu; public bool allReady; public bool canStart; public int lobbyCount;
            public bool weaponShown; public string held; public string weaponKind; public int itemId;
            public bool usesAmmo; public int feedAmmo; public int feedMax; public int hudAmmo; public int hudMax;
            public string weaponArea; public string crosshair; public string aimTarget; public bool aimShown;
        }
        private string _directory; private int _peer; private int _sequence;
        private double _nextPoll; private double _deadline; private bool _lobbyProbeConfigured;
        private readonly HashSet<int> _knownScenes = new HashSet<int>();
        private string _result = ""; private string _error = ""; private int _errorCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin()
        {
            if (Application.isEditor || !Debug.isDebugBuild) return;
            var args = Environment.GetCommandLineArgs();
            int path = Array.IndexOf(args, "-getoutPeerRun"), id = Array.IndexOf(args, "-getoutPeerId");
            if (path < 0 || path + 1 >= args.Length || id < 0 || id + 1 >= args.Length) return;
            if (!int.TryParse(args[id + 1], out int peer) || peer < 0 || peer > 4) return;
            string directory = Path.GetFullPath(args[path + 1]);
            if (!Directory.Exists(directory)) return;
            var go = new GameObject("DevelopmentOnly_CombatHealthPeerProbe");
            DontDestroyOnLoad(go);
            var probe = go.AddComponent<CombatHealthPeerProbe>();
            probe._directory = directory; probe._peer = peer;
            probe._deadline = Time.realtimeSinceStartupAsDouble + 1500;
            Application.runInBackground = true; Application.targetFrameRate = 30;
            Application.logMessageReceived += probe.OnLog;
            LocalPlayerHealth.Changed += probe.OnHealthChanged;
            LocalPlayerHealth.Cleared += probe.OnHealthCleared;
        }
        private void OnHealthChanged(int scene, float current, float max) => RecordEvent("Changed", scene, current, max);
        private void OnHealthCleared(int scene) => RecordEvent("Cleared", scene, 0, 0);
        private void RecordEvent(string kind, int scene, float current, float max)
        {
            _knownScenes.Add(scene);
            File.AppendAllText(Path.Combine(_directory, $"health-{_peer}.events.jsonl"), JsonUtility.ToJson(new HealthEvent
                { time = Time.realtimeSinceStartupAsDouble, kind = kind, scene = scene, current = current, max = max }) + "\n");
        }
        private static int SourceSubscribers(string eventName)
        {
            var handlers = typeof(LocalPlayerHealth).GetField(eventName, BindingFlags.Static | BindingFlags.NonPublic)?.GetValue(null) as Delegate;
            return handlers?.GetInvocationList().Count(h => h.Target is CombatHealthSource) ?? 0;
        }
        private static Feed ReadFeed(int scene)
        {
            bool available = LocalPlayerHealth.TryGet(scene, out float current, out float max);
            return new Feed { scene = scene, available = available, current = current, max = max };
        }
        private void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception) _errorCount++;
        }
        private static object Read(object obj, string name)
        {
            if (obj == null) return null;
            return obj.GetType().GetProperty(name)?.GetValue(obj) ?? obj.GetType().GetField(name)?.GetValue(obj);
        }
        private static object NetworkObject(MonoBehaviour actor) => Read(actor, "Object");
        private static int ActorId(MonoBehaviour actor) => Convert.ToInt32(Read(Read(NetworkObject(actor), "InputAuthority"), "RawEncoded"));
        private static bool Authority(MonoBehaviour actor) => Read(NetworkObject(actor), "HasStateAuthority") is true;
        private static MonoBehaviour[] HealthActors() => FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
            .Where(x => x != null && x.GetType().FullName == "GetOut.Player.PlayerHealthController" && NetworkObject(x) != null).ToArray();

        private void Update()
        {
            if (Time.realtimeSinceStartupAsDouble < _nextPoll) return;
            _nextPoll = Time.realtimeSinceStartupAsDouble + .2;
            try
            {
                if (Time.realtimeSinceStartupAsDouble > _deadline) { _error = "검증 시간 초과"; WriteState(); Application.Quit(1); return; }
                if (!_lobbyProbeConfigured)
                {
                    // 경기 시계는 그대로 둔다. 로비 검증 도구의 실행 제한만 자연 종료·재경기 길이로 늘린다.
                    var probes = FindObjectsByType<BootstrapPeerProbe>(FindObjectsSortMode.None);
                    foreach (var probe in probes)
                        typeof(BootstrapPeerProbe).GetField("_deadline", BindingFlags.Instance | BindingFlags.NonPublic)
                            ?.SetValue(probe, _deadline);
                    _lobbyProbeConfigured = probes.Length > 0;
                }
                ReadCommand(); WriteState();
            }
            catch (Exception e) { _error = e.GetType().Name + ": " + e.Message; WriteState(); }
        }
        private void ReadCommand()
        {
            string path = Path.Combine(_directory, $"health-{_peer}.command.json");
            if (!File.Exists(path)) return;
            Command command;
            try { command = JsonUtility.FromJson<Command>(File.ReadAllText(path)); }
            catch (ArgumentException) { return; }
            if (command == null || command.sequence <= _sequence) return;
            _sequence = command.sequence; _result = "";
            if (command.action == "start")
            {
                if (_peer != 0) throw new InvalidOperationException("시작은 Host 검증 프로세스만 요청한다.");
                var ui = FindObjectsByType<LobbyUiController>(FindObjectsSortMode.None).Single();
                var button = ui.GetComponentsInChildren<Button>(false).Single(b => b.name == "Button_Start");
                if (!button.IsInteractable()) throw new InvalidOperationException("정상 시작 버튼이 비활성이다.");
                button.onClick.Invoke(); _result = "정상 시작 버튼 요청";
            }
            else if (command.action == "damage")
            {
                var actor = HealthActors().Single(a => ActorId(a) == command.actor);
                if (_peer != 0 || !Authority(actor)) throw new InvalidOperationException("실제 StateAuthority가 필요하다.");
                if (NetworkServices.Instance == null || !NetworkServices.Instance.IsMatchPhaseReady)
                    throw new InvalidOperationException("경기 문맥이 준비되지 않았다.");
                ((IDamageable)actor).ApplyDamage(new DamageRequest(30f, actor.transform.position, DamageSourceKind.Trap, 0f));
                _result = "실제 Player 피해 API 30 요청: " + command.actor;
            }
            else if (command.action == "capture")
            {
                string label = command.label ?? "capture";
                if (label.Any(c => !(char.IsLetterOrDigit(c) || c == '-'))) throw new InvalidOperationException("잘못된 캡처 이름");
                StartCoroutine(Capture(label));
            }
            else if (command.action == "english") { UiLanguage.SetKorean(false); _result = "영어 선택"; }
            else if (command.action == "return")
            {
                // 종료/Host 가드까지 포함한 제품 공개 API를 호출한다. 결과 화면 버튼 검증은 아니다.
                bool accepted = NetworkServices.Instance != null && NetworkServices.Instance.ReturnPartyToLobby();
                _result = accepted ? "return-accepted" : "return-rejected";
            }
            else if (command.action == "fire")
            {
                var relay = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Single(a =>
                    a.GetType().FullName == "GetOut.Interaction.Network.InteractionInputRelay" && ActorId(a) == command.actor);
                if (_peer != 0 || !Authority(relay)) throw new InvalidOperationException("실제 발사 판정은 Host StateAuthority에서만 검증한다.");
                // UI 입력 구현이 아니다. 기존 Host 발사 처리(단계·쿨다운·탄약·명중 판정)를 통제된 자극으로 실행한다.
                relay.GetType().GetMethod("HandleFire", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(relay, null);
                _result = "실제 Host 발사 처리 요청: " + command.actor;
            }
            else if (command.action == "quit") StartCoroutine(Quit());
            else throw new InvalidOperationException("알 수 없는 검증 명령");
        }
        private IEnumerator Capture(string label)
        {
            yield return new WaitForEndOfFrame();
            var image = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(_directory, $"peer-{_peer}-{label}.png"), image.EncodeToPNG());
            Destroy(image); _result = "실제 Player 프레임 캡처: " + label;
            WriteState();
            File.Copy(Path.Combine(_directory, $"health-{_peer}.state.json"), Path.Combine(_directory, $"peer-{_peer}-{label}.json"), true);
        }
        private IEnumerator Quit()
        {
            _result = "종료 요청"; WriteState();
            NetworkServices.Instance?.RequestLeaveSession();
            yield return new WaitForSecondsRealtime(4);
            Application.Quit(string.IsNullOrEmpty(_error) ? 0 : 1);
        }
        private void WriteState()
        {
            var services = NetworkServices.Instance;
            var runtime = FindObjectsByType<CombatHealthRuntime>(FindObjectsSortMode.None);
            var one = runtime.Length == 1 ? runtime[0] : null;
            var snapshot = one == null ? default : one.CurrentSnapshot;
            var actors = HealthActors();
            var locals = actors.Where(a => Read(NetworkObject(a), "HasInputAuthority") is true).ToArray();
            var local = locals.Length == 1 ? locals[0] : null;
            int scene = local == null ? -1 : local.gameObject.scene.handle;
            bool published = LocalPlayerHealth.TryGet(scene, out float current, out float max);
            if (published) _knownScenes.Add(scene);
            var ui = FindObjectsByType<LobbyUiController>(FindObjectsSortMode.None).FirstOrDefault();
            bool mainMenu = ui != null && ui.GetComponentsInChildren<Button>(false).Any(b => b.name == "Button_CreateRoom");
            float elapsed = 0;
            services?.TryGetMatchElapsedSeconds(out elapsed);
            var loadout = WeaponLoadoutFeed.Get(scene);
            bool heldItem = loadout.TryGetHeld(out var held);
            var aim = AimStateFeed.Get(scene);
            var state = new State
            {
                peer = _peer, pid = System.Diagnostics.Process.GetCurrentProcess().Id, sequence = _sequence,
                time = Time.realtimeSinceStartupAsDouble, phase = services?.CurrentMatchPhase.ToString() ?? "",
                participants = services?.MatchParticipants.Count ?? 0,
                role = services?.MatchParticipants.FirstOrDefault(p => p.IsSelf).Role.ToString() ?? "",
                self = local == null ? 0 : ActorId(local),
                scenes = Enumerable.Range(0, SceneManager.sceneCount).Select(i => SceneManager.GetSceneAt(i).path).ToArray(),
                actors = actors.Select(a => new Actor { id = ActorId(a), local = Read(NetworkObject(a), "HasInputAuthority") is true,
                    authority = Authority(a), scene = a.gameObject.scene.handle, health = Convert.ToSingle(Read(a, "CurrentHealth")),
                    incapacity = Read(a, "CurrentIncapacitation")?.ToString() ?? "" }).ToArray(),
                runtimes = runtime.Length, visible = snapshot.Visible, health = snapshot.Health ?? -1, max = snapshot.MaxHealth ?? -1,
                published = published, publishedHealth = current, publishedMax = max, cameraReady = LocalAvatarCamera.IsReady(scene),
                text = one == null ? Array.Empty<string>() : one.GetComponentsInChildren<TMP_Text>(false).Select(t => t.text).ToArray(),
                language = UiLanguage.IsKorean ? "ko" : "en", width = Screen.width, height = Screen.height,
                result = _result, error = _error, errorCount = _errorCount,
                feeds = _knownScenes.Select(ReadFeed).ToArray(), sourceSubscribers = SourceSubscribers("Changed"),
                clearSubscribers = SourceSubscribers("Cleared"), runtimeId = one == null ? 0 : one.GetInstanceID(), localScene = scene,
                phaseReady = services != null && services.IsMatchPhaseReady, elapsed = elapsed,
                inLobby = ui != null && !mainMenu && services?.Lobby != null, mainMenu = mainMenu,
                allReady = services?.Lobby?.Room.AllPlayersReady ?? false, canStart = services?.Lobby?.Permissions.CanStartGame ?? false,
                lobbyCount = services?.Lobby?.Room.CurrentPlayerCount ?? 0,
                weaponShown = loadout.IsShown, held = loadout.Held.ToString(), weaponKind = heldItem ? held.Kind.ToString() : "",
                itemId = heldItem ? held.ItemId : 0, usesAmmo = heldItem && held.UsesAmmo,
                feedAmmo = heldItem ? held.Ammo : -1, feedMax = heldItem ? held.MaxAmmo : -1,
                hudAmmo = snapshot.Ammo ?? -1, hudMax = snapshot.AmmoCapacity ?? -1, weaponArea = snapshot.WeaponState.ToString(),
                crosshair = snapshot.Crosshair.ToString(), aimTarget = aim.WeaponTarget.ToString(), aimShown = aim.IsShown
            };
            string json = JsonUtility.ToJson(state, true);
            File.WriteAllText(Path.Combine(_directory, $"health-{_peer}.state.json"), json);
        }
        private void OnDestroy()
        {
            Application.logMessageReceived -= OnLog;
            LocalPlayerHealth.Changed -= OnHealthChanged;
            LocalPlayerHealth.Cleared -= OnHealthCleared;
        }
    }
}
#endif
