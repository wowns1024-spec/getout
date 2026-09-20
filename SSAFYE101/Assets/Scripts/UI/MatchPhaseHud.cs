using GetOut.Network;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GetOut.UI
{
    /// <summary>승인된 S193 상단 타이머. 씬/Prefab 통합 시 UI 소유 루트에 한 개 배치한다.</summary>
    [DisallowMultipleComponent]
    public sealed class MatchPhaseHud : MonoBehaviour
    {
        [SerializeField] private NetworkServices networkServices;
        private NetworkServices _boundServices;
        private MatchHudBinding _binding;
        private IMatchHudSource _explicitSource;
        private bool _explicitBinding;
        private RectTransform _safeArea;
        private GameObject _timer;
        private TMP_Text _number;
        private HudLocalizedLabel _phase;
        private Image _topLine;
        private Image _bottomLine;
        private Rect _lastSafeArea;
        private Vector2Int _lastScreen;

        public Canvas HudCanvas { get; private set; }

        private void OnEnable()
        {
            if (_binding == null)
            {
                Build();
                _binding = new MatchHudBinding(Present);
            }
            if (_explicitBinding) _binding.Bind(_explicitSource);
            else BindNetwork();
        }

        private void OnDisable()
        {
            _binding?.Dispose();
            _boundServices = null;
        }

        /// <summary>명시적 주입은 자동 서비스 탐색보다 우선한다. 테스트는 이 경계로 가짜 값을 공급한다.</summary>
        public void Bind(IMatchHudSource source)
        {
            _explicitBinding = true;
            _explicitSource = source;
            if (isActiveAndEnabled) _binding.Bind(source);
        }

        private void LateUpdate()
        {
            if (!_explicitBinding)
            {
                var current = networkServices != null ? networkServices : NetworkServices.Instance;
                if (!ReferenceEquals(current, _boundServices)) BindNetwork();
            }
            _binding.Tick();
            RefreshSafeArea();
        }

        private void BindNetwork()
        {
            _boundServices = networkServices != null ? networkServices : NetworkServices.Instance;
            _binding.Bind(_boundServices == null ? null : new NetworkMatchHudSource(_boundServices));
        }

        private void Build()
        {
            var canvasObject = new GameObject("MatchHudCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasObject.transform.SetParent(transform, false);
            HudCanvas = canvasObject.GetComponent<Canvas>();
            HudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            HudCanvas.sortingOrder = 10;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1;
            // 표시 전용 Canvas에는 Raycaster나 입력 포커스를 추가하지 않는다.
            _safeArea = Rect("SafeArea", canvasObject.transform, Vector2.zero, Vector2.zero);
            var timer = Rect("Timer", _safeArea, new Vector2(300, 104), new Vector2(0, -24));
            _timer = timer.gameObject;
            _topLine = Line("TopLine", timer, -1);
            _bottomLine = Line("BottomLine", timer, -92);
            _phase = Label("Phase", timer, 28, -8, LobbyUiTokens.BodyM).gameObject.AddComponent<HudLocalizedLabel>();
            // 최신 44px 타입과 TMP의 64px 글자 영역은 유지하고, S193 시안의 촘촘한 세로 배치에 맞춘다.
            _number = Label("Time", timer, 64, -26, LobbyUiTokens.HudNumberL);
            _timer.SetActive(false);
            RefreshSafeArea();
        }

        private void Present(MatchHudState state)
        {
            _timer.SetActive(state.Visible);
            _number.text = state.TimeText;
            if (!state.Visible)
            {
                _phase.Clear();
                return;
            }
            _phase.SetKey(state.PhaseKey);
            // 확정된 탈출 국면에만 강조색을 주고, 마감 1분 미만(IsClosing)은 경고색으로 바꾼다 — 국면·시간 모두 공급값이다.
            Color color = state.IsClosing ? LobbyUiTokens.Critical
                : state.IsEscape ? LobbyUiTokens.PlayfulYellow : LobbyUiTokens.WarmIvory;
            _topLine.color = color;
            _bottomLine.color = color;
            _number.color = state.IsClosing ? LobbyUiTokens.Critical : LobbyUiTokens.WarmIvory;
        }

        private void RefreshSafeArea()
        {
            var size = new Vector2Int(Screen.width, Screen.height);
            Rect safe = Screen.safeArea;
            if (size == _lastScreen && safe == _lastSafeArea) return;
            _lastScreen = size;
            _lastSafeArea = safe;
            if (size.x <= 0 || size.y <= 0) return;
            _safeArea.anchorMin = new Vector2(safe.xMin / size.x, safe.yMin / size.y);
            _safeArea.anchorMax = new Vector2(safe.xMax / size.x, safe.yMax / size.y);
            _safeArea.offsetMin = _safeArea.offsetMax = Vector2.zero;
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 size, Vector2 position)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1);
            rect.pivot = new Vector2(.5f, 1);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return rect;
        }

        private static Image Line(string name, Transform parent, float y)
        {
            var image = Rect(name, parent, new Vector2(56, 5), new Vector2(0, y)).gameObject.AddComponent<Image>();
            image.sprite = Resources.Load<Sprite>(LobbyUiResources.PanelResourcePath);
            image.type = Image.Type.Sliced;
            image.raycastTarget = false;
            return image;
        }

        private static TMP_Text Label(string name, Transform parent, float height, float y, LobbyUiTokens.TypeStyle style)
        {
            var label = Rect(name, parent, new Vector2(300, height), new Vector2(0, y)).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = LobbyUiResources.LoadFont(style.Face);
            label.fontSize = style.Size;
            label.fontWeight = (FontWeight)style.Weight;
            label.enableAutoSizing = false;
            label.color = LobbyUiTokens.WarmIvory;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            label.richText = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            var shadow = label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = LobbyUiTokens.WithAlpha(LobbyUiTokens.InkNavy, .8f);
            shadow.effectDistance = new Vector2(1, -1);
            return label;
        }
    }
}
