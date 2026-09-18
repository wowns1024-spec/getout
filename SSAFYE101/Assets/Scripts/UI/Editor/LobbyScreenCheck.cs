using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using GetOut.Network;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GetOut.UI.Editor
{
    /// <summary>
    /// 시작 화면·참가 화면·로비 이탈의 <b>승인 시안 대조용 캡처</b>(E4).
    ///
    /// <para>
    /// <b><see cref="LobbyUiReviewCheck"/> 와 일부러 나눴다.</b> 저쪽은 S297 의 제품 회귀 관문이다 —
    /// 아이콘 연결·타이포그래피·휠 기하가 깨지면 실패해야 한다. 여기 캡처 상태가 하나 늘거나
    /// 줄었다고 그 관문이 빨개지면 <b>「S297 이 깨졌다」로 읽힌다.</b> 관심사가 다르면 관문도 다르다.
    /// </para>
    ///
    /// <para>
    /// <b>저쪽이 지나치는 자리를 덮는다.</b> S297 은 0단계에서 바로 「방 만들기」를 눌러
    /// 시작 화면과 참가 화면을 지나가므로, 그 두 화면과 <b>실패 경로 전부가 한 장도 남지 않는다.</b>
    /// </para>
    ///
    /// <para>
    /// <b>「종료」 확인 버튼은 절대 누르지 않는다.</b> <c>Application.Quit()</c> 이라 배치 실행 중이면
    /// 에디터가 그 자리에서 죽고 남은 상태는 캡처되지 않는다. 모달은 열어서 찍기만 한다.
    /// </para>
    /// </summary>
    [InitializeOnLoad]
    public static class LobbyScreenCheck
    {
        private const string Key = "GetOut.S297.Screens.";

        // 화면 뿌리의 이름. LobbyUiViewFactory 가 짓는 이름이 그대로 계약이다.
        private const string MainScreen = "Screen_MainMenu";
        private const string JoinScreen = "Screen_JoinRoom";
        private const string ExitModal = "Modal_ExitConfirm";
        private const string ToastRoot = "Toast";

        private static int _frames;
        private static int _checks;
        private static int _captures;
        private static readonly string Output =
            Path.GetFullPath(Path.Combine(Application.dataPath, "../../docs/ui_ux/S297_screens"));

        /// <summary>참가 실패 6종의 본문을 모아 둔다. <b>둘이 같은 문구면 무엇이 잘못됐는지 알 수 없다.</b></summary>
        private static readonly Dictionary<string, string> JoinBodies = new Dictionary<string, string>();

        static LobbyScreenCheck()
        {
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredEditMode || !SessionState.GetBool(Key + "Stop", false)) return;
                SessionState.SetBool(Key + "Active", false);
                SessionState.SetBool(Key + "Stop", false);
                string previous = SessionState.GetString(Key + "PreviousStart", "");
                EditorSceneManager.playModeStartScene =
                    string.IsNullOrEmpty(previous) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
                if (Application.isBatchMode) EditorApplication.Exit(SessionState.GetBool(Key + "Passed", false) ? 0 : 1);
            };
        }

        /// <summary>
        /// 배치 진입점.
        ///
        /// <para>
        /// 🔴 <b><c>-nographics</c> 를 주면 안 된다.</b> 그러면 Unity 가 <c>Renderer: Null Device</c> 로 올라와
        /// <b>아무것도 래스터화하지 않고, 36장이 전부 같은 빈 회색으로 저장된다.</b> 검사는 개체 그래프만 보므로
        /// <b>그래도 PASS 가 찍힌다</b> — 빈 캡처를 통과시킨 채로.
        /// </para>
        ///
        /// <para>
        /// <c>Unity.exe -batchmode -projectPath &lt;프로젝트&gt; -executeMethod GetOut.UI.Editor.LobbyScreenCheck.RunBatch</c>
        /// </para>
        /// </summary>
        public static void RunBatch()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("전용 배치 진입점입니다.");
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                throw new InvalidOperationException(
                    "그래픽 장치가 없습니다(-nographics). 이대로 두면 빈 화면 36장이 PASS 로 저장됩니다.");
            Directory.CreateDirectory(Output);
            SessionState.SetString(Key + "PreviousStart", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene =
                AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/UI/Lobby.unity");
            EditorSceneManager.OpenScene("Assets/Scenes/UI/Lobby.unity", OpenSceneMode.Single);
            SessionState.SetBool(Key + "Active", true);
            SessionState.SetBool(Key + "Pending", true);
            SessionState.SetBool(Key + "Stop", false);
            SessionState.SetInt(Key + "Step", 0);
            SessionState.SetString(Key + "Deadline", DateTime.UtcNow.AddMinutes(8).Ticks.ToString());
        }

        // ---------------------------------------------------------------- 상태표

        private readonly struct State
        {
            public readonly string Name;
            public readonly Action<LobbyUiController> Apply;
            public State(string name, Action<LobbyUiController> apply) { Name = name; Apply = apply; }
        }

        /// <summary>
        /// 승인 시안이 명시한 검토 Payload 그대로 만든다.
        ///
        /// <para>
        /// <b>여기를 임의로 정하면 캡처가 승인 시나리오가 아니게 된다.</b> <c>CanRetry</c> 하나로
        /// 「참가」 버튼의 활성 여부가 갈리고 문구까지 달라지므로, 각 spec 의 「검증 문맥」 줄을 따른다 —
        /// 여섯 중 <c>MatchInProgress</c> 만 <c>CanRetry=false</c> 다.
        /// </para>
        /// </summary>
        private static JoinRoomResult Failed(JoinRoomFailure failure) =>
            new JoinRoomResult(failure, true, failure != JoinRoomFailure.MatchInProgress);

        private static readonly State[] States =
        {
            new State("mainmenu", ui => GoTo(ui, "MainMenu")),

            // 네트워크가 아직 없을 때. 두 버튼이 같이 죽는 자리라 시안과 대조할 값이 있다.
            new State("mainmenu-unavailable", ui =>
            {
                GoTo(ui, "MainMenu");
                ui.PresentSessionAvailability(false, false);
            }),

            new State("mainmenu-exitconfirm", ui =>
            {
                GoTo(ui, "MainMenu");
                Button(ui, "Button_Exit").onClick.Invoke();   // 확인이 아니라 여는 버튼이다.
            }),

            new State("createroom-loading", ui =>
            {
                GoTo(ui, "MainMenu");
                ui.PresentCreateRoomState(AsyncOperationState.Loading, CreateRoomFailure.None);
            }),
            new State("createroom-error-network", ui =>
            {
                GoTo(ui, "MainMenu");
                ui.PresentCreateRoomState(AsyncOperationState.Error, CreateRoomFailure.NetworkError);
            }),
            new State("createroom-error-capacity", ui =>
            {
                GoTo(ui, "MainMenu");
                ui.PresentCreateRoomState(AsyncOperationState.Error, CreateRoomFailure.ServiceCapacityReached);
            }),

            new State("join-default", ui => GoTo(ui, "JoinRoom")),
            new State("join-code-entered", ui => { GoTo(ui, "JoinRoom"); Code(ui, "ABCD12"); }),
            new State("join-loading", ui =>
            {
                GoTo(ui, "JoinRoom");
                Code(ui, "ABCD12");
                ui.PresentJoinRoomState(AsyncOperationState.Loading);
            }),

            new State("join-invalid-code", ui => JoinFailure(ui, JoinRoomFailure.InvalidCode)),
            new State("join-not-found", ui => JoinFailure(ui, JoinRoomFailure.NotFound)),
            new State("join-room-full", ui => JoinFailure(ui, JoinRoomFailure.RoomFull)),
            new State("join-match-in-progress", ui => JoinFailure(ui, JoinRoomFailure.MatchInProgress)),
            new State("join-network-error", ui => JoinFailure(ui, JoinRoomFailure.NetworkError)),
            new State("join-capacity", ui => JoinFailure(ui, JoinRoomFailure.ServiceCapacityReached)),

            // 넘침 표본. 정상 코드는 6자라 어느 칸도 시험하지 못한다.
            new State("join-long-code", ui =>
            {
                GoTo(ui, "JoinRoom");
                Code(ui, new string('W', 64));
            }),

            new State("exit-host-left", ui => ui.PresentLobbyExited(LobbyExitReason.HostLeft)),
            new State("exit-network-error", ui => ui.PresentLobbyExited(LobbyExitReason.NetworkError)),
        };

        private static void JoinFailure(LobbyUiController ui, JoinRoomFailure failure)
        {
            GoTo(ui, "JoinRoom");
            Code(ui, "ABCD12");
            ui.PresentJoinRoomState(AsyncOperationState.Loading);
            ui.PresentJoinRoomCompleted(Failed(failure));
        }

        // ---------------------------------------------------------------- 진행

        private static void Tick()
        {
            if (!SessionState.GetBool(Key + "Active", false) || SessionState.GetBool(Key + "Stop", false)) return;
            try
            {
                if (DateTime.UtcNow.Ticks > long.Parse(SessionState.GetString(Key + "Deadline", "0")))
                    throw new TimeoutException("화면 캡처 시간 초과");
                if (SessionState.GetBool(Key + "Pending", false))
                {
                    if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
                    SessionState.SetBool(Key + "Pending", false);
                    EditorApplication.EnterPlaymode();
                    return;
                }
                if (!EditorApplication.isPlaying || ++_frames < 45 || ShaderUtil.anythingCompiling) return;

                var ui = UnityEngine.Object.FindFirstObjectByType<LobbyUiController>();
                if (ui == null || !ui.LocalPreviewEnabled)
                    throw new InvalidOperationException("로비 단독 미리보기에서만 검사합니다.");

                int step = SessionState.GetInt(Key + "Step", 0);
                if (step >= States.Length * 2)
                {
                    VerifyDistinctFailureMessages();
                    Debug.Log($"[S297-SCREENS] PASS {_checks} checks, {_captures} captures");
                    Stop(true);
                    return;
                }

                bool korean = step < States.Length;
                State state = States[step % States.Length];
                string language = korean ? "ko" : "en";

                Reset(ui, korean);
                state.Apply(ui);

                Capture(ui, state.Name + "-" + language);
                Verify(ui, state.Name, language);

                SessionState.SetInt(Key + "Step", step + 1);
                _frames = 0;
            }
            catch (Exception exception) { Debug.LogError("[S297-SCREENS] FAIL: " + exception); Stop(false); }
        }

        /// <summary>
        /// 상태를 서로 물들지 않게 되돌린다.
        ///
        /// <para>
        /// <c>createRoomState</c>·<c>joinRoomState</c>·<c>hasJoinRoomResult</c> 는 컨트롤러에 남는다.
        /// 셋을 한 번에 내리는 <b>공개</b> 자리가 <see cref="LobbyUiController.PresentLobbyEntered"/> 뿐이라
        /// 이것을 되돌리기로 쓴다 — 사적 필드를 반사로 직접 건드리면 <b>초기화 순서가 제품과 달라진다.</b>
        /// </para>
        /// </summary>
        private static void Reset(LobbyUiController ui, bool korean)
        {
            Invoke(ui, "SetLanguage", korean);
            ui.PresentLobbyEntered();
            ui.PresentSessionAvailability(true, true);
            Code(ui, string.Empty);
            EventSystem.current?.SetSelectedGameObject(null);
        }

        // ---------------------------------------------------------------- 검사

        private static void Verify(LobbyUiController ui, string name, string language)
        {
            string where = name + "-" + language;

            // 1. 글자가 잘려 사라지거나 칸 밖으로 넘치지 않는다.
            foreach (var text in ui.GetComponentsInChildren<TMP_Text>(false))
            {
                if (string.IsNullOrEmpty(text.text)) continue;
                _checks++;
                if (text.isTextOverflowing)
                    throw new InvalidOperationException($"{where}: 글자가 잘려 사라졌다 — {Where(text)} 「{text.text}」");
                if (text.overflowMode == TextOverflowModes.Overflow &&
                    text.preferredHeight > text.rectTransform.rect.height + 1f)
                    throw new InvalidOperationException($"{where}: 글자가 칸 밖으로 넘쳤다 — {Where(text)} 「{text.text}」");
            }

            // 2. 참가 화면은 언제나 무슨 일인지 말한다. 빈 안내는 멈춘 화면으로 보인다.
            if (Node(ui, JoinScreen).activeInHierarchy)
            {
                _checks += 2;
                if (string.IsNullOrWhiteSpace(Label(ui, "StatusTitle").text))
                    throw new InvalidOperationException(where + ": 참가 안내 제목이 비었다");
                if (string.IsNullOrWhiteSpace(Label(ui, "StatusBody").text))
                    throw new InvalidOperationException(where + ": 참가 안내 본문이 비었다");
                if (name.StartsWith("join-") && name != "join-default" &&
                    name != "join-code-entered" && name != "join-long-code" && name != "join-loading")
                    JoinBodies[where] = Label(ui, "StatusBody").text;
            }

            // 3. 토스트가 떴으면 문구가 있다.
            if (Node(ui, ToastRoot).activeInHierarchy)
            {
                _checks++;
                if (string.IsNullOrWhiteSpace(Label(ui, "ToastLabel").text))
                    throw new InvalidOperationException(where + ": 토스트가 떴는데 문구가 없다");
            }

            // 4. 종료 확인은 뒤 화면의 키보드 탐색을 막는다. 안 막으면 모달 뒤로 초점이 샌다.
            if (name == "mainmenu-exitconfirm")
            {
                _checks += 2;
                if (!Node(ui, ExitModal).activeInHierarchy)
                    throw new InvalidOperationException(where + ": 종료 확인이 열리지 않았다");
                var group = Node(ui, MainScreen).GetComponent<CanvasGroup>();
                if (group == null || group.interactable)
                    throw new InvalidOperationException(where + ": 종료 확인 뒤 화면이 아직 조작된다");
            }
        }

        /// <summary>
        /// 참가 실패 6종이 서로 다른 말을 한다.
        ///
        /// <para>
        /// <b>여기가 이 하네스의 값어치다.</b> 여섯 사유가 같은 문구로 뭉치면 사용자는 방 코드를
        /// 고쳐야 하는지, 자리를 기다려야 하는지, 잠시 뒤 다시 와야 하는지 <b>구분할 수 없다.</b>
        /// </para>
        /// </summary>
        private static void VerifyDistinctFailureMessages()
        {
            foreach (string language in new[] { "ko", "en" })
            {
                var bodies = JoinBodies.Where(pair => pair.Key.EndsWith("-" + language)).ToArray();
                _checks++;
                if (bodies.Length != 6)
                    throw new InvalidOperationException($"{language}: 참가 실패 표본이 6종이 아니다 — {bodies.Length}종");

                var duplicates = bodies.GroupBy(pair => pair.Value).Where(group => group.Count() > 1).ToArray();
                _checks++;
                if (duplicates.Length > 0)
                    throw new InvalidOperationException($"{language}: 참가 실패 사유가 같은 문구로 뭉쳤다 — " +
                        string.Join(" / ", duplicates.Select(g => string.Join("·", g.Select(p => p.Key)) + " 「" + g.Key + "」")));
            }

            // 한국어와 영어가 같으면 번역이 빠진 것이다.
            foreach (var korean in JoinBodies.Where(pair => pair.Key.EndsWith("-ko")).ToArray())
            {
                string englishKey = korean.Key.Substring(0, korean.Key.Length - 3) + "-en";
                if (!JoinBodies.TryGetValue(englishKey, out string english)) continue;
                _checks++;
                if (korean.Value == english)
                    throw new InvalidOperationException($"{englishKey}: 영어 문구가 한국어와 같다 — 번역 누락 「{english}」");
            }
        }

        // ---------------------------------------------------------------- 도구

        private static Button Button(LobbyUiController ui, string name) =>
            ui.GetComponentsInChildren<Button>(true).Single(b => b.name == name);

        private static void Code(LobbyUiController ui, string code) =>
            ui.GetComponentsInChildren<TMP_InputField>(true).Single(f => f.name == "Input_RoomCode")
              .SetTextWithoutNotify(code);

        /// <summary>
        /// 이름으로 찾는다. <b><c>LobbyUiView</c> 가 <c>internal</c> 이라 Editor 어셈블리에서 부를 수 없고,</b>
        /// QA 도구 하나 때문에 제품 어셈블리의 내부를 열지 않는다 — <see cref="LobbyUiReviewCheck"/> 도 같은 방식이다.
        /// 이름이 바뀌면 <c>Single</c> 이 그 자리에서 던지므로 조용히 빗나가지 않는다.
        /// </summary>
        private static GameObject Node(LobbyUiController ui, string name) =>
            ui.GetComponentsInChildren<Transform>(true).Single(t => t.name == name).gameObject;

        private static TMP_Text Label(LobbyUiController ui, string name) =>
            ui.GetComponentsInChildren<TMP_Text>(true).Single(t => t.name == name);

        /// <summary>사적 <c>ShowScreen(ScreenId)</c> 을 이름으로 부른다. 화면 전환의 정본이 그것뿐이다.</summary>
        private static void GoTo(LobbyUiController ui, string screen)
        {
            Type id = typeof(LobbyUiController).GetNestedType("ScreenId", BindingFlags.NonPublic);
            typeof(LobbyUiController).GetMethod("ShowScreen", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(ui, new[] { Enum.Parse(id, screen) });
        }

        private static void Invoke(LobbyUiController ui, string name, params object[] args) =>
            typeof(LobbyUiController).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(ui, args);

        private static string Where(TMP_Text text)
        {
            string path = text.name;
            for (Transform t = text.transform.parent; t != null; t = t.parent) path = t.name + "/" + path;
            return path;
        }

        private static void Capture(LobbyUiController ui, string name, int width = 1920, int height = 1080)
        {
            Camera camera = Camera.allCameras.Single();
            Canvas canvas = ui.GetComponentsInChildren<Canvas>(true).Single();
            RenderMode mode = canvas.renderMode;
            Camera oldCamera = canvas.worldCamera;
            float oldDistance = canvas.planeDistance;
            RenderTexture oldTarget = camera.targetTexture;
            RenderTexture oldActive = RenderTexture.active;
            RenderTexture target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            Texture2D pixels = new Texture2D(width, height, TextureFormat.RGBA32, false);
            try
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = camera.nearClipPlane + 1;
                camera.targetTexture = target;
                Canvas.ForceUpdateCanvases();
                Invoke(ui, "LateUpdate");
                foreach (var feedback in ui.GetComponentsInChildren<LobbyUiButtonFeedback>())
                    typeof(LobbyUiButtonFeedback).GetMethod("LateUpdate", BindingFlags.NonPublic | BindingFlags.Instance)
                        .Invoke(feedback, null);
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                pixels.Apply();
                File.WriteAllBytes(Path.Combine(Output, name + ".png"), pixels.EncodeToPNG());
                _captures++;
                Debug.Log($"[S297-SCREENS] CAPTURE {name} {width}x{height}");
            }
            finally
            {
                camera.targetTexture = oldTarget;
                canvas.renderMode = mode;
                canvas.worldCamera = oldCamera;
                canvas.planeDistance = oldDistance;
                RenderTexture.active = oldActive;
                UnityEngine.Object.DestroyImmediate(pixels);
                RenderTexture.ReleaseTemporary(target);
            }
        }

        private static void Stop(bool passed)
        {
            SessionState.SetBool(Key + "Passed", passed);
            SessionState.SetBool(Key + "Stop", true);
            EditorApplication.ExitPlaymode();
        }
    }
}
