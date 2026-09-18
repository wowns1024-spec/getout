using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GetOut.Interaction;
using GetOut.Interaction.Network;
using UnityEditor;
using UnityEngine;

namespace GetOut.UI.Editor
{
    /// <summary>
    /// 실제 설치 전 모델을 투명 아이콘으로 렌더한다.
    ///
    /// <para>
    /// <b>바닥에 놓이는 종류는 기본 법선(<c>Vector3.up</c>)을 쓴다.</b> 벽에 붙는 Punch 와
    /// 천장에서 떨어지는 Flour 만 예외다 — 아래 <c>surfaceNormal</c> 분기가 그 둘만 가른다.
    /// 바운스 패드(S438)는 바닥 종류라 분기를 늘리지 않는다.
    /// </para>
    /// </summary>
    public static class TrapModelIconBake
    {
        public static void RunBatch()
        {
            foreach (var kind in new[] { TrapKind.Punch, TrapKind.Collapse, TrapKind.Flour, TrapKind.Bounce }) Bake(kind);
            AssetDatabase.SaveAssets();
            EditorApplication.Exit(0);
        }

        /// <summary>
        /// 바운스 패드(S438) 한 종만 굽는다.
        ///
        /// <para>
        /// <b><see cref="RunBatch"/> 를 쓰지 않는다.</b> 그쪽은 이미 보정이 끝난 Punch·Flour 까지 다시 구워
        /// A6 보정 결과를 덮을 수 있다. 새 종류 하나를 더할 때 기존 아이콘을 건드릴 이유가 없다.
        /// </para>
        /// </summary>
        public static void RunBounceBatch()
        {
            Bake(TrapKind.Bounce);
            AssetDatabase.SaveAssets();
            EditorApplication.Exit(0);
        }

        public static void RunPoseCorrectionBatch()
        {
            Bake(TrapKind.Punch);
            Bake(TrapKind.Flour);
            AssetDatabase.SaveAssets();
            EditorApplication.Exit(0);
        }

        /// <summary>
        /// 설치 프리팹에 외형이 없는 종류의 모델 원본. <b>없으면 <c>null</c></b> —
        /// 프리팹이 외형을 들고 있는 종류는 그대로 프리팹에서 굽는다.
        /// </summary>
        private static string ModelSourceOf(TrapKind kind) => kind == TrapKind.Bounce
            ? "Assets/Asset/Interaction/Pitfall/bounce-pad/source/BouncePad.fbx"
            : null;

        /// <summary>
        /// 구울 외형 한 조각. <b>메시가 어느 컴포넌트에 달렸는지를 감춘다.</b>
        /// </summary>
        private readonly struct Visual
        {
            public readonly Transform Node;
            public readonly Mesh Mesh;
            public readonly Material[] Materials;
            public Visual(Transform node, Mesh mesh, Material[] materials)
            { Node = node; Mesh = mesh; Materials = materials; }
        }

        /// <summary>
        /// 외형을 모은다. <b><c>MeshFilter</c> 만 보면 놓치는 것이 있다</b> —
        /// 리그가 붙은 모델(<c>animationType</c> 이 Generic·Humanoid)은 Unity 가
        /// <c>SkinnedMeshRenderer</c> 로 임포트한다. 바운스 패드가 그랬고, 그래서 오랫동안
        /// 「메시가 0개」로 보였다.
        ///
        /// <para>
        /// 아이콘은 한 자세로 멈춰 굽는 그림이라 <b>스키닝 결과가 아니라 <c>sharedMesh</c> 를 그대로 쓴다.</b>
        /// </para>
        /// </summary>
        private static IEnumerable<Visual> Visuals(GameObject visual, bool placementOnly)
        {
            foreach (var filter in visual.GetComponentsInChildren<MeshFilter>(true))
            {
                if (placementOnly && !TrapPreviewBindingCheck.IsPlacementVisual(filter, visual.transform)) { continue; }
                var renderer = filter.GetComponent<MeshRenderer>();
                if (filter.sharedMesh == null || renderer == null) { continue; }
                yield return new Visual(filter.transform, filter.sharedMesh, renderer.sharedMaterials);
            }

            foreach (var skinned in visual.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (skinned.sharedMesh == null) { continue; }
                yield return new Visual(skinned.transform, skinned.sharedMesh, skinned.sharedMaterials);
            }
        }

        private static void Bake(TrapKind kind)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Interaction/PlacedTrap_" + kind + ".prefab");
            if (prefab == null) throw new InvalidOperationException("프리팹 없음: " + kind);

            // 설치 프리팹에 외형이 없는 종류가 있다. 바운스가 그렇다 — 스크립트와 천장 자국 참조뿐이고
            // 바닥 판을 프리팹이 들고 있지 않다. 그때는 모델 원본에서 굽는다.
            //
            // 그 길에서는 「배치 외형만」 거르개를 쓰지 않는다. 그 거르개는 설치 프리팹 안에서
            // 미리보기·표식 같은 곁가지를 걸러 내라고 있는 것인데, 모델에는 걸러 낼 곁가지가 없다.
            GameObject visual = prefab;
            bool placementOnly = true;
            string model = ModelSourceOf(kind);
            if (model != null && prefab.GetComponentsInChildren<MeshFilter>(true).Length == 0)
            {
                visual = AssetDatabase.LoadAssetAtPath<GameObject>(model);
                if (visual == null) throw new InvalidOperationException("모델 원본 없음: " + model);
                placementOnly = false;
            }
            var preview = new PreviewRenderUtility();
            Texture2D pixels = null;
            var previous = RenderTexture.active;
            try
            {
                var root = new GameObject("TrapIconMeshes") { hideFlags = HideFlags.HideAndDontSave };
                preview.AddSingleGO(root);
                foreach (var source in Visuals(visual, placementOnly))
                {
                    var matrix = visual.transform.worldToLocalMatrix * source.Node.localToWorldMatrix;
                    var part = new GameObject(source.Node.name) { hideFlags = HideFlags.HideAndDontSave };
                    part.transform.SetParent(root.transform, false);
                    part.transform.localPosition = matrix.GetColumn(3);
                    part.transform.localRotation = matrix.rotation;
                    part.transform.localScale = matrix.lossyScale;
                    part.AddComponent<MeshFilter>().sharedMesh = source.Mesh;
                    part.AddComponent<MeshRenderer>().sharedMaterials = source.Materials;
                }
                // 실물과 같은 벽·천장 자세를 사용한다. 이 의존성은 에디터 아이콘 제작에만 있다.
                Vector3 surfaceNormal = kind == TrapKind.Punch ? Vector3.back :
                    kind == TrapKind.Flour ? Vector3.down : Vector3.up;
                root.transform.rotation = TrapSiteProbe.SurfaceRotation(surfaceNormal, Vector3.forward);
                var renderers = root.GetComponentsInChildren<MeshRenderer>();
                if (renderers.Length == 0)
                {
                    // 무엇이 없는지 말한다. 「외형 없음」만으로는 메시가 없는 것인지 걸러진 것인지 알 수 없다.
                    var all = visual.GetComponentsInChildren<MeshFilter>(true);
                    var skinned = visual.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                    if (all.Length == 0 && skinned.Length == 0)
                    {
                        throw new InvalidOperationException("아이콘 외형 없음: " + kind +
                            " — MeshFilter 도 SkinnedMeshRenderer 도 없다. 모델이 붙어 있는지 확인할 것");
                    }
                    var reasons = all.Select(f =>
                    {
                        var mr = f.GetComponent<MeshRenderer>();
                        string why = mr == null ? "MeshRenderer 없음"
                            : !mr.enabled ? "renderer 비활성"
                            : f.sharedMesh == null ? "sharedMesh 없음"
                            : "부모 비활성";
                        return f.name + "(" + why + ")";
                    }).ToArray();
                    throw new InvalidOperationException("아이콘 외형 없음: " + kind +
                        " — MeshFilter " + all.Length + "개, 통과 0개" +
                        (all.Length == 0 ? " (프리팹에 메시 자체가 없다)" : " [" + string.Join(", ", reasons) + "]"));
                }
                var vertices = root.GetComponentsInChildren<MeshFilter>()
                    .SelectMany(f => f.sharedMesh.vertices.Select(v => f.transform.TransformPoint(v))).ToArray();
                Bounds bounds = new Bounds(vertices[0], Vector3.zero);
                foreach (var vertex in vertices) bounds.Encapsulate(vertex);
                var camera = preview.camera;
                camera.orthographic = true;
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.clear;
                camera.allowHDR = false; camera.allowMSAA = false;
                camera.nearClipPlane = .01f; camera.farClipPlane = 100;
                // 주먹은 벽의 앞면에서 촬영해 설치판 뒤에 글러브가 가려지지 않게 한다.
                Vector3 cameraOffset = kind == TrapKind.Punch ? new Vector3(1, 1.2f, -1.6f) : new Vector3(1, 1.2f, 1.6f);
                camera.transform.position = bounds.center + cameraOffset.normalized * (bounds.size.magnitude * 3 + 1);
                camera.transform.LookAt(bounds.center);
                // 카메라 공간의 외곽을 재서 메시의 방향·가로세로에 관계없이 일정한 여백을 둔다.
                var projected = vertices.Select(v => camera.transform.InverseTransformPoint(v)).ToArray();
                float minX = projected.Min(v => v.x), maxX = projected.Max(v => v.x);
                float minY = projected.Min(v => v.y), maxY = projected.Max(v => v.y);
                camera.transform.position += camera.transform.right * ((minX + maxX) * .5f) + camera.transform.up * ((minY + maxY) * .5f);
                camera.orthographicSize = Mathf.Max(maxX - minX, maxY - minY) * .54f;
                preview.lights[0].intensity = 1.4f; preview.lights[0].transform.rotation = Quaternion.Euler(40, 35, 0);
                preview.lights[1].intensity = .8f; preview.lights[1].transform.rotation = Quaternion.Euler(340, 218, 177);
                preview.ambientColor = new Color(.55f, .55f, .55f);
                float points = 512 / EditorGUIUtility.pixelsPerPoint;
                preview.BeginPreview(new Rect(0, 0, points, points), GUIStyle.none);
                preview.Render(true);
                var rendered = preview.EndPreview();
                if (rendered.width != 512 || rendered.height != 512) throw new InvalidOperationException("아이콘 렌더 DPI 크기 불일치");
                RenderTexture.active = (RenderTexture)rendered;
                pixels = new Texture2D(512, 512, TextureFormat.RGBA32, false);
                pixels.ReadPixels(new Rect(0, 0, 512, 512), 0, 0); pixels.Apply();
                // Preview RT는 선형 UNorm이다. PNG와 sRGB 텍스처가 같은 모델 색을 재현하게 한다.
                if (QualitySettings.activeColorSpace == ColorSpace.Linear)
                {
                    var colors = pixels.GetPixels();
                    for (int i = 0; i < colors.Length; i++) colors[i] = colors[i].gamma;
                    pixels.SetPixels(colors); pixels.Apply();
                }
                string path = "Assets/UI/Resources/UI/Icons/trap-" + kind.ToString().ToLowerInvariant() + "-model.png";
                File.WriteAllBytes(path, pixels.EncodeToPNG());
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.alphaIsTransparency = true; importer.mipmapEnabled = true;
                importer.wrapMode = TextureWrapMode.Clamp; importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.maxTextureSize = 512; importer.SaveAndReimport();
                Debug.Log("[S362] 실제 모델 아이콘 렌더: " + path + ", meshes=" + renderers.Length +
                    ", normal=" + surfaceNormal + ", rotation=" + root.transform.rotation.eulerAngles);
            }
            finally
            {
                RenderTexture.active = previous;
                if (pixels != null) UnityEngine.Object.DestroyImmediate(pixels);
                preview.Cleanup();
            }
        }
    }
}
