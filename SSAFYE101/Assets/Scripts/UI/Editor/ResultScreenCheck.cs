using System;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GetOut.UI.Editor
{
    /// <summary>
    /// 결과 화면의 오프라인 캡처 검사. 승인본 <c>GetOut_AlphaResult_v1_spec.md</c> 의 시안 8종과
    /// 같은 구성(Host·참가자 × 기본·나가기 확인 × 한영)으로 찍는다.
    ///
    /// <para>
    /// <b>Editor 고정 값을 공급한다.</b> 실제 Network 결과 조회·복귀 요청 연결은 C6 이며
    /// 이 검사로 그것을 대신하지 않는다.
    /// </para>
    /// </summary>
    [InitializeOnLoad]
    public static class ResultScreenCheck
    {
        private const string Key = "GetOut.UIResult.Check.";
        private static int _checks, _captures;

        private static readonly string Output = Path.GetFullPath(
            Environment.GetEnvironmentVariable("GETOUT_UI_RESULT_REVIEW") ??
            Path.Combine(Application.dataPath, "../../docs/ui_ux/S241_result_review"));

        /// <summary>검사 전용 공급자. 요청은 횟수만 센다 — 화면이 스스로 실행하지 않는지 보는 값이다.</summary>
        private sealed class Source : IResultScreenSource
        {
            private readonly StringTable _copy;
            public ResultScreenSnapshot CurrentSnapshot { get; } = new();
            public event Action Changed;
            public int Returns, Opens, Cancels, Leaves;

            public Source(StringTable copy) => _copy = copy;
            public string Format(string key, params object[] args)
            {
                string value = _copy?.GetEntry(key)?.LocalizedValue ?? string.Empty;
                return args == null || args.Length == 0 || string.IsNullOrEmpty(value)
                    ? value : string.Format(value, args);
            }
            public void RequestPartyReturn() => Returns++;
            public void OpenLeaveConfirm() { Opens++; CurrentSnapshot.ConfirmOpen = true; Raise(); }
            public void CancelLeaveConfirm() { Cancels++; CurrentSnapshot.ConfirmOpen = false; Raise(); }
            public void ConfirmLeave() => Leaves++;
            public void Raise() => Changed?.Invoke();
        }

        static ResultScreenCheck()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (!SessionState.GetBool(Key + "Active", false)) return;
                if (state == PlayModeStateChange.EnteredPlayMode) Run();
                if (state != PlayModeStateChange.EnteredEditMode) return;
                string previous = SessionState.GetString(Key + "Previous", "");
                EditorSceneManager.playModeStartScene =
                    string.IsNullOrEmpty(previous) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
                SessionState.SetBool(Key + "Active", false);
                EditorApplication.Exit(SessionState.GetBool(Key + "Passed", false) ? 0 : 1);
            };
        }

        public static void RunBatch()
        {
            if (!Application.isBatchMode || Application.isPlaying)
                throw new InvalidOperationException("전용 배치에서 실행하세요.");
            ResultScreenLocalizationSetup.Prepare();
            BootstrapSceneSetup.ValidateEntryScene();
            Directory.CreateDirectory(Output);
            SessionState.SetString(Key + "Previous", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene =
                AssetDatabase.LoadAssetAtPath<SceneAsset>(BootstrapSceneSetup.BootstrapPath);
            EditorSceneManager.OpenScene(BootstrapSceneSetup.BootstrapPath, OpenSceneMode.Single);
            SessionState.SetBool(Key + "Active", true);
            SessionState.SetBool(Key + "Passed", false);
            double readyAt = EditorApplication.timeSinceStartup + 3;
            void BeginWhenReady()
            {
                if (EditorApplication.isCompiling || EditorApplication.isUpdating ||
                    EditorApplication.timeSinceStartup < readyAt) return;
                EditorApplication.update -= BeginWhenReady;
                EditorApplication.EnterPlaymode();
            }
            EditorApplication.update += BeginWhenReady;
        }

        private static void Check(bool value, string name)
        {
            if (!value) throw new InvalidOperationException(name);
            _checks++;
            Debug.Log("[UI-RESULT CHECK] " + name);
        }

        private static async Task Until(Func<bool> value, string name)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 50;
            while (!value())
            {
                if (Time.realtimeSinceStartupAsDouble > deadline) throw new TimeoutException(name);
                await Task.Yield();
            }
            _checks++;
            Debug.Log("[UI-RESULT CHECK] " + name);
        }

        private static async void Run()
        {
            string error = null;
            Application.LogCallback log = (condition, _, type) =>
            {
                if (error == null && (type == LogType.Error || type == LogType.Exception)) error = condition;
            };
            Application.logMessageReceived += log;

            ResultScreenView view = null;
            try
            {
                await Until(() => SceneManager.GetActiveScene().path == BootstrapSceneSetup.LobbyPath, "Bootstrap → Lobby");
                var load = SceneManager.LoadSceneAsync(BootstrapSceneSetup.GamePath, LoadSceneMode.Single);
                await Until(() => load.isDone && UiLanguage.IsReady, "오프라인 Game Main·언어 준비");

                var camera = Camera.main;
                Check(camera != null, "게임 씬 카메라 확보");
                var ko = Resources.Load<StringTable>(ResultScreenTextKeys.KoTable);
                var en = Resources.Load<StringTable>(ResultScreenTextKeys.EnTable);
                Check(ko != null && en != null, "한영 표 로드");

                var host = new GameObject("ResultScreenOfflineView", typeof(RectTransform));
                view = host.AddComponent<ResultScreenView>();

                var directory = Path.Combine(Output, "captures");
                Directory.CreateDirectory(directory);
                var report = new StringBuilder();
                report.AppendLine("결과 화면 오프라인 PlayMode 캡처. 승인본 GetOut_AlphaResult_v1_spec.md 시안 8종과 같은 구성.");
                report.AppendLine("Editor 고정 값 공급. 실제 Network 결과 조회·복귀 요청 연결(C6)은 검증하지 않는다.");
                report.AppendLine("결과 도착 화면 16장 + 게시 실패 화면(C7) 8장.");
                report.AppendLine($"Camera: {camera.name} pos={camera.transform.position}");
                report.AppendLine();

                foreach (bool korean in new[] { true, false })
                {
                    var source = new Source(korean ? ko : en);
                    view.Bind(source);
                    foreach (bool isHost in new[] { true, false })
                    foreach (bool confirm in new[] { false, true })
                    {
                        Fill(source.CurrentSnapshot, korean, isHost, confirm);
                        source.Raise();
                        await Task.Yield();
                        await Task.Yield();

                        // 승인본 §2·§5 의 판단 경계를 화면 상태로 확인한다.
                        Check(Part(view, "HostBlock").activeInHierarchy == isHost, $"Host 전용 복귀 묶음 host={isHost}");
                        Check(Part(view, "WaitBlock").activeInHierarchy == !isHost,
                            $"비-Host 는 비활성 버튼 대신 기다림 문장 host={isHost}");
                        if (confirm)
                        {
                            Check(!view.LeaveButton.interactable && !view.ReturnButton.interactable,
                                "확인창이 열린 동안 배경 버튼 입력 차단");
                            Check(Part(view, "ConfirmImpact").activeInHierarchy == isHost,
                                $"Host 에게만 세션 종료 영향 안내 host={isHost}");
                        }
                        Check(source.Leaves == 0 && source.Returns == 0, "화면이 행동을 자동 실행하지 않는다");

                        string tag = (korean ? "ko" : "en") + "-" + (isHost ? "host" : "participant") + (confirm ? "-leave" : "");
                        foreach (int width in new[] { 1920, 1440 })
                        {
                            string name = $"{tag}-{width}.png";
                            await Capture(view, camera, width, 1080, Path.Combine(directory, name));
                            report.AppendLine($"{name} | {view.AccessibleText}");
                            _captures++;
                            await Task.Yield();
                        }
                    }
                }

                // --- C7 게시 실패 화면 ---
                report.AppendLine();
                report.AppendLine("게시 실패 진단(C7). 확정 결과와 공존하지 않는다 — Settle 이 ClearFailure 를 부른다.");
                foreach (bool korean in new[] { true, false })
                {
                    var table = korean ? ko : en;
                    var source = new Source(table);
                    view.Bind(source);
                    foreach (bool isHost in new[] { true, false })
                    {
                        FillFailure(source.CurrentSnapshot, table, isHost);
                        source.Raise();
                        await Task.Yield();
                        await Task.Yield();

                        Check(source.CurrentSnapshot.FailureText.Length > 0, "실패 본문이 표에 있다");
                        Check(Part(view, "FailureBand").activeInHierarchy, "실패 배너가 뜬다");
                        // 빈 문자열을 큰 제목 자리에 두지 않는다 — 비어 보이는 것과 없는 것은 다르다.
                        Check(!Part(view, "Outcome").activeInHierarchy, "결과가 없으면 승패 줄을 내린다");
                        Check(!Part(view, "OutcomeEmblem").activeInHierarchy, "결과가 없으면 상징을 내린다");
                        Check(!Part(view, "PersonalCard").activeInHierarchy, "결과가 없으면 개인 카드를 내린다");
                        // 결과가 없다고 나가기까지 막으면 사용자가 경기에 갇힌다.
                        Check(view.LeaveButton.interactable, "실패 화면에서도 나가기는 살아 있다");
                        Check(Part(view, "HostBlock").activeInHierarchy == isHost,
                            $"실패 화면에서도 Host 복귀 경로 유지 host={isHost}");
                        Check(source.Leaves == 0 && source.Returns == 0, "실패 화면이 행동을 자동 실행하지 않는다");

                        string tag = (korean ? "ko" : "en") + "-" + (isHost ? "host" : "participant") + "-failure";
                        foreach (int width in new[] { 1920, 1440 })
                        {
                            string name = $"{tag}-{width}.png";
                            await Capture(view, camera, width, 1080, Path.Combine(directory, name));
                            report.AppendLine($"{name} | {view.AccessibleText}");
                            _captures++;
                            await Task.Yield();
                        }
                    }
                }

                view.Bind(null);
                Check(error == null, "오류·예외 없음: " + error);
                string result = $"[UI-RESULT] PASS {_checks} checks, {_captures} captures. 오프라인 표시 검사; 실제 결과 공급·복귀 연결 미검증.";
                report.AppendLine();
                report.AppendLine(result);
                File.WriteAllText(Path.Combine(directory, "checks.txt"), report.ToString());
                Debug.Log(result);
                SessionState.SetBool(Key + "Passed", true);
            }
            catch (Exception exception) { Debug.LogError("[UI-RESULT] FAIL " + exception); }
            finally { Application.logMessageReceived -= log; EditorApplication.ExitPlaymode(); }
        }

        /// 승인본 §2 「시안용 예시 데이터」 그대로. 실제 경기·계정값이 아니다.
        private static void Fill(ResultScreenSnapshot s, bool korean, bool isHost, bool confirm)
        {
            s.IsShown = true;
            s.HasResult = true;
            s.Outcome = korean ? "집주인 패배" : "Homeowner defeated";
            s.Reason = korean ? "돈보따리가 반출되었습니다." : "The money bag was taken out.";
            s.Nickname = korean ? "야식먹고도망가는도둑" : "MidnightSnackBanditWithALongName";
            s.PersonalOutcome = korean ? "탈출함" : "Escaped";
            s.IsThief = true;      // Host 시안도 도둑 역할이다 — Host 권한과 플레이 역할은 독립이다.
            s.IsHost = isHost;
            s.CanReturnParty = isHost;
            s.CanLeave = true;
            s.ConfirmOpen = confirm;
        }

        /// <summary>
        /// 게시가 끝내 안 올라온 화면(C7). <b>결과 자리가 비고 배너만 선다.</b>
        ///
        /// <para>
        /// 문구를 여기 적지 않고 표에서 읽는다 — 시안 예시와 달리 이 문구는 <b>실제 제품 문구</b>라,
        /// 검사가 표를 거치지 않으면 표가 비어도 캡처는 멀쩡해 보인다.
        /// </para>
        /// </summary>
        private static void FillFailure(ResultScreenSnapshot s, StringTable copy, bool isHost)
        {
            s.IsShown = true;
            s.HasResult = false;
            s.Outcome = s.Reason = s.PersonalOutcome = s.Nickname = string.Empty;
            s.IsThief = true;
            s.IsHost = isHost;
            s.CanReturnParty = isHost;
            s.CanLeave = true;
            s.ConfirmOpen = false;
            s.FailureText = copy?.GetEntry(ResultScreenTextKeys.FailureBody)?.LocalizedValue ?? string.Empty;
            s.FailureDetail = "NeverPublished/0";
        }

        private static async Task Capture(ResultScreenView view, Camera camera, int width, int height, string path)
        {
            var canvas = view.HudCanvas;
            var previousMode = canvas.renderMode;
            var previousCamera = canvas.worldCamera;
            float previousPlane = canvas.planeDistance;
            float previousAspect = camera.aspect;
            Transform[] transforms = null;
            int[] layers = null;

            var overlayObject = new GameObject("ResultOfflineCaptureCamera", typeof(Camera));
            var overlay = overlayObject.GetComponent<Camera>();
            overlay.transform.SetPositionAndRotation(camera.transform.position, camera.transform.rotation);
            overlay.enabled = false;
            overlay.clearFlags = CameraClearFlags.SolidColor;
            overlay.cullingMask = 1 << 31;
            overlay.nearClipPlane = .1f;

            var previousActive = RenderTexture.active;
            var target = RenderTexture.GetTemporary(width, height, 24);

            // 결과 화면은 게임 위에 겹치는 HUD 가 아니라 전용 전체 화면이다. 배경 맵을 합성하면
            // 캡처가 제품과 달라진다 — 화면이 불투명한데 뒤가 비치는 것처럼 보인다.

            Texture2D pixels = null;
            try
            {
                camera.aspect = (float)width / height;
                overlay.targetTexture = target;
                overlay.aspect = camera.aspect;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = overlay;
                canvas.planeDistance = 1;
                typeof(CanvasScaler).GetMethod("Handle", BindingFlags.Instance | BindingFlags.NonPublic)
                    ?.Invoke(canvas.GetComponent<CanvasScaler>(), null);
                Canvas.ForceUpdateCanvases();
                await Task.Yield();
                await Task.Yield();
                Canvas.ForceUpdateCanvases();

                string shot = Path.GetFileName(path);
                foreach (var label in view.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (!label.gameObject.activeInHierarchy || string.IsNullOrEmpty(label.text)) continue;
                    label.ForceMeshUpdate();
                    var box = label.rectTransform.rect;
                    // 닉네임만 말줄임이 허용된다 — 사용자 입력이라 길이를 정할 수 없다(승인본 §5).
                    // 시스템 상태·버튼 라벨은 축소나 말줄임으로 숨기지 않는다.
                    if (label.name != "Nickname")
                        Check(label.preferredWidth <= box.width + .5f,
                            $"문구 가로 초과 없음 {shot}/{label.name} ({label.preferredWidth:F0} > {box.width:F0}) \"{label.text}\"");
                    Check(label.preferredHeight <= box.height + .5f,
                        $"문구 세로 초과 없음 {shot}/{label.name} ({label.preferredHeight:F1} > {box.height:F0}) \"{label.text}\"");
                }

                Canvas.ForceUpdateCanvases();
                await Task.Yield();
                transforms = view.GetComponentsInChildren<Transform>(true);
                layers = new int[transforms.Length];
                for (int i = 0; i < transforms.Length; i++)
                {
                    layers[i] = transforms[i].gameObject.layer;
                    transforms[i].gameObject.layer = 31;
                }
                Canvas.ForceUpdateCanvases();
                await Task.Yield();

                overlay.Render();
                RenderTexture.active = target;
                pixels = new Texture2D(width, height, TextureFormat.RGBA32, false);
                pixels.ReadPixels(new UnityEngine.Rect(0, 0, width, height), 0, 0);
                pixels.Apply();
                File.WriteAllBytes(path, pixels.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previousActive;
                overlay.targetTexture = null;
                UnityEngine.Object.DestroyImmediate(overlayObject);
                if (pixels != null) UnityEngine.Object.DestroyImmediate(pixels);
                camera.aspect = previousAspect;
                canvas.renderMode = previousMode;
                canvas.worldCamera = previousCamera;
                canvas.planeDistance = previousPlane;
                if (transforms != null && layers != null)
                    for (int i = 0; i < transforms.Length; i++)
                        if (transforms[i] != null) transforms[i].gameObject.layer = layers[i];
                RenderTexture.ReleaseTemporary(target);
            }
        }

        private static GameObject Part(ResultScreenView view, string name)
        {
            foreach (var child in view.GetComponentsInChildren<Transform>(true))
                if (child.name == name) return child.gameObject;
            throw new InvalidOperationException("화면 요소를 찾지 못했다: " + name);
        }
    }
}
