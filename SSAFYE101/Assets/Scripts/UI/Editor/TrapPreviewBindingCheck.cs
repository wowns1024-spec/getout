using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using GetOut.Core;
using GetOut.Interaction;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GetOut.UI.Editor
{
    [InitializeOnLoad]
    public static class TrapPreviewBindingCheck
    {
        private const string Key = "GetOut.UI362.Preview.";
        private static readonly StringBuilder Report = new();
        private static int _checks, _captures;
        static TrapPreviewBindingCheck()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (!SessionState.GetBool(Key, false)) return;
                if (state == PlayModeStateChange.EnteredPlayMode) Run();
                if (state != PlayModeStateChange.EnteredEditMode) return;
                EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(SessionState.GetString(Key + "Previous", ""));
                SessionState.SetBool(Key, false); EditorApplication.Exit(SessionState.GetBool(Key + "Pass", false) ? 0 : 1);
            };
        }
        public static void PrepareAndWarm()
        {
            TrapLoadoutBindingCheck.Prepare();
            const string path = "Assets/UI/Resources/UI/TrapPreviewVisualCatalog.asset";
            var catalog = AssetDatabase.LoadAssetAtPath<TrapPreviewVisualCatalog>(path);
            if (catalog == null) { catalog = ScriptableObject.CreateInstance<TrapPreviewVisualCatalog>(); AssetDatabase.CreateAsset(catalog, path); }
            var entries = new System.Collections.Generic.List<TrapPreviewVisualCatalog.Entry>();
            foreach (var kind in new[] { TrapKind.Lego, TrapKind.Banana, TrapKind.Slime, TrapKind.Punch, TrapKind.Collapse, TrapKind.Flour, TrapKind.Bounce })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Interaction/PlacedTrap_" + kind + ".prefab");
                // 비활성 Debris와 파티클은 설치 전 외형이 아니다. 스크립트를 실행하지 않고 시각 메시만 읽는다.
                TrapPreviewVisualCatalog.Part MakePart(Mesh mesh, Transform source)
                {
                    var matrix = prefab.transform.worldToLocalMatrix * source.localToWorldMatrix;
                    var part = new TrapPreviewVisualCatalog.Part { Mesh = mesh, Position = matrix.GetColumn(3), Rotation = matrix.rotation, Scale = matrix.lossyScale };
                    var restored = Matrix4x4.TRS(part.Position, part.Rotation, part.Scale);
                    for (int i = 0; i < 16; i++) if (Mathf.Abs(matrix[i] - restored[i]) > .0001f) throw new InvalidOperationException("미리보기 외형에 지원되지 않는 shear: " + kind);
                    return part;
                }
                // 스킨 메시(바운스 패드 — 뼈 하나짜리 SkinnedMeshRenderer)도 설치 전 외형이다. MeshFilter 만 보면 항목이 통째로
                // 빠져 고스트가 안 뜬다(2026-09-22 실측: 카탈로그에 Bounce 가 없었다). 뼈 하나라 렌더러 변환으로 옮긴 정적
                // 메시가 실제 렌더 경계와 같다(0.6×0.21×0.6).
                var parts = prefab.GetComponentsInChildren<MeshFilter>(true).Where(f => IsPlacementVisual(f, prefab.transform))
                    .Select(f => MakePart(f.sharedMesh, f.transform))
                    .Concat(prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                        .Where(s => s.sharedMesh != null && IsPlacementVisual(s, prefab.transform))
                        .Select(s => MakePart(s.sharedMesh, s.transform)))
                    .ToArray();
                if (parts.Length == 0) throw new InvalidOperationException("실물 메시 없음: " + kind);
                entries.Add(new TrapPreviewVisualCatalog.Entry { Kind = kind, Parts = parts,
                    ShowsDetectionSphere = kind is TrapKind.Lego or TrapKind.Banana or TrapKind.Slime or TrapKind.Collapse or TrapKind.Bounce });
            }
            catalog.SetEntries(entries.ToArray()); EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
            HudLocalizationCheck.WarmEditor();
        }
        internal static bool IsPlacementVisual(MeshFilter filter, Transform root)
        {
            var renderer = filter.GetComponent<MeshRenderer>();
            if (renderer == null || filter.sharedMesh == null) return false;
            return IsPlacementVisual(renderer, root);
        }
        internal static bool IsPlacementVisual(Renderer renderer, Transform root)
        {
            if (renderer == null || !renderer.enabled) return false;
            for (var current = renderer.transform; current != root; current = current.parent)
                if (!current.gameObject.activeSelf) return false;
            return true;
        }
        public static void RunBatch()
        {
            BootstrapSceneSetup.ValidateEntryScene();
            SessionState.SetString(Key + "Previous", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(BootstrapSceneSetup.BootstrapPath);
            EditorSceneManager.OpenScene(BootstrapSceneSetup.BootstrapPath, OpenSceneMode.Single);
            SessionState.SetBool(Key, true); SessionState.SetBool(Key + "Pass", false); EditorApplication.EnterPlaymode();
        }
        private static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
            _checks++; Report.AppendLine("PASS | " + message);
        }
        private static async Task Until(Func<bool> condition)
        {
            double deadline = EditorApplication.timeSinceStartup + 60;
            while (!condition()) { if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException(); await Task.Yield(); }
        }
        private static async Task Frames() { for (int i = 0; i < 6; i++) await Task.Yield(); }
        private static Transform Part(Component root, string name) => root.GetComponentsInChildren<Transform>(true).Single(t => t.name == name);
        private static void Capture(Camera camera, string path, int width, int height = 1080, HomeownerTrapPreviewView view = null)
        {
            var previous = camera.targetTexture; var active = RenderTexture.active; float aspect = camera.aspect;
            var target = RenderTexture.GetTemporary(width, height, 24);
            Texture2D pixels = null;
            try
            {
                camera.targetTexture = target; camera.aspect = (float)width / height;
                // 출력 화면비가 바뀐 뒤 제품 배치를 갱신한다. 기존 검사 화면을 늘려 저장하지 않는다.
                if (view != null)
                {
                    view.SendMessage("LateUpdate");
                    var badge = Part(view, "PlacementValidity").GetComponent<SpriteRenderer>();
                    var corners = new[] { new Vector3(-1,-1), new Vector3(-1,1), new Vector3(1,-1), new Vector3(1,1) }
                        .Select(c => camera.WorldToScreenPoint(badge.transform.TransformPoint(Vector3.Scale(c, badge.sprite.bounds.extents)))).ToArray();
                    Check(badge.enabled && corners.All(c => c.z > camera.nearClipPlane && c.x >= 0 && c.x <= width && c.y >= height * .18f - 1 && c.y <= height * .84f + 1), "표식 화면 내부·HUD 여백 " + Path.GetFileName(path));
                    Check(Mathf.Abs(corners.Max(c => c.y) - corners.Min(c => c.y) - height * 48f / 1080) < .1f, "표식 화면 크기 48/1080 " + Path.GetFileName(path));
                }
                camera.Render(); RenderTexture.active = target;
                pixels = new Texture2D(width, height, TextureFormat.RGBA32, false);
                pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0); pixels.Apply(); File.WriteAllBytes(path, pixels.EncodeToPNG()); _captures++;
            }
            finally { camera.targetTexture = previous; camera.aspect = aspect; RenderTexture.active = active; RenderTexture.ReleaseTemporary(target); if (pixels != null) UnityEngine.Object.Destroy(pixels); }
        }
        private static async void Run()
        {
            string directory = Path.GetFullPath(Environment.GetEnvironmentVariable("GETOUT_UI_PREVIEW_REVIEW") ?? "../docs/ui_ux/S362_preview_review"); Directory.CreateDirectory(directory);
            GameObject root = null, placeholderRoot = null; int scene = -1; string error = null;
            Application.LogCallback log = (message, stack, type) => { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) error ??= message; };
            Application.logMessageReceived += log;
            try
            {
                await Until(() => SceneManager.GetActiveScene().path == BootstrapSceneSetup.LobbyPath && UiLanguage.IsReady);
                var load = SceneManager.LoadSceneAsync(BootstrapSceneSetup.GamePath); await Until(() => load.isDone); scene = SceneManager.GetActiveScene().handle;
                root = new GameObject("OfflinePreviewFixture"); var runtime = root.AddComponent<HomeownerTrapLoadoutRuntime>(); runtime.Initialize(scene); runtime.SetPresentationAllowed(true);
                var view = runtime.PreviewView; await Frames();
                Check(view.IsPrepared && TrapPreviewFeed.IsPlaceholderSuppressed(scene), "리소스 준비 후 원반 억제");
                Check(!view.IsVisible, "미게시 상태 숨김");
                Check(view.GetComponentsInChildren<Collider>(true).Length == 0, "고스트에 Collider 없음");
                Check(view.GetComponentsInChildren<Component>(true).All(c => c == null || c.GetType().Namespace?.StartsWith("Fusion") != true), "고스트에 Network 컴포넌트 없음");
                var camera = Camera.main; Check(camera != null, "실제 맵 카메라 준비");
                // 큰 슬라임/천장 형상까지 맵에 가려지지 않도록 검사 카메라만 위로 이동한다.
                camera.transform.position += Vector3.up * 4;
                Vector3 position;
                // 가독성 검사는 맵 카메라 앞 고정 지점에 계약 값을 주입한다. 실제 조준/설치 검사가 아니다.
                foreach (var kind in new[] { TrapKind.Lego, TrapKind.Banana, TrapKind.Slime })
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Interaction/PlacedTrap_" + kind + ".prefab");
                    var trigger = prefab.GetComponentsInChildren<SphereCollider>(true).First(c => c.isTrigger);
                    var center = prefab.transform.InverseTransformPoint(trigger.transform.TransformPoint(trigger.center));
                    float radius = trigger.radius * Mathf.Max(trigger.transform.lossyScale.x, Mathf.Max(trigger.transform.lossyScale.y, trigger.transform.lossyScale.z));
                    position = camera.transform.position + camera.transform.forward * Mathf.Max(4, radius * 7);
                    foreach (var orientation in new[] { "floor", "wall", "ceiling" })
                    foreach (bool valid in new[] { true, false })
                    {
                        var rotation = orientation == "floor" ? Quaternion.identity : orientation == "ceiling" ? Quaternion.Euler(180, 0, 0) : Quaternion.Euler(90, 0, 0);
                        var p = new TrapPlacementPreview(true, valid, false, valid ? HoldDenyReason.None : HoldDenyReason.NoPlacementSite, kind, position, rotation, radius, position + rotation * center, true);
                        TrapPreviewFeed.Publish(scene, p); await Frames();
                        Check(view.IsVisible && Vector3.Distance(Part(view, "TrapAppearance").position, p.Position) < .0001f, "외형 원점 " + kind + "/" + orientation + "/" + valid);
                        Check(Vector3.Distance(Part(view, "DetectionSphere").position, p.DetectionCenter) < .0001f && Mathf.Abs(Part(view, "DetectionSphere").localScale.x - radius) < .0001f, "감지 중심·반경 " + kind + "/" + orientation + "/" + valid);
                        var material = Part(view, "DetectionSphere").GetComponent<MeshRenderer>().sharedMaterial;
                        Vector4 plane = material.GetVector("_ClipPlane"); Vector3 boundary = p.Position - p.SurfaceNormal * TrapSurfaceSide.Tolerance;
                        Check(material.GetFloat("_ClipEnabled") == 1 && Mathf.Abs(Vector3.Dot(new Vector3(plane.x, plane.y, plane.z), boundary) + plane.w) < .0001f, "공개 Tolerance 절단 평면 " + kind + "/" + orientation + "/" + valid);
                        Capture(camera, Path.Combine(directory, kind + "-" + orientation + "-" + (valid ? "valid" : "invalid") + ".png"), 1920, 1080, view);
                    }
                }
                // 실피어에서 드러난 근접/화면 상단 조건의 렌더 회귀 검사. 판정은 공급된 계약 값을 그대로 사용한다.
                foreach (var kind in new[] { TrapKind.Lego, TrapKind.Banana, TrapKind.Slime })
                foreach (var orientation in new[] { "floor", "wall", "ceiling" })
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Interaction/PlacedTrap_" + kind + ".prefab");
                    var trigger = prefab.GetComponentsInChildren<SphereCollider>(true).First(c => c.isTrigger);
                    var center = prefab.transform.InverseTransformPoint(trigger.transform.TransformPoint(trigger.center));
                    float radius = trigger.radius * Mathf.Max(trigger.transform.lossyScale.x, Mathf.Max(trigger.transform.lossyScale.y, trigger.transform.lossyScale.z));
                    var rotation = orientation == "floor" ? Quaternion.identity : orientation == "ceiling" ? Quaternion.Euler(180, 0, 0) : Quaternion.Euler(90, 0, 0);
                    position = camera.transform.position + camera.transform.forward * Mathf.Max(.6f, radius * .9f);
                    if (orientation == "ceiling") position += camera.transform.up * radius * .6f;
                    var p = new TrapPlacementPreview(true, orientation != "wall", false, orientation == "wall" ? HoldDenyReason.NoPlacementSite : HoldDenyReason.None, kind, position, rotation, radius, position + rotation * center, true);
                    TrapPreviewFeed.Publish(scene, p); await Frames();
                    Check(Vector3.Distance(Part(view, "TrapAppearance").position, p.Position) < .0001f && Vector3.Distance(Part(view, "DetectionSphere").position, p.DetectionCenter) < .0001f && Mathf.Abs(Part(view, "DetectionSphere").localScale.x - radius) < .0001f, "근접에서도 공급 형상 유지 " + kind + "/" + orientation);
                    Capture(camera, Path.Combine(directory, kind + "-" + orientation + "-near.png"), 1920, 1080, view);
                }
                Capture(camera, Path.Combine(directory, "near-ceiling-720.png"), 1280, 720, view);
                Capture(camera, Path.Combine(directory, "near-ceiling-4x3.png"), 1440, 1080, view);
                Capture(camera, Path.Combine(directory, "near-ceiling-wide.png"), 2560, 1080, view);
                var occluder = GameObject.CreatePrimitive(PrimitiveType.Cube);
                var occluderMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                try
                {
                    occluder.transform.SetPositionAndRotation(camera.transform.position + camera.transform.forward * .4f, camera.transform.rotation);
                    occluder.transform.localScale = new Vector3(2, 2, .05f);
                    occluderMaterial.SetColor("_BaseColor", new Color(.18f, .18f, .18f)); occluder.GetComponent<Renderer>().sharedMaterial = occluderMaterial;
                    Capture(camera, Path.Combine(directory, "badge-behind-opaque-surface.png"), 1920, 1080, view);
                }
                finally { UnityEngine.Object.DestroyImmediate(occluder); UnityEngine.Object.DestroyImmediate(occluderMaterial); }
                var latest = view.Displayed;
                var whole = new TrapPlacementPreview(true, true, true, HoldDenyReason.None, latest.Kind, latest.Position, latest.Rotation, latest.DetectionRadius, latest.DetectionCenter, false);
                TrapPreviewFeed.Publish(scene, whole); await Frames();
                Check(Part(view, "DetectionSphere").GetComponent<Renderer>().sharedMaterial.GetFloat("_ClipEnabled") == 0 && !Part(view, "DetectionCutBoundary").gameObject.activeSelf, "FrontOnly false는 절단하지 않음");
                Check(view.Displayed.IsLocked, "잠금은 피드 상태만 보존·진행률 생성 없음");
                Capture(camera, Path.Combine(directory, "whole-sphere-1440.png"), 1440);
                // 실제 임시 View를 사용하되 Fusion 스폰/판정 대신 Preview 값만 주입한다.
                var authorityType = Type.GetType("GetOut.Interaction.Network.NetworkTrapPlacementAuthority, GetOut.Interaction.Network", true);
                var placeholderType = Type.GetType("GetOut.Interaction.Network.TrapPlacementPreviewView, GetOut.Interaction.Network", true);
                placeholderRoot = new GameObject("OfflinePlaceholderFixture");
                var authority = placeholderRoot.AddComponent(authorityType);
                authorityType.GetProperty("Preview").SetValue(authority, whole);
                var placeholder = placeholderRoot.AddComponent(placeholderType);
                bool PlaceholderVisible() => (bool)placeholderType.GetProperty("IsGhostVisible").GetValue(placeholder);
                await Frames(); Check(!PlaceholderVisible() && view.IsVisible, "실제 임시 View 억제 중 UI만 표시");
                runtime.enabled = false; await Frames(); Check(PlaceholderVisible() && !view.IsVisible, "UI 비활성 후 실제 임시 원반 복귀");
                ((Behaviour)placeholder).enabled = false; Check(!PlaceholderVisible(), "임시 View OnDisable 원반 숨김");
                ((Behaviour)placeholder).enabled = true; await Frames(); Check(PlaceholderVisible(), "임시 View 재활성 복원");
                runtime.enabled = true; await Frames(); Check(view.IsVisible && !PlaceholderVisible(), "제품 UI 재활성 후 임시 원반 숨김");
                foreach (var kind in new[] { TrapKind.Punch, TrapKind.Collapse, TrapKind.Flour, TrapKind.Bounce })
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Interaction/PlacedTrap_" + kind + ".prefab");
                    var trigger = prefab.GetComponentsInChildren<SphereCollider>(true).First(c => c.isTrigger);
                    var localCenter = prefab.transform.InverseTransformPoint(trigger.transform.TransformPoint(trigger.center));
                    float radius = trigger.radius * Mathf.Max(trigger.transform.lossyScale.x, Mathf.Max(trigger.transform.lossyScale.y, trigger.transform.lossyScale.z));
                    var rotation = kind == TrapKind.Flour ? Quaternion.Euler(180, 0, 0) : kind == TrapKind.Punch ? Quaternion.Euler(90, 0, 0) : Quaternion.identity;
                    position = camera.transform.position + camera.transform.forward * 6;
                    foreach (bool valid in new[] { true, false })
                    {
                        var p = new TrapPlacementPreview(true, valid, false, valid ? HoldDenyReason.None : HoldDenyReason.NoPlacementSite,
                            kind, position, rotation, radius, position + rotation * localCenter, true);
                        TrapPreviewFeed.Publish(scene, p); authorityType.GetProperty("Preview").SetValue(authority, p); await Frames();
                        Check(view.IsVisible && view.Displayed.Kind == kind && !PlaceholderVisible(), "신규 외형·유효성 표시 및 원반 중복 없음 " + kind + "/" + valid);
                        var appearance = Part(view, kind.ToString());
                        Check(appearance.GetComponentsInChildren<MeshFilter>().Length == prefab.GetComponentsInChildren<MeshFilter>(true).Count(f => IsPlacementVisual(f, prefab.transform)),
                            "설치 전 활성 메시만 재사용·비활성 잔해 제외 " + kind);
                        Check(Part(view, "DetectionSphere").gameObject.activeSelf == (kind == TrapKind.Collapse) &&
                            (kind == TrapKind.Collapse || !Part(view, "DetectionCutBoundary").gameObject.activeSelf), "계약 없는 박스·낙하 기둥을 구로 오표기하지 않음 " + kind);
                        Capture(camera, Path.Combine(directory, kind + "-" + (valid ? "valid" : "invalid") + ".png"), 1920, 1080, view);
                    }
                }
                position = camera.transform.position + camera.transform.forward * 6;
                foreach (var shape in new[] {
                    TrapDetectionShape.Box(position + Vector3.right, Quaternion.Euler(25, 40, 10), new Vector3(.8f, 3, .8f)),
                    TrapDetectionShape.Capsule(position - Vector3.up, Quaternion.identity, .65f, 3.41f),
                    TrapDetectionShape.Capsule(position - Vector3.up * .5f, Quaternion.Euler(0, 0, 25), .65f, 1),
                    TrapDetectionShape.Sphere(position, .9f) })
                {
                    var p = new TrapPlacementPreview(true, true, false, default, TrapKind.Flour, position,
                        Quaternion.Euler(160, 0, 0), 1.15f, position + Vector3.down * .3f, true,
                        new[] { TrapDetectionShape.Sphere(position + Vector3.down * .3f, 1.15f), shape });
                    TrapPreviewFeed.Publish(scene, p); await Frames();
                    var extra = Part(view, "DetectionExtra0"); var mesh = extra.GetComponent<MeshFilter>().sharedMesh;
                    Check(extra.gameObject.activeSelf && Vector3.Distance(extra.position, shape.Center) < .0001f &&
                        Quaternion.Angle(extra.rotation, shape.Rotation) < .01f, "형상 월드 중심·회전 보존 " + shape.Kind);
                    Vector3 expected = shape.Kind == TrapDetectionShapeKind.Box ? shape.Size :
                        new Vector3(shape.Radius * 2, shape.Kind == TrapDetectionShapeKind.Capsule ? Mathf.Max(shape.Size.y, shape.Radius * 2) : shape.Radius * 2, shape.Radius * 2);
                    Check(Vector3.Distance(mesh.bounds.size, expected) < .001f, "박스 전체 크기·캡슐 반구 포함 높이 " + shape.Kind + "/" + shape.Size.y);
                    Check(Part(view, "DetectionSphere").gameObject.activeSelf, "새 목록의 루트 구도 표시");
                    Capture(camera, Path.Combine(directory, "shapes-" + shape.Kind + "-" + shape.Size.y.ToString("F2", System.Globalization.CultureInfo.InvariantCulture) + ".png"), 1920, 1080, view);
                    var sameMesh = mesh; view.SendMessage("LateUpdate");
                    Check(extra.GetComponent<MeshFilter>().sharedMesh == sameMesh, "같은 형상 매 프레임 메시 재생성 없음");
                }
                TrapPreviewFeed.Publish(scene, whole); await Frames();
                Check(!Part(view, "DetectionExtra0").gameObject.activeSelf, "새 형상→옛/null 목록 전환 잔류 없음");
                var unsupported = new TrapPlacementPreview(true, true, false, HoldDenyReason.None, (TrapKind)99,
                    whole.Position, whole.Rotation, whole.DetectionRadius, whole.DetectionCenter, true);
                foreach (var p in new[] { unsupported, whole, unsupported, whole })
                {
                    TrapPreviewFeed.Publish(scene, p); authorityType.GetProperty("Preview").SetValue(authority, p);
                    // 제품 실행 순서대로 같은 프레임에 대조한다. 다음 프레임 보정을 성공으로 세지 않는다.
                    view.SendMessage("LateUpdate"); placeholder.SendMessage("LateUpdate");
                    Check(view.IsVisible != PlaceholderVisible() && view.IsVisible == (p.Kind != (TrapKind)99),
                        "미지원↔지원 같은 프레임 전환 중복·공백 없음 " + p.Kind);
                }
                TrapPreviewFeed.Publish(scene, unsupported); authorityType.GetProperty("Preview").SetValue(authority, unsupported); await Frames();
                var fallbackFocus = new object(); InputFocus.Acquire(scene, fallbackFocus); await Frames();
                Check(!view.IsVisible && !PlaceholderVisible(), "미지원 종류도 UI 포커스 중 양쪽 숨김");
                InputFocus.Release(scene, fallbackFocus); await Frames(); Check(!view.IsVisible && PlaceholderVisible(), "미지원 종류 포커스 반환 후 원반 복원");
                runtime.enabled = false; Check(!TrapPreviewFeed.IsPlaceholderSuppressed(scene), "미지원 상태 비활성 억제 반환");
                runtime.enabled = true;
                TrapPreviewFeed.Publish(scene, whole); authorityType.GetProperty("Preview").SetValue(authority, whole); await Frames();
                var other = new object(); InputFocus.Acquire(scene, other); await Frames(); Check(!view.IsVisible && TrapPreviewFeed.IsPlaceholderSuppressed(scene), "메뉴/휠 포커스 중 양쪽 미리보기 숨김");
                InputFocus.Release(scene, other); await Frames(); Check(view.IsVisible, "포커스 반환 최신 피드 복원");
                var duplicate = new GameObject("DuplicatePreview"); var second = duplicate.AddComponent<HomeownerTrapPreviewView>(); second.Initialize(scene); await Frames();
                Check(!second.enabled && TrapPreviewFeed.IsPlaceholderSuppressed(scene), "중복 렌더러가 기존 소유자 억제를 해제하지 않음"); UnityEngine.Object.DestroyImmediate(duplicate);
                runtime.enabled = false; Check(!view.IsVisible && !TrapPreviewFeed.IsPlaceholderSuppressed(scene), "Runtime 비활성 억제 반환");
                Check(TrapPreviewFeed.Get(scene).IsShown, "UI 비활성은 게시값 유지"); runtime.enabled = true; await Frames(); Check(view.IsVisible && TrapPreviewFeed.IsPlaceholderSuppressed(scene), "재활성 최신 피드·억제 복원");
                runtime.SetPresentationAllowed(false); await Frames(); Check(!view.IsVisible, "역할/경기 게이트 종료 숨김"); runtime.SetPresentationAllowed(true);
                TrapPreviewFeed.Clear(scene); await Frames(); Check(!view.IsVisible, "발행자 Clear 후 잔상 없음");
                TrapPreviewFeed.Publish(scene + 9000, whole); await Frames(); Check(!view.IsVisible, "다른 씬 피드 격리"); TrapPreviewFeed.Clear(scene + 9000);
                load = SceneManager.LoadSceneAsync(BootstrapSceneSetup.LobbyPath); await Until(() => load.isDone); await Frames();
                Check(view == null && !TrapPreviewFeed.IsPlaceholderSuppressed(scene), "씬 종료 UI 파괴·억제 반환");
                Check(error == null, "실행 오류/예외 없음: " + error);
                Report.AppendLine($"PASS {_checks} checks, {_captures} captures. Bootstrap Play→offline Game Main. 실제 S399 피드·임시 View Preview 주입. 물리 G/실제 조준/설치/Host+Client/UI-원반 교체 실피어 미검증.");
                File.WriteAllText(Path.Combine(directory, "checks.txt"), Report.ToString()); SessionState.SetBool(Key + "Pass", true);
            }
            catch (Exception exception) { File.WriteAllText(Path.Combine(directory, "failure.txt"), Report + "\n" + exception); Debug.LogError(exception); }
            finally { if (root != null) UnityEngine.Object.DestroyImmediate(root); if (placeholderRoot != null) UnityEngine.Object.DestroyImmediate(placeholderRoot); TrapPreviewFeed.Clear(scene); Application.logMessageReceived -= log; EditorApplication.ExitPlaymode(); }
        }
    }
}
