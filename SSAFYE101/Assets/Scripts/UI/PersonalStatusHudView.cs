using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GetOut.UI.PersonalStatusHudElements;

namespace GetOut.UI
{
    /// <summary>개인 표시만 담당한다. 게임 상태·카메라 조작·체력·구조 권한은 공급자가 결정한다.</summary>
    [DisallowMultipleComponent]
    public sealed class PersonalStatusHudView : MonoBehaviour
    {
        private IPersonalStatusHudSource _source;
        private bool _subscribed, _entry;
        private PersonalStatusHudSnapshot _snapshot;
        private double _enteredAt;
        private RectTransform _safe, _pill;
        private RawImage _icon;
        private TMP_Text _label, _cause, _time;
        private Vector2 _size;
        private Rect _screenSafe;
        public Canvas HudCanvas { get; private set; }
        public PersonalStatusVfxView Vfx { get; private set; }
        /// <summary>
        /// 구조 프롬프트. <b>이 뷰가 만들지 않는다 — 받아서 잠그기만 한다.</b>
        ///
        /// <para>
        /// 만드는 쪽은 <see cref="InteractionPromptRuntime"/> 하나다. 전에는 이 뷰도 제 것을 만들었는데,
        /// 둘 다 제품에 서면 <b>구조 프롬프트가 화면에 두 개</b>가 된다. 그동안 드러나지 않은 것은
        /// 이 뷰를 제품이 세우지 않았기 때문이다.
        /// </para>
        ///
        /// <para>
        /// <b>잠그는 쪽이 여기인 것은 맞다</b> — 기절·수면·속박 중에는 동료를 구할 수 없다는 규칙은
        /// 개인 상태가 정한다. 소유와 잠금을 나눈다.
        /// </para>
        /// </summary>
        public RescueHudView Rescue { get; private set; }

        /// <summary>구조 프롬프트를 넘겨받는다. 받기 전에는 잠금도 걸지 않는다.</summary>
        public void AttachRescue(RescueHudView rescue)
        {
            Rescue = rescue;
            Render();
        }
        public bool EntryVisible => _entry && _pill.gameObject.activeInHierarchy;
        public string AccessibleText { get; private set; } = "";
        public PersonalStatusEffect Effect => _snapshot.Active ? _snapshot.Effect : PersonalStatusEffect.Normal;

        private void Awake() => Build();
        private void OnEnable() { Build(); Subscribe(); Refresh(); }
        private void OnDisable()
        {
            Unsubscribe(); _pill.gameObject.SetActive(false); AccessibleText = "";
            Vfx.SetEffect(PersonalStatusEffect.Normal, true);
            if (Rescue != null) { Rescue.DisplayAllowed = false; }
        }
        private void OnDestroy() => Unsubscribe();
        public void Bind(IPersonalStatusHudSource source)
        {
            if (ReferenceEquals(source, _source)) { Refresh(); return; }
            Unsubscribe(); _source = source; _snapshot = default; _entry = false; Subscribe(); Refresh();
        }
        private void Subscribe()
        { if (_subscribed || _source == null || !isActiveAndEnabled) return; _source.Changed += Refresh; _subscribed = true; }
        private void Unsubscribe()
        { if (!_subscribed) return; _source.Changed -= Refresh; _subscribed = false; }
        private void Refresh()
        {
            if (!isActiveAndEnabled) return;
            var next = _source?.CurrentSnapshot ?? default;
            bool transition = next.ContextId != _snapshot.ContextId || next.Effect != _snapshot.Effect || next.Active != _snapshot.Active;
            if (transition)
            {
                _enteredAt = Time.unscaledTimeAsDouble;
                _entry = next.Active && next.Effect == PersonalStatusEffect.Sleep && next.ShowSleepEntry;
            }
            _snapshot = next; Render();
        }
        private void LateUpdate()
        {
            if (_entry && Time.unscaledTimeAsDouble - _enteredAt >= 1.1) { _entry = false; Render(); }
            var size = ((RectTransform)HudCanvas.transform).rect.size;
            if (_size != size || _screenSafe != Screen.safeArea) { _size = size; _screenSafe = Screen.safeArea; LayoutSafe(); Render(); }
        }
        private void LayoutSafe()
        {
            float w = Mathf.Max(1, Screen.width), h = Mathf.Max(1, Screen.height);
            _safe.anchorMin = new Vector2(_screenSafe.xMin / w, _screenSafe.yMin / h);
            _safe.anchorMax = new Vector2(_screenSafe.xMax / w, _screenSafe.yMax / h);
            _safe.offsetMin = _safe.offsetMax = Vector2.zero;
        }
        private void Render()
        {
            var effect = Effect;
            bool visible = effect != PersonalStatusEffect.Normal;
            _pill.gameObject.SetActive(visible);
            Vfx.SetEffect(effect, _snapshot.ReduceMotion);
            if (Rescue != null)
            {
                Rescue.ReduceMotion = _snapshot.ReduceMotion;
                Rescue.DisplayAllowed = _snapshot.Active && effect == PersonalStatusEffect.Normal;
            }
            if (!visible) { AccessibleText = ""; return; }
            string icon = effect switch { PersonalStatusEffect.Sleep => "thief-hud-sleep", PersonalStatusEffect.Taser => "status-taser", PersonalStatusEffect.Knockdown => "thief-hud-knockdown", _ => "thief-hud-bound" };
            _icon.texture = LobbyUiResources.LoadUiIcon(icon);
            _label.text = _snapshot.Label ?? ""; _cause.text = _snapshot.Cause ?? "";
            _time.text = _snapshot.RemainingText ?? "";
            _cause.gameObject.SetActive(_entry && !string.IsNullOrEmpty(_cause.text));
            bool timer = !_entry && effect != PersonalStatusEffect.Bound && !string.IsNullOrEmpty(_time.text);
            _time.gameObject.SetActive(timer);
            _time.color = effect == PersonalStatusEffect.Taser ? LobbyUiTokens.PlayfulYellow : LobbyUiTokens.WithAlpha(LobbyUiTokens.WarmIvory, .72f);
            _label.fontSize = _entry ? 18 : 16;
            _label.font = LobbyUiResources.LoadFont(_entry ? LobbyUiTokens.FontFace.NotoBold : LobbyUiTokens.FontFace.NotoMedium);
            float leading = _entry ? 60 : 44, trailing = _entry ? 16 : 12;
            float available = Mathf.Max(240, _safe.rect.width - 48);
            float timeWidth = timer ? Mathf.Min(120, _time.preferredWidth + 2) : 0;
            float labelWidth = Mathf.Min(_label.preferredWidth + 2, available - leading - trailing - (timer ? timeWidth + 8 : 0));
            float contentWidth = _entry ? Mathf.Max(labelWidth, Mathf.Min(_cause.preferredWidth + 2, available - leading - trailing)) : labelWidth + (timer ? timeWidth + 8 : 0);
            float width = leading + contentWidth + trailing;
            _pill.sizeDelta = new Vector2(width, _entry ? 56 : 40);
            Place(_icon.rectTransform, _entry ? 16 : 12, _entry ? -12 : -8, _entry ? 32 : 24, _entry ? 32 : 24);
            Place(_label.rectTransform, leading, _entry ? -1 : -6, labelWidth, 28);
            Place(_cause.rectTransform, leading, -27, contentWidth, 26);
            Place(_time.rectTransform, leading + labelWidth + 8, -7, timeWidth, 26);
            AccessibleText = _label.text + (_entry ? " " + _cause.text : timer ? " " + _time.text : "");
        }
        private void Build()
        {
            if (HudCanvas != null) return;
            var root = Rect("PersonalStatusCanvas", transform);
            HudCanvas = root.gameObject.AddComponent<Canvas>(); HudCanvas.renderMode = RenderMode.ScreenSpaceOverlay; HudCanvas.sortingOrder = 9;
            var scaler = root.gameObject.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 1;
            Vfx = Rect("PersonalStatusVfx", root).gameObject.AddComponent<PersonalStatusVfxView>(); Stretch((RectTransform)Vfx.transform);
            _safe = Rect("PersonalStatusSafeArea", root); Stretch(_safe);
            _pill = Rect("PersonalStatusPill", _safe); _pill.anchorMin = _pill.anchorMax = _pill.pivot = Vector2.zero;
            _pill.anchoredPosition = new Vector2(24, 184);
            Panel(_pill, LobbyUiTokens.WithAlpha(LobbyUiTokens.InkNavy, .85f));
            var border = Rect("PersonalStatusBorder", _pill); Stretch(border);
            var borderGraphic = border.gameObject.AddComponent<PersonalStatusBorderGraphic>();
            borderGraphic.color = LobbyUiTokens.WithAlpha(LobbyUiTokens.WarmIvory, .72f); borderGraphic.raycastTarget = false;
            _icon = Icon("PersonalStatusIcon", _pill, "thief-hud-sleep");
            _label = Label("PersonalStatusLabel", _pill, 16, LobbyUiTokens.FontFace.NotoMedium);
            _cause = Label("PersonalStatusCause", _pill, 16, LobbyUiTokens.FontFace.NotoRegular);
            _cause.color = LobbyUiTokens.WithAlpha(LobbyUiTokens.WarmIvory, .72f);
            _time = Label("PersonalStatusTime", _pill, 16, LobbyUiTokens.FontFace.NotoRegular);
            _pill.gameObject.SetActive(false);
        }
    }
}
