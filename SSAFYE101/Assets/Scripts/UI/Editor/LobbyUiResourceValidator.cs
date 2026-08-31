using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace GetOut.UI.Editor
{
    /// <summary>로비 에셋 누락을 빌드 전에 발견하고 OS 폰트 없이 글리프를 검증한다.</summary>
    public sealed class LobbyUiResourceValidator : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            // 다른 모듈 전용 빌드에는 로비 리소스를 강제하지 않는다.
            if (EditorBuildSettings.scenes.Any(scene => scene.enabled &&
                scene.path == "Assets/Scenes/UI/Lobby.unity"))
            {
                ValidateAssets();
                LobbyUiFontFoundationValidator.Validate();
            }
        }

        [MenuItem("GetOut/UI/Validate Lobby Resources")]
        public static void ValidateAssets()
        {
            if (!LobbyUiResources.TryLoad(out TMP_FontAsset font, out Sprite panel))
            {
                throw new BuildFailedException("로비 필수 리소스 검증 실패. 앞선 오류를 확인하세요.");
            }

            if (panel == null || panel.texture == null || panel.border.x <= 0 || panel.border.y <= 0)
            {
                throw new BuildFailedException("로비 RoundedPanel 또는 9-slice 테두리가 없습니다.");
            }

            if (font.atlasPopulationMode != AtlasPopulationMode.Dynamic || font.sourceFontFile == null)
            {
                throw new BuildFailedException("로비 폰트는 원본을 포함한 Dynamic 에셋이어야 합니다.");
            }

            string sourcePath = AssetDatabase.GetAssetPath(font.sourceFontFile);
            var importer = AssetImporter.GetAtPath(sourcePath) as TrueTypeFontImporter;
            if (importer == null || !importer.includeFontData)
            {
                throw new BuildFailedException("로비 폰트의 Include Font Data가 꺼져 있습니다.");
            }

            if (!File.Exists("Assets/StreamingAssets/ThirdPartyNotices/NotoSansKR-OFL.txt"))
            {
                throw new BuildFailedException("배포용 Noto Sans KR 라이선스 고지가 없습니다.");
            }

            Debug.Log("[GetOut.UI] 리소스 검증 통과: TMP Settings, Noto Sans KR, 원본 포함, 9-slice, 라이선스.");
        }

        [MenuItem("GetOut/UI/Validate Lobby Text Coverage")]
        public static void ValidateTextCoverage()
        {
            ValidateAssets();
            var characters = new HashSet<char>();
            foreach (string file in Directory.GetFiles("Assets/Scripts/UI", "*.cs", SearchOption.TopDirectoryOnly))
            {
                foreach (char character in File.ReadAllText(file))
                {
                    // 모든 UI 리터럴과 주석을 포함한 상위 집합. 제어 문자는 글리프가 아니다.
                    if (!char.IsControl(character)) { characters.Add(character); }
                }
            }

            TMP_FontAsset savedFont = Resources.Load<TMP_FontAsset>(LobbyUiResources.FontResourcePath);
            TMP_FontAsset probe = TMP_FontAsset.CreateFontAsset(savedFont.sourceFontFile);
            if (probe == null) { throw new BuildFailedException("검증용 폰트 생성 실패."); }
            try
            {
                string text = new string(characters.OrderBy(character => character).ToArray());
                if (!probe.HasCharacters(text, out uint[] missing, false, true))
                {
                    throw new BuildFailedException("로비 폰트 누락 글리프: " +
                        string.Join(", ", missing.Select(code => "U+" + code.ToString("X4"))));
                }

                Debug.Log($"[GetOut.UI] 글리프 검증 통과: {characters.Count}개 문자, OS 폰트/대체 폰트 미사용.");
            }
            finally
            {
                foreach (Texture2D texture in probe.atlasTextures) { UnityEngine.Object.DestroyImmediate(texture); }
                UnityEngine.Object.DestroyImmediate(probe.material);
                UnityEngine.Object.DestroyImmediate(probe);
            }
        }

        [MenuItem("GetOut/UI/Validate Lobby View Construction")]
        public static void ValidateViewConstruction()
        {
            ValidateAssets();
            var root = new GameObject("LobbyUiResourceValidation");
            root.SetActive(false);
            try
            {
                Type factory = typeof(LobbyUiResources).Assembly.GetType("GetOut.UI.LobbyUiViewFactory", true);
                object view = factory.GetMethod("Build", BindingFlags.Public | BindingFlags.Static)
                    .Invoke(null, new object[] { root.transform });
                if (view == null) { throw new BuildFailedException("로비 화면 생성 실패."); }

                foreach (bool korean in new[] { true, false })
                {
                    view.GetType().GetMethod("SetLanguage").Invoke(view, new object[] { korean });
                    foreach (TMP_Text label in root.GetComponentsInChildren<TMP_Text>(true))
                    {
                        if (label.font == null || !label.font.HasCharacters(label.text, out uint[] missing, false, true))
                        {
                            throw new BuildFailedException("글꼴/글리프 누락: " + label.name);
                        }
                        label.ForceMeshUpdate(true, true);
                    }
                }
                Debug.Log($"[GetOut.UI] 화면 생성 검증 통과: {root.GetComponentsInChildren<TMP_Text>(true).Length}개 텍스트, 한국어/영어.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }
    }
}
