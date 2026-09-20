using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GetOut.UI
{
    /// <summary>
    /// S193 전투 표시만 담당한다. 생성과 데이터 공급은 통합 어댑터가 명시적으로 맡으며,
    /// 이 컴포넌트는 플레이어 탐색·입력 처리·피해/조준 판정을 하지 않는다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CombatHudView : MonoBehaviour
    {
        private static readonly Color Ivory = LobbyUiTokens.WarmIvory;
        private static readonly Color Yellow = LobbyUiTokens.PlayfulYellow;
        private ICombatHudSource _source;
        private bool _subscribed;
        private CombatHudSnapshot _snapshot;
        private CombatHudCopy _copy;
        private RectTransform _safeArea;
        private RectTransform _panel;
        private CanvasGroup _panelGroup;
        private int _presentationScene;
        private TMP_Text _healthLabel;
        private TMP_Text _healthNumber;
        private TMP_Text _weaponText;
        private RawImage _weapon;
        private RawImage _crosshair;
        private Image _fill;
        private RectTransform _staminaTrack;
        private Image _staminaFill;
        // 1·2번 전환 표시 — 하단 중앙, 번호가 바뀐 순간부터 1.5초(2026-09-18 디자인 결정: 전환 순간만).
        private RectTransform _switchRoot;
        private RawImage _switchIcon;
        private TMP_Text _switchKey;
        private int _switchSeen;
        private double _switchUntil;        private Texture2D[] _crosshairTextures;
        private Rect _lastSafeArea;
        private Vector2Int _lastScreen;

        public Canvas HudCanvas { get; private set; }

        private void Awake() => Build();
        private void OnEnable()
        {
            Build();
            TrapWheelPresentation.Changed += OnWheelPresentationChanged;
            Subscribe();
            Refresh();
        }
        private void OnDisable()
        {
            Unsubscribe();
            TrapWheelPresentation.Changed -= OnWheelPresentationChanged;
            if (_panel != null) _panel.gameObject.SetActive(false);
            if (_crosshair != null) _crosshair.gameObject.SetActive(false);
            if (_switchRoot != null) _switchRoot.gameObject.SetActive(false);
        }
        private void OnDestroy() { Unsubscribe(); TrapWheelPresentation.Changed -= OnWheelPresentationChanged; }
        private void OnWheelPresentationChanged(int sceneHandle)
        {
            if (isActiveAndEnabled && sceneHandle == gameObject.scene.handle) Render();
        }

        public void Bind(ICombatHudSource source)
        {
            Unsubscribe();
            _source = source;
            Subscribe();
            Refresh();
        }

        public void SetCopy(CombatHudCopy copy)
        {
            _copy = copy;
            if (isActiveAndEnabled) Render();
        }

        private void Subscribe()
        {
            if (_source == null || _subscribed || !isActiveAndEnabled) return;
            _source.Changed += Refresh;
            _subscribed = true;
        }
        private void Unsubscribe()
        {
            if (_subscribed) _source.Changed -= Refresh;
            _subscribed = false;
        }
        private void Refresh()
        {
            _snapshot = _source?.CurrentSnapshot ?? default;
            if (isActiveAndEnabled) Render();
        }

        private void LateUpdate()
        {
            if (_switchRoot != null && _switchRoot.gameObject.activeSelf && Time.unscaledTimeAsDouble >= _switchUntil) _switchRoot.gameObject.SetActive(false);
            if (_presentationScene != gameObject.scene.handle) Render();
            // 안전 영역만 갱신한다. 게임 데이터는 공급자의 Changed 이벤트로 갱신한다.
            if (_lastSafeArea == Screen.safeArea && _lastScreen == new Vector2Int(Screen.width, Screen.height)) return;
            _lastSafeArea = Screen.safeArea;
            _lastScreen = new Vector2Int(Screen.width, Screen.height);
            _safeArea.anchorMin = new Vector2(_lastSafeArea.xMin / Mathf.Max(1, Screen.width), _lastSafeArea.yMin / Mathf.Max(1, Screen.height));
            _safeArea.anchorMax = new Vector2(_lastSafeArea.xMax / Mathf.Max(1, Screen.width), _lastSafeArea.yMax / Mathf.Max(1, Screen.height));
        }

        private void Render()
        {
            if (_panel == null) return;
            _presentationScene = gameObject.scene.handle;
            bool wheelOpen = TrapWheelPresentation.IsOpen(_presentationScene);
            _panelGroup.alpha = wheelOpen ? TrapWheelPresentation.NonessentialAlpha : 1;
            _panel.gameObject.SetActive(_snapshot.Visible);
            int crosshair = (int)_snapshot.Crosshair;
            bool showCrosshair = _snapshot.Visible && !wheelOpen && crosshair > 0 && crosshair < _crosshairTextures.Length;
            _crosshair.gameObject.SetActive(showCrosshair);
            if (showCrosshair)
            {
                _crosshair.texture = _crosshairTextures[crosshair];
                // 기본은 승인 스타일프레임의 Warm Ivory, 상태형은 Figma 원본의 두 색을 보존한다.
                _crosshair.material = crosshair == 1 ? LobbyUiResources.LoadIconSilhouetteMaterial() : null;
                _crosshair.color = crosshair == 1 ? Ivory : Color.white;
            }
            if (!_snapshot.Visible) { _switchRoot.gameObject.SetActive(false); return; }

            _healthLabel.text = _copy.Health ?? string.Empty;
            _healthNumber.text = HealthNumber(_snapshot.Health, false) + " / " + HealthNumber(_snapshot.MaxHealth, true);
            bool validRatio = Valid(_snapshot.Health, false) && Valid(_snapshot.MaxHealth, true);
            _fill.gameObject.SetActive(validRatio && _snapshot.Health.Value > 0);
            if (validRatio)
            {
                var rect = _fill.rectTransform;
                rect.anchorMax = new Vector2(Mathf.Clamp01(_snapshot.Health.Value / _snapshot.MaxHealth.Value), 1);
            }

            // 스태미너 — 게시가 없으면 막대 자체를 숨긴다. 숫자는 쓰지 않는다.
            bool staminaValid = Valid(_snapshot.Stamina, false) && Valid(_snapshot.MaxStamina, true);
            _staminaTrack.gameObject.SetActive(staminaValid);
            if (staminaValid)
            {
                _staminaFill.gameObject.SetActive(_snapshot.Stamina.Value > 0);
                _staminaFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(_snapshot.Stamina.Value / _snapshot.MaxStamina.Value), 1);
            }
            // 1·2번 전환 — 새 번호가 오면 1.5초 타이머를 건다. 같은 번호는 재생하지 않는다.
            if (_snapshot.SwitchNoticeId != _switchSeen)
            {
                _switchSeen = _snapshot.SwitchNoticeId;
                if (_snapshot.SwitchNoticeId > 0 && _snapshot.SwitchIcon != null && !string.IsNullOrEmpty(_snapshot.SwitchKey))
                {
                    _switchUntil = Time.unscaledTimeAsDouble + 1.5;
                    _switchIcon.texture = _snapshot.SwitchIcon;
                    _switchIcon.material = _snapshot.SwitchMonochromeIcon ? LobbyUiResources.LoadIconSilhouetteMaterial() : null;
                    _switchIcon.color = _snapshot.SwitchMonochromeIcon ? Ivory : Color.white;
                    float switchRatio = (float)_snapshot.SwitchIcon.width / _snapshot.SwitchIcon.height;
                    _switchIcon.rectTransform.sizeDelta = switchRatio >= 1 ? new Vector2(56, 56 / switchRatio) : new Vector2(56 * switchRatio, 56);
                    _switchKey.text = _snapshot.SwitchKey;
                }
            }
            _switchRoot.gameObject.SetActive(!wheelOpen && Time.unscaledTimeAsDouble < _switchUntil);
            bool equipped = _snapshot.WeaponState == CombatHudWeaponState.Equipped;            _weaponText.gameObject.SetActive(_snapshot.WeaponState != CombatHudWeaponState.Hidden);
            _weapon.gameObject.SetActive(equipped && _snapshot.WeaponIcon != null);
            if (_weapon.gameObject.activeSelf)
            {
                _weapon.texture = _snapshot.WeaponIcon;
                _weapon.material = _snapshot.MonochromeWeaponIcon ? LobbyUiResources.LoadIconSilhouetteMaterial() : null;
                _weapon.color = _snapshot.MonochromeWeaponIcon ? Ivory : Color.white;
                float ratio = (float)_snapshot.WeaponIcon.width / _snapshot.WeaponIcon.height;
                _weapon.rectTransform.sizeDelta = ratio >= 80f / 52 ? new Vector2(80, 80 / ratio) : new Vector2(52 * ratio, 52);
            }
            bool hasIcon = _weapon.gameObject.activeSelf;
            bool showAmmoWithIcon = equipped && hasIcon && _snapshot.UsesAmmo;
            _weaponText.fontSize = showAmmoWithIcon ? LobbyUiTokens.HeadingM.Size : LobbyUiTokens.BodyM.Size;
            _weaponText.font = LobbyUiResources.LoadFont(showAmmoWithIcon ? LobbyUiTokens.FontFace.NotoBold : LobbyUiTokens.FontFace.NotoRegular);
            _weaponText.text = _snapshot.WeaponState switch
            {
                CombatHudWeaponState.None => _copy.NoWeapon ?? string.Empty,
                CombatHudWeaponState.Equipped => _snapshot.UsesAmmo
                    ? (hasIcon ? string.Empty : (_snapshot.WeaponName ?? string.Empty) + "  ") + AmmoNumber(_snapshot.Ammo) + " / " + AmmoNumber(_snapshot.AmmoCapacity)
                    : _snapshot.WeaponName ?? string.Empty,
                CombatHudWeaponState.Hidden => string.Empty,
                _ => _copy.Waiting ?? string.Empty
            };
            // 폰트 축소 대신 표시값 너비를 확보한다. 임의의 게임 최대값을 가정하지 않는다.
            float labelWidth = Mathf.Max(56, _healthLabel.preferredWidth);
            float numberWidth = _healthNumber.preferredWidth;
            _healthLabel.rectTransform.sizeDelta = new Vector2(labelWidth, 32);
            _healthNumber.rectTransform.anchoredPosition = new Vector2(16 + labelWidth + 18, -10);
            _healthNumber.rectTransform.sizeDelta = new Vector2(numberWidth + 2, 32);
            float weaponX = hasIcon ? 104 : 16;
            _weaponText.rectTransform.anchoredPosition = new Vector2(weaponX, 8);
            float width = Mathf.Max(268, 16 + labelWidth + 18 + numberWidth + 16, weaponX + _weaponText.preferredWidth + 16);
            _panel.sizeDelta = new Vector2(width, 132);
            _weaponText.rectTransform.sizeDelta = new Vector2(width - weaponX - 16, 52);
        }

        private static bool Valid(float? value, bool positive) => value.HasValue && !float.IsNaN(value.Value) && !float.IsInfinity(value.Value) && (positive ? value.Value > 0 : value.Value >= 0);
        private static string HealthNumber(float? value, bool positive) => Valid(value, positive) ? value.Value.ToString("0.#", CultureInfo.InvariantCulture) : "—";
        private static string AmmoNumber(int? value) => value.HasValue && value.Value >= 0 ? value.Value.ToString(CultureInfo.InvariantCulture) : "—";

        private void Build()
        {
            if (HudCanvas != null) return;
            var canvasObject = new GameObject("CombatHudCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasObject.transform.SetParent(transform, false);
            HudCanvas = canvasObject.GetComponent<Canvas>();
            HudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            HudCanvas.sortingOrder = 11;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1;
            _safeArea = Rect("SafeArea", canvasObject.transform, Vector2.zero, Vector2.zero, Vector2.zero);
            _safeArea.anchorMax = Vector2.one;
            _panel = Rect("CombatStatus", _safeArea, Vector2.zero, new Vector2(24, 32), new Vector2(268, 132));
            _panelGroup = _panel.gameObject.AddComponent<CanvasGroup>();
            _panelGroup.blocksRaycasts = _panelGroup.interactable = false;
            var panelImage = _panel.gameObject.AddComponent<Image>();
            panelImage.sprite = Resources.Load<Sprite>(LobbyUiResources.PanelResourcePath);
            panelImage.type = Image.Type.Sliced;
            panelImage.color = LobbyUiTokens.WithAlpha(LobbyUiTokens.InkNavy, .5f);
            panelImage.raycastTarget = false;
            _healthLabel = Label("HealthLabel", _panel, new Vector2(0, 1), new Vector2(16, -10), new Vector2(56, 32), LobbyUiTokens.BodyM);
            _healthNumber = Label("HealthNumber", _panel, new Vector2(0, 1), new Vector2(90, -10), new Vector2(160, 32), LobbyUiTokens.LabelL);
            var track = Rect("HealthTrack", _panel, new Vector2(0, 1), new Vector2(16, -48), new Vector2(-32, 10));
            track.anchorMax = Vector2.one;
            var trackImage = track.gameObject.AddComponent<Image>();
            trackImage.sprite = panelImage.sprite;
            trackImage.type = Image.Type.Sliced;
            trackImage.color = Ivory;
            trackImage.raycastTarget = false;
            var fillRect = Rect("HealthFill", track, Vector2.zero, Vector2.zero, Vector2.zero);
            fillRect.anchorMax = Vector2.one;
            _fill = fillRect.gameObject.AddComponent<Image>();
            _fill.sprite = panelImage.sprite;
            _fill.type = Image.Type.Sliced;
            _fill.color = Yellow;
            _fill.raycastTarget = false;
            // 스태미너 막대 — 체력 막대 바로 아래, 더 얇게. 게시 전에는 숨긴다.
            _staminaTrack = Rect("StaminaTrack", _panel, new Vector2(0, 1), new Vector2(16, -62), new Vector2(-32, 6));
            _staminaTrack.anchorMax = Vector2.one;
            var staminaTrackImage = _staminaTrack.gameObject.AddComponent<Image>();
            staminaTrackImage.sprite = panelImage.sprite;
            staminaTrackImage.type = Image.Type.Sliced;
            staminaTrackImage.color = LobbyUiTokens.WithAlpha(Ivory, .55f);
            staminaTrackImage.raycastTarget = false;
            var staminaFillRect = Rect("StaminaFill", _staminaTrack, Vector2.zero, Vector2.zero, Vector2.zero);
            staminaFillRect.anchorMax = Vector2.one;
            _staminaFill = staminaFillRect.gameObject.AddComponent<Image>();
            _staminaFill.sprite = panelImage.sprite;
            _staminaFill.type = Image.Type.Sliced;
            _staminaFill.color = LobbyUiTokens.SkyBlue;
            _staminaFill.raycastTarget = false;
            _staminaTrack.gameObject.SetActive(false);
            // 1·2번 전환 표시 — 하단 중앙: 무기 아이콘 위, 키캡 아래.
            _switchRoot = Rect("WeaponSwitch", _safeArea, new Vector2(.5f, 0), new Vector2(0, 96), new Vector2(96, 96));
            var switchGroup = _switchRoot.gameObject.AddComponent<CanvasGroup>();
            switchGroup.blocksRaycasts = switchGroup.interactable = false;
            _switchIcon = Rect("SwitchIcon", _switchRoot, new Vector2(.5f, 1), Vector2.zero, new Vector2(56, 56)).gameObject.AddComponent<RawImage>();
            _switchIcon.raycastTarget = false;
            var keycap = Rect("SwitchKeycap", _switchRoot, new Vector2(.5f, 0), Vector2.zero, new Vector2(30, 30));
            var keycapImage = keycap.gameObject.AddComponent<Image>();
            keycapImage.sprite = panelImage.sprite;
            keycapImage.type = Image.Type.Sliced;
            keycapImage.color = Ivory;
            keycapImage.raycastTarget = false;
            var keycapOutline = keycap.gameObject.AddComponent<Outline>();
            keycapOutline.effectColor = LobbyUiTokens.InkNavy;
            keycapOutline.effectDistance = new Vector2(1, -1);
            _switchKey = Label("SwitchKey", keycap, new Vector2(.5f, .5f), Vector2.zero, new Vector2(30, 30), LobbyUiTokens.LabelL);
            _switchKey.color = LobbyUiTokens.InkNavy;
            _switchKey.alignment = TextAlignmentOptions.Center;
            _switchRoot.gameObject.SetActive(false);            _weapon = Rect("WeaponIcon", _panel, Vector2.zero, new Vector2(56, 34), new Vector2(80, 52)).gameObject.AddComponent<RawImage>();
            _weapon.rectTransform.pivot = new Vector2(.5f, .5f);
            _weapon.raycastTarget = false;
            _weaponText = Label("WeaponStatus", _panel, Vector2.zero, new Vector2(104, 8), new Vector2(148, 52), LobbyUiTokens.HeadingM);
            _crosshair = Rect("Crosshair", canvasObject.transform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(32, 32)).gameObject.AddComponent<RawImage>();
            _crosshair.raycastTarget = false;
            var outline = _crosshair.gameObject.AddComponent<Outline>();
            outline.effectColor = LobbyUiTokens.WithAlpha(LobbyUiTokens.InkNavy, .9f);
            outline.effectDistance = new Vector2(1, -1);
            _crosshairTextures = new[] { null, LobbyUiResources.LoadUiIcon("crosshair-default"), LobbyUiResources.LoadUiIcon("crosshair-interactable"), LobbyUiResources.LoadUiIcon("crosshair-blocked") };
            Render();
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static TMP_Text Label(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, LobbyUiTokens.TypeStyle style)
        {
            var label = Rect(name, parent, anchor, position, size).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = LobbyUiResources.LoadFont(style.Face);
            label.fontSize = style.Size;
            label.color = Ivory;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.richText = false;
            label.raycastTarget = false;
            return label;
        }
    }
}
