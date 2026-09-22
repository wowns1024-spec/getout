#if GETOUT_UI_STATUS_PEER && DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using GetOut.Interaction;
using GetOut.Network;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GetOut.UI
{
    /// <summary>
    /// <b>개인 상태 알약을 실제 멀티피어 경기에서 관찰한다</b> — 함정별 원인 표시(!623)와
    /// 행동 불가·수면 타이머(!625)의 Play 검증.
    ///
    /// <para>
    /// 오프라인 하네스(<c>PersonalStatusHudCheck</c>)는 스냅샷을 주입한다. 그래서
    /// <b>Host 판정 → 원인 장부 → 복제 → 피드 → 알약</b> 의 사슬이 한 번도 검증되지 않았다.
    /// 이 프로브는 그 사슬만 본다 — 화면 치수·문구 넘침은 하네스 몫이라 여기서 다시 재지 않는다.
    /// </para>
    ///
    /// <para>
    /// <b>로비 진행은 하지 않는다.</b> 방 생성·입장·역할·준비는 <see cref="BootstrapPeerProbe"/>
    /// 가 이미 한다(같은 빌드에 둘 다 들어간다). 여기는 경기 시작부터다 — 겹치면 버튼을 두 번 누른다.
    /// </para>
    ///
    /// <para>
    /// <b>자극은 제품의 Host 입구로 준다.</b> 함정 실물을 실제로 스폰하고 <c>HostReportOverlap</c>
    /// 으로 발동시킨다 — 그래야 <c>TrapActivationRule</c> 과 <c>HostApplyStatus</c> 가 실제로 돌고,
    /// 거기서 불리는 <see cref="TrapCauseMapping"/> 이 검증 대상이 된다. 원인을 프로브가 만들어
    /// 넣으면 검증하려던 그 줄을 건너뛴다.
    /// </para>
    ///
    /// <para>
    /// <b>설치 조작은 흉내 내지 않는다.</b> 조준·2초 홀드·표면 판정은 이 검증의 대상이 아니고,
    /// 그것까지 자동화하면 실패가 설치 탓인지 표시 탓인지 갈리지 않는다. 장부에 기록을 넣고 실물을
    /// 스폰하는 <b>설치 완료 시점의 상태</b>를 그대로 만든다.
    /// </para>
    ///
    /// <para>
    /// <b>왜 리플렉션인가.</b> <c>GetOut.UI</c> 는 Fusion 도 <c>GetOut.Interaction.Network</c> 도
    /// 참조하지 않는다 — 그 단절이 <c>ActorStatusFeed</c> 가 존재하는 이유다. 검증 도구 하나 때문에
    /// 어셈블리 참조를 늘리면 그 경계가 무너지므로, <c>CombatHealthPeerProbe</c> 와 같이 이름으로 찾는다.
    /// </para>
    /// </summary>
    public sealed class PersonalStatusPeerProbe : MonoBehaviour
    {
        private const string TrapTypeName = "GetOut.Interaction.Network.NetworkPlacedTrapAuthority";
        private const string PlacementTypeName = "GetOut.Interaction.Network.NetworkTrapPlacementAuthority";
        private const string ContextTypeName = "GetOut.Interaction.Network.InteractionLedgerContext";
        private const string RelayTypeName = "GetOut.Interaction.Network.InteractionInputRelay";

        [Serializable] private sealed class Command { public int sequence; public string action; public string label; public int actor; }

        [Serializable] private sealed class Trap
        {
            public int placementId; public string kind; public bool armed; public bool revealed; public int triggers;
        }

        /// <summary>알약에 <b>실제로 그려진</b> 것. 스냅샷이 아니라 화면에 선 글자·그림이다.</summary>
        [Serializable] private sealed class Pill
        {
            public bool visible; public string effect; public string label; public string cause;
            public string remaining; public string icon; public bool entry; public string accessible;
        }

        [Serializable] private sealed class Feed
        {
            public bool ready; public string kind; public string cause;
            public bool hasRemaining; public float remaining; public bool restrained;
        }

        /// <summary>
        /// <b>지나간 상태를 걸어 둔다.</b> 레고는 0.3초짜리인데 이 프로브는 0.2초마다,
        /// 구동 스크립트는 0.25초마다 본다 — 순간 표본만으로는 놓치는 것이 정상이다.
        /// 짧아서 못 봤다와 아예 안 떴다는 완전히 다른 결론이라 구분할 수 있어야 한다.
        ///
        /// <para>
        /// 상태가 걸린 동안을 한 사건(episode)으로 묶어 그 사건의 원인·최대 남은 시간·
        /// <b>알약이 실제로 떠 있던 순간</b>을 남긴다. 구동 쪽은 <c>count</c> 가 오르는 것으로
        /// 새 사건을 안다.
        /// </para>
        /// </summary>
        [Serializable] private sealed class Observed
        {
            /// <summary>
            /// 몇 번째 사건인가. <b>이름이 count 가 아닌 이유가 있다</b> — PowerShell 은 모든 객체에
            /// 내장 <c>Count</c> 를 달아서 JSON 의 count 와 구분되지 않는다. 구동 스크립트가
            /// <c>1 -gt 1</c> 을 비교하며 영영 기다렸다(2026-09-22).
            /// </summary>
            public int episodes;
            public string kind = "", cause = "";
            public float remainingMax;
            public bool sawPill;
            public Pill pill;
        }

        [Serializable] private sealed class State
        {
            public int peer; public int pid; public int sequence; public double time;
            public string phase; public string role; public int self; public bool phaseReady;
            /// <summary>본게임 경과. <b>음수면 준비 시간이라 함정이 발동하지 않는다</b>(TrapActivationRule).</summary>
            public float elapsed;
            public int runtimes; public bool viewExists;
            public Pill pill; public Feed feed; public Trap[] traps;
            public Observed observed;
            public string language; public int width; public int height;
            public string result; public string error; public int errorCount;
        }

        private string _directory;
        private int _peer, _sequence, _errorCount;
        private double _nextPoll, _deadline;
        private string _result = "", _error = "";
        private bool _lobbyProbeConfigured;

        /// <summary>마지막으로 세운 함정 — <c>trigger</c> 가 대상을 찾는 끈.</summary>
        private int _lastPlacementId = -1;

        private readonly Observed _observed = new Observed();
        private bool _inEpisode;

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
            var go = new GameObject("DevelopmentOnly_PersonalStatusPeerProbe");
            DontDestroyOnLoad(go);
            var probe = go.AddComponent<PersonalStatusPeerProbe>();
            probe._directory = directory;
            probe._peer = peer;
            probe._deadline = Time.realtimeSinceStartupAsDouble + 1500;
            Application.runInBackground = true;
            Application.targetFrameRate = 30;
            Application.logMessageReceived += probe.OnLog;
        }

        private void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception) { _errorCount++; }
        }

        private void OnDestroy() => Application.logMessageReceived -= OnLog;

        // ── 리플렉션 도구 ────────────────────────────────────────────────────────

        private static object Read(object obj, string name)
        {
            if (obj == null) return null;
            return obj.GetType().GetProperty(name)?.GetValue(obj) ?? obj.GetType().GetField(name)?.GetValue(obj);
        }

        /// <summary>
        /// Fusion 의 <c>NetworkBool</c> 은 bool 이 아니라 구조체다. 박싱된 값을 캐스팅하면 터지므로
        /// 그 타입이 가진 암시적 변환을 찾아 쓴다.
        /// </summary>
        private static bool AsBool(object value)
        {
            if (value is bool b) return b;
            if (value == null) return false;
            var op = value.GetType().GetMethod("op_Implicit", BindingFlags.Public | BindingFlags.Static,
                null, new[] { value.GetType() }, null);
            if (op != null && op.ReturnType == typeof(bool)) { return (bool)op.Invoke(null, new[] { value }); }
            return bool.TryParse(value.ToString(), out bool parsed) && parsed;
        }

        private static object NetObj(MonoBehaviour actor) => Read(actor, "Object");
        private static object InputAuthorityOf(MonoBehaviour actor) => Read(NetObj(actor), "InputAuthority");
        private static int ActorId(MonoBehaviour actor) => Convert.ToInt32(Read(InputAuthorityOf(actor), "RawEncoded"));
        private static bool HasInput(MonoBehaviour actor) => AsBool(Read(NetObj(actor), "HasInputAuthority"));

        private static MonoBehaviour[] ByTypeName(string fullName) =>
            FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
                .Where(x => x != null && x.GetType().FullName == fullName).ToArray();

        private static MonoBehaviour[] TrapObjects() => ByTypeName(TrapTypeName).Where(t => NetObj(t) != null).ToArray();
        private static MonoBehaviour RelayOf(int actorId) => ByTypeName(RelayTypeName)
            .FirstOrDefault(r => NetObj(r) != null && ActorId(r) == actorId);
        private static MonoBehaviour LocalRelay() => ByTypeName(RelayTypeName)
            .FirstOrDefault(r => NetObj(r) != null && HasInput(r));

        // ── 관찰 ────────────────────────────────────────────────────────────────

        /// <summary>
        /// 피드를 읽을 씬. <b>런타임이 선 씬을 그대로 쓴다</b> — 그 자신이 같은 핸들로 피드를 읽어
        /// 화면을 만들기 때문이다(PersonalStatusRuntime.Update).
        ///
        /// <para>
        /// 전에는 <c>MatchHudSceneBinding</c> 을 Resources 에서 찾아 경로로 맞췄는데, 빌드에서
        /// -1 이 나와 피드가 통째로 비었다(2026-09-22 실측). 정답을 이미 들고 있는 쪽에 묻는 것이
        /// 맞다 — 런타임이 없으면 그때만 경로로 찾는다.
        /// </para>
        /// </summary>
        /// <summary>
        /// <b>찾았는지를 반환값으로 가른다 — 핸들 값으로 가르지 않는다.</b> 씬 핸들은 음수일 수
        /// 있다(실측 -1102502203). -1 을 「못 찾음」으로 쓰고 <c>handle >= 0</c> 으로 거르면
        /// 멀쩡한 씬이 통째로 걸러진다(2026-09-22 에 그렇게 당했다).
        /// </summary>
        private static bool TryGetSceneHandle(out int handle)
        {
            var runtime = FindObjectsByType<PersonalStatusRuntime>(FindObjectsSortMode.None).FirstOrDefault();
            if (runtime != null) { handle = runtime.gameObject.scene.handle; return true; }

            var binding = Resources.Load<MatchHudSceneBinding>(MatchHudSceneBinding.ResourcePath);
            if (binding != null)
            {
                for (int i = 0; i < SceneManager.sceneCount; i++)
                {
                    Scene scene = SceneManager.GetSceneAt(i);
                    if (scene.isLoaded && scene.path == binding.GameScenePath) { handle = scene.handle; return true; }
                }
            }
            handle = 0;
            return false;
        }

        private static PersonalStatusHudView FindView() =>
            FindObjectsByType<PersonalStatusRuntime>(FindObjectsSortMode.None)
                .Select(runtime => runtime.View).FirstOrDefault(view => view != null);

        private static Pill ReadPill(PersonalStatusHudView view)
        {
            if (view == null)
            {
                return new Pill { effect = "", label = "", cause = "", remaining = "", icon = "", accessible = "" };
            }

            string Text(string name)
            {
                var label = view.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t => t.name == name);
                return label != null && label.gameObject.activeInHierarchy ? label.text : "";
            }

            var icon = view.GetComponentsInChildren<RawImage>(true).FirstOrDefault(i => i.name == "PersonalStatusIcon");
            var pill = view.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "PersonalStatusPill");
            return new Pill
            {
                visible = pill != null && pill.gameObject.activeInHierarchy,
                effect = view.Effect.ToString(),
                label = Text("PersonalStatusLabel"),
                cause = Text("PersonalStatusCause"),
                remaining = Text("PersonalStatusTime"),
                // 텍스처 이름이 곧 리소스 이름이다(status-taser / trap-punch-model …) — 아이콘 분기의 증거.
                icon = icon != null && icon.texture != null ? icon.texture.name : "",
                entry = view.EntryVisible,
                accessible = view.AccessibleText ?? "",
            };
        }

        private static Feed ReadFeed(int scene)
        {
            ActorStatusState state = ActorStatusFeed.Get(scene);
            return new Feed
            {
                ready = state.IsReady,
                kind = state.Kind.ToString(),
                cause = state.Cause.ToString(),
                hasRemaining = state.HasRemaining,
                remaining = state.RemainingSeconds,
                restrained = state.IsRestrained,
            };
        }

        // ── 자극 ────────────────────────────────────────────────────────────────

        /// <summary>
        /// 함정 실물을 <b>설치 완료 시점의 상태</b>로 세운다 — 장부 기록 + 실물 스폰.
        /// 제품의 완료 경로가 하는 것과 같은 둘이다(<c>TryCompletePlacement</c> → <c>SpawnPlacedTrap</c>).
        /// </summary>
        private int PlaceTrap(TrapKind kind, int ownerActorId, int victimActorId)
        {
            var context = ByTypeName(ContextTypeName).FirstOrDefault()
                ?? throw new InvalidOperationException("장부 컨텍스트가 씬에 없다");
            var placementAuthority = ByTypeName(PlacementTypeName)
                .FirstOrDefault(a => NetObj(a) != null && ActorId(a) == ownerActorId)
                ?? throw new InvalidOperationException("설치 권한자를 못 찾았다: " + ownerActorId);
            var victim = RelayOf(victimActorId)
                ?? throw new InvalidOperationException("피해자 아바타를 못 찾았다: " + victimActorId);

            var ledger = Read(context, "TrapPlacements") as TrapPlacementLedger
                ?? throw new InvalidOperationException("설치 장부를 못 읽었다");
            if (ledger.IsFull) { throw new InvalidOperationException("설치 한도가 찼다 — 먼저 회수하라"); }

            int placementId = ledger.Place(ownerActorId, kind, 0);

            // 피해자 발밑에 세운다. 밟는 계열은 그 자리가 곧 발동 자리이고, 벽·천장 계열도
            // 발동은 프로브가 직접 보고하므로 자리에 기대지 않는다.
            Vector3 position = victim.transform.position;
            var spawn = placementAuthority.GetType()
                .GetMethod("SpawnPlacedTrap", BindingFlags.Instance | BindingFlags.NonPublic)
                ?? throw new InvalidOperationException("SpawnPlacedTrap 입구가 바뀌었다 — 프로브를 고쳐라");
            spawn.Invoke(placementAuthority, new object[] { kind, placementId, position, Quaternion.identity });
            _lastPlacementId = placementId;
            return placementId;
        }

        private void TriggerTrap(int victimActorId)
        {
            var trap = TrapObjects().FirstOrDefault(t => Convert.ToInt32(Read(t, "PlacementId")) == _lastPlacementId)
                ?? throw new InvalidOperationException("세운 함정을 못 찾았다: " + _lastPlacementId);
            if (!AsBool(Read(trap, "IsArmed")))
            {
                throw new InvalidOperationException($"{Read(trap, "Kind")} 가 아직 무장 전이다 — armed 를 기다려라");
            }
            var victim = RelayOf(victimActorId)
                ?? throw new InvalidOperationException("피해자 아바타를 못 찾았다: " + victimActorId);

            // 제품의 겹침 보고 입구. 여기서부터 TrapActivationRule → HostApplyStatus →
            // TrapCauseMapping 이 실제로 돈다. PlayerRef 를 직접 만들지 않고 피해자의 것을
            // 그대로 건넨다 — Fusion 타입을 이 어셈블리가 알지 못한다.
            var report = trap.GetType().GetMethod("HostReportOverlap")
                ?? throw new InvalidOperationException("HostReportOverlap 입구가 바뀌었다 — 프로브를 고쳐라");
            report.Invoke(trap, new[] { InputAuthorityOf(victim) });
            _result = $"{Read(trap, "Kind")} 겹침 보고: actor={victimActorId}";
        }

        // ── 구동 ────────────────────────────────────────────────────────────────

        /// <summary>
        /// <b>걸어두기는 매 프레임, 그리고 LateUpdate 다.</b>
        ///
        /// <para>
        /// 매 프레임인 이유: 상태 기록은 0.2초마다면 충분하지만 표본을 거기 맞추면 0.3초짜리
        /// 레고가 표본 사이로 빠진다 — 실제로 빠졌다(무장·발동은 통과했는데 사건이 0 이었다).
        /// </para>
        ///
        /// <para>
        /// LateUpdate 인 이유: 알약을 그리는 <c>PersonalStatusRuntime</c> 도 Update 에서 돈다.
        /// 같은 프레임의 Update 에서 읽으면 <b>갱신 전</b> 화면을 본다 — 그래서 상태는 잡히는데
        /// sawPill 만 계속 거짓이었다.
        /// </para>
        /// </summary>
        private void LateUpdate() => LatchNow();

        private void Update()
        {
            if (Time.realtimeSinceStartupAsDouble < _nextPoll) return;
            _nextPoll = Time.realtimeSinceStartupAsDouble + .2;
            try
            {
                if (Time.realtimeSinceStartupAsDouble > _deadline)
                {
                    _error = "검증 시간 초과";
                    WriteState();
                    Application.Quit(1);
                    return;
                }
                if (!_lobbyProbeConfigured)
                {
                    // 로비 프로브의 자체 제한을 이 검증 길이에 맞춘다(Health 프로브와 같은 문법).
                    // 경기 시계는 건드리지 않는다.
                    var probes = FindObjectsByType<BootstrapPeerProbe>(FindObjectsSortMode.None);
                    foreach (var probe in probes)
                    {
                        typeof(BootstrapPeerProbe).GetField("_deadline", BindingFlags.Instance | BindingFlags.NonPublic)
                            ?.SetValue(probe, _deadline);
                    }
                    _lobbyProbeConfigured = probes.Length > 0;
                }
                ReadCommand();
                WriteState();
            }
            catch (Exception e)
            {
                _error = e.GetType().Name + ": " + e.Message;
                WriteState();
            }
        }

        private void ReadCommand()
        {
            string path = Path.Combine(_directory, $"status-{_peer}.command.json");
            if (!File.Exists(path)) return;
            Command command;
            try { command = JsonUtility.FromJson<Command>(File.ReadAllText(path)); }
            catch (ArgumentException) { return; }
            if (command == null || command.sequence <= _sequence) return;
            _sequence = command.sequence;
            _result = "";

            if (command.action == "start")
            {
                if (_peer != 0) throw new InvalidOperationException("시작은 Host 검증 프로세스만 요청한다.");
                var ui = FindObjectsByType<LobbyUiController>(FindObjectsSortMode.None).Single();
                var button = ui.GetComponentsInChildren<Button>(false).Single(b => b.name == "Button_Start");
                if (!button.IsInteractable()) throw new InvalidOperationException("정상 시작 버튼이 비활성이다.");
                button.onClick.Invoke();
                _result = "정상 시작 버튼 요청";
            }
            else if (command.action == "place")
            {
                if (_peer != 0) throw new InvalidOperationException("스폰은 Host 에서만 한다.");
                if (!Enum.TryParse(command.label, out TrapKind kind) || kind == TrapKind.None)
                {
                    throw new InvalidOperationException("알 수 없는 함정 종류: " + command.label);
                }
                if (NetworkServices.Instance == null || !NetworkServices.Instance.IsMatchPhaseReady)
                {
                    throw new InvalidOperationException("경기 문맥이 준비되지 않았다.");
                }
                var local = LocalRelay() ?? throw new InvalidOperationException("내 아바타를 못 찾았다");
                int id = PlaceTrap(kind, ActorId(local), command.actor);
                _result = $"{kind} 설치 완료 상태로 스폰: placement={id}";
            }
            else if (command.action == "trigger")
            {
                if (_peer != 0) throw new InvalidOperationException("발동 보고는 Host 에서만 한다.");
                TriggerTrap(command.actor);
            }
            else if (command.action == "capture") { StartCoroutine(Capture(command.label ?? "capture")); }
            else if (command.action == "english") { UiLanguage.SetKorean(false); _result = "영어 선택"; }
            else if (command.action == "korean") { UiLanguage.SetKorean(true); _result = "한국어 선택"; }
            else if (command.action == "quit") { StartCoroutine(Quit()); }
            else throw new InvalidOperationException("알 수 없는 검증 명령: " + command.action);
        }

        private IEnumerator Capture(string label)
        {
            if (label.Any(c => !(char.IsLetterOrDigit(c) || c == '-')))
            {
                _error = "잘못된 캡처 이름";
                yield break;
            }
            yield return new WaitForEndOfFrame();
            var image = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(_directory, $"status-{_peer}-{label}.png"), image.EncodeToPNG());
            Destroy(image);
            _result = "실제 프레임 캡처: " + label;
            WriteState();
            File.Copy(Path.Combine(_directory, $"status-{_peer}.state.json"),
                Path.Combine(_directory, $"status-{_peer}-{label}.json"), true);
        }

        private IEnumerator Quit()
        {
            _result = "종료 요청";
            WriteState();
            NetworkServices.Instance?.RequestLeaveSession();
            yield return new WaitForSecondsRealtime(4);
            Application.Quit(string.IsNullOrEmpty(_error) ? 0 : 1);
        }

        private static float MatchElapsed(NetworkServices services)
        {
            float elapsed = 0f;
            services?.TryGetMatchElapsedSeconds(out elapsed);
            return elapsed;
        }

        /// <summary>지금 값을 한 번 본다. <see cref="Update"/> 가 매 프레임 부른다.</summary>
        private void LatchNow()
        {
            if (!TryGetSceneHandle(out int scene)) { _inEpisode = false; return; }
            Feed feed = ReadFeed(scene);
            // 알약은 상태가 걸렸을 때만 읽는다 — 매 프레임 자식 전체를 뒤지는 값이라 평소엔 아깝다.
            bool active = feed.ready && !string.IsNullOrEmpty(feed.kind) && feed.kind != "None";
            Latch(in feed, active ? ReadPill(FindView()) : null);
        }

        /// <summary>상태가 걸린 동안을 한 사건으로 묶어 걸어 둔다. 자세한 이유는 <see cref="Observed"/>.</summary>
        private void Latch(in Feed feed, Pill pill)
        {
            bool active = feed.ready && !string.IsNullOrEmpty(feed.kind) && feed.kind != "None";
            if (!active) { _inEpisode = false; return; }

            if (!_inEpisode)
            {
                _inEpisode = true;
                _observed.episodes++;
                _observed.kind = feed.kind;
                _observed.cause = feed.cause;
                _observed.remainingMax = feed.remaining;
                _observed.sawPill = false;
                _observed.pill = null;
            }
            // 같은 사건 안에서는 가장 많이 아는 표본을 남긴다.
            if (feed.remaining > _observed.remainingMax) { _observed.remainingMax = feed.remaining; }
            if (feed.cause != "Unknown") { _observed.cause = feed.cause; }
            _observed.kind = feed.kind;
            if (pill != null && pill.visible) { _observed.sawPill = true; _observed.pill = pill; }
        }

        private void WriteState()
        {
            var services = NetworkServices.Instance;
            var view = FindView();
            var local = LocalRelay();
            bool sceneFound = TryGetSceneHandle(out int scene);
            Feed feedNow = sceneFound ? ReadFeed(scene) : new Feed { kind = "", cause = "" };
            Pill pillNow = ReadPill(view);
            var state = new State
            {
                peer = _peer,
                pid = System.Diagnostics.Process.GetCurrentProcess().Id,
                sequence = _sequence,
                time = Time.realtimeSinceStartupAsDouble,
                phase = services?.CurrentMatchPhase.ToString() ?? "",
                role = services?.MatchParticipants.FirstOrDefault(p => p.IsSelf).Role.ToString() ?? "",
                self = local == null ? 0 : ActorId(local),
                phaseReady = services != null && services.IsMatchPhaseReady,
                elapsed = MatchElapsed(services),
                runtimes = FindObjectsByType<PersonalStatusRuntime>(FindObjectsSortMode.None).Length,
                viewExists = view != null,
                pill = pillNow,
                feed = feedNow,
                observed = _observed,
                traps = TrapObjects().Select(t => new Trap
                {
                    placementId = Convert.ToInt32(Read(t, "PlacementId")),
                    kind = Read(t, "Kind")?.ToString() ?? "",
                    armed = AsBool(Read(t, "IsArmed")),
                    revealed = AsBool(Read(t, "IsRevealed")),
                    triggers = Convert.ToInt32(Read(t, "TriggerCount")),
                }).ToArray(),
                language = UiLanguage.IsKorean ? "ko" : "en",
                width = Screen.width,
                height = Screen.height,
                result = _result,
                error = _error,
                errorCount = _errorCount,
            };
            File.WriteAllText(Path.Combine(_directory, $"status-{_peer}.state.json"), JsonUtility.ToJson(state, true));
        }
    }
}
#endif
