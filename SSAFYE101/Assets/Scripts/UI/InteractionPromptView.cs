using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GetOut.UI
{
    /// <summary>승인된 공통 Prompt 표시. 제품 씬 생성·입력·게임 조건 판단은 S359 어댑터의 책임이다.</summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(120)] // 같은 프레임의 함정 결과 영역을 확인한 뒤 표시한다.
    public sealed class InteractionPromptView : MonoBehaviour
    {
        private readonly InteractionPromptPresentation _presentation = new();
        private IInteractionPromptSource _source;
        private bool _subscribed;
        private int _revision = -1;
        private RectTransform _panel;
        private CanvasGroup _surfaceGroup;
        private CanvasGroup _contentGroup;
        private RectTransform _content;
        private Image _keyBorder;
        private Image _keySurface;
        private TMP_Text _key;
        private TMP_Text _primary;
        private TMP_Text _secondary;
        private TMP_Text _hint;
        private RawImage _icon;
        private Image _track;
        private Image _fill;
        private Vector2 _anchor = new(.5f, .5f);
        private Vector2 _canvasSize;
        private Rect _safeArea;
        private Sprite _rounded;
        private Texture2D _success;
        private Texture2D _error;
        public Canvas HudCanvas { get; private set; }
        public string AccessibleText { get; private set; }
        public string AccessibleBinding { get; private set; }
        public bool ReduceMotion { get => _presentation.ReduceMotion; set => _presentation.ReduceMotion = value; }

        private void Awake() => Build();
        private void OnEnable() { Build(); Subscribe(); Refresh(); }
        private void OnDisable()
        {
            Unsubscribe();
            _presentation.Reset();
            AccessibleText = AccessibleBinding = string.Empty;
            if (_panel != null) _panel.gameObject.SetActive(false);
        }
        private void OnDestroy() => Unsubscribe();

        public void Bind(IInteractionPromptSource source)
        {
            Unsubscribe();
            _presentation.Reset();
            _source = source;
            Subscribe();
            Refresh();
            if (source == null && _panel != null) _panel.gameObject.SetActive(false);
        }
        public void SetAnchor(Vector2 normalizedViewportPoint)
        {
            _anchor = new Vector2(Mathf.Clamp01(normalizedViewportPoint.x), Mathf.Clamp01(normalizedViewportPoint.y));
            _canvasSize = Vector2.zero;
        }
        private void Subscribe()
        {
            if (_source == null || _subscribed || !isActiveAndEnabled) return;
            _source.Changed += Refresh;
            _source.Feedback += ShowFeedback;
            _subscribed = true;
        }
        private void Unsubscribe()
        {
            if (!_subscribed) return;
            _source.Changed -= Refresh;
            _source.Feedback -= ShowFeedback;
            _subscribed = false;
        }
        private void Refresh()
        {
            if (isActiveAndEnabled) _presentation.SetCurrent(_source?.CurrentSnapshot ?? default);
        }
        private void ShowFeedback(InteractionPromptSnapshot snapshot) => _presentation.ShowFeedback(snapshot);

        private void LateUpdate()
        {
            _presentation.Advance(Time.unscaledDeltaTime);
            bool showing = _presentation.Alpha > 0 && !HudFeedbackLayout.HasCentralFeedback(gameObject.scene.handle);
            _panel.gameObject.SetActive(showing);
            _surfaceGroup.alpha = _presentation.Alpha;
            _contentGroup.alpha = _presentation.ContentAlpha;
            var size = ((RectTransform)HudCanvas.transform).rect.size;
            if (_revision != _presentation.Revision || _canvasSize != size || _safeArea != Screen.safeArea)
            {
                _revision = _presentation.Revision;
                _canvasSize = size;
                _safeArea = Screen.safeArea;
                // Fade Out 동안 직전 콘텐츠를 유지하고 종료 시 접근성 문자열도 비운다.
                if (_presentation.Displayed.State != InteractionPromptState.Hidden) Render(_presentation.Displayed);
            }
            if (!showing)
            {
                AccessibleText = AccessibleBinding = string.Empty;
                _revision = -1; // 영역이 비면 최신 대상의 문구도 다시 복원한다.
            }
        }

        private void Render(InteractionPromptSnapshot snapshot)
        {
            AccessibleText = snapshot.AccessibleText;
            AccessibleBinding = snapshot.Binding;
            bool feedback = snapshot.State == InteractionPromptState.Complete || snapshot.State == InteractionPromptState.Error;
            bool hold = snapshot.State == InteractionPromptState.Hold || snapshot.State == InteractionPromptState.Interrupted;
            bool validProgress = snapshot.Progress01.HasValue && !float.IsNaN(snapshot.Progress01.Value) && !float.IsInfinity(snapshot.Progress01.Value);
            bool disabled = snapshot.State == InteractionPromptState.Disabled;
            _keyBorder.gameObject.SetActive(!feedback && !string.IsNullOrEmpty(snapshot.Binding));
            // 막힌 키는 <b>빨강</b>이다(디자인 결정 2026-09-19) — 회색은 「비활성」으로 읽혀 지금 왜 안 되는지를
            // 말해 주지 않았다. 바탕은 그대로 두고 테두리와 글자만 바꾼다: 키캡 모양이 흔들리지 않게.
            _keyBorder.color = disabled ? LobbyUiTokens.Error : LobbyUiTokens.InkNavy;
            _keySurface.color = LobbyUiTokens.WarmIvory;
            _key.color = disabled ? LobbyUiTokens.Error : LobbyUiTokens.InkNavy;
            _key.text = snapshot.Binding;
            _primary.text = snapshot.Primary;
            _primary.font = LobbyUiResources.LoadFont(feedback ? LobbyUiTokens.FontFace.NotoRegular : LobbyUiTokens.FontFace.NotoBold);
            _primary.color = snapshot.State == InteractionPromptState.Complete ? LobbyUiTokens.Success : LobbyUiTokens.WarmIvory;
            _secondary.text = snapshot.Secondary;
            _secondary.gameObject.SetActive(!string.IsNullOrEmpty(snapshot.Secondary));
            // 둘째 줄 — 용도 안내. 없는 대상이 대부분이라 줄 자체를 접고 패널 높이도 되돌린다.
            bool hasHint = !string.IsNullOrEmpty(snapshot.Hint);
            _hint.text = hasHint ? snapshot.Hint : string.Empty;
            _hint.gameObject.SetActive(hasHint);
            _icon.gameObject.SetActive(feedback);
            _icon.texture = snapshot.State == InteractionPromptState.Complete ? _success : _error;
            _track.gameObject.SetActive(hold && validProgress);
            float progress = validProgress ? Mathf.Clamp01(snapshot.Progress01.Value) : 0;
            _fill.gameObject.SetActive(progress > 0);
            _fill.rectTransform.anchorMax = new Vector2(progress, 1);

            Rect safe = CanvasSafeRect();
            float maxWidth = Mathf.Max(264, safe.width - 48);
            float keyWidth = Mathf.Clamp(_key.preferredWidth + 24, 40, Mathf.Min(360, maxWidth * .4f));
            float leadingWidth = feedback ? 24 : _keyBorder.gameObject.activeSelf ? keyWidth : 0;
            float leadingGap = leadingWidth > 0 ? 12 : 0;
            float textSpace = maxWidth - 24 - leadingWidth - leadingGap;
            float primaryWidth = Mathf.Min(_primary.preferredWidth + 1, textSpace);
            float textGap = string.IsNullOrEmpty(snapshot.Secondary) ? 0 : 4;
            float secondarySpace = Mathf.Max(0, textSpace - primaryWidth - textGap);
            if (_secondary.preferredWidth > secondarySpace && !string.IsNullOrEmpty(snapshot.ShortSecondary)) _secondary.text = snapshot.ShortSecondary;
            float secondaryWidth = Mathf.Min(_secondary.preferredWidth + 1, secondarySpace);
            float rowWidth = leadingWidth + leadingGap + primaryWidth + textGap + secondaryWidth;
            // 안내 줄은 키캡 아래가 아니라 패널 폭 전체를 쓴다 — 첫 줄이 짧아도 문장이 잘리지 않게 한다.
            float hintWidth = hasHint ? Mathf.Min(_hint.preferredWidth + 1, maxWidth - 24) : 0;
            float hintHeight = hasHint ? 24 : 0;
            float width = Mathf.Min(maxWidth, Mathf.Max(hold ? 264 : 24, Mathf.Max(rowWidth, hintWidth) + 24));
            float height = (hold ? 76 : 56) + hintHeight;
            _panel.sizeDelta = new Vector2(width, height);
            _content.sizeDelta = _panel.sizeDelta;
            float x = (width - rowWidth) * .5f;
            SetRect(_keyBorder.rectTransform, x, -8, keyWidth, 40);
            _keySurface.rectTransform.offsetMin = new Vector2(2, 2);
            _keySurface.rectTransform.offsetMax = new Vector2(-2, -2);
            SetRect(_icon.rectTransform, x, -16, 24, 24);
            x += leadingWidth + leadingGap;
            if (snapshot.SecondaryFirst)
            {
                SetRect(_secondary.rectTransform, x, -12, secondaryWidth, 32);
                SetRect(_primary.rectTransform, x + secondaryWidth + textGap, -12, primaryWidth, 32);
            }
            else
            {
                SetRect(_primary.rectTransform, x, -12, primaryWidth, 32);
                SetRect(_secondary.rectTransform, x + primaryWidth + textGap, -12, secondaryWidth, 32);
            }
            if (hasHint) SetRect(_hint.rectTransform, (width - hintWidth) * .5f, -44, hintWidth, 24);
            SetRect(_track.rectTransform, (width - 240) * .5f, -56 - hintHeight, 240, 12);
            // 내용 행 중심을 조준점 아래 96px에 유지하고 Hold 높이만 아래로 늘린다.
            Vector2 desired = new((_anchor.x - .5f) * _canvasSize.x, (_anchor.y - .5f) * _canvasSize.y - 68);
            _panel.anchoredPosition = new Vector2(Mathf.Clamp(desired.x, safe.xMin + width * .5f, safe.xMax - width * .5f),
                Mathf.Clamp(desired.y, safe.yMin + height, safe.yMax));
        }

        private Rect CanvasSafeRect()
        {
            float width = Mathf.Max(1, Screen.width), height = Mathf.Max(1, Screen.height);
            return Rect.MinMaxRect((_safeArea.xMin / width - .5f) * _canvasSize.x,
                (_safeArea.yMin / height - .5f) * _canvasSize.y,
                (_safeArea.xMax / width - .5f) * _canvasSize.x,
                (_safeArea.yMax / height - .5f) * _canvasSize.y);
        }

        private void Build()
        {
            if (HudCanvas != null) return;
            _rounded = Resources.Load<Sprite>(LobbyUiResources.PanelResourcePath);
            _success = LobbyUiResources.LoadUiIcon("prompt-success");
            _error = LobbyUiResources.LoadUiIcon("prompt-error");
            var canvasObject = new GameObject("InteractionPromptCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasObject.transform.SetParent(transform, false);
            HudCanvas = canvasObject.GetComponent<Canvas>();
            HudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            HudCanvas.sortingOrder = 12;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1;
            _panel = CreateRect("InteractionPrompt", canvasObject.transform);
            _panel.anchorMin = _panel.anchorMax = new Vector2(.5f, .5f);
            _panel.pivot = new Vector2(.5f, 1);
            AddImage(_panel, LobbyUiTokens.WithAlpha(LobbyUiTokens.InkNavy, .85f));
            _surfaceGroup = _panel.gameObject.AddComponent<CanvasGroup>();
            _surfaceGroup.blocksRaycasts = _surfaceGroup.interactable = false;
            _content = CreateRect("Content", _panel);
            _contentGroup = _content.gameObject.AddComponent<CanvasGroup>();
            _contentGroup.blocksRaycasts = _contentGroup.interactable = false;
            _keyBorder = AddImage(CreateRect("Keycap", _content), LobbyUiTokens.InkNavy);
            _keySurface = AddImage(CreateRect("KeySurface", _keyBorder.transform), LobbyUiTokens.WarmIvory);
            _keySurface.rectTransform.anchorMin = Vector2.zero;
            _keySurface.rectTransform.anchorMax = Vector2.one;
            _key = Label("Binding", _keySurface.transform, 16, LobbyUiTokens.FontFace.NotoRegular);
            _key.rectTransform.anchorMin = Vector2.zero;
            _key.rectTransform.anchorMax = Vector2.one;
            _key.rectTransform.offsetMin = new Vector2(10, 0);
            _key.rectTransform.offsetMax = new Vector2(-10, 0);
            _key.alignment = TextAlignmentOptions.Midline;
            _primary = Label("Primary", _content, 18, LobbyUiTokens.FontFace.NotoBold);
            _secondary = Label("Secondary", _content, LobbyUiTokens.CaptionS.Size, LobbyUiTokens.FontFace.NotoRegular);
            _secondary.color = LobbyUiTokens.WithAlpha(LobbyUiTokens.WarmIvory, .72f);
            _hint = Label("Hint", _content, LobbyUiTokens.CaptionS.Size, LobbyUiTokens.FontFace.NotoRegular);
            _hint.color = LobbyUiTokens.WithAlpha(LobbyUiTokens.WarmIvory, .64f);
            _hint.gameObject.SetActive(false);
            _icon = CreateRect("FeedbackIcon", _content).gameObject.AddComponent<RawImage>();
            _icon.raycastTarget = false;
            _track = AddImage(CreateRect("HoldTrack", _content), LobbyUiTokens.WithAlpha(LobbyUiTokens.WarmIvory, .32f));
            var fillRect = CreateRect("HoldFill", _track.transform);
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = fillRect.offsetMax = Vector2.zero;
            _fill = AddImage(fillRect, LobbyUiTokens.PlayfulYellow);
            _panel.gameObject.SetActive(false);
        }
        private static RectTransform CreateRect(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.sizeDelta = Vector2.zero;
            return rect;
        }
        private static void SetRect(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }
        private Image AddImage(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = _rounded;
            image.type = Image.Type.Sliced;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }
        private static TMP_Text Label(string name, Transform parent, float size, LobbyUiTokens.FontFace face)
        {
            var label = CreateRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = LobbyUiResources.LoadFont(face);
            label.fontSize = size;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.color = LobbyUiTokens.WarmIvory;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.richText = false;
            label.raycastTarget = false;
            return label;
        }
    }
}
