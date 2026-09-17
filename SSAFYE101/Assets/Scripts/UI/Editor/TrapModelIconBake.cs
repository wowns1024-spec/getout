using System;
using System.IO;
using System.Linq;
using GetOut.Interaction;
using GetOut.Interaction.Network;
using UnityEditor;
using UnityEngine;

namespace GetOut.UI.Editor
{
    /// <summary>사용자 승인에 따라 새 3종의 실제 설치 전 모델을 투명 아이콘으로 렌더한다.</summary>
    public static class TrapModelIconBake
    {
        public static void RunBatch()
        {
            foreach (var kind in new[] { TrapKind.Punch, TrapKind.Collapse, TrapKind.Flour }) Bake(kind);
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

        private static void Bake(TrapKind kind)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Interaction/PlacedTrap_" + kind + ".prefab");
            var preview = new PreviewRenderUtility();
            Texture2D pixels = null;
            var previous = RenderTexture.active;
            try
            {
                var root = new GameObject("TrapIconMeshes") { hideFlags = HideFlags.HideAndDontSave };
                preview.AddSingleGO(root);
                foreach (var source in prefab.GetComponentsInChildren<MeshFilter>(true)
                    .Where(f => TrapPreviewBindingCheck.IsPlacementVisual(f, prefab.transform)))
                {
                    var matrix = prefab.transform.worldToLocalMatrix * source.transform.localToWorldMatrix;
                    var part = new GameObject(source.name) { hideFlags = HideFlags.HideAndDontSave };
                    part.transform.SetParent(root.transform, false);
                    part.transform.localPosition = matrix.GetColumn(3);
                    part.transform.localRotation = matrix.rotation;
                    part.transform.localScale = matrix.lossyScale;
                    part.AddComponent<MeshFilter>().sharedMesh = source.sharedMesh;
                    part.AddComponent<MeshRenderer>().sharedMaterials = source.GetComponent<MeshRenderer>().sharedMaterials;
                }
                // 실물과 같은 벽·천장 자세를 사용한다. 이 의존성은 에디터 아이콘 제작에만 있다.
                Vector3 surfaceNormal = kind == TrapKind.Punch ? Vector3.back :
                    kind == TrapKind.Flour ? Vector3.down : Vector3.up;
                root.transform.rotation = TrapSiteProbe.SurfaceRotation(surfaceNormal, Vector3.forward);
                var renderers = root.GetComponentsInChildren<MeshRenderer>();
                if (renderers.Length == 0) throw new InvalidOperationException("아이콘 외형 없음: " + kind);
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
