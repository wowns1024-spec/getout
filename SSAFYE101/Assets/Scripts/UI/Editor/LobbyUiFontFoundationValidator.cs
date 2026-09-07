using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace GetOut.UI.Editor
{
    /// <summary>폰트 원본, 실제 굵기, 타입 토큰의 연결을 OS 폰트 없이 검사한다.</summary>
    public static class LobbyUiFontFoundationValidator
    {
        [MenuItem("GetOut/UI/Validate Font Foundations")]
        public static void Validate()
        {
            string[] sources = { LobbyUiResourceBuilder.SourceFontPath, LobbyUiResourceBuilder.MediumSourcePath,
                LobbyUiResourceBuilder.BoldSourcePath, LobbyUiResourceBuilder.DisplaySourcePath };
            string[] hashes = {
                "69975a0ac8472717870aefeab0a4d52739308d90856b9955313b2ad5e0148d68",
                "b46988ef13e8bac08f3933af686eaf770972994f9b6d335be0184d60169b5431",
                "5a6ceb287ed2fc6cfc6213144ebea68cbd94b20fc9eb873d8486493bf02d9bda",
                "31960809284026681774a8e52dc19ebcad26cf69b0ad9d560f288296fbb52739" };
            string[] styles = { "Regular", "Medium", "Bold", "Regular" };
            for (int i = 0; i < sources.Length; i++)
            {
                VerifyHash(sources[i], hashes[i]);
                TMP_FontAsset asset = LobbyUiResources.LoadFont((LobbyUiTokens.FontFace)i);
                Require(asset != null && asset.atlasPopulationMode == AtlasPopulationMode.Dynamic,
                    "Dynamic TMP 폰트 누락: " + sources[i]);
                Require(asset.sourceFontFile != null && AssetDatabase.GetAssetPath(asset.sourceFontFile) == sources[i],
                    "TMP 원본 참조 불일치: " + sources[i]);
                var importer = AssetImporter.GetAtPath(sources[i]) as TrueTypeFontImporter;
                Require(importer != null && importer.includeFontData, "빌드에 원본이 포함되지 않음: " + sources[i]);
                Require(asset.faceInfo.styleName == styles[i], "원본 폰트 굵기 불일치: " + asset.faceInfo.styleName);
                Require(asset.material != null && asset.material.shader != null && asset.atlasTextures.Length > 0,
                    "TMP Material/Atlas 누락: " + sources[i]);
            }

            VerifyLicense("Assets/UI/Fonts/OFL.txt", "Assets/StreamingAssets/ThirdPartyNotices/NotoSansKR-OFL.txt",
                "6a73f9541c2de74158c0e7cf6b0a58ef774f5a780bf191f2d7ec9cc53efe2bf2");
            VerifyLicense("Assets/UI/Fonts/BlackHanSans-OFL.txt", "Assets/StreamingAssets/ThirdPartyNotices/BlackHanSans-OFL.txt",
                "c324192c8b3a988bae45a9a7e4ac1258b684739003bda114e0523423440457c9");

            var tokens = new[] { LobbyUiTokens.CaptionS, LobbyUiTokens.BodyM, LobbyUiTokens.LabelL,
                LobbyUiTokens.HeadingM, LobbyUiTokens.DisplayL, LobbyUiTokens.HudNumberL, LobbyUiTokens.DisplayXL };
            string[] names = { "Caption/S", "Body/M", "Label/L", "Heading/M", "Display/L", "HUD Number/L", "Display/XL" };
            float[] sizes = { 16, 18, 22, 32, 44, 44, 64 };
            float[] lineHeights = { 22, 28, 28, 40, 52, 52, 72 };
            int[] weights = { 400, 400, 500, 700, 400, 700, 400 };
            int[] faces = { 0, 0, 1, 2, 3, 2, 3 };
            Require(tokens.Select(t => t.Name).Distinct().Count() == 7, "타입 토큰 이름이 중복됩니다.");
            for (int i = 0; i < tokens.Length; i++)
            {
                var token = tokens[i];
                Require(token.Name == names[i] && token.Size == sizes[i] && token.LineHeight == lineHeights[i] &&
                    token.Weight == weights[i] && (int)token.Face == faces[i], "타입 명세 불일치: " + names[i]);
                ValidateRenderedFace(token, LobbyUiResources.LoadFont(token.Face), FontStyles.Normal, (FontWeight)token.Weight);
            }

            TMP_FontAsset regular = LobbyUiResources.LoadFont(LobbyUiTokens.FontFace.NotoRegular);
            TMP_FontAsset medium = LobbyUiResources.LoadFont(LobbyUiTokens.FontFace.NotoMedium);
            TMP_FontAsset bold = LobbyUiResources.LoadFont(LobbyUiTokens.FontFace.NotoBold);
            foreach (TMP_FontAsset asset in new[] { regular, medium, bold })
            {
                Require(asset.fontWeightTable[4].regularTypeface == regular && asset.fontWeightTable[5].regularTypeface == medium &&
                    asset.fontWeightTable[7].regularTypeface == bold, "TMP 400/500/700 연결 불일치: " + asset.name);
            }
            ValidateRenderedFace(LobbyUiTokens.HeadingM, regular, FontStyles.Bold, FontWeight.Bold);
            ValidateRenderedFace(LobbyUiTokens.LabelL, regular, FontStyles.Normal, FontWeight.Medium);
            Debug.Log("[UI-FONTS] PASS: 원본 4종, OFL/배포 고지 2종, 타입 토큰 7개, 실제 Medium/Bold 렌더링.");
        }

        private static void ValidateRenderedFace(LobbyUiTokens.TypeStyle token, TMP_FontAsset source, FontStyles style, FontWeight weight)
        {
            GameObject root = new("FontFoundationProbe", typeof(RectTransform), typeof(Canvas));
            GameObject child = new("Text", typeof(RectTransform));
            child.transform.SetParent(root.transform, false);
            try
            {
                var text = child.AddComponent<TextMeshProUGUI>();
                text.font = source;
                text.fontStyle = style;
                text.fontWeight = weight;
                text.fontSize = token.Size;
                text.richText = false;
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.rectTransform.sizeDelta = new Vector2(1920, 200);
                text.text = "방 만들기 참가 준비 완료 승리 패배 GETOUT 0123456789";
                text.ForceMeshUpdate();
                TMP_FontAsset expected = LobbyUiResources.LoadFont(token.Face);
                int visible = 0;
                for (int i = 0; i < text.textInfo.characterCount; i++)
                {
                    TMP_CharacterInfo character = text.textInfo.characterInfo[i];
                    if (!character.isVisible) { continue; }
                    visible++;
                    Require(character.fontAsset == expected && character.character != '\u25A1',
                        "대체/합성 폰트 또는 누락 문자: " + token.Name + " / " + character.character);
                }
                Require(visible > 0, "표시된 문자가 없음: " + token.Name);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        private static void VerifyLicense(string source, string distribution, string hash)
        {
            VerifyHash(source, hash);
            VerifyHash(distribution, hash);
        }

        private static void VerifyHash(string path, string expected)
        {
            Require(File.Exists(path), "파일 누락: " + path);
            using var sha = SHA256.Create();
            using var stream = File.OpenRead(path);
            string actual = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
            Require(actual == expected, "원본 해시 불일치: " + path);
        }

        private static void Require(bool condition, string reason)
        {
            if (!condition) { throw new BuildFailedException("[UI-FONTS] " + reason); }
        }
    }
}
