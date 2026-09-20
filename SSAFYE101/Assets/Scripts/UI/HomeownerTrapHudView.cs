using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GetOut.UI
{
    /// <summary>집주인 함정 표시 전용. 제품 생성·입력·월드 모델·Host 판정 연결은 S362에서 담당한다.</summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(110)] // 탈출 공지 배치 이후, 일반 Prompt 표시 이전에 영역을 게시한다.
    public sealed class HomeownerTrapHudView : MonoBehaviour
    {
        private sealed class Slot
        {
            public RectTransform Root, Content, Arrow;
            public LobbyRadialSegmentGraphic Fill, Border;
            public RawImage Icon;
            public TMP_Text Name, Count;
        }
        private readonly List<Slot> _slots = new();
        private IHomeownerTrapHudSource _source;
        private bool _subscribed, _dirty = true;
        private HomeownerTrapHudSnapshot _snapshot;
        private RectTransform _root, _strip, _selection, _micro, _notice, _wheel, _wheelOverlay;
        private CanvasGroup _stripGroup;
        private int? _presentationScene;
        private TMP_Text _name, _quantity, _availability, _role, _cableQuantity, _selectionHint;
        private TMP_Text _selectionKey, _actionKey, _action, _detail, _percent, _noticeTitle, _noticeDetail;
        private TMP_Text _centerName, _centerCount, _centerStatus, _release, _cancel, _wheelKey;
        private RawImage _trapIcon, _cableIcon, _roleIcon, _statusIcon, _noticeIcon;
        private LobbyRadialSegmentGraphic _progress, _track;
        private Sprite _rounded;
        private Vector2 _size;
        private Rect _safeArea;
        private long _feedbackId = long.MinValue;
        private double _feedbackEndsAt;
        public Canvas HudCanvas { get; private set; }
        public bool WheelVisible => _snapshot?.ShowWheel == true && isActiveAndEnabled;
        public bool SuppressCrosshair => WheelVisible;
        public float NonessentialHudAlpha => WheelVisible ? TrapWheelPresentation.NonessentialAlpha : 1;
        public string AccessibleText { get; private set; } = string.Empty;

        private void Awake() => Build();
        private void OnEnable() { Build(); Subscribe(); Refresh(); }
        private void OnDisable() { Unsubscribe(); ReleasePresentation(); _root.gameObject.SetActive(false); AccessibleText = string.Empty; }
        private void OnDestroy() { Unsubscribe(); ReleasePresentation(); }
        private void ReleasePresentation()
        {
            if (_presentationScene.HasValue)
            {
                TrapWheelPresentation.SetOpen(_presentationScene.Value, this, false);
                HudFeedbackLayout.Release(_presentationScene.Value, this);
            }
            _presentationScene = null;
        }
        private void PublishPresentation()
        {
            int scene = gameObject.scene.handle;
            if (_presentationScene != scene) { ReleasePresentation(); _presentationScene = scene; }
            TrapWheelPresentation.SetOpen(scene, this, WheelVisible);
            HudFeedbackLayout.SetCentralFeedback(scene, this, isActiveAndEnabled && _snapshot?.Visible == true && ShowMicro());
        }
        public void Bind(IHomeownerTrapHudSource source)
        {
            Unsubscribe(); _feedbackId = long.MinValue; _source = source; Subscribe(); Refresh();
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
            _snapshot = _source?.CurrentSnapshot;
            if (_snapshot != null && _feedbackId != _snapshot.FeedbackId)
            {
                _feedbackId = _snapshot.FeedbackId;
                float duration = _snapshot.FeedbackDurationSeconds;
                _feedbackEndsAt = Time.unscaledTimeAsDouble + (float.IsNaN(duration) || float.IsInfinity(duration) ? 0 : Mathf.Max(0, duration));
            }
            PublishPresentation();
            _dirty = true;
            if (_snapshot?.Visible != true) { _root.gameObject.SetActive(false); AccessibleText = string.Empty; }
        }
        private void LateUpdate()
        {
            // 씬 이동도 이전 씬의 표시 소유권을 남기지 않는다. 객체 탐색·할당은 하지 않는다.
            PublishPresentation();
            _notice.anchoredPosition = new Vector2(0, HudFeedbackLayout.TrapNoticeTop(gameObject.scene.handle));
            if (Time.unscaledTimeAsDouble >= _feedbackEndsAt)
            {
                _notice.gameObject.SetActive(false);
                if (_snapshot?.State == HomeownerTrapHudState.Cancelled) _micro.gameObject.SetActive(false);
            }
            var size = ((RectTransform)HudCanvas.transform).rect.size;
            if (!_dirty && size == _size && _safeArea == Screen.safeArea) return;
            _dirty = false; _size = size; _safeArea = Screen.safeArea;
            _root.gameObject.SetActive(_snapshot?.Visible == true);
            if (_snapshot?.Visible != true) return;
            // 실제 카메라 viewport는 연결 어댑터가 별도 Canvas로 제한한다. 일반 전체 화면 Safe Area를 보존한다.
            _root.offsetMin = new Vector2(_safeArea.xMin / Mathf.Max(1, Screen.width) * size.x, _safeArea.yMin / Mathf.Max(1, Screen.height) * size.y);
            _root.offsetMax = new Vector2((_safeArea.xMax / Mathf.Max(1, Screen.width) - 1) * size.x, (_safeArea.yMax / Mathf.Max(1, Screen.height) - 1) * size.y);
            AccessibleText = _snapshot.AccessibleText ?? string.Empty;
            RenderStrip(); RenderWheel(); RenderFeedback();
        }
        public int CandidateAt(Vector2 localWheelPoint) => _snapshot?.ShowWheel != true ? -1 :
            HomeownerTrapRadialLayout.HitTest(localWheelPoint, _snapshot.Items.Count, _snapshot.WheelAnchorIndex);
        public Vector2 WheelScreenCenter => RectTransformUtility.WorldToScreenPoint(HudCanvas.worldCamera, _wheel.position);
        public int CandidateAtScreenPoint(Vector2 point) =>
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_wheel, point, HudCanvas.worldCamera, out var local)
                ? CandidateAt(local) : -1;

        private void RenderStrip()
        {
            var s = _snapshot;
            bool valid = s.Items != null && s.SelectedIndex >= 0 && s.SelectedIndex < s.Items.Count;
            HomeownerTrapHudItem item = valid ? s.Items[s.SelectedIndex] : default;
            _name.text = valid ? item.Name : s.EmptyLabel;
            _quantity.text = valid ? item.Quantity : string.Empty;
            _availability.text = valid ? item.Availability : string.Empty;
            _trapIcon.gameObject.SetActive(valid);
            if (valid) _trapIcon.texture = Icon(item);
            float details = Mathf.Max(70, Mathf.Max(_name.preferredWidth, Mathf.Max(_quantity.preferredWidth, _availability.preferredWidth))) + 4;
            bool showSelection = s.Items?.Count > 1 && !string.IsNullOrEmpty(s.SelectionBinding);
            _selection.gameObject.SetActive(showSelection);
            _selectionHint.text = s.SelectionHint;
            float bindingWidth = Key(_selectionKey, s.SelectionBinding, false);
            Set(_selectionHint.rectTransform, bindingWidth + 12, 0, _selectionHint.preferredWidth, 40);
            float selectWidth = showSelection ? bindingWidth + 12 + _selectionHint.preferredWidth + 16 : 0;
            float iconWidth = valid ? 64 : 0;
            float width = selectWidth + iconWidth + details;
            Set(_strip, -48, 44, width, 124);
            Set(_selection, 0, -55, selectWidth, 40);
            Set(_trapIcon.rectTransform, selectWidth, -47, 56, 56);
            Set(_name.rectTransform, selectWidth + iconWidth, -26, details, 22);
            Set(_quantity.rectTransform, selectWidth + iconWidth, -56, details, 35);
            Set(_availability.rectTransform, selectWidth + iconWidth, -95, details, 26);
            _role.text = s.RoleLabel;
            _cableQuantity.text = s.CableTieQuantity;
            float roleWidth = _role.preferredWidth;
            float cableWidth = _cableQuantity.preferredWidth;
            float secondary = roleWidth + cableWidth + 96;
            Set(_roleIcon.rectTransform, Mathf.Max(0, width - secondary), 9, 20, 20);
            Set(_role.rectTransform, Mathf.Max(0, width - secondary) + 26, 9, roleWidth, 22);
            Set(_cableIcon.rectTransform, width - cableWidth - 42, 9, 24, 24);
            Set(_cableQuantity.rectTransform, width - cableWidth, 9, cableWidth, 22);
            _cableIcon.gameObject.SetActive(!string.IsNullOrEmpty(s.CableTieQuantity));
            _stripGroup.alpha = NonessentialHudAlpha;
        }
        private void RenderWheel()
        {
            var s = _snapshot; _wheelOverlay.gameObject.SetActive(s.ShowWheel);
            if (!s.ShowWheel) return;
            int count = s.Items.Count;
            EnsureSlots(count);
            for (int i = 0; i < _slots.Count; i++)
            {
                var slot = _slots[i]; slot.Root.gameObject.SetActive(i < count); if (i >= count) continue;
                HomeownerTrapRadialLayout.GetAngles(count, s.WheelAnchorIndex, i, out float angle, out float span);
                bool selected = i == s.CandidateIndex;
                Vector2 direction = new(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                slot.Root.anchoredPosition = selected ? direction * 24 : Vector2.zero;
                slot.Fill.Configure(angle - span / 2, angle + span / 2, 128, 288, LobbyUiTokens.WithAlpha(LobbyUiTokens.InkNavy, .81f));
                slot.Border.Configure(angle - span / 2, angle + span / 2, 126, 290, selected ? LobbyUiTokens.PlayfulYellow : LobbyUiTokens.WithAlpha(LobbyUiTokens.WarmIvory, .78f), true, !selected);
                bool compact = count >= 6;
                float contentWidth = compact ? 144 : 180;
                slot.Content.sizeDelta = new Vector2(contentWidth, compact ? 132 : 172);
                slot.Content.anchoredPosition = compact ? direction * 208 + Vector2.up * 64 :
                    direction * 220 + new Vector2(0, direction.y < -.5f ? 92 : 80);
                float iconSize = compact ? 64 : 72;
                Set(slot.Icon.rectTransform, (contentWidth - iconSize) * .5f, 0, iconSize, iconSize);
                slot.Name.enableAutoSizing = compact; slot.Name.fontSizeMin = 16; slot.Name.fontSizeMax = compact ? 20 : 22;
                slot.Name.fontSize = compact ? 20 : 22; slot.Count.fontSize = compact ? 20 : 22;
                Set(slot.Name.rectTransform, 0, compact ? -68 : -78, contentWidth, compact ? 32 : 36);
                Set(slot.Count.rectTransform, 0, compact ? -98 : -118, contentWidth, compact ? 34 : 58);
                slot.Icon.texture = Icon(s.Items[i]); slot.Name.text = s.Items[i].Name; slot.Count.text = s.Items[i].Quantity;
                slot.Name.color = selected ? LobbyUiTokens.PlayfulYellow : LobbyUiTokens.WarmIvory;
                slot.Arrow.gameObject.SetActive(selected);
                // 측면 후보는 중앙 제목 아래 빈 공간을 사용해 중앙 이름과 조각 이름을 모두 보존한다.
                slot.Arrow.anchoredPosition = direction * 94 + (Mathf.Abs(direction.x) > .5f ? new Vector2(0, -44) : Vector2.zero);
                slot.Arrow.localRotation = Quaternion.Euler(0, 0, angle - 90);
            }
            bool candidate = s.CandidateIndex >= 0 && s.CandidateIndex < count;
            _centerName.text = candidate ? s.Items[s.CandidateIndex].Name : s.SelectionHint;
            _centerCount.text = candidate ? s.Items[s.CandidateIndex].Quantity : string.Empty;
            _centerStatus.text = candidate ? s.Items[s.CandidateIndex].Availability : s.CancelHint;
            _release.text = s.ReleaseHint; _cancel.text = s.CancelHint;
            float key = Key(_wheelKey, s.SelectionBinding, false);
            float full = key + 12 + _release.preferredWidth;
            Set((RectTransform)_wheelKey.transform.parent, -full / 2, -320, key, 40);
            Set(_release.rectTransform, -full / 2 + key + 12, -320, _release.preferredWidth, 40);
            Set(_cancel.rectTransform, -210, -368, 420, 28);
        }
        private bool ShowMicro()
        {
            var s = _snapshot;
            return s != null && s.State != HomeownerTrapHudState.Idle &&
                s.State != HomeownerTrapHudState.PlacementComplete && s.State != HomeownerTrapHudState.RecoveryComplete &&
                !s.ShowWheel && (s.State != HomeownerTrapHudState.Cancelled || Time.unscaledTimeAsDouble < _feedbackEndsAt);
        }
        private void RenderFeedback()
        {
            var s = _snapshot;
            bool complete = s.State == HomeownerTrapHudState.PlacementComplete || s.State == HomeownerTrapHudState.RecoveryComplete;
            bool hold = s.State == HomeownerTrapHudState.Placing || s.State == HomeownerTrapHudState.Recovering;
            bool blocked = s.State == HomeownerTrapHudState.PlacementBlocked || s.State == HomeownerTrapHudState.RecoveryBlocked;
            bool feedbackAlive = Time.unscaledTimeAsDouble < _feedbackEndsAt;
            bool micro = ShowMicro();
            _micro.gameObject.SetActive(micro); _notice.gameObject.SetActive(complete && !s.ShowWheel && feedbackAlive);
            _noticeTitle.text = s.ActionLabel; _noticeDetail.text = s.DetailLabel;
            float noticeWidth = Mathf.Max(_noticeTitle.preferredWidth, _noticeDetail.preferredWidth) + 72;
            Set(_notice, 0, HudFeedbackLayout.TrapNoticeTop(gameObject.scene.handle), noticeWidth, 64);
            Set(_noticeTitle.rectTransform, 52, -4, noticeWidth - 64, 28);
            Set(_noticeDetail.rectTransform, 52, -33, noticeWidth - 64, 22);
            if (!micro) return;
            _action.text = s.ActionLabel;
            _action.color = blocked ? (s.State == HomeownerTrapHudState.RecoveryBlocked ? LobbyUiTokens.Warning : LobbyUiTokens.Error) : LobbyUiTokens.WarmIvory;
            _detail.text = s.DetailLabel;
            if (_detail.preferredWidth > 180 && !string.IsNullOrEmpty(s.ShortDetailLabel)) _detail.text = s.ShortDetailLabel;
            _detail.color = LobbyUiTokens.WithAlpha(LobbyUiTokens.WarmIvory, .8f);
            bool showProgress = hold && s.DisplayProgress.HasValue;
            _track.gameObject.SetActive(showProgress); _progress.gameObject.SetActive(showProgress); _percent.gameObject.SetActive(showProgress);
            if (showProgress)
            {
                _track.Configure(0, 360, 14, 17, LobbyUiTokens.WithAlpha(LobbyUiTokens.WarmIvory, .25f));
                _progress.Configure(90 - s.DisplayProgress.Value * 360, 90, 14, 17, LobbyUiTokens.PlayfulYellow);
                _percent.text = s.ProgressLabel;
            }
            bool warning = s.State == HomeownerTrapHudState.RecoveryBlocked;
            bool available = s.State == HomeownerTrapHudState.PlacementAvailable;
            _statusIcon.gameObject.SetActive(warning || available);
            _statusIcon.texture = LobbyUiResources.LoadUiIcon(warning ? "trap-hud-warning" : "trap-hud-success");
            _statusIcon.color = warning ? LobbyUiTokens.Warning : LobbyUiTokens.Success;
            float key = Key(_actionKey, s.ActionBinding, blocked);
            float iconStart = key > 0 ? key + 20 : 10;
            float lead = iconStart + (showProgress ? 46 : warning || available ? 36 : 0);
            float width = Mathf.Max(180, lead + Mathf.Max(_action.preferredWidth, _detail.preferredWidth) + 12);
            Set(_micro, 0, -68, width, 70);
            Set(_action.rectTransform, lead, -5, width - lead - 8, 30);
            Set((RectTransform)_actionKey.transform.parent, 10, -21, key, 28);
            Set(_detail.rectTransform, lead, -35, width - lead - 8, 32);
            Set(_statusIcon.rectTransform, iconStart, -23, 24, 24);
            Set(_track.rectTransform, iconStart + 17, -35, 34, 34);
            Set(_progress.rectTransform, iconStart + 17, -35, 34, 34);
            _percent.fontSize = 12;
            Set(_percent.rectTransform, iconStart, -18, 34, 34);
        }
        private float Key(TMP_Text label, string text, bool disabled)
        {
            label.text = text ?? string.Empty;
            var rect = (RectTransform)label.transform.parent;
            rect.gameObject.SetActive(!string.IsNullOrEmpty(text));
            float width = string.IsNullOrEmpty(text) ? 0 : Mathf.Max(label == _actionKey ? 32 : 40, label.preferredWidth + 24);
            rect.sizeDelta = new Vector2(width, rect.sizeDelta.y);
            rect.GetComponent<Image>().color = disabled ? LobbyUiTokens.DisabledBorder : LobbyUiTokens.WarmIvory;
            label.color = disabled ? LobbyUiTokens.DisabledSurface : LobbyUiTokens.WarmIvory;
            return width;
        }
        private static Texture2D Icon(HomeownerTrapHudItem item) => item.Icon != null ? item.Icon :
            LobbyUiResources.LoadTrapIcon(item.Id) ?? LobbyUiResources.LoadUiIcon("trap-hud-unknown");
        private void Build()
        {
            if (HudCanvas != null) return;
            _rounded = Resources.Load<Sprite>(LobbyUiResources.PanelResourcePath);
            var go = new GameObject("HomeownerTrapHudCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false); HudCanvas = go.GetComponent<Canvas>();
            HudCanvas.renderMode = RenderMode.ScreenSpaceOverlay; HudCanvas.sortingOrder = 13;
            var scaler = go.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 1;
            _root = Rect("HomeownerHud", go.transform); Stretch(_root);
            _strip = Rect("UtilityStrip", _root); _strip.anchorMin = _strip.anchorMax = _strip.pivot = new Vector2(1, 0);
            _stripGroup = _strip.gameObject.AddComponent<CanvasGroup>(); _stripGroup.blocksRaycasts = _stripGroup.interactable = false;
            _selection = Rect("SelectionHint", _strip); _selectionKey = Keycap("SelectionBinding", _selection);
            _selectionHint = Label("SelectionLabel", _selection, 18);
            _trapIcon = Art("SelectedTrapIcon", _strip); _name = Label("SelectedName", _strip, 16);
            _quantity = Label("SelectedQuantity", _strip, 22, true); _availability = Label("SelectedAvailability", _strip, 16);
            _role = Label("RoleLabel", _strip, 16); _role.color = LobbyUiTokens.HomeownerAmber;
            _roleIcon = Art("RoleIcon", _strip); _roleIcon.texture = LobbyUiResources.LoadRoleIcon(true, true);
            _cableIcon = Art("CableTieIcon", _strip); _cableIcon.texture = LobbyUiResources.LoadUiIcon("trap-hud-cable-tie");
            _cableQuantity = Label("CableTieQuantity", _strip, 16);
            _wheelOverlay = Rect("WheelOverlay", _root); Stretch(_wheelOverlay); Surface(_wheelOverlay, LobbyUiTokens.WithAlpha(LobbyUiTokens.InkNavy, .3f)).sprite = null;
            _wheelOverlay.SetAsFirstSibling();
            _wheel = Rect("Wheel", _wheelOverlay); _wheel.anchorMin = _wheel.anchorMax = _wheel.pivot = new Vector2(.5f, .5f); Set(_wheel, 0, 20, 636, 636);
            _centerName = CenterLabel("WheelCenterName", _wheel, 32, -112, 80, 224, 96);
            _centerName.font = LobbyUiResources.LoadFont(LobbyUiTokens.FontFace.NotoBold);
            _centerCount = CenterLabel("WheelCenterCount", _wheel, 22, -105, -24, 210, 35);
            _centerStatus = CenterLabel("WheelCenterStatus", _wheel, 18, -105, -70, 210, 56);
            _wheelKey = Keycap("WheelBinding", _wheel); _release = CenterLabel("ReleaseHint", _wheel, 18, 0, -320, 300, 40);
            _cancel = CenterLabel("CancelHint", _wheel, 16, -210, -368, 420, 28);
            foreach (var child in new[] { _centerName.rectTransform, _centerCount.rectTransform, _centerStatus.rectTransform, (RectTransform)_wheelKey.transform.parent, _release.rectTransform, _cancel.rectTransform }) child.anchorMin = child.anchorMax = new Vector2(.5f, .5f);
            _micro = Rect("TrapMicroFeedback", _root); _micro.anchorMin = _micro.anchorMax = _micro.pivot = new Vector2(.5f, .5f); _micro.pivot = new Vector2(.5f, 1);
            Surface(_micro, LobbyUiTokens.WithAlpha(LobbyUiTokens.InkNavy, .65f));
            _action = Label("ActionLabel", _micro, 16); _detail = Label("DetailLabel", _micro, 16);
            _actionKey = Keycap("ActionBinding", _micro); _statusIcon = Art("StatusIcon", _micro); _statusIcon.material = LobbyUiResources.LoadIconSilhouetteMaterial();
            _track = Arc("ProgressTrack", _micro); _progress = Arc("ProgressArc", _micro);
            Set(_track.rectTransform, 26, -17, 34, 34); Set(_progress.rectTransform, 26, -17, 34, 34);
            _percent = CenterLabel("ProgressLabel", _micro, 16, 4, 0, 44, 34);
            _notice = Rect("TrapNotice", _root); _notice.anchorMin = _notice.anchorMax = new Vector2(.5f, 1); _notice.pivot = new Vector2(.5f, 1);
            Surface(_notice, LobbyUiTokens.WithAlpha(LobbyUiTokens.InkNavy, .72f));
            _noticeIcon = Art("NoticeIcon", _notice); _noticeIcon.texture = LobbyUiResources.LoadUiIcon("trap-hud-success"); Set(_noticeIcon.rectTransform, 16, -18, 24, 24);
            _noticeTitle = Label("NoticeTitle", _notice, 18, true); _noticeDetail = Label("NoticeDetail", _notice, 16);
            _root.gameObject.SetActive(false);
        }
        private void EnsureSlots(int count)
        {
            while (_slots.Count < count)
            {
                var s = new Slot(); int index = _slots.Count;
                s.Root = Rect("TrapSlot" + index, _wheel); s.Root.anchorMin = s.Root.anchorMax = s.Root.pivot = new Vector2(.5f, .5f); s.Root.SetAsFirstSibling();
                s.Fill = Arc("Fill" + index, s.Root); s.Border = Arc("Border" + index, s.Root);
                s.Fill.rectTransform.anchorMin = s.Fill.rectTransform.anchorMax = s.Border.rectTransform.anchorMin = s.Border.rectTransform.anchorMax = new Vector2(.5f, .5f);
                s.Content = Rect("Item" + index, s.Root); s.Content.anchorMin = s.Content.anchorMax = new Vector2(.5f, .5f); s.Content.pivot = new Vector2(.5f, 1); s.Content.sizeDelta = new Vector2(180, 172);
                s.Icon = Art("Icon" + index, s.Content); Set(s.Icon.rectTransform, 54, 0, 72, 72);
                s.Name = CenterLabel("Name" + index, s.Content, 22, 0, -78, 180, 36);
                s.Count = CenterLabel("Quantity" + index, s.Content, 22, 0, -118, 180, 58);
                s.Arrow = Rect("Arrow" + index, s.Root); s.Arrow.anchorMin = s.Arrow.anchorMax = s.Arrow.pivot = new Vector2(.5f, .5f); s.Arrow.sizeDelta = new Vector2(24, 40);
                var art = Art("ArrowArt" + index, s.Arrow); Stretch(art.rectTransform); art.texture = LobbyUiResources.LoadUiIcon("radial-selection-arrow");
                _slots.Add(s);
            }
        }
        private static RectTransform Rect(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1); rect.sizeDelta = Vector2.zero; return rect;
        }
        private static void Set(RectTransform rect, float x, float y, float width, float height)
        {
            // Noto SDF의 실제 ascender/descender는 Figma 행 높이보다 크다. 글리프를 자르지 않는 공간을 확보한다.
            if (rect.TryGetComponent<TMP_Text>(out var label)) { width += 2; height = Mathf.Max(height, label.fontSize * 1.5f + 2); }
            rect.anchoredPosition = new Vector2(x, y); rect.sizeDelta = new Vector2(width, height);
        }
        private static void Stretch(RectTransform rect) { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
        private Image Surface(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>(); image.sprite = _rounded; image.type = Image.Type.Sliced; image.color = color; image.raycastTarget = false; return image;
        }
        private static RawImage Art(string name, Transform parent) { var art = Rect(name, parent).gameObject.AddComponent<RawImage>(); art.raycastTarget = false; return art; }
        private static LobbyRadialSegmentGraphic Arc(string name, Transform parent)
        {
            var arc = Rect(name, parent).gameObject.AddComponent<LobbyRadialSegmentGraphic>();
            arc.raycastTarget = false; return arc;
        }
        private static TMP_Text Label(string name, Transform parent, float size, bool medium = false)
        {
            var label = Rect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = LobbyUiResources.LoadFont(medium ? LobbyUiTokens.FontFace.NotoMedium : LobbyUiTokens.FontFace.NotoRegular);
            label.fontSize = size; label.color = LobbyUiTokens.WarmIvory; label.alignment = TextAlignmentOptions.MidlineLeft;
            label.richText = false; label.raycastTarget = false; label.textWrappingMode = TextWrappingModes.NoWrap; return label;
        }
        private static TMP_Text CenterLabel(string name, Transform parent, float size, float x, float y, float w, float h)
        {
            var text = Label(name, parent, size, size >= 22); text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.Normal; Set(text.rectTransform, x, y, w, h); return text;
        }
        private TMP_Text Keycap(string name, Transform parent)
        {
            var key = Rect(name + "Keycap", parent); Set(key, 0, 0, 40, 40); Surface(key, LobbyUiTokens.WarmIvory);
            var inside = Rect(name + "Surface", key); Stretch(inside); inside.offsetMin = new Vector2(2, 2); inside.offsetMax = new Vector2(-2, -2); Surface(inside, LobbyUiTokens.InkNavy);
            var label = Label(name, key, 16); Stretch(label.rectTransform); label.alignment = TextAlignmentOptions.Center; return label;
        }
    }
}
