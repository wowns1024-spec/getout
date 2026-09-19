using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GetOut.UI
{
    /// <summary>현재 목표와 탈출 공지 표시 전용. 제품 진입·확정 상태·Localization 연결은 S371에서 담당한다.</summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(100)] // 상단 공지의 실제 하단을 후순위 공지보다 먼저 게시한다.
    public sealed class EscapeObjectiveHudView : MonoBehaviour
    {
        private readonly HashSet<string> _seenNotices = new();
        private IEscapeObjectiveHudSource _source;
        private EscapeObjectiveHudSnapshot _snapshot;
        private string _context;
        private bool _hasContext, _subscribed, _dirty = true, _transition, _noticeReduced;
        private double _started;
        private Vector2 _size;
        private Rect _safeArea;
        private RectTransform _root, _objective, _banner, _category, _accent;
        private TMP_Text _objectiveLabel, _oldObjective, _newObjective, _noticeTitle, _noticeDetail, _categoryLabel;
        private RawImage _exitIcon;
        private CanvasGroup _bannerGroup;
        private Sprite _rounded;
        private int? _layoutScene;
        public Canvas HudCanvas { get; private set; }
        public bool NoticeVisible => _banner != null && _banner.gameObject.activeInHierarchy;
        public float NoticeAlpha => _bannerGroup == null ? 0 : _bannerGroup.alpha;
        public double NoticeAge => Time.unscaledTimeAsDouble - _started;
        public float ObjectiveBlend { get; private set; } = 1;
        public string AccessibleText { get; private set; } = string.Empty;

        private void Awake() => Build();
        private void OnEnable() { Build(); Subscribe(); Refresh(); }
        private void OnDisable() { Unsubscribe(); _transition = false; _root.gameObject.SetActive(false); AccessibleText = string.Empty; ReleaseLayout(); }
        private void OnDestroy()
        {
            Unsubscribe();
            ReleaseLayout();
            // 컴포넌트만 재생성해도 자신이 만든 Canvas가 남아 HUD를 중복 표시하지 않는다.
            if (HudCanvas != null) Destroy(HudCanvas.gameObject);
        }
        public void Bind(IEscapeObjectiveHudSource source)
        {
            if (ReferenceEquals(source, _source)) { Refresh(); return; }
            Unsubscribe(); _source = source; Subscribe(); Refresh();
        }
        private void Subscribe()
        {
            if (_source == null || _subscribed || !isActiveAndEnabled) return;
            _source.Changed += Refresh; _subscribed = true;
        }
        private void Unsubscribe()
        {
            if (!_subscribed) return;
            _source.Changed -= Refresh; _subscribed = false;
        }
        private void Refresh()
        {
            _snapshot = _source?.CurrentSnapshot; _dirty = true;
            if (_snapshot == null) { Hide(); return; }
            if (!_hasContext || _context != _snapshot.ContextId)
            {
                _hasContext = true; _context = _snapshot.ContextId;
                _seenNotices.Clear(); _transition = false;
            }
            bool fresh = !string.IsNullOrEmpty(_snapshot.EscapeNoticeId) && _seenNotices.Add(_snapshot.EscapeNoticeId);
            if (fresh)
            {
                _transition = _snapshot.Visible && isActiveAndEnabled && _snapshot.RequestEscapeNotice && !string.IsNullOrWhiteSpace(_snapshot.NoticeTitle);
                _started = Time.unscaledTimeAsDouble; _noticeReduced = _snapshot.ReduceMotion;
            }
            if (!_snapshot.Visible) Hide();
        }
        private void Hide() { _transition = false; _root.gameObject.SetActive(false); AccessibleText = string.Empty; ReleaseLayout(); }
        private void ReleaseLayout()
        {
            if (_layoutScene.HasValue) HudFeedbackLayout.Release(_layoutScene.Value, this);
            _layoutScene = null;
        }
        private void PublishLayout()
        {
            int scene = gameObject.scene.handle;
            if (_layoutScene != scene) { ReleaseLayout(); _layoutScene = scene; }
            HudFeedbackLayout.SetTopNotice(scene, this, NoticeVisible ? _banner.anchoredPosition.y - _banner.rect.height : (float?)null);
        }
        private void LateUpdate()
        {
            if (_snapshot?.Visible != true) return;
            var size = ((RectTransform)HudCanvas.transform).rect.size;
            bool layoutChanged = _dirty || size != _size || _safeArea != Screen.safeArea;
            if (!layoutChanged && !_transition) { PublishLayout(); return; }
            bool previouslyTarget = ObjectiveBlend > 0, previouslyNotice = NoticeVisible;
            if (layoutChanged)
            {
                _dirty = false; _size = size; _safeArea = Screen.safeArea;
                _root.gameObject.SetActive(true);
                _root.offsetMin = new Vector2(_safeArea.xMin / Mathf.Max(1, Screen.width) * size.x, _safeArea.yMin / Mathf.Max(1, Screen.height) * size.y);
                _root.offsetMax = new Vector2((_safeArea.xMax / Mathf.Max(1, Screen.width) - 1) * size.x, (_safeArea.yMax / Mathf.Max(1, Screen.height) - 1) * size.y);
                Layout();
            }
            double age = NoticeAge;
            if (_transition && age >= EscapeNoticeMotion.EndAt(_noticeReduced)) _transition = false;
            ObjectiveBlend = _transition ? EscapeNoticeMotion.ObjectiveBlend(age, _noticeReduced) : 1;
            _banner.gameObject.SetActive(_transition && age < EscapeNoticeMotion.BannerEndAt(_noticeReduced));
            _bannerGroup.alpha = _transition ? EscapeNoticeMotion.Alpha(age, _noticeReduced) : 0;
            // 도중에 동작 줄이기를 켜면 위치 이동은 즉시 제거하되 1회성 공지를 다시 시작하지 않는다.
            float slide = _snapshot.ReduceMotion ? 0 : EscapeNoticeMotion.Slide(age, _noticeReduced);
            _banner.anchoredPosition = new Vector2(0, -144 + slide);
            PublishLayout();
            _oldObjective.gameObject.SetActive(ObjectiveBlend < 1);
            _newObjective.gameObject.SetActive(ObjectiveBlend > 0);
            _oldObjective.alpha = 1 - ObjectiveBlend; _newObjective.alpha = ObjectiveBlend;
            if (layoutChanged || previouslyTarget != (ObjectiveBlend > 0) || previouslyNotice != NoticeVisible)
            {
                AccessibleText = _objective.gameObject.activeSelf ? _snapshot.ObjectiveLabel + ": " + (ObjectiveBlend > 0 ? _snapshot.ObjectiveText : _oldObjective.text) : string.Empty;
                if (NoticeVisible) AccessibleText += "\n" + _snapshot.NoticeCategory + " " + _snapshot.NoticeTitle + " " + _snapshot.NoticeDetail;
            }
        }
        private void Layout()
        {
            var s = _snapshot;
            _objective.gameObject.SetActive(s.ShowObjective && !string.IsNullOrWhiteSpace(s.ObjectiveText));
            _objectiveLabel.text = s.ObjectiveLabel; _newObjective.text = s.ObjectiveText;
            _oldObjective.text = string.IsNullOrEmpty(s.ObjectiveDuringNotice) ? s.ObjectiveText : s.ObjectiveDuringNotice;
            float maxWidth = Mathf.Min(640, _root.rect.width * .44f);
            float width = Mathf.Clamp(Mathf.Max(_newObjective.preferredWidth, _oldObjective.preferredWidth) + 36, 452, maxWidth);
            Set(_objective, 28, -28, width, 76);
            Set(_objectiveLabel.rectTransform, 16, -6, width - 32, 26);
            Set(_oldObjective.rectTransform, 16, -37, width - 32, 30);
            Set(_newObjective.rectTransform, 16, -37, width - 32, 30);
            _noticeTitle.text = s.NoticeTitle; _noticeDetail.text = s.NoticeDetail; _categoryLabel.text = s.NoticeCategory;
            _exitIcon.texture = LobbyUiResources.LoadUiIcon(string.IsNullOrEmpty(s.NoticeIcon) ? "escape-hud-exit" : s.NoticeIcon);
            bool category = !string.IsNullOrEmpty(s.NoticeCategory); _category.gameObject.SetActive(category);
            float categoryWidth = category ? _categoryLabel.preferredWidth + 20 : 0;
            float lead = 68;
            float headlineWidth = (category ? categoryWidth + 12 : 0) + _noticeTitle.preferredWidth;
            float bannerWidth = Mathf.Clamp(Mathf.Max(headlineWidth, _noticeDetail.preferredWidth) + lead + 24, 640, 800);
            Set(_banner, 0, -144, bannerWidth, 106);
            Set(_accent, 8, 0, bannerWidth - 16, 3);
            Set(_exitIcon.rectTransform, 24, -21, 32, 32);
            Set(_category, lead, -16, categoryWidth, 34);
            Set(_noticeTitle.rectTransform, lead + (category ? categoryWidth + 12 : 0), -12,
                bannerWidth - lead - (category ? categoryWidth + 12 : 0) - 24, 38);
            Set(_noticeDetail.rectTransform, lead, -64, bannerWidth - lead - 24, 28);
        }
        private void Build()
        {
            if (HudCanvas != null) return;
            _rounded = Resources.Load<Sprite>(LobbyUiResources.PanelResourcePath);
            var go = new GameObject("EscapeObjectiveHudCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false); HudCanvas = go.GetComponent<Canvas>();
            HudCanvas.renderMode = RenderMode.ScreenSpaceOverlay; HudCanvas.sortingOrder = 14;
            var scaler = go.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 1;
            _root = Rect("EscapeObjectiveHud", go.transform); Stretch(_root);
            _objective = Rect("CurrentObjective", _root); Surface(_objective, LobbyUiTokens.WithAlpha(LobbyUiTokens.InkNavy, .78f));
            _objectiveLabel = Label("ObjectiveLabel", _objective, 16); _objectiveLabel.color = LobbyUiTokens.WithAlpha(LobbyUiTokens.WarmIvory, .72f);
            _oldObjective = Label("PreviousObjective", _objective, 18); _newObjective = Label("CurrentObjectiveText", _objective, 18);
            _oldObjective.overflowMode = _newObjective.overflowMode = TextOverflowModes.Ellipsis;
            _banner = Rect("EscapeNotice", _root); _banner.anchorMin = _banner.anchorMax = _banner.pivot = new Vector2(.5f, 1);
            Surface(_banner, LobbyUiTokens.WithAlpha(LobbyUiTokens.InkNavy, .9f));
            _bannerGroup = _banner.gameObject.AddComponent<CanvasGroup>(); _bannerGroup.blocksRaycasts = _bannerGroup.interactable = false;
            _accent = Rect("EscapeNoticeAccent", _banner); Surface(_accent, LobbyUiTokens.PlayfulYellow);
            _exitIcon = Rect("EscapeExitIcon", _banner).gameObject.AddComponent<RawImage>();
            _exitIcon.texture = LobbyUiResources.LoadUiIcon("escape-hud-exit"); _exitIcon.raycastTarget = false;
            _category = Rect("EscapeNoticeCategory", _banner); Surface(_category, LobbyUiTokens.PlayfulYellow);
            _categoryLabel = Label("EscapeCategoryLabel", _category, 16, true); Stretch(_categoryLabel.rectTransform);
            _categoryLabel.color = LobbyUiTokens.InkNavy; _categoryLabel.alignment = TextAlignmentOptions.Center;
            _noticeTitle = Label("EscapeNoticeTitle", _banner, 24, true);
            _noticeDetail = Label("EscapeNoticeDetail", _banner, 16);
            _noticeDetail.color = LobbyUiTokens.WithAlpha(LobbyUiTokens.WarmIvory, .8f);
            _root.gameObject.SetActive(false);
        }
        private static RectTransform Rect(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1); return rect;
        }
        private static void Set(RectTransform rect, float x, float y, float width, float height)
        { rect.anchoredPosition = new Vector2(x, y); rect.sizeDelta = new Vector2(width, height); }
        private static void Stretch(RectTransform rect)
        { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
        private Image Surface(RectTransform rect, Color color)
        { var image = rect.gameObject.AddComponent<Image>(); image.sprite = _rounded; image.type = Image.Type.Sliced; image.color = color; image.raycastTarget = false; return image; }
        private static TMP_Text Label(string name, Transform parent, float size, bool bold = false)
        {
            var label = Rect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = LobbyUiResources.LoadFont(bold ? LobbyUiTokens.FontFace.NotoBold : LobbyUiTokens.FontFace.NotoRegular);
            label.fontSize = size; label.color = LobbyUiTokens.WarmIvory; label.alignment = TextAlignmentOptions.MidlineLeft;
            label.richText = false; label.raycastTarget = false; label.textWrappingMode = TextWrappingModes.NoWrap; return label;
        }
    }
}
