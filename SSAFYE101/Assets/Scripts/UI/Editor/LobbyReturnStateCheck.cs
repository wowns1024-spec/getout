using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using GetOut.Network;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GetOut.UI.Editor
{
    /// <summary>S315 오프라인 PlayMode 배선 검사. 실제 복귀 씬 로드·복제·다중 피어 검증은 별도다.</summary>
    [InitializeOnLoad]
    public static class LobbyReturnStateCheck
    {
        private const string Key = "GetOut.UI315.Return.";
        private const BindingFlags InstanceFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static int _checks;

        static LobbyReturnStateCheck()
        {
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredEditMode || !SessionState.GetBool(Key + "Stopping", false)) return;
                string previous = SessionState.GetString(Key + "PreviousStart", "");
                EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous)
                    ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
                SessionState.SetBool(Key + "Stopping", false);
                EditorApplication.Exit(SessionState.GetBool(Key + "Passed", false) ? 0 : 1);
            };
            Application.logMessageReceived += (message, stack, type) =>
            {
                if (SessionState.GetBool(Key + "Active", false) &&
                    (type == LogType.Error || type == LogType.Exception || type == LogType.Assert))
                    SessionState.SetString(Key + "Error", message);
            };
        }

        public static void RunBatch()
        {
            if (!Application.isBatchMode || Application.isPlaying || NetworkServices.Instance != null)
                throw new InvalidOperationException("실행 중인 세션이 없는 전용 배치에서 실행하세요.");
            SessionState.SetString(Key + "PreviousStart", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(LobbyEnvironmentIntegrator.LobbyPath);
            EditorSceneManager.OpenScene(LobbyEnvironmentIntegrator.LobbyPath, OpenSceneMode.Single);
            SessionState.SetBool(Key + "Active", true);
            SessionState.SetBool(Key + "PendingPlay", true);
            SessionState.SetBool(Key + "Stopping", false);
            SessionState.SetString(Key + "Error", "");
            SessionState.SetString(Key + "Deadline", DateTime.UtcNow.AddMinutes(4).Ticks.ToString());
        }

        private static void Tick()
        {
            if (!SessionState.GetBool(Key + "Active", false)) return;
            try
            {
                if (DateTime.UtcNow.Ticks > long.Parse(SessionState.GetString(Key + "Deadline", "0")))
                    throw new TimeoutException("로비 복귀 배선 검사 시간 초과");
                if (SessionState.GetBool(Key + "PendingPlay", false))
                {
                    if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
                    SessionState.SetBool(Key + "PendingPlay", false);
                    EditorApplication.EnterPlaymode();
                    return;
                }
                if (!EditorApplication.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
                if (NetworkServices.Instance != null)
                    throw new InvalidOperationException("오프라인 로비 씬에 실제 세션이 있어 검사를 중단합니다.");
                RunChecks();
            }
            catch (Exception exception)
            {
                Debug.LogError("[UI-315] FAIL: " + exception);
                Stop(false);
            }
        }

        private static void RunChecks()
        {
            bool passed = false;
            _checks = 0;
            string loggedError = null;
            Application.LogCallback captureError = (message, stack, type) =>
            {
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                    loggedError ??= message;
            };
            Application.logMessageReceived += captureError;
            try
            {
                CheckInitialMenuAndExitNotice();
                CheckReturnAndLateData(true);
                CheckReturnAndLateData(false);
                CheckFutureEntry();
                CheckExitWithoutLobbyUi();
                CheckRebuiltExitRelay();
                CheckExitRelayIsolation();
                CheckExitWithLobbyUi();
                if (loggedError != null) throw new InvalidOperationException(loggedError);
                string startupError = SessionState.GetString(Key + "Error", "");
                if (startupError.Length > 0) throw new InvalidOperationException(startupError);
                passed = true;
                Debug.Log($"[UI-315] PASS: {_checks} assertions. 오프라인 PlayMode 배선·현재값 검사이며 실제 Host+Client 복귀는 별도.");
            }
            catch (Exception exception)
            {
                Debug.LogError("[UI-315] FAIL: " + exception);
            }
            finally
            {
                Application.logMessageReceived -= captureError;
                Stop(passed);
            }
        }

        private static void Stop(bool passed)
        {
            SessionState.SetBool(Key + "Active", false);
            SessionState.SetBool(Key + "Passed", passed);
            SessionState.SetBool(Key + "Stopping", true);
            if (EditorApplication.isPlaying) EditorApplication.ExitPlaymode();
            else EditorApplication.Exit(passed ? 0 : 1);
        }

        private static void CheckInitialMenuAndExitNotice()
        {
            using var fixture = new Fixture();
            fixture.CreateUi();
            fixture.StartUi();
            Check(fixture.Screen == "MainMenu", "최초 IsInLobby=false는 메인 메뉴 유지");
            Check(!fixture.Toast.activeSelf, "최초 메인 메뉴에 종료 안내를 만들지 않음");
            fixture.DestroyUi();

            foreach (LobbyExitReason reason in new[] { LobbyExitReason.SelfLeft, LobbyExitReason.HostLeft, LobbyExitReason.NetworkError })
            {
                PublishNotice(fixture.Services, reason);
                fixture.CreateUi();
                fixture.StartUi();
                Check(fixture.Screen == "MainMenu" && fixture.Toast.activeSelf, $"실제 이탈 안내 보존: {reason}");
                string expected = reason == LobbyExitReason.SelfLeft ? "파티에서 나와" :
                    reason == LobbyExitReason.HostLeft ? "방장이" : "연결";
                Check(fixture.ToastText.Contains(expected), $"이탈 사유별 문구 유지: {reason}");
                Check(!HasNotice(fixture.Services), "이탈 안내 한 번 소비");
                fixture.DestroyUi();
                fixture.CreateUi();
                fixture.StartUi();
                Check(!fixture.Toast.activeSelf, "다음 UI에 소비한 이탈 안내를 반복하지 않음");
                fixture.DestroyUi();
            }
        }

        private static void CheckReturnAndLateData(bool host)
        {
            using var fixture = new Fixture();
            fixture.Session.RequestCreateRoom();
            Check(fixture.Session.IsInLobby, "UI 생성 전에 로비 진입 이벤트 종료");
            PublishNotice(fixture.Services, LobbyExitReason.HostLeft);
            fixture.CreateUi();
            Set(fixture.Binder, "_hasPendingExitNotice", true);
            fixture.StartUi();
            Check(fixture.Services.Lobby == null && fixture.Screen == "PartyLobby", "로비 데이터가 없어도 현재값으로 화면 복원");
            Check(!fixture.Toast.activeSelf && !HasNotice(fixture.Services), "과거 이탈 안내가 복귀 화면을 덮지 않음");
            Check(!Get<bool>(fixture.Binder, "_hasPendingExitNotice"), "바인더 내부 이탈 보류도 제거");
            Check(Get<AsyncOperationState>(fixture.Ui, "createRoomState") == AsyncOperationState.Idle,
                "생성 성공 현재값보다 로비 진입 처리를 마지막에 반영");

            var backend = new LobbyBackend(host);
            var lobby = new LobbyCoordinator(backend, new PreferenceRandomRoleAssignment(_ => 0), () => 0d,
                fixture.Session.NotifyLobbyExited, () => { }, _ => { });
            lobby.NotifyLobbyOpened("ABCDEF", "S315 검증 파티", new PlayerId(1));
            if (host)
            {
                lobby.NotifyPlayerJoined(new PlayerId(1), "검증 방장");
                lobby.NotifyPlayerJoined(new PlayerId(2), "검증 참가자");
            }
            else
            {
                lobby.ApplyPlayers(new[]
                {
                    LobbyPlayerState.Joined(new PlayerId(1), "검증 방장", 0),
                    LobbyPlayerState.Joined(new PlayerId(2), "검증 참가자", 1)
                });
            }
            Set(fixture.Services, "_lobby", lobby);
            Set(fixture.Services, "_lobbyIsCurrentContext", true);
            RaiseLobbyAvailable(fixture.Services);
            CheckLobbyData(fixture, backend.LocalPlayerId);
            RaiseLobbyAvailable(fixture.Services);
            Check(SubscriberCount(lobby, "RoomChanged") == 1, "반복 가용 알림에서 로비 구독 중복 없음");
            Check(SubscriberCount(fixture.Session, "LobbyEntered") == 1, "세션 구독 하나 유지");

            fixture.DestroyUi();
            Check(SubscriberCount(lobby, "RoomChanged") == 0 && SubscriberCount(fixture.Session, "LobbyEntered") == 0,
                "UI 해제 시 이전 로비·세션 구독 해제");
            Check(SubscriberCount(fixture.Services, "LobbyAvailable") == 1, "UI 구독 해제 뒤 경기 중 종료 사유 중계만 유지");
            Check(!HasNotice(fixture.Services), "복귀 UI 해제 시 과거 이탈 안내를 재게시하지 않음");
            fixture.CreateUi();
            fixture.StartUi();
            Check(fixture.Screen == "PartyLobby", "이벤트 재발행 없이 재생성 UI 복원");
            CheckLobbyData(fixture, backend.LocalPlayerId);
            Check(SubscriberCount(lobby, "RoomChanged") == 1, "재생성 뒤에도 새 구독 하나");
        }

        private static void CheckLobbyData(Fixture fixture, PlayerId self)
        {
            var players = Get<LobbyPlayerInfo[]>(fixture.Ui, "presentedPlayers");
            Check(Get<LobbyRoomInfo>(fixture.Ui, "presentedRoom").RoomCode == "ABCDEF", "방 코드 현재값 전달");
            Check(players.Length == 2 && players.Count(player => player.IsSelf && player.Id == self) == 1,
                "주입한 피어 관점의 본인·참가자 전달");
            Check(players.All(player => player.Ready == ReadyState.Waiting), "공급된 준비 대기 상태 전달");
            Check(fixture.Ui.GetComponentsInChildren<TMP_Text>(true).Any(label => label.name == "RoomCode" && label.text == "ABCDEF"),
                "화면 라벨까지 방 코드 반영");
        }

        private static void CheckFutureEntry()
        {
            using var fixture = new Fixture();
            fixture.CreateUi();
            fixture.StartUi();
            fixture.Session.RequestCreateRoom();
            Check(fixture.Screen == "PartyLobby", "초기값 false 이후 정상 LobbyEntered 이벤트도 유지");
        }

        private static LobbyCoordinator AttachTestLobby(Fixture fixture, bool rebuilt = false)
        {
            var lobby = new LobbyCoordinator(new LobbyBackend(true), new PreferenceRandomRoleAssignment(_ => 0), () => 0d,
                fixture.Session.NotifyLobbyExited, () => { }, _ => { });
            lobby.NotifyLobbyOpened("ABCDEF", "종료 안내 검사", new PlayerId(1));
            Set(fixture.Services, "_lobby", lobby);
            Set(fixture.Services, "_lobbyIsCurrentContext", true);
            Get<Action>(fixture.Services, rebuilt ? "LobbyRebuilt" : "LobbyAvailable")?.Invoke();
            return lobby;
        }
        private static void CheckExitWithoutLobbyUi()
        {
            foreach (LobbyExitReason reason in new[] { LobbyExitReason.SelfLeft, LobbyExitReason.HostLeft, LobbyExitReason.NetworkError })
            {
                using var fixture = new Fixture();
                fixture.CreateUi(); fixture.StartUi();
                var lobby = AttachTestLobby(fixture);
                fixture.DestroyUi();
                Set(fixture.Services, "_lobbyIsCurrentContext", false);
                Check(fixture.Services.Lobby == null && SubscriberCount(lobby, "LobbyExited") == 1,
                    "경기 중 공개 Lobby/UI가 없어도 종료 구독 유지");
                if (reason == LobbyExitReason.HostLeft) lobby.NotifyHostLeft();
                else if (reason == LobbyExitReason.NetworkError) lobby.NotifyDisconnected();
                else lobby.RequestLeaveLobby();
                Set(fixture.Services, "_lobby", null);
                Check(SubscriberCount(lobby, "LobbyExited") == 0, "종료한 코디네이터 구독 해제");
                fixture.CreateUi(); fixture.StartUi();
                Check(fixture.Screen == "MainMenu" && fixture.Toast.activeSelf && fixture.ToastText.Contains("메인 화면"),
                    "경기 중 종료 사유를 복귀 UI에 표시: " + reason);
                Check(fixture.ToastText.Contains(reason == LobbyExitReason.HostLeft ? "방장이" : reason == LobbyExitReason.NetworkError ? "연결" : "파티에서 나와"),
                    "공급자가 준 종료 사유 구분 유지: " + reason);
                fixture.DestroyUi(); fixture.CreateUi(); fixture.StartUi();
                Check(!fixture.Toast.activeSelf, "소비한 종료 안내는 재생성 때 반복하지 않음");
            }
        }
        private static void CheckRebuiltExitRelay()
        {
            using var fixture = new Fixture(); fixture.CreateUi(); fixture.StartUi();
            var previous = AttachTestLobby(fixture); fixture.DestroyUi();
            PublishNotice(fixture.Services, LobbyExitReason.NetworkError);
            var next = AttachTestLobby(fixture, true);
            Check(SubscriberCount(previous, "LobbyExited") == 0 && SubscriberCount(next, "LobbyExited") == 1,
                "정상 파티 복귀 시 새 코디네이터로 종료 구독 교체");
            Check(!HasNotice(fixture.Services), "새 로비에서 지난 종료 안내 제거");
            LobbyExitNoticeRelay.Ensure(fixture.Services); LobbyExitNoticeRelay.Ensure(fixture.Services);
            Check(fixture.Services.GetComponents<LobbyExitNoticeRelay>().Length == 1 && SubscriberCount(next, "LobbyExited") == 1,
                "화면 재생성으로 종료 구독 중복 없음");
            var relay = fixture.Services.GetComponent<LobbyExitNoticeRelay>(); Invoke(relay, "OnDestroy");
            Check(SubscriberCount(next, "LobbyExited") == 0 && SubscriberCount(fixture.Services, "LobbyAvailable") == 0 &&
                SubscriberCount(fixture.Services, "LobbyRebuilt") == 0, "서비스 종료 시 중계 구독 모두 해제");
        }
        private static void CheckExitRelayIsolation()
        {
            // 같은 프로세스 안의 서비스 객체만 주입한다. 게임 창/러너를 여러 개 실행하지 않는다.
            using var first = new Fixture(); LobbyExitNoticeRelay.Ensure(first.Services); var firstLobby = AttachTestLobby(first);
            using var second = new Fixture(); LobbyExitNoticeRelay.Ensure(second.Services); var secondLobby = AttachTestLobby(second);
            firstLobby.NotifyHostLeft(); secondLobby.NotifyDisconnected();
            var firstArgs = new object[] { first.Services, default(LobbyExitReason) };
            var secondArgs = new object[] { second.Services, default(LobbyExitReason) };
            Check((bool)NoticeStore.GetMethod("TryConsume").Invoke(null, firstArgs) && (LobbyExitReason)firstArgs[1] == LobbyExitReason.HostLeft,
                "첫 서비스의 HostLeft 유지");
            Check((bool)NoticeStore.GetMethod("TryConsume").Invoke(null, secondArgs) && (LobbyExitReason)secondArgs[1] == LobbyExitReason.NetworkError,
                "두 번째 서비스의 NetworkError 격리");
        }
        private static void CheckExitWithLobbyUi()
        {
            using var fixture = new Fixture(); fixture.CreateUi(); fixture.StartUi();
            var lobby = AttachTestLobby(fixture);
            // 실제 NetworkServices의 선행 종료 정리와 같은 상태로 맞춘 뒤 UI에 통보한다.
            Set(fixture.Services, "_lobby", null); Set(fixture.Services, "_lobbyIsCurrentContext", false);
            lobby.NotifyHostLeft();
            Check(fixture.Toast.activeSelf && fixture.ToastText.Contains("방장이"), "살아 있는 로비 UI에는 즉시 안내");
            Check(!HasNotice(fixture.Services), "즉시 표시 뒤 중계 저장소 중복 보류 제거");
            fixture.DestroyUi(); fixture.CreateUi(); fixture.StartUi();
            Check(fixture.Toast.activeSelf && fixture.ToastText.Contains("방장이"), "러너 정리로 UI가 교체돼도 안내 보존");
            fixture.DestroyUi(); fixture.CreateUi(); fixture.StartUi();
            Check(!fixture.Toast.activeSelf, "교체 화면에서 소비한 안내 재게시 없음");
        }

        private sealed class Fixture : IDisposable
        {
            private readonly GameObject _serviceOwner;
            private GameObject _uiOwner;
            public NetworkServices Services { get; }
            public SessionCoordinator Session { get; }
            public LobbyUiController Ui { get; private set; }
            public LobbyNetworkBinder Binder { get; private set; }
            public string Screen => Get<object>(Ui, "currentScreen").ToString();
            public GameObject Toast => Get<GameObject>(Get<object>(Ui, "view"), "Toast");
            public string ToastText => Get<TMP_Text>(Get<object>(Ui, "view"), "ToastLabel").text;

            public Fixture()
            {
                // 실제 러너를 만드는 Awake는 호출하지 않는다. 테스트용 순수 코디네이터만 주입한다.
                _serviceOwner = new GameObject("S315_OfflineServices");
                _serviceOwner.SetActive(false);
                Services = _serviceOwner.AddComponent<NetworkServices>();
                Session = new SessionCoordinator(new SessionBackend(), () => "ABCDEF", () => 0d);
                Set(Services, "_session", Session);
                typeof(NetworkServices).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, Services);
            }

            public void CreateUi()
            {
                _uiOwner = new GameObject("S315_OfflineUi");
                Ui = _uiOwner.AddComponent<LobbyUiController>();
                if (Get<object>(Ui, "view") == null) Invoke(Ui, "Awake");
                _uiOwner.AddComponent<LobbyUiIntegrationSlot>().Configure(Ui);
                Binder = _uiOwner.AddComponent<LobbyNetworkBinder>();
            }

            public void StartUi() => Invoke(Binder, "Start");

            public void DestroyUi()
            {
                if (_uiOwner == null) return;
                // 같은 프레임에서 재생성을 검사하므로 배선 해제를 명시적으로 호출한다.
                Invoke(Binder, "OnDestroy");
                UnityEngine.Object.DestroyImmediate(_uiOwner);
                _uiOwner = null;
            }

            public void Dispose()
            {
                DestroyUi();
                var relay = Services.GetComponent<LobbyExitNoticeRelay>();
                if (relay != null) Invoke(relay, "OnDestroy");
                typeof(NetworkServices).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, null);
                UnityEngine.Object.DestroyImmediate(_serviceOwner);
            }
        }

        private sealed class SessionBackend : ISessionBackend
        {
            public Task<SessionStartOutcome> StartHostAsync(string sessionName) => Task.FromResult(SessionStartOutcome.Success);
            public Task<SessionStartOutcome> StartClientAsync(string sessionName) => Task.FromResult(SessionStartOutcome.Success);
        }

        private sealed class LobbyBackend : ILobbyBackend
        {
            public LobbyBackend(bool host) { IsHost = host; }
            public bool IsHost { get; }
            public PlayerId LocalPlayerId => new PlayerId(IsHost ? 1 : 2);
            public void PublishPlayers(IReadOnlyList<LobbyPlayerState> players) { }
            public void PublishPhase(LobbyPhase phase, int countdownRemainingSeconds) { }
            public void PublishCountdownAborted(CountdownAbortReason reason) { }
            public void SendRequest(LobbyRequestKind kind, RolePreference preference, bool ready) { }
            public void SendRejection(PlayerId target, LobbyRequestKind kind, RequestRejectionReason reason) { }
        }

        private static Type NoticeStore => typeof(LobbyNetworkBinder).Assembly.GetType("GetOut.UI.LobbyExitNoticeStore");
        private static void PublishNotice(NetworkServices services, LobbyExitReason reason) =>
            NoticeStore.GetMethod("Publish").Invoke(null, new object[] { services, reason });
        private static bool HasNotice(NetworkServices services) =>
            (bool)NoticeStore.GetMethod("TryConsume").Invoke(null, new object[] { services, default(LobbyExitReason) });
        private static void RaiseLobbyAvailable(NetworkServices services) => Get<Action>(services, "LobbyAvailable")?.Invoke();
        private static int SubscriberCount(object target, string name) => Get<Delegate>(target, name)?.GetInvocationList().Length ?? 0;
        private static void Set(object target, string name, object value) => target.GetType().GetField(name, InstanceFlags).SetValue(target, value);
        private static T Get<T>(object target, string name)
        {
            FieldInfo field = target.GetType().GetField(name, InstanceFlags);
            return (T)(field != null ? field.GetValue(target) : target.GetType().GetProperty(name, InstanceFlags).GetValue(target));
        }
        private static void Invoke(object target, string name) => target.GetType().GetMethod(name, InstanceFlags).Invoke(target, null);
        private static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
            _checks++;
            Debug.Log("[UI-315] OK: " + message);
        }
    }
}
