using System;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace GetOut.UI.Editor
{
    /// <summary>한영 화면의 실제 글꼴·고정 크기·잘림·버튼 규격을 검사한다. Scene은 저장하지 않는다.</summary>
    public static class LobbyUiTypographyValidator
    {
        [MenuItem("GetOut/UI/Validate Typography and Buttons")]
        public static void Validate()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Play Mode를 종료한 뒤 검사하세요.");
            foreach (bool korean in new[] { true, false })
            {
                GameObject root = new GameObject("TypographyValidation");
                try
                {
                    var controller = root.AddComponent<LobbyUiController>();
                    typeof(LobbyUiController).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                        .Invoke(controller, null);
                    object view = typeof(LobbyUiController).GetField("view", BindingFlags.Instance | BindingFlags.NonPublic)
                        .GetValue(controller);
                    if (view == null) throw new InvalidOperationException("UI 리소스를 먼저 준비하세요.");
                    if (!korean) Get<Button>(view, "LanguageButton").onClick.Invoke();
                    ValidateVisible(root);
                    Get<Button>(view, "ExitButton").onClick.Invoke();
                    ValidateVisible(root);
                    Get<Button>(view, "ExitCancelButton").onClick.Invoke();
                    Get<Button>(view, "JoinRoomButton").onClick.Invoke();
                    ValidateVisible(root);
                    Get<Button>(view, "JoinBackButton").onClick.Invoke();
                    Get<Button>(view, "CreateRoomButton").onClick.Invoke();
                    ValidateVisible(root);
                    Get<GameObject>(view, "RadialWheel").SetActive(true);
                    ValidateVisible(root);
                    Get<GameObject>(view, "RadialWheel").SetActive(false);
                    controller.PresentCountdownTick(5);
                    ValidateVisible(root);
                    controller.PresentGameSceneTransitionRequested();
                    ValidateVisible(root);
                }
                finally { UnityEngine.Object.DestroyImmediate(root); }
            }
            Debug.Log("[UI-103] PASS: 7개 화면/Overlay × 한영, 실제 글꼴·고정 크기·줄바꿈·버튼 규격.");
        }

        public static void ValidateVisible(GameObject root)
        {
            Canvas.ForceUpdateCanvases();
            foreach (TMP_Text label in root.GetComponentsInChildren<TMP_Text>())
            {
                Require(!label.enableAutoSizing, "Auto Size 금지: " + label.name);
                LobbyUiTokens.TypeStyle token = FindToken(label);
                Require(label.font == LobbyUiResources.LoadFont(token.Face), "폰트 토큰 불일치: " + label.name);
                Require(label.fontStyle == FontStyles.Normal, "합성 스타일 금지: " + label.name);
                if (string.IsNullOrWhiteSpace(label.text)) continue;
                label.ForceMeshUpdate();
                for (int c = 0; c < label.textInfo.characterCount; c++)
                {
                    var character = label.textInfo.characterInfo[c];
                    if (!character.isVisible) continue;
                    Require(character.fontAsset == label.font, "실제 렌더링 굵기/폰트 불일치: " + label.name);
                }
                // 닉네임·방 이름은 사용자 입력이다. 시스템 상태와 달리 한 줄 말줄임을 허용한다.
                if (label.overflowMode == TextOverflowModes.Ellipsis) continue;
                Rect bounds = label.rectTransform.rect;
                Vector2 preferred = label.GetPreferredValues(label.text, bounds.width, float.PositiveInfinity);
                Require(preferred.y <= bounds.height + 1f,
                    $"세로 잘림: {label.name} ({preferred.y:0.0}>{bounds.height:0.0}) {label.text}");
                // Overflow 모드에서도 넘친 텍스트를 통과시키지 않는다.
                for (int i = 0; i < label.textInfo.lineCount; i++)
                {
                    Require(label.textInfo.lineInfo[i].length <= bounds.width + 1f,
                        "가로 잘림: " + label.name + " " + label.text);
                }
                var button = label.GetComponentInParent<Button>();
                if (button == null) continue;
                Require(label.textInfo.lineCount == 1, "버튼 두 줄 금지: " + label.text);
                Rect buttonRect = ((RectTransform)button.transform).rect;
                if (token.Name == LobbyUiTokens.DisplayL.Name) continue;
                Require(token.Name == LobbyUiTokens.LabelL.Name, "버튼 Label/L 누락: " + label.text);
                if (Mathf.Approximately(buttonRect.width, 40f) && Mathf.Approximately(buttonRect.height, 40f))
                {
                    Require(button.name is "Button_Copy" or "Button_Settings" or "Button_Leave",
                        "승인되지 않은 아이콘 버튼 규격: " + button.name);
                    Require(Mathf.Approximately(bounds.width, buttonRect.width),
                        "아이콘 버튼 Glyph 영역 불일치: " + button.name);
                    continue;
                }
                Require(Mathf.Approximately(buttonRect.height, LobbyUiTokens.ButtonHeight) &&
                    buttonRect.width >= LobbyUiTokens.ButtonMinWidth, "버튼 규격 불일치: " + button.name);
                Require(Mathf.Approximately(bounds.width, buttonRect.width - LobbyUiTokens.ButtonPadding * 2),
                    "버튼 좌우 Padding 불일치: " + button.name);
            }
        }

        private static LobbyUiTokens.TypeStyle FindToken(TMP_Text label)
        {
            var tokens = new[] { LobbyUiTokens.CaptionS, LobbyUiTokens.BodyM, LobbyUiTokens.LabelL,
                LobbyUiTokens.HeadingM, LobbyUiTokens.DisplayL, LobbyUiTokens.HudNumberL,
                LobbyUiTokens.DisplayXL, LobbyUiTokens.CountdownNumber };
            foreach (var token in tokens)
                if (Mathf.Approximately(label.fontSize, token.Size) && label.font == LobbyUiResources.LoadFont(token.Face))
                    return token;
            throw new InvalidOperationException("승인되지 않은 글자 크기/폰트: " + label.name);
        }

        private static T Get<T>(object view, string name) => (T)view.GetType().GetProperty(name).GetValue(view);
        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("[UI-103] " + message);
        }
    }
}
