using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GetOut.UI
{
    /// <summary>도둑 전용 표시 컴포넌트. 제품 생성·실제 상태·로컬 역할 검증은 S368 어댑터 책임이다.</summary>
    [DisallowMultipleComponent]
    public sealed class ThiefHudView : MonoBehaviour
    {
        private sealed class Row
        {
            public RectTransform Root;
            public RawImage Role, Status;
            public Image Dot;
            public TMP_Text Name, Label;
        }
        private sealed class Slot
        {
            public RectTransform Root;
            public Image Border;
            public RawImage Icon, Disabled;
            public TMP_Text Label, Detail;
        }
        /// <summary>
        /// 명부 줄 수. <b>임의로 자른 값이 아니다</b> — <c>GAME_RULES</c> 15행이 「집주인 1명 대 도둑 4명,
        /// 총 5명」이라, 한 도둑이 보는 동료는 <b>정확히 셋</b>이다. 승인 시안도 전부 세 줄이다.
        /// </summary>
        public const int TeammateRows = 3;

        private readonly Row[] _rows = new Row[TeammateRows];

        /// <summary>넘친 것을 이미 한 번 알렸는가. 매 프레임 같은 말을 쌓지 않는다.</summary>
        private int _warnedOverflow;
        private IThiefHudSource _source;
        private ThiefHudSnapshot _snapshot;
        private bool _subscribed, _dirty = true;
        private RectTransform _root, _team, _utility, _notice;
        private TMP_Text _role, _noticeTitle, _noticeDetail;
        private Slot _bag, _equipment, _speed, _restriction;
        private Sprite _rounded;
        private Vector2 _size;
        private Rect _safeArea;
        private long _noticeId = long.MinValue;
        private double _noticeDeadline;
        public Canvas HudCanvas { get; private set; }
        public string AccessibleText { get; private set; } = string.Empty;

        private void Awake() => Build();
        private void OnEnable() { Build(); Subscribe(); Refresh(); }
        private void OnDisable() { Unsubscribe(); _root.gameObject.SetActive(false); AccessibleText = string.Empty; }
        private void OnDestroy() => Unsubscribe();
        public void Bind(IThiefHudSource source)
        {
            if (ReferenceEquals(_source, source)) { Refresh(); return; }
            Unsubscribe(); _source = source; _noticeId = long.MinValue; Subscribe(); Refresh();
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
            if (_snapshot != null && _noticeId != _snapshot.NoticeId)
            {
                _noticeId = _snapshot.NoticeId;
                float duration = _snapshot.NoticeDurationSeconds;
                _noticeDeadline = Time.unscaledTimeAsDouble + (float.IsNaN(duration) || float.IsInfinity(duration) ? 0 : Mathf.Max(0, duration));
            }
            if (_snapshot?.Visible != true) { _root.gameObject.SetActive(false); AccessibleText = string.Empty; }
        }
        private void LateUpdate()
        {
            if (Time.unscaledTimeAsDouble >= _noticeDeadline) _notice.gameObject.SetActive(false);
            var size = ((RectTransform)HudCanvas.transform).rect.size;
            if (!_dirty && size == _size && _safeArea == Screen.safeArea) return;
            _dirty = false; _size = size; _safeArea = Screen.safeArea;
            _root.gameObject.SetActive(_snapshot?.Visible == true);
            if (_snapshot?.Visible != true) return;
            _root.offsetMin = new Vector2(_safeArea.xMin / Mathf.Max(1, Screen.width) * size.x, _safeArea.yMin / Mathf.Max(1, Screen.height) * size.y);
            _root.offsetMax = new Vector2((_safeArea.xMax / Mathf.Max(1, Screen.width) - 1) * size.x, (_safeArea.yMax / Mathf.Max(1, Screen.height) - 1) * size.y);
            var accessible = new StringBuilder(_snapshot.AccessibleText);
            RenderTeam(accessible); RenderUtility(accessible); RenderNotice();
            AccessibleText = accessible.ToString();
        }
        /// <summary>
        /// 동료가 세 줄보다 많이 오면 <b>개발 빌드에서만</b> 알린다.
        ///
        /// <para>
        /// 정식 경기에서는 일어나지 않는다 — 다섯 명 정원이라 동료는 셋이 최대다.
        /// <c>GAME_RULES</c> 58행이 <b>개발 빌드에서만 인원 제한을 푼다</b>고 하므로,
        /// 그때 넷째부터는 <b>화면에서 조용히 사라진다.</b> 화면을 늘리지는 않는다 —
        /// 승인 시안에 없는 레이아웃을 검사도 없이 지어내는 쪽이 더 위험하다.
        /// <b>대신 조용하지는 않게 둔다.</b> QA 가 「저 사람이 왜 없지」로 시간을 쓰지 않도록.
        /// </para>
        /// </summary>
        [System.Diagnostics.Conditional("UNITY_EDITOR"), System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        private void WarnIfOverflowing(int supplied)
        {
            if (supplied <= TeammateRows || supplied == _warnedOverflow) { return; }
            _warnedOverflow = supplied;
            Debug.LogWarning($"[도둑 HUD] 동료 {supplied}명 중 {TeammateRows}명만 그립니다. " +
                "정식 경기는 5명 정원이라 동료가 셋을 넘지 않습니다(GAME_RULES 15·58행). " +
                "개발 빌드에서 인원 제한을 푼 경우입니다.");
        }

        private void RenderTeam(StringBuilder accessible)
        {
            float availableWidth = Mathf.Min(540, _root.rect.width * .42f);
            Set(_team, 28, -118, availableWidth, 160);
            int supplied = _snapshot.Teammates?.Count ?? 0;
            int count = Mathf.Min(TeammateRows, supplied);
            WarnIfOverflowing(supplied);
            _team.gameObject.SetActive(count > 0);
            for (int i = 0; i < _rows.Length; i++)
            {
                var r = _rows[i]; var member = i < count ? _snapshot.Teammates[i] : null;
                r.Root.gameObject.SetActive(member != null); if (member == null) continue;
                r.Name.text = Clean(member.DisplayName, _snapshot.MissingNameLabel);
                r.Label.text = string.IsNullOrWhiteSpace(member.StatusLabel) ? _snapshot.MissingStatusLabel : member.StatusLabel;
                bool critical = member.State == ThiefTeammateState.Knockdown || member.State == ThiefTeammateState.Bound;
                bool quiet = member.State == ThiefTeammateState.Left || member.State == ThiefTeammateState.Unknown;
                Color color = critical ? LobbyUiTokens.Critical : quiet ? LobbyUiTokens.DisabledBorder : LobbyUiTokens.ThiefTeal;
                r.Dot.color = color; r.Label.color = critical ? LobbyUiTokens.Critical : LobbyUiTokens.WarmIvory;
                r.Role.color = quiet ? LobbyUiTokens.WithAlpha(Color.white, .55f) : Color.white;
                string icon = member.State switch {
                    ThiefTeammateState.Sleep => "sleep", ThiefTeammateState.Knockdown => "knockdown",
                    ThiefTeammateState.Bound => "bound", ThiefTeammateState.Escaped => "escaped",
                    ThiefTeammateState.Left => "left", _ => null };
                r.Status.gameObject.SetActive(icon != null);
                r.Status.texture = icon == null ? null : LobbyUiResources.LoadUiIcon("thief-hud-" + icon);
                float statusWidth = Mathf.Min(r.Label.preferredWidth + 2, availableWidth * .5f);
                float statusIconWidth = icon == null ? 0 : 32;
                float nameWidth = Mathf.Min(r.Name.preferredWidth + 2, availableWidth - statusWidth - statusIconWidth - 100);
                float width = Mathf.Clamp(100 + nameWidth + statusIconWidth + statusWidth, 346, availableWidth);
                Set(r.Root, 0, -i * 56, width, 48);
                Set(r.Role.rectTransform, 8, -5, 38, 38);
                float labelStart = width - statusWidth - 16;
                Set(r.Label.rectTransform, labelStart, -10, statusWidth, 28);
                Set(r.Status.rectTransform, labelStart - statusIconWidth, -10, 28, 28);
                Set(r.Name.rectTransform, 54, -10, nameWidth, 28);
                Set(r.Dot.rectTransform, 62 + nameWidth, -19, 10, 10);
                accessible.Append('\n').Append(r.Name.text).Append(": ").Append(r.Label.text);
            }
        }
        private void RenderUtility(StringBuilder accessible)
        {
            var s = _snapshot; _role.text = s.RoleLabel;
            bool carrying = s.CarryingMoneyBag == true;
            bool restrict = s.ShowCarryRestrictions;
            float x = 12;
            _bag.Root.gameObject.SetActive(true);
            x += RenderSlot(_bag, x, s.MoneyBagLabel, "", s.CarryingMoneyBag.HasValue ? LobbyUiResources.LoadUiIcon("thief-hud-money-bag") : null, carrying, false);
            _equipment.Root.gameObject.SetActive(!restrict && s.Equipment != null);
            _speed.Root.gameObject.SetActive(restrict && !string.IsNullOrEmpty(s.SpeedLabel));
            _restriction.Root.gameObject.SetActive(restrict && !string.IsNullOrEmpty(s.RestrictionLabel));
            if (restrict)
            {
                if (_speed.Root.gameObject.activeSelf) x += RenderSlot(_speed, x, s.SpeedLabel, "", LobbyUiResources.LoadUiIcon("hud-walking"), false, false);
                if (_restriction.Root.gameObject.activeSelf) x += RenderSlot(_restriction, x, s.RestrictionLabel, "", LobbyUiResources.LoadUiIcon("hud-prohibited"), false, false);
            }
            else if (s.Equipment != null)
            {
                var e = s.Equipment;
                Texture icon = e.Icon;
                if (!e.Occupied) icon = LobbyUiResources.LoadUiIcon("hud-empty-equipment");
                else if (icon == null && (e.ItemId == "Scissors" || e.ItemId == "Crowbar" || e.ItemId == "Lockpick"))
                    icon = LobbyUiResources.LoadUiIcon("thief-hud-" + e.ItemId.ToLowerInvariant());
                x += RenderSlot(_equipment, x, e.Label, e.AvailabilityLabel, icon, false, e.Unavailable, e.Occupied && e.MonochromeIcon);
            }
            Set(_utility, -28, 26, x, 128);
            Set(_role.rectTransform, 14, -5, Mathf.Max(80, _role.preferredWidth + 2), 28);
            accessible.Append('\n').Append(s.MoneyBagLabel);
            if (s.Equipment != null) accessible.Append('\n').Append(s.Equipment.Label).Append(' ').Append(s.Equipment.AvailabilityLabel);
            if (restrict) accessible.Append('\n').Append(s.SpeedLabel).Append(' ').Append(s.RestrictionLabel);
        }
        private float RenderSlot(Slot slot, float x, string label, string detail, Texture icon, bool highlighted, bool disabled, bool monochrome = false)
        {
            slot.Label.text = label; slot.Detail.text = detail;
            slot.Detail.gameObject.SetActive(!string.IsNullOrEmpty(detail));
            float lead = icon == null ? 12 : 62;
            float textWidth = Mathf.Clamp(Mathf.Max(slot.Label.preferredWidth, slot.Detail.preferredWidth) + 2, 34, 250);
            float minimum = slot == _equipment ? 200 : slot == _speed ? 116 : 176;
            float width = Mathf.Max(minimum, lead + textWidth + 14);
            Set(slot.Root, x, -43, width, 72);
            slot.Border.color = highlighted ? LobbyUiTokens.ThiefTeal : LobbyUiTokens.WithAlpha(LobbyUiTokens.WarmIvory, .5f);
            slot.Icon.texture = icon; slot.Icon.gameObject.SetActive(icon != null);
            slot.Icon.material = monochrome ? LobbyUiResources.LoadIconSilhouetteMaterial() : null;
            slot.Icon.color = LobbyUiTokens.WithAlpha(monochrome ? LobbyUiTokens.WarmIvory : Color.white, disabled ? .4f : 1);
            slot.Disabled.gameObject.SetActive(disabled);
            Set(slot.Icon.rectTransform, 10, -12, 46, 46);
            Set(slot.Disabled.rectTransform, 16, -18, 34, 34);
            slot.Label.color = disabled ? LobbyUiTokens.DisabledBorder : LobbyUiTokens.WarmIvory;
            Set(slot.Label.rectTransform, lead, string.IsNullOrEmpty(detail) ? -22 : -9, textWidth, 28);
            Set(slot.Detail.rectTransform, lead, -39, textWidth, 26);
            return width + 12;
        }
        private void RenderNotice()
        {
            var s = _snapshot;
            _notice.gameObject.SetActive(Time.unscaledTimeAsDouble < _noticeDeadline && !string.IsNullOrEmpty(s.NoticeTitle));
            _noticeTitle.text = s.NoticeTitle; _noticeDetail.text = s.NoticeDetail;
            _noticeTitle.color = s.NoticeCritical ? LobbyUiTokens.Critical : LobbyUiTokens.ThiefTeal;
            float width = Mathf.Min(720, Mathf.Max(_noticeTitle.preferredWidth, _noticeDetail.preferredWidth) + 36);
            // 위 공지가 떠 있으면 그 아래로 내려간다. 고정 -140 이면 탈출 배너(-144)와 겹친다 —
            // 집주인 함정 공지가 이미 같은 자리를 이 규칙으로 피하고 있다(HomeownerTrapHudView).
            float top = HudFeedbackLayout.TrapNoticeTop(gameObject.scene.handle);
            Set(_notice, 0, top, width, string.IsNullOrEmpty(s.NoticeDetail) ? 48 : 82);
            Set(_noticeTitle.rectTransform, 18, -8, width - 36, 30);
            Set(_noticeDetail.rectTransform, 18, -43, width - 36, 28);
        }
        private void Build()
        {
            if (HudCanvas != null) return;
            _rounded = Resources.Load<Sprite>(LobbyUiResources.PanelResourcePath);
            var go = new GameObject("ThiefHudCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false); HudCanvas = go.GetComponent<Canvas>();
            HudCanvas.renderMode = RenderMode.ScreenSpaceOverlay; HudCanvas.sortingOrder = 13;
            var scaler = go.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 1;
            _root = Rect("ThiefHud", go.transform); Stretch(_root);
            _team = Rect("TeammateRail", _root);
            for (int i = 0; i < _rows.Length; i++)
            {
                var row = new Row(); row.Root = Rect("TeammateRow" + i, _team);
                Surface(row.Root, LobbyUiTokens.WithAlpha(LobbyUiTokens.InkNavy, .78f));
                row.Role = Art("TeammateRole" + i, row.Root); row.Role.texture = LobbyUiResources.LoadRoleIcon(false, true);
                row.Name = Label("TeammateName" + i, row.Root, 18); row.Name.overflowMode = TextOverflowModes.Ellipsis;
                row.Label = Label("TeammateStatus" + i, row.Root, 16); row.Label.overflowMode = TextOverflowModes.Ellipsis;
                row.Dot = Surface(Rect("TeammateDot" + i, row.Root), LobbyUiTokens.ThiefTeal);
                row.Status = Art("TeammateStateIcon" + i, row.Root); _rows[i] = row;
            }
            _utility = Rect("ThiefUtilityStrip", _root); _utility.anchorMin = _utility.anchorMax = _utility.pivot = new Vector2(1, 0);
            Surface(_utility, LobbyUiTokens.WithAlpha(LobbyUiTokens.InkNavy, .82f));
            _role = Label("ThiefRoleLabel", _utility, 16); _role.color = LobbyUiTokens.ThiefTeal;
            _bag = MakeSlot("MoneyBag"); _equipment = MakeSlot("Equipment"); _speed = MakeSlot("Speed"); _restriction = MakeSlot("Restriction");
            _notice = Rect("ThiefNotice", _root); _notice.anchorMin = _notice.anchorMax = _notice.pivot = new Vector2(.5f, 1);
            Surface(_notice, LobbyUiTokens.WithAlpha(LobbyUiTokens.InkNavy, .8f));
            _noticeTitle = Label("ThiefNoticeTitle", _notice, 18); _noticeDetail = Label("ThiefNoticeDetail", _notice, 16);
            _noticeTitle.alignment = _noticeDetail.alignment = TextAlignmentOptions.Center;
            _root.gameObject.SetActive(false);
        }
        private Slot MakeSlot(string name)
        {
            var slot = new Slot { Root = Rect(name + "Slot", _utility) };
            slot.Border = Surface(slot.Root, LobbyUiTokens.WarmIvory);
            var inside = Rect(name + "Surface", slot.Root); Stretch(inside); inside.offsetMin = Vector2.one; inside.offsetMax = -Vector2.one;
            Surface(inside, LobbyUiTokens.InkNavy);
            slot.Icon = Art(name + "Icon", slot.Root); slot.Disabled = Art(name + "DisabledIcon", slot.Root);
            slot.Disabled.texture = LobbyUiResources.LoadUiIcon("hud-prohibited");
            slot.Label = Label(name + "Label", slot.Root, 16); slot.Detail = Label(name + "Detail", slot.Root, 16);
            slot.Label.overflowMode = slot.Detail.overflowMode = TextOverflowModes.Ellipsis; return slot;
        }
        private static string Clean(string value, string fallback)
        {
            if (string.IsNullOrWhiteSpace(value)) return fallback ?? string.Empty;
            var result = new StringBuilder(value.Length);
            foreach (char c in value) if (!char.IsControl(c)) result.Append(c);
            return result.Length == 0 ? fallback ?? string.Empty : result.ToString();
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
        private static RawImage Art(string name, Transform parent)
        { var art = Rect(name, parent).gameObject.AddComponent<RawImage>(); art.raycastTarget = false; return art; }
        private static TMP_Text Label(string name, Transform parent, float size)
        {
            var label = Rect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = LobbyUiResources.LoadFont(LobbyUiTokens.FontFace.NotoRegular);
            label.fontSize = size; label.color = LobbyUiTokens.WarmIvory; label.alignment = TextAlignmentOptions.MidlineLeft;
            label.richText = false; label.raycastTarget = false; label.textWrappingMode = TextWrappingModes.NoWrap; return label;
        }
    }
}
