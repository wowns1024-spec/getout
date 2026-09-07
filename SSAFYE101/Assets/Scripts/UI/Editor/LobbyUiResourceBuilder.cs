using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace GetOut.UI.Editor
{
    /// <summary>
    /// 최초 리소스 생성 또는 누락 복구용. 기존 에셋과 GUID는 덮어쓰지 않는다.
    /// TMP Essentials는 현재 설치된 uGUI에 동봉된 리소스만 가져온다.
    /// </summary>
    public static class LobbyUiResourceBuilder
    {
        public const string SourceFontPath = "Assets/UI/Fonts/NotoSansKR-Regular.otf";
        public const string FontAssetPath = "Assets/UI/Resources/UI/Fonts/NotoSansKR-Regular SDF.asset";
        public const string MediumSourcePath = "Assets/UI/Fonts/NotoSansKR-Medium.otf";
        public const string BoldSourcePath = "Assets/UI/Fonts/NotoSansKR-Bold.otf";
        public const string DisplaySourcePath = "Assets/UI/Fonts/BlackHanSans-Regular.ttf";
        public const string MediumAssetPath = "Assets/UI/Resources/UI/Fonts/NotoSansKR-Medium SDF.asset";
        public const string BoldAssetPath = "Assets/UI/Resources/UI/Fonts/NotoSansKR-Bold SDF.asset";
        public const string DisplayAssetPath = "Assets/UI/Resources/UI/Fonts/BlackHanSans-Regular SDF.asset";
        public const string PanelAssetPath = "Assets/UI/Resources/UI/Sprites/RoundedPanel.asset";
        private static double _batchDeadline;

        // ImportPackage는 비동기이므로 CLI에서는 -quit 없이 이 진입점을 사용한다.
        public static void PrepareBatch()
        {
            _batchDeadline = EditorApplication.timeSinceStartup + 120;
            EditorApplication.update += WaitForBatchPreparation;
            Prepare();
        }

        private static void WaitForBatchPreparation()
        {
            bool ready = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath) != null &&
                AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(MediumAssetPath) != null &&
                AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BoldAssetPath) != null &&
                AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(DisplayAssetPath) != null &&
                AssetDatabase.LoadAssetAtPath<Sprite>(PanelAssetPath) != null;
            if (!ready && EditorApplication.timeSinceStartup < _batchDeadline) { return; }

            EditorApplication.update -= WaitForBatchPreparation;
            if (!ready) { Debug.LogError("[GetOut.UI] 리소스 준비 시간 초과. ImportPackage 오류를 확인하세요."); }
            EditorApplication.Exit(ready ? 0 : 1);
        }

        [MenuItem("GetOut/UI/Prepare Lobby Resources")]
        public static void Prepare()
        {
            if (Resources.Load<TMP_Settings>("TMP Settings") == null)
            {
                // ImportPackage 완료 후 다시 호출한다. 패키지 의존성/버전은 변경하지 않는다.
                var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(TMP_Settings).Assembly);
                if (package == null)
                {
                    throw new InvalidOperationException("TMP가 포함된 uGUI 패키지를 찾을 수 없습니다.");
                }

                string path = Path.Combine(package.resolvedPath, "Package Resources", "TMP Essential Resources.unitypackage");
                AssetDatabase.importPackageCompleted -= CompleteImport;
                AssetDatabase.importPackageCompleted += CompleteImport;
                AssetDatabase.ImportPackage(path, false);
                return;
            }

            CreateFontIfMissing(SourceFontPath, FontAssetPath);
            CreateFontIfMissing(MediumSourcePath, MediumAssetPath);
            CreateFontIfMissing(BoldSourcePath, BoldAssetPath);
            CreateFontIfMissing(DisplaySourcePath, DisplayAssetPath);
            ConnectNotoWeights();
            CreatePanelIfMissing();
            AssetDatabase.SaveAssets();
            Debug.Log("[GetOut.UI] 로비 폰트·스프라이트 준비 완료. 기존 에셋은 유지했습니다.");
        }

        private static void CompleteImport(string packageName)
        {
            if (!packageName.Contains("TMP Essential Resources", StringComparison.Ordinal))
            {
                return;
            }

            AssetDatabase.importPackageCompleted -= CompleteImport;
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Prepare();
        }

        private static void CreateFontIfMissing(string sourcePath, string assetPath)
        {
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath) != null)
            {
                return;
            }
            if (File.Exists(assetPath))
            {
                throw new InvalidOperationException("기존 파일이 TMP 폰트가 아닙니다. 덮어쓰지 않고 중단합니다: " + assetPath);
            }

            Font source = AssetDatabase.LoadAssetAtPath<Font>(sourcePath);
            if (source == null)
            {
                throw new InvalidOperationException("원본 폰트가 없습니다: " + sourcePath);
            }

            TrueTypeFontImporter importer = (TrueTypeFontImporter)AssetImporter.GetAtPath(sourcePath);
            if (!importer.includeFontData)
            {
                importer.includeFontData = true;
                importer.SaveAndReimport();
            }

            FontEngine.InitializeFontEngine();
            TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(
                source, 64, 7, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
            if (font == null)
            {
                throw new InvalidOperationException("Noto Sans KR FontEngine 초기화 실패. 원본 폰트와 Include Font Data를 확인하세요.");
            }

            EnsureFolder(Path.GetDirectoryName(assetPath).Replace('\\', '/'));
            string fontName = Path.GetFileNameWithoutExtension(sourcePath);
            font.name = fontName + " SDF";
            font.atlasTextures[0].name = fontName + " Atlas";
            font.material.name = fontName + " Material";
            font.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset>();
            AssetDatabase.CreateAsset(font, assetPath);
            AssetDatabase.AddObjectToAsset(font.atlasTextures[0], font);
            AssetDatabase.AddObjectToAsset(font.material, font);

            // 닉네임 등 런타임 글자는 포함된 원본으로 추가한다. OS 폰트는 참조하지 않는다.
            EditorUtility.SetDirty(font);
        }

        private static void ConnectNotoWeights()
        {
            TMP_FontAsset regular = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
            TMP_FontAsset medium = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(MediumAssetPath);
            TMP_FontAsset bold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BoldAssetPath);
            // 기존 GUID를 유지한 채 500/700 요청을 실제 원본으로 연결한다.
            foreach (TMP_FontAsset font in new[] { regular, medium, bold })
            {
                var weights = font.fontWeightTable;
                weights[4].regularTypeface = regular;
                weights[5].regularTypeface = medium;
                weights[7].regularTypeface = bold;
                EditorUtility.SetDirty(font);
            }
        }

        private static void CreatePanelIfMissing()
        {
            if (AssetDatabase.LoadAssetAtPath<Sprite>(PanelAssetPath) != null)
            {
                return;
            }
            if (File.Exists(PanelAssetPath))
            {
                throw new InvalidOperationException("기존 파일이 Sprite가 아닙니다. 덮어쓰지 않고 중단합니다: " + PanelAssetPath);
            }

            const int size = 32;
            const float radius = 8f;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "RoundedPanel Texture",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(Mathf.Abs(x + 0.5f - size / 2f) - (size / 2f - radius), 0);
                    float dy = Mathf.Max(Mathf.Abs(y + 0.5f - size / 2f) - (size / 2f - radius), 0);
                    float alpha = Mathf.Clamp01(radius + 0.5f - Mathf.Sqrt(dx * dx + dy * dy));
                    pixels[y * size + x] = new Color(1, 1, 1, alpha);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(false, false);
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f),
                100, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
            sprite.name = "RoundedPanel";
            EnsureFolder(Path.GetDirectoryName(PanelAssetPath).Replace('\\', '/'));
            AssetDatabase.CreateAsset(sprite, PanelAssetPath);
            AssetDatabase.AddObjectToAsset(texture, sprite);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
