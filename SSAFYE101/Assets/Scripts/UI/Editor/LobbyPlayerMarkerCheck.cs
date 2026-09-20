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
using UnityEngine.UI;

namespace GetOut.UI.Editor
{
    /// <summary>로비 마커의 위치·상태 주입 검사. 실제 원격 참가자 검증과 구분한다.</summary>
    [InitializeOnLoad]
    public static class LobbyPlayerMarkerCheck
    {
        private const string Key = "GetOut.S342.";
        private static int _frames;
        private static int _checks;
        private static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        static LobbyPlayerMarkerCheck()
        {
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredEditMode || !SessionState.GetBool(Key + "Stop", false)) return;
                string previous = SessionState.GetString(Key + "Previous", "");
                EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
                SessionState.SetBool(Key + "Active", false);
                SessionState.SetBool(Key + "Stop", false);
                EditorApplication.Exit(SessionState.GetBool(Key + "Passed", false) ? 0 : 1);
            };
        }

        public static void RunBatch()
        {
            SessionState.SetString(Key + "Previous", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/UI/Lobby.unity");
            EditorSceneManager.OpenScene("Assets/Scenes/UI/Lobby.unity", OpenSceneMode.Single);
            SessionState.SetBool(Key + "Active", true);
            SessionState.SetBool(Key + "Pending", true);
            SessionState.SetBool(Key + "Stop", false);
            SessionState.SetString(Key + "Deadline", DateTime.UtcNow.AddMinutes(4).Ticks.ToString());
        }

        private static void Tick()
        {
            if (!SessionState.GetBool(Key + "Active", false) || SessionState.GetBool(Key + "Stop", false)) return;
            try
            {
                if (DateTime.UtcNow.Ticks > long.Parse(SessionState.GetString(Key + "Deadline", "0"))) throw new TimeoutException("S342 검사 시간 초과");
                if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
                if (SessionState.GetBool(Key + "Pending", false))
                {
                    SessionState.SetBool(Key + "Pending", false);
                    EditorApplication.EnterPlaymode();
                    return;
                }
                if (!EditorApplication.isPlaying || ++_frames < 45) return;
                CheckTracking();
                Debug.Log($"[S342] PASS: {_checks} assertions. 위치 주입 PlayMode 검사이며 실제 Host+Client 이동 검증은 별도.");
                Stop(true);
            }
            catch (Exception exception) { Debug.LogError("[S342] FAIL: " + exception); Stop(false); }
        }

        private static void CheckTracking()
        {
            var ui = UnityEngine.Object.FindFirstObjectByType<LobbyUiController>();
            Check(ui != null && ui.LocalPreviewEnabled, "로비 단독 미리보기 진입");
            ui.GetComponentsInChildren<Button>(true).Single(x => x.name == "Button_CreateRoom").onClick.Invoke();
            var canvas = ui.GetComponentInChildren<Canvas>();
            foreach (Transform child in ui.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = 30;
            var cameraObject = new GameObject("S342 검사용 카메라");
            var camera = cameraObject.AddComponent<Camera>();
            camera.transform.position = new Vector3(0, 2, -8);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.13f, 0.17f, 0.22f);
            camera.cullingMask = 1 << 30;
            camera.nearClipPlane = 0.1f;
            var source = new FixtureSource { ViewCamera = camera };
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "S342 위치 주입 캡슐";
            body.layer = 30;
            body.transform.position = new Vector3(-1.5f, 1, 1);
            source.Bodies[7] = body.transform;
            ui.SetLocalPreviewEnabled(false);
            typeof(LobbyUiController).GetField("_playerMarkerSource", Private).SetValue(ui, source);
            ui.PresentPlayers(new[] { Player(1, true), Player(7), Player(9) });
            var markers = ui.GetComponentsInChildren<RectTransform>(true).Where(x => x.name.StartsWith("Marker_Player", StringComparison.Ordinal)).OrderBy(x => x.name).ToArray();
            Step(ui);
            Check(!markers[0].gameObject.activeSelf, "1인칭 본인 마커 숨김");
            Check(markers[1].gameObject.activeSelf && !markers[2].gameObject.activeSelf, "실제 위치가 있는 대상만 표시");
            Check(markers[1].GetComponentsInChildren<TMP_Text>().Single(x => x.name == "Name").text == "검증 참가자7", "ID와 닉네임 일치");
            foreach ((int width, int height) in new[] { (1920, 1080), (1440, 1080), (1728, 1080) })
            {
                Capture(ui, camera, canvas, markers[1], body.transform, $"before-{width}x{height}", width, height);
                body.transform.position += new Vector3(2, 1, 1);
                Capture(ui, camera, canvas, markers[1], body.transform, $"moved-jumped-{width}x{height}", width, height);
                body.transform.position = new Vector3(-1.5f, 1, 1);
            }
            Step(ui);
            Vector2 before = markers[1].anchoredPosition;
            body.transform.position += Vector3.right * 2;
            Step(ui);
            Check(markers[1].anchoredPosition.x > before.x + 10, "이동 후 마커 x 갱신");
            before = markers[1].anchoredPosition;
            body.transform.position += Vector3.up;
            Step(ui);
            Check(markers[1].anchoredPosition.y > before.y + 10, "점프 후 마커 y 갱신");
            before = markers[1].anchoredPosition;
            camera.transform.rotation = Quaternion.Euler(0, 10, 0);
            Step(ui);
            Check(markers[1].gameObject.activeSelf && Vector2.Distance(before, markers[1].anchoredPosition) > 10, "카메라 회전 후 투영 갱신");
            camera.transform.rotation = Quaternion.identity;
            foreach (Vector3 hidden in new[] { new Vector3(0, 1, -20), new Vector3(100, 1, 0), new Vector3(0, 100, 0), new Vector3(0, 1, 2000) })
            {
                body.transform.position = hidden;
                Step(ui);
                Check(!markers[1].gameObject.activeSelf, "카메라 뒤·화면 밖·원거리 숨김 " + hidden);
            }
            body.transform.position = new Vector3(-1.5f, 1, 1);
            ui.PresentPlayers(new[] { Player(7, ready: true), Player(1, true) });
            Step(ui);
            Check(markers[0].gameObject.activeSelf && !markers[1].gameObject.activeSelf && !markers[2].gameObject.activeSelf, "명부 축소·순서 변경 시 ID로 재연결");
            Check(markers[0].GetComponentsInChildren<RawImage>().Single(x => x.name == "ReadyIcon").texture.name == "ready-on", "준비 데이터 유지");
            source.Bodies.Remove(7);
            Step(ui);
            Check(!markers[0].gameObject.activeSelf, "퇴장·디스폰 직후 숨김");
            source.Bodies[7] = body.transform;
            Step(ui);
            Check(markers[0].gameObject.activeSelf, "늦은 스폰·복귀 재연결");
            camera.enabled = false;
            Step(ui);
            Check(!markers[0].gameObject.activeSelf, "카메라 중단 시 숨김");
            camera.enabled = true;
            ui.PresentPlayers(Array.Empty<LobbyPlayerInfo>());
            Step(ui);
            Check(markers.All(x => !x.gameObject.activeSelf), "빈 명부의 잔류 마커 없음");
            ui.SetLocalPreviewEnabled(true);
            Check(markers.All(x => x.gameObject.activeSelf), "디자인 미리보기 표본 복구");
            Check(markers[0].pivot == new Vector2(0.5f, 0.5f) && markers[0].anchoredPosition == new Vector2(-500, 150), "미리보기 고정 좌표 복구");
            UnityEngine.Object.Destroy(body);
            UnityEngine.Object.Destroy(cameraObject);
        }

        private static void Capture(LobbyUiController ui, Camera camera, Canvas canvas, RectTransform marker,
            Transform body, string name, int width, int height)
        {
            var target = RenderTexture.GetTemporary(width, height, 24);
            var previousTarget = camera.targetTexture;
            var previousActive = RenderTexture.active;
            var mode = canvas.renderMode;
            var previousCamera = canvas.worldCamera;
            float distance = canvas.planeDistance;
            var pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 0.5f;
                Canvas.ForceUpdateCanvases();
                Step(ui);
                Canvas.ForceUpdateCanvases();
                Vector2 expected = camera.WorldToScreenPoint(body.position + Vector3.up * 1.2f);
                Vector2 actual = RectTransformUtility.WorldToScreenPoint(camera, marker.position);
                Check(marker.gameObject.activeSelf && Vector2.Distance(actual, expected) < 1f, "머리 상단과 마커 하단 일치 " + name);
                camera.Render();
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                pixels.Apply();
                string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../../docs/ui_ux/S342_review"));
                Directory.CreateDirectory(folder);
                File.WriteAllBytes(Path.Combine(folder, name + ".png"), pixels.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = previousTarget;
                canvas.renderMode = mode;
                canvas.worldCamera = previousCamera;
                canvas.planeDistance = distance;
                RenderTexture.active = previousActive;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.Destroy(pixels);
            }
        }

        private static LobbyPlayerInfo Player(int id, bool self = false, bool ready = false) =>
            new LobbyPlayerInfo(new PlayerId(id), "검증 참가자" + id, self, self,
                RolePreference.Thief, ready ? ReadyState.Ready : ReadyState.Waiting, FinalRole.Unassigned, false, id);

        private static void Step(LobbyUiController ui) => typeof(LobbyUiController).GetMethod("LateUpdate", Private).Invoke(ui, null);
        private static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException(message);
            _checks++;
        }
        private static void Stop(bool passed)
        {
            SessionState.SetBool(Key + "Passed", passed);
            SessionState.SetBool(Key + "Stop", true);
            EditorApplication.ExitPlaymode();
        }
        private sealed class FixtureSource : ILobbyPlayerMarkerSource
        {
            public Camera ViewCamera { get; set; }
            public readonly Dictionary<int, Transform> Bodies = new();
            public bool TryGetHeadPosition(PlayerId player, out Vector3 position)
            {
                if (Bodies.TryGetValue(player.Value, out Transform body) && body != null)
                { position = body.position + Vector3.up * 1.2f; return true; }
                position = default;
                return false;
            }
            public void Clear() { }
        }
    }
}
