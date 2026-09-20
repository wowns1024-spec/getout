using System.Collections.Generic;
using System.Text;
using GetOut.Interaction;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GetOut.UI.PersonalStatusHudElements;

namespace GetOut.UI
{
    /// <summary>
    /// 금고 미니게임 화면. 공통 프레임 + 1단계 키패드 + 2단계 타이밍 바 + 3단계 연타 게이지를 그린다.
    ///
    /// <para>
    /// 2·3단계는 <b>값을 그리기만 한다.</b> 마커 위치·존·게이지는 피드가 이 피어의 틱 기준으로 계산해 준
    /// 값(<c>BarPosition01</c> 등)이며 UI 는 시간을 재지 않고 캐시하지 않는다 — 존 반폭은 시도마다 달라진다.
    /// 스페이스바는 UI 가 가로채지 않는다(누른 틱이 판정이라 RPC 로 보내면 지연이 섞인다).
    /// 존 위치 전환은 즉시(트윈 없음) — 시도마다 자리가 바뀐다는 것을 플레이어가 알아야 한다.
    /// </para>
    ///
    /// <para>
    /// <b>연출을 더하지 않는다.</b> 조작은 무소음이고 소리는 실수했을 때만 나며 그것이
    /// 집주인에게 가는 정보다. 성공음·실패음·붉은 플래시를 UI 가 얹으면 그 규칙이 깨진다.
    /// 「단계 실패」 화면도 없다 — 비용은 시간과 소음뿐이다.
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SafeMinigameView : MonoBehaviour
    {
        private const float PanelWidth = 880, PanelHeight = 660;

        private ISafeMinigameSource _source;
        private bool _subscribed, _built;
        private long _painted = -1;
        private int _paintedDenyRevision = -1;

        private RectTransform _root, _panel, _entryRow, _keypad, _logContent;
        private RectTransform _lockBody, _openBody;
        private const float TrackWidth = PanelWidth - 64;
        private readonly Image[] _streakDots = new Image[SafeDialRules.LockRequiredStreak];
        private TMP_Text _streakLabel, _openLabel;
        private CanvasGroup _panelGroup, _denyGroup;
        private Image _dim;
        private ScrollRect _log;
        private TMP_Text _stepLabel, _stageLabel, _beepLabel, _missLabel, _totalLabel,
                         _hintLabel, _teamLabel, _stageHint, _denyLabel, _logEmpty;
        /// 입력 칸. <b>길이가 형식에서 온다</b> — 상수 배열로 두면 자릿수가 바뀔 때 칸만 옛 개수로 남는다.
        private TMP_Text[] _entrySlots = System.Array.Empty<TMP_Text>();
        private Image[] _entrySlotFills = System.Array.Empty<Image>();
        // 자리별 판정 표시 — 추측이 확정된 순간부터 1초. 순번(LandedSerial)이 바뀔 때만 시작한다.
        private int _revealSerial;
        private SafeDialGuessRecord _reveal;
        private double _revealUntil;
        /// 지금 지어 둔 형식. 이것과 스냅샷의 형식이 갈리면 입력 칸·키패드를 다시 짓는다.
        private SafeDialFormat _builtFormat;
        private readonly Dictionary<int, Button> _digits = new();
        private readonly Dictionary<int, Image> _digitFills = new();
        private readonly Dictionary<int, TMP_Text> _digitLabels = new();
        private readonly List<TMP_Text> _logLines = new();
        private readonly StringBuilder _accessible = new();

        public Canvas HudCanvas { get; private set; }
        public Button SubmitButton { get; private set; }
        public Button BackspaceButton { get; private set; }
        public Button CloseButton { get; private set; }

        /// 검사기가 기하를 읽는 자리. 2단계 존·마커, 3단계 채움. 값은 트랙 폭 기준 픽셀이다.
        public RectTransform LockZone { get; private set; }
        public RectTransform LockMarker { get; private set; }
        public RectTransform OpenFill { get; private set; }
        public float TrackPixelWidth => TrackWidth;
        /// i 번째 연속 점이 채워졌는가(0 기준). 범위 밖이면 false.
        public bool StreakDotFilled(int i) => i >= 0 && i < _streakDots.Length && _streakDots[i].color == LobbyUiTokens.PlayfulYellow;

        /// <summary>검사기가 읽는 화면 요약. 실제로 그려진 것만 담는다.</summary>
        public string AccessibleText { get; private set; } = string.Empty;

        /// <summary>숫자 버튼을 검사기가 누를 수 있게 낸다. 없는 숫자는 null 이다.</summary>
        public Button Digit(int digit) => _digits.TryGetValue(digit, out var button) ? button : null;

        private void Awake() => Build();
        private void OnEnable() { Build(); Subscribe(); Repaint(true); }
        private void OnDisable() { Unsubscribe(); }
        private void OnDestroy() { Unsubscribe(); }

        public void Bind(ISafeMinigameSource source)
        {
            Build();
            if (ReferenceEquals(_source, source)) { Repaint(true); return; }
            Unsubscribe();
            _source = source;
            Subscribe();
            Repaint(true);
        }

        private void Subscribe()
        {
            if (_subscribed || _source == null || !isActiveAndEnabled) return;
            _source.Changed += OnChanged;
            _subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!_subscribed) return;
            _source.Changed -= OnChanged;
            _subscribed = false;
        }

        private void OnChanged() => Repaint(false);
        private void LateUpdate()
        {
            // 자리별 색은 1초만 보인다 — 지문은 그대로라 만료 순간 한 번 강제로 다시 그린다.
            bool expired = _revealUntil > 0 && Time.unscaledTimeAsDouble >= _revealUntil;
            if (expired) _revealUntil = 0;
            Repaint(expired);
        }
        // --- 그리기 ---

        private void Repaint(bool force)
        {
            if (!_built) return;
            var s = _source?.CurrentSnapshot;
            if (s == null) { SetPanel(false); SetDeny(null, -1); return; }

            SetPanel(s.IsShown);
            SetDeny(s, s.DenyRevision);
            if (!s.IsShown)
            {
                // 패널이 닫혀 있어도 거부 문구는 뜬다. 요약도 그 사실을 적는다 —
                // 지난 패널 내용을 남겨 두면 검사 보고가 실제와 어긋난다.
                AccessibleText = string.IsNullOrEmpty(s.DenyText) ? "hidden" : "hidden | " + s.DenyText;
                return;
            }

            // 형식이 갈리면 입력 칸과 키패드를 다시 짓는다. <b>지문 비교보다 먼저다</b> —
            // 지문이 같다고 건너뛰면 새 형식인데 화면만 옛 모양으로 남는다.
            if (s.Format != _builtFormat)
            {
                BuildDialFormat(s.Format);
                force = true;
            }

            long fingerprint = Fingerprint(s);
            if (!force && fingerprint == _painted) return;
            _painted = fingerprint;

            bool dial = s.Stage == SafeStage.Dial;
            bool lockStage = s.Stage == SafeStage.Lock;
            bool open = s.Stage == SafeStage.Open;
            _stepLabel.text = Format(SafeMinigameTextKeys.StageStep, StepNumber(s.Stage));
            _stageLabel.text = Text(StageKey(s.Stage));
            _beepLabel.text = Format(SafeMinigameTextKeys.BeepLabel, s.BeepCount);
            // 삑이 막 올랐을 때만 색을 바꾼다. 소리도 플래시도 없다.
            _beepLabel.color = s.BeepJustRaised ? LobbyUiTokens.Warning : LobbyUiTokens.WarmIvory;

            _entryRow.gameObject.SetActive(dial);
            _keypad.gameObject.SetActive(dial);
            SubmitButton.gameObject.SetActive(dial);
            BackspaceButton.gameObject.SetActive(dial);
            // 키패드만 남긴다(디자인 결정 2026-09-18·19) — 미스·총 시도 줄도 기록 메모와 함께 걷는다.
            // 값 계산은 그대로 둔다: 다시 켜려면 이 두 줄을 dial 로 되돌리면 된다.
            _missLabel.gameObject.SetActive(false);
            _totalLabel.gameObject.SetActive(false);
            // 「2S2B」 메모는 없앤다 — 키패드만(디자인 결정 2026-09-18). 총 횟수·미스 표시는 남는다.
            _log.gameObject.SetActive(false);
            _stageHint.gameObject.SetActive(!dial);
            _lockBody.gameObject.SetActive(lockStage);
            _openBody.gameObject.SetActive(open);

            if (dial) PaintDial(s);
            else if (lockStage) PaintLock(s);
            else PaintOpen(s);

            _hintLabel.text = Text(SafeMinigameTextKeys.ReleaseHint);
            _teamLabel.text = Text(SafeMinigameTextKeys.TeamHint);
            BuildAccessible(s, dial);
        }

        private void PaintDial(SafeMinigameSnapshot s)
        {
            // 추측이 확정된 순간 그 자리마다 스트라이크=초록, 볼=연노랑을 1초 보여주고 「····」로 돌아간다.
            // 마스크가 0 인 기록(옛 생성자·복제 해제)은 색을 입히지 않는다 — Interaction 공급 안내(09-18).
            if (s.LandedSerial != _revealSerial)
            {
                _revealSerial = s.LandedSerial;
                bool colored = (s.LandedRecord.StrikeMask | s.LandedRecord.BallMask) != 0 && !string.IsNullOrEmpty(s.LandedRecord.Guess);
                _reveal = s.LandedRecord;
                _revealUntil = colored ? Time.unscaledTimeAsDouble + 1.0 : 0;
            }
            bool revealing = _revealUntil > 0 && Time.unscaledTimeAsDouble < _revealUntil;
            string entry = revealing ? _reveal.Guess : (s.Entry ?? string.Empty);
            for (int i = 0; i < _entrySlots.Length; i++)
            {
                bool filled = i < entry.Length;
                _entrySlots[i].text = filled ? entry[i].ToString() : "·";
                _entrySlots[i].color = filled ? LobbyUiTokens.InkNavy : LobbyUiTokens.DisabledLabel;
                Color fill = LobbyUiTokens.WarmIvory;
                if (revealing && filled)
                {
                    switch (_reveal.VerdictAt(i))
                    {
                        case SafeDialDigitVerdict.Strike: fill = LobbyUiTokens.Success; break;
                        case SafeDialDigitVerdict.Ball: fill = LobbyUiTokens.PlayfulYellow; break;
                    }
                }
                if (i < _entrySlotFills.Length && _entrySlotFills[i] != null) _entrySlotFills[i].color = fill;
            }

            for (int digit = _builtFormat.DigitMin; digit <= _builtFormat.DigitMax; digit++)
            {
                if (!_digits.TryGetValue(digit, out var button)) continue;
                // 이미 쓴 숫자는 잠근다 — 중복 금지를 UI 가 먼저 반영하라는 계약이다.
                bool used = (s.UsedDigits & (1 << digit)) != 0;
                bool full = entry.Length >= _builtFormat.DigitCount;
                bool usable = !used && !full && !revealing;
                button.interactable = usable;
                _digitFills[digit].color = usable ? LobbyUiTokens.WarmIvory : LobbyUiTokens.DisabledSurface;
                _digitLabels[digit].color = usable ? LobbyUiTokens.InkNavy : LobbyUiTokens.DisabledLabel;
            }

            SubmitButton.interactable = s.CanSubmit && !revealing;
            BackspaceButton.interactable = !revealing && (s.Entry?.Length ?? 0) > 0;

            _missLabel.text = Format(SafeMinigameTextKeys.DialMiss, s.MissCount, s.MissesUntilBeep);
            _totalLabel.text = Format(SafeMinigameTextKeys.DialTotal, s.TotalGuessCount);
            PaintLog(s);
        }

        private void PaintLock(SafeMinigameSnapshot s)
        {
            _stageHint.text = Text(SafeMinigameTextKeys.LockHint);

            // 존 = [중심 − 반폭, 중심 + 반폭]. 바 밖으로 나가지 않게 0~1 로 자르되 값 자체는 바꾸지 않는다.
            float left = Mathf.Clamp01(s.ZoneCenter01 - s.ZoneHalfWidth01);
            float right = Mathf.Clamp01(s.ZoneCenter01 + s.ZoneHalfWidth01);
            Place(LockZone, left * TrackWidth, 0, Mathf.Max(0, right - left) * TrackWidth, 28);

            // 마커는 트랙보다 위아래로 8 씩 길게 — 존 위에 겹쳐도 보인다.
            float marker = Mathf.Clamp01(s.BarPosition01) * TrackWidth;
            Place(LockMarker, marker - 4, 8, 8, 44);

            // 연속 점. 미스로 0 이 되면 전부 비운다 — 연출 없이 즉시.
            int streak = Mathf.Clamp(s.LockStreak, 0, _streakDots.Length);
            for (int i = 0; i < _streakDots.Length; i++)
                _streakDots[i].color = i < streak ? LobbyUiTokens.PlayfulYellow : LobbyUiTokens.DisabledLabel;
            _streakLabel.text = Format(SafeMinigameTextKeys.LockStreak, streak, SafeDialRules.LockRequiredStreak);
        }

        private void PaintOpen(SafeMinigameSnapshot s)
        {
            _stageHint.text = Text(SafeMinigameTextKeys.OpenHint);
            float progress = Mathf.Clamp01(s.OpenProgress01);
            Place(OpenFill, 0, 0, progress * TrackWidth, 40);
            // 초당 10회 상한을 넘는 탭은 무시된다(문서 §7) — 게이지가 안 오르는 구간이 있어도 정상이라 따로 표시하지 않는다.
            _openLabel.text = Format(SafeMinigameTextKeys.OpenProgress, Mathf.RoundToInt(progress * 100f));
        }

        private void PaintLog(SafeMinigameSnapshot s)
        {
            var records = s.Records;
            int count = records?.Count ?? 0;
            // 기록은 오래된 것부터 온다. 위→아래로 같은 순서로 쌓고 최신이 보이게 끝으로 내린다.
            EnsureLogLines(count);
            for (int i = 0; i < _logLines.Count; i++)
            {
                bool live = i < count;
                _logLines[i].gameObject.SetActive(live);
                if (!live) continue;
                var record = records[i];
                _logLines[i].text = Format(SafeMinigameTextKeys.DialRecord, record.Guess, record.Strikes, record.Balls);
            }

            _logEmpty.gameObject.SetActive(count == 0);
            if (count == 0) _logEmpty.text = Text(SafeMinigameTextKeys.DialEmpty);

            // 32줄을 넘기면 앞이 버려진다. 「총 N회 중 최근 32회」를 적어 잘렸다는 사실을 숨기지 않는다.
            bool truncated = s.TotalGuessCount > count;
            _totalLabel.text = truncated
                ? Format(SafeMinigameTextKeys.DialTruncated, s.TotalGuessCount, count)
                : Format(SafeMinigameTextKeys.DialTotal, s.TotalGuessCount);

            _logContent.sizeDelta = new Vector2(_logContent.sizeDelta.x, Mathf.Max(1, count) * 32f + 8f);
            if (_log.verticalNormalizedPosition > 0f) _log.verticalNormalizedPosition = 0f;   // 최신이 보이게
        }

        private void EnsureLogLines(int count)
        {
            while (_logLines.Count < count)
            {
                var line = Label("Record" + _logLines.Count, _logContent, 18, LobbyUiTokens.FontFace.NotoRegular);
                Place(line.rectTransform, 12, -4 - _logLines.Count * 32f, 380, Box(18));
                line.color = LobbyUiTokens.WarmIvory;
                _logLines.Add(line);
            }
        }

        private void SetPanel(bool shown)
        {
            if (_panelGroup == null) return;
            _panelGroup.alpha = shown ? 1 : 0;
            _panelGroup.interactable = shown;
            _panelGroup.blocksRaycasts = shown;
            _dim.enabled = shown;
            if (!shown) _painted = -1;
        }

        /// <summary>
        /// 거부 문구는 <b>패널이 닫혀 있어도 뜬다.</b> E 로 시작하려다 거부되는 시점에는
        /// 조작 권한이 없어 <c>IsShown</c> 이 거짓이라, 패널에 매달면 아무것도 보이지 않는다.
        /// </summary>
        private void SetDeny(SafeMinigameSnapshot s, int revision)
        {
            bool has = s != null && s.DenyReason != SafeOperationDenyReason.None && !string.IsNullOrEmpty(s.DenyText);
            // 문구는 매번 넣는다. 사유가 같아도 언어가 바뀌면 글자가 달라지기 때문이다.
            // 표시가 꺼지는 시점은 공급자가 정한다 — View 는 자체 타이머를 두지 않는다.
            if (has) { _paintedDenyRevision = revision; _denyLabel.text = s.DenyText; }
            else _paintedDenyRevision = -1;
            _denyGroup.alpha = has ? 1 : 0;
        }

        private void BuildAccessible(SafeMinigameSnapshot s, bool dial)
        {
            _accessible.Clear();
            _accessible.Append(_stepLabel.text).Append(' ').Append(_stageLabel.text);
            _accessible.Append(" | ").Append(_beepLabel.text);
            if (dial)
            {
                _accessible.Append(" | ").Append(string.IsNullOrEmpty(s.Entry) ? "----" : s.Entry);
                _accessible.Append(" | ").Append(_missLabel.text);
                _accessible.Append(" | ").Append(_totalLabel.text);
                _accessible.Append(" | submit=").Append(s.CanSubmit ? "on" : "off");
            }
            else if (s.Stage == SafeStage.Lock)
            {
                _accessible.Append(" | ").Append(_stageHint.text);
                _accessible.Append($" | bar={s.BarPosition01:F2} zone={s.ZoneCenter01:F2}±{s.ZoneHalfWidth01:F3}");
                _accessible.Append(" | ").Append(_streakLabel.text);
            }
            else
            {
                _accessible.Append(" | ").Append(_stageHint.text);
                _accessible.Append(" | ").Append(_openLabel.text);
            }
            AccessibleText = _accessible.ToString();
        }

        private static int StepNumber(SafeStage stage) => stage switch
        {
            SafeStage.Dial => 1,
            SafeStage.Lock => 2,
            _ => 3,
        };

        private static string StageKey(SafeStage stage) => stage switch
        {
            SafeStage.Dial => SafeMinigameTextKeys.StageDial,
            SafeStage.Lock => SafeMinigameTextKeys.StageLock,
            _ => SafeMinigameTextKeys.StageOpen,
        };

        private static long Fingerprint(SafeMinigameSnapshot s)
        {
            unchecked
            {
                long hash = 17;
                hash = hash * 31 + (int)s.Stage;
                hash = hash * 31 + s.Format.GetHashCode();
                hash = hash * 31 + (s.Entry?.GetHashCode() ?? 0);
                hash = hash * 31 + s.UsedDigits;
                hash = hash * 31 + (s.CanSubmit ? 1 : 0);
                hash = hash * 31 + s.MissCount;
                hash = hash * 31 + s.TotalGuessCount;
                hash = hash * 31 + (s.Records?.Count ?? -1);
                hash = hash * 31 + s.LandedSerial;
                hash = hash * 31 + s.BeepCount;
                hash = hash * 31 + (s.BeepJustRaised ? 1 : 0);
                // 2·3단계 연속값은 1/1000 로 양자화한다 — 픽셀 아래 변화로 매 프레임 다시 그리지 않게.
                if (s.Stage == SafeStage.Lock)
                {
                    hash = hash * 31 + Mathf.RoundToInt(s.BarPosition01 * 1000f);
                    hash = hash * 31 + Mathf.RoundToInt(s.ZoneCenter01 * 1000f);
                    hash = hash * 31 + Mathf.RoundToInt(s.ZoneHalfWidth01 * 1000f);
                    hash = hash * 31 + s.LockStreak;
                }
                if (s.Stage == SafeStage.Open) hash = hash * 31 + Mathf.RoundToInt(s.OpenProgress01 * 1000f);
                return hash;
            }
        }

        private string Text(string key) => _source?.Format(key) ?? string.Empty;
        private string Format(string key, params object[] args) => _source?.Format(key, args) ?? string.Empty;

        // --- 구성 ---

        /// <summary>
        /// 한 줄 라벨. <b>칸 높이는 승인 행간이 아니라 글꼴의 실제 줄 높이로 잡는다.</b>
        ///
        /// <para>
        /// 승인 행간(22pt → 28)을 그대로 rect 높이로 쓰면 NotoSansKR 의 실제 줄 높이(31.9)가 넘쳐
        /// <c>Ellipsis</c> 가 그 줄을 <b>통째로 버린다</b> — 배경 스프라이트만 남고 글자가 사라진다.
        /// 행간 자체는 디자인 시스템 값이라 건드리지 않고, 담는 칸만 넉넉히 준다.
        /// </para>
        /// </summary>
        private static TMP_Text Line(string name, Transform parent, int size, LobbyUiTokens.FontFace face,
            Color color, float lineHeight) => InGameMenuElements.Text(name, parent, size, face, color, lineHeight);

        /// 글꼴 줄 높이를 담을 수 있는 칸 높이. 실측(진단 로그) 기준 1.6배면 한영 모두 들어간다.
        private static float Box(int fontSize) => Mathf.Ceil(fontSize * 1.6f);


        private void Build()
        {
            if (_built) return;
            _built = true;

            var canvasObject = new GameObject("SafeMinigameCanvas", typeof(RectTransform));
            canvasObject.transform.SetParent(transform, false);
            HudCanvas = canvasObject.AddComponent<Canvas>();
            HudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // HUD(11~14) 위, 인게임 메뉴(60) 아래. 메뉴가 열리면 메뉴가 덮는다.
            HudCanvas.sortingOrder = 40;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            canvasObject.AddComponent<GraphicRaycaster>();

            _root = (RectTransform)canvasObject.transform;
            _dim = _root.gameObject.AddComponent<Image>();
            // 전체를 가리지 않는다 — 주변 소리·상황 인지를 위해 옅게만 덮는다(문서 §7).
            _dim.color = new Color(0, 0, 0, .35f);
            _dim.raycastTarget = true;

            BuildPanel();
            BuildDeny();
            SetPanel(false);
        }

        private void BuildPanel()
        {
            _panel = Rect("Panel", _root, 0, 0, PanelWidth, PanelHeight);
            _panel.anchorMin = _panel.anchorMax = _panel.pivot = new Vector2(.5f, .5f);
            _panel.anchoredPosition = Vector2.zero;
            Panel(_panel, LobbyUiTokens.InkNavy);
            _panelGroup = _panel.gameObject.AddComponent<CanvasGroup>();

            // 머리
            _stepLabel = Line("Step", _panel, 22, LobbyUiTokens.FontFace.NotoMedium, LobbyUiTokens.PlayfulYellow, 28);
            Place(_stepLabel.rectTransform, 32, -30, 80, Box(22));
            _stageLabel = Line("Stage", _panel, 32, LobbyUiTokens.FontFace.NotoBold, LobbyUiTokens.WarmIvory, 40);
            Place(_stageLabel.rectTransform, 112, -24, 300, Box(32));
            _beepLabel = Line("Beep", _panel, 22, LobbyUiTokens.FontFace.NotoMedium, LobbyUiTokens.WarmIvory, 28);
            Place(_beepLabel.rectTransform, PanelWidth - 372, -30, 280, Box(22));
            _beepLabel.alignment = TextAlignmentOptions.MidlineRight;

            CloseButton = SmallButton("Close", _panel, "×", PanelWidth - 64, -20, 48, 48, () => _source?.RequestRelease());

            BuildDialBody();

            // 발
            _hintLabel = Line("ReleaseHint", _panel, 18, LobbyUiTokens.FontFace.NotoRegular, LobbyUiTokens.WarmIvory, 24);
            Place(_hintLabel.rectTransform, 32, -(PanelHeight - 82), PanelWidth - 64, Box(18));
            _teamLabel = Line("TeamHint", _panel, 16, LobbyUiTokens.FontFace.NotoRegular, LobbyUiTokens.DisabledSurface, 22);
            Place(_teamLabel.rectTransform, 32, -(PanelHeight - 52), PanelWidth - 64, Box(16));
        }

        private void BuildDialBody()
        {
            // 입력 칸과 키패드는 형식에서 짓는다. 피드가 아직 값을 안 실었으면 폴백으로 서고,
            // 실리는 순간 Repaint 가 다시 짓는다.
            BuildDialFormat(SafeDialFormat.Fallback);

            BackspaceButton = SmallButton("Backspace", _panel, "←", 32, -500, 118, 56, () => _source?.Backspace());
            SubmitButton = SmallButton("Submit", _panel, "OK", 162, -500, 250, 56, () => _source?.Submit(), primary: true);

            _missLabel = Line("Miss", _panel, 18, LobbyUiTokens.FontFace.NotoMedium, LobbyUiTokens.Warning, 24);
            Place(_missLabel.rectTransform, 444, -96, 404, Box(18));
            _totalLabel = Line("Total", _panel, 16, LobbyUiTokens.FontFace.NotoRegular, LobbyUiTokens.DisabledSurface, 22);
            Place(_totalLabel.rectTransform, 444, -128, 404, Box(16));

            // 기록 로그
            var viewport = Rect("LogViewport", _panel, 444, -166, 404, 386);
            Panel(viewport, new Color(0, 0, 0, .25f));
            viewport.gameObject.AddComponent<RectMask2D>();
            _logContent = Rect("LogContent", viewport, 0, 0, 404, 400);
            _log = viewport.gameObject.AddComponent<ScrollRect>();
            _log.content = _logContent;
            _log.viewport = viewport;
            _log.horizontal = false;
            _log.movementType = ScrollRect.MovementType.Clamped;
            _log.scrollSensitivity = 24;

            _logEmpty = Line("LogEmpty", viewport, 16, LobbyUiTokens.FontFace.NotoRegular, LobbyUiTokens.DisabledLabel, 22);
            Place(_logEmpty.rectTransform, 12, -12, 380, Box(16));

            _stageHint = Line("StageHint", _panel, 22, LobbyUiTokens.FontFace.NotoMedium, LobbyUiTokens.WarmIvory, 28);
            Place(_stageHint.rectTransform, 32, -200, PanelWidth - 64, Box(22));
            _stageHint.alignment = TextAlignmentOptions.Midline;

            BuildLockBody();
            BuildOpenBody();
        }

        /// <summary>
        /// 입력 칸과 키패드를 형식에 맞춰 짓는다. <b>형식이 갈릴 때마다 다시 부른다.</b>
        ///
        /// <para>
        /// 키패드는 3열 격자다. 풀이 1~9 면 지금까지와 같은 3×3 이고, 그보다 적거나 많으면
        /// 줄 수만 달라진다. <b>열 수를 형식에서 뽑지 않는 이유</b>는 패널 폭(380)이 고정이라
        /// 3열이 들어가는 최대이기 때문이다 — 열을 늘리면 버튼이 패널 밖으로 나간다.
        /// </para>
        /// </summary>
        private void BuildDialFormat(SafeDialFormat format)
        {
            // 먼저 끄고 버린다. Destroy 는 프레임 끝에 실제로 지우므로, 끄지 않으면
            // 이번 프레임에 옛 칸과 새 칸이 겹쳐 보인다.
            if (_entryRow != null) { _entryRow.gameObject.SetActive(false); Destroy(_entryRow.gameObject); }
            if (_keypad != null) { _keypad.gameObject.SetActive(false); Destroy(_keypad.gameObject); }
            _digits.Clear();
            _digitFills.Clear();
            _digitLabels.Clear();

            _entryRow = Rect("Entry", _panel, 32, -96, 380, 72);
            _entrySlots = new TMP_Text[format.DigitCount];
            _entrySlotFills = new Image[format.DigitCount];
            for (int i = 0; i < format.DigitCount; i++)
            {
                var slot = Rect("Slot" + i, _entryRow, i * 96f, 0, 84, 72);
                Panel(slot, LobbyUiTokens.WarmIvory);
                _entrySlotFills[i] = slot.GetComponent<Image>();
                var label = Line("SlotLabel" + i, slot, 44, LobbyUiTokens.FontFace.NotoBold, LobbyUiTokens.InkNavy, 52);
                Stretch(label.rectTransform);
                label.alignment = TextAlignmentOptions.Midline;
                _entrySlots[i] = label;
            }

            const int columns = 3;
            int rows = (format.PoolSize + columns - 1) / columns;
            _keypad = Rect("Keypad", _panel, 32, -188, 380, rows * 100f);
            for (int digit = format.DigitMin; digit <= format.DigitMax; digit++)
            {
                int index = digit - format.DigitMin;
                float x = (index % columns) * 130f, y = -(index / columns) * 100f;
                int captured = digit;
                var button = SmallButton("Digit" + digit, _keypad, digit.ToString(), x, y, 118, 88,
                    () => _source?.AppendDigit(captured));
                _digits[digit] = button;
                _digitFills[digit] = button.targetGraphic as Image;
                _digitLabels[digit] = button.GetComponentInChildren<TMP_Text>(true);
            }

            _builtFormat = format;
        }

        private void BuildLockBody()
        {
            _lockBody = Rect("LockBody", _panel, 32, -272, TrackWidth, 160);

            // 가로 바 하나. 존을 채우고 마커를 얹는다. 세 값 모두 매 프레임 갱신(PaintLock).
            var track = Rect("LockTrack", _lockBody, 0, 0, TrackWidth, 28);
            Panel(track, new Color(0, 0, 0, .35f));
            LockZone = Rect("LockZone", track, 0, 0, 0, 28);
            Panel(LockZone, LobbyUiTokens.Success);
            LockMarker = Rect("LockMarker", track, -4, 8, 8, 44);
            var markerFill = LockMarker.gameObject.AddComponent<Image>();
            markerFill.raycastTarget = false;
            markerFill.color = LobbyUiTokens.PlayfulYellow;

            // 연속 점(SafeDialRules.LockRequiredStreak 개). 채움 = 연속 성공 수.
            for (int i = 0; i < _streakDots.Length; i++)
            {
                var dot = Rect("StreakDot" + i, _lockBody, i * 40f, -72, 28, 28);
                _streakDots[i] = Panel(dot, LobbyUiTokens.DisabledLabel);
            }
            _streakLabel = Line("Streak", _lockBody, 20, LobbyUiTokens.FontFace.NotoMedium, LobbyUiTokens.WarmIvory, 26);
            Place(_streakLabel.rectTransform, _streakDots.Length * 40f + 8, -72, 400, Box(20));
            _lockBody.gameObject.SetActive(false);
        }

        private void BuildOpenBody()
        {
            _openBody = Rect("OpenBody", _panel, 32, -272, TrackWidth, 120);
            var track = Rect("OpenTrack", _openBody, 0, 0, TrackWidth, 40);
            Panel(track, new Color(0, 0, 0, .35f));
            OpenFill = Rect("OpenFill", track, 0, 0, 0, 40);
            Panel(OpenFill, LobbyUiTokens.Success);
            _openLabel = Line("OpenPercent", _openBody, 28, LobbyUiTokens.FontFace.NotoBold, LobbyUiTokens.WarmIvory, 34);
            Place(_openLabel.rectTransform, 0, -60, TrackWidth, Box(28));
            _openLabel.alignment = TextAlignmentOptions.Midline;
            _openBody.gameObject.SetActive(false);
        }

        private void BuildDeny()
        {
            var toast = Rect("Deny", _root, 0, 0, 640, 56);
            toast.anchorMin = toast.anchorMax = toast.pivot = new Vector2(.5f, .5f);
            toast.anchoredPosition = new Vector2(0, -320);
            Panel(toast, LobbyUiTokens.Error);
            _denyGroup = toast.gameObject.AddComponent<CanvasGroup>();
            _denyGroup.blocksRaycasts = false;
            _denyGroup.interactable = false;
            _denyLabel = Line("DenyLabel", toast, 20, LobbyUiTokens.FontFace.NotoMedium, LobbyUiTokens.WarmIvory, 26);
            Stretch(_denyLabel.rectTransform);
            _denyLabel.alignment = TextAlignmentOptions.Midline;
            _denyGroup.alpha = 0;
        }

        private static Button SmallButton(string name, Transform parent, string caption,
            float x, float y, float w, float h, UnityEngine.Events.UnityAction callback, bool primary = false)
        {
            var root = Rect(name, parent, x, y, w, h);
            var fill = root.gameObject.AddComponent<Image>();
            fill.sprite = Resources.Load<Sprite>(LobbyUiResources.PanelResourcePath);
            fill.type = Image.Type.Sliced;
            fill.color = primary ? LobbyUiTokens.PlayfulYellow : LobbyUiTokens.WarmIvory;
            fill.raycastTarget = true;
            var button = root.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.ColorTint;
            UiSfxButtonHook.Attach(button);
            button.targetGraphic = fill;
            var label = Line(name + "Label", root, primary ? 24 : 28,
                LobbyUiTokens.FontFace.NotoBold, LobbyUiTokens.InkNavy, primary ? 30 : 34);
            Stretch(label.rectTransform);
            label.alignment = TextAlignmentOptions.Midline;
            label.text = caption;
            button.onClick.AddListener(callback);
            return button;
        }
    }
}
