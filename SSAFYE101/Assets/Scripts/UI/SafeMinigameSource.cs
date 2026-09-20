using System;
using System.Text;
using GetOut.Interaction;
using UnityEngine;
using UnityEngine.Localization.Tables;

namespace GetOut.UI
{
    /// <summary>
    /// 금고 미니게임 화면의 공급자. <b>피드를 매 프레임 폴링해 한 장으로 접고, 입력 두 통로로 요청을 보낸다.</b>
    ///
    /// <para>
    /// 판정은 전부 Host 가 한다. 여기서 하는 「검사」는 <b>제출 형식</b> 하나뿐이고, 그것도
    /// 판정을 대신하려는 것이 아니라 <b>조용히 버려지는 것을 막으려는 것</b>이다 —
    /// Host 는 형식 불량과 틱당 1건 초과분을 통지 없이 버린다.
    /// </para>
    ///
    /// <para>
    /// 2·3단계 입력(스페이스바)은 <b>건드리지 않는다.</b> 누른 틱이 곧 판정 기준이라
    /// RPC 로 돌리면 지연이 판정에 섞인다. UI 는 그 키를 가로채지도 소비하지도 않는다.
    /// </para>
    /// </summary>
    public sealed class SafeMinigameSource : ISafeMinigameSource, IDisposable
    {
        /// 거부 문구가 떠 있는 시간. 조작을 막지 않으므로 짧게 둔다.
        private const double DenySeconds = 3;

        /// 제출 직후 재제출을 막는 시간. 틱당 1건 초과분이 조용히 버려지는 것을 피한다.
        /// 4칸을 다시 채우는 데 사람 손으로는 이보다 오래 걸리므로 실사용을 막지 않는다.
        private const double SubmitCooldownSeconds = .15;

        private readonly int _sceneHandle;
        private readonly Func<double> _clock;
        private readonly SafeMinigameSnapshot _snapshot = new();
        private readonly StringBuilder _entry = new(SafeDialRules.FallbackDigitCount);

        /// 이번 판의 입력 형식. 피드가 실어 줄 때까지는 폴백이다.
        /// <b>입력 처리는 마지막으로 읽은 형식을 쓴다</b> — 키 입력은 프레임 사이에 오고
        /// 형식은 매 프레임 갱신되므로, 둘을 같은 값으로 묶어 두지 않으면 어긋난다.
        private SafeDialFormat _format = SafeDialFormat.Fallback;

        private StringTable _copy;
        private bool _allowed, _disposed;
        private bool _wasShown;
        private int _usedDigits;
        private int _lastOperator, _lastTotalGuessCount, _lastBeepCount;
        private SafeDialGuessRecord _landed;
        private int _landedSerial;
        private SafeStage _lastStage;
        private double _submitBlockedUntil, _denyUntil;
        private SafeOperationDenyReason _denyReason;
        private int _denyRevision;

        public SafeMinigameSnapshot CurrentSnapshot => _snapshot;
        public event Action Changed;

        /// <summary>제출이 실제로 나갔을 때 알린다. 검사기가 요청 도달을 재는 자리다.</summary>
        public event Action<string> Submitted;

        public SafeMinigameSource(int sceneHandle, Func<double> clock = null)
        {
            _sceneHandle = sceneHandle;
            _clock = clock ?? (() => Time.unscaledTimeAsDouble);
            InteractionDenialFeed.Denied += OnDenied;
        }

        public void SetCopy(StringTable copy) { _copy = copy; Refresh(); }
        public void SetPresentationAllowed(bool allowed) { _allowed = allowed; Refresh(); }

        // --- 입력 ---

        public void AppendDigit(int digit)
        {
            if (!CanType || !_format.IsAllowedDigit(digit)) return;
            if (_entry.Length >= _format.DigitCount) return;
            int bit = 1 << digit;
            if ((_usedDigits & bit) != 0) return;         // 중복 금지를 UI 가 먼저 반영한다
            _usedDigits |= bit;
            _entry.Append((char)('0' + digit));
            Refresh();
        }

        public void Backspace()
        {
            if (!CanType || _entry.Length == 0) return;
            int digit = _entry[_entry.Length - 1] - '0';
            _usedDigits &= ~(1 << digit);
            _entry.Length--;
            Refresh();
        }

        public void ClearEntry()
        {
            if (_entry.Length == 0 && _usedDigits == 0) return;
            ResetEntry();
            Refresh();
        }

        public bool Submit()
        {
            if (!CanType) return false;
            string guess = _entry.ToString();
            if (!_format.IsSubmittable(guess)) return false;
            if (_clock() < _submitBlockedUntil) return false;

            InteractionInputRequests.RequestSafeDialGuess(_sceneHandle, guess);
            _submitBlockedUntil = _clock() + SubmitCooldownSeconds;
            // 보낸 뒤 바로 비운다. 기록이 돌아오기를 기다리지 않는 이유는, 형식이 맞아도
            // 구독자가 없으면 조용히 버려질 수 있어 「응답을 기다리는 잠김」이 풀리지 않기 때문이다.
            ResetEntry();
            Submitted?.Invoke(guess);
            Refresh();
            return true;
        }

        public void RequestRelease()
        {
            if (!_allowed) return;
            InteractionInputRequests.RequestReleaseSafeOperation(_sceneHandle);
        }

        /// 조작 권한자이고 1단계일 때만 키패드가 산다.
        private bool CanType => _allowed && !_disposed && _snapshot.IsShown && _snapshot.Stage == SafeStage.Dial;

        // --- 폴링 ---

        /// <summary>매 프레임 부른다. 값이 달라졌을 때만 <see cref="Changed"/> 를 올린다.</summary>
        public void Refresh()
        {
            if (_disposed) return;
            SafeMinigameState state = _allowed ? SafeMinigameFeed.Get(_sceneHandle) : SafeMinigameState.Hidden;
            double now = _clock();

            // 화면이 새로 열렸거나, 조작자가 바뀌었거나, 1단계를 벗어났으면 내 입력은 버린다.
            // 팀에 남는 것은 기록·누적 미스뿐이고 입력 칸은 내 피어의 것이다.
            bool reopened = state.IsShown && !_wasShown;
            bool operatorChanged = state.OperatorActorId != _lastOperator;
            bool leftDial = state.Stage != SafeStage.Dial && _lastStage == SafeStage.Dial;
            // 총 추측 수가 올랐다 = 내 제출이 실제로 반영됐다(조작자는 한 명뿐이다).
            bool guessLanded = state.DialTotalGuessCount != _lastTotalGuessCount;
            if (reopened || operatorChanged || leftDial || guessLanded)
            {
                ResetEntry();
                if (guessLanded) _submitBlockedUntil = 0;   // 반영이 확인됐으니 쿨다운을 일찍 푼다
                // 내 제출이 실제로 늘린 경우만 「확정된 추측」으로 기억한다 — 처음 열어 기존 기록을 받는 것,
                // 조작자 교대는 아니다. 뷰가 이 기록의 자리별 판정을 1초 보여준다.
                if (guessLanded && _wasShown && !reopened && !operatorChanged &&
                    state.DialTotalGuessCount > _lastTotalGuessCount &&
                    state.DialRecords != null && state.DialRecords.Count > 0)
                {
                    _landed = state.DialRecords[state.DialRecords.Count - 1];
                    _landedSerial = state.DialTotalGuessCount;
                }            }

            bool beepRaised = state.BeepCount > _lastBeepCount;
            _wasShown = state.IsShown;
            _lastOperator = state.OperatorActorId;
            _lastStage = state.Stage;
            _lastTotalGuessCount = state.DialTotalGuessCount;
            _lastBeepCount = state.BeepCount;

            if (_denyReason != SafeOperationDenyReason.None && now >= _denyUntil)
                _denyReason = SafeOperationDenyReason.None;

            long before = Fingerprint();
            Fill(state, beepRaised);
            if (Fingerprint() != before) Changed?.Invoke();
        }

        private void Fill(in SafeMinigameState state, bool beepRaised)
        {
            _snapshot.IsShown = state.IsShown;
            _snapshot.Stage = state.Stage;
            _snapshot.OperatorActorId = state.OperatorActorId;

            _snapshot.Records = state.DialRecords;
            _snapshot.TotalGuessCount = state.DialTotalGuessCount;
            _snapshot.LandedRecord = _landed;
            _snapshot.LandedSerial = _landedSerial;
            _snapshot.MissCount = state.DialMissCount;
            _snapshot.MissesUntilBeep = SafeDialRules.MissesUntilBeep(state.DialMissCount);
            // 형식을 먼저 잡는다 — 아래 제출 가능 판정이 이 값을 쓴다.
            // <b>형식이 갈리면 쓰던 입력을 버린다.</b> 옛 형식으로 찍어 둔 네 자리는
            // 새 형식에서 제출할 수 없는데, 남겨 두면 눌리지 않는 제출 버튼만 보인다.
            var format = SafeDialFormat.From(state);
            if (format != _format)
            {
                _format = format;
                ResetEntry();
            }
            _snapshot.Format = _format;

            _snapshot.Entry = _entry.ToString();
            _snapshot.UsedDigits = _usedDigits;
            _snapshot.CanSubmit = CanType && _format.IsSubmittable(_snapshot.Entry) &&
                                  _clock() >= _submitBlockedUntil;

            _snapshot.BarPosition01 = state.BarPosition01;
            _snapshot.ZoneCenter01 = state.ZoneCenter01;
            _snapshot.ZoneHalfWidth01 = state.ZoneHalfWidth01;
            _snapshot.LockStreak = state.LockStreak;
            _snapshot.OpenProgress01 = state.OpenProgress01;

            _snapshot.BeepCount = state.BeepCount;
            _snapshot.BeepJustRaised = beepRaised;

            _snapshot.DenyReason = _denyReason;
            _snapshot.DenyRevision = _denyRevision;
            _snapshot.DenyText = _denyReason == SafeOperationDenyReason.None
                ? string.Empty
                : Text(SafeMinigameTextKeys.DenyKey(_denyReason));
        }

        /// <summary>
        /// 값이 달라졌는지 가르는 지문. 2·3단계는 매 프레임 바뀌는 연속값이라 그대로 섞고,
        /// 1단계는 이산값만 있어 실제로 바뀔 때만 올라간다.
        /// </summary>
        private long Fingerprint()
        {
            unchecked
            {
                long hash = 17;
                hash = hash * 31 + (_snapshot.IsShown ? 1 : 0);
                hash = hash * 31 + (int)_snapshot.Stage;
                hash = hash * 31 + _snapshot.OperatorActorId;
                hash = hash * 31 + _snapshot.TotalGuessCount;
                hash = hash * 31 + _landedSerial;
                hash = hash * 31 + _snapshot.MissCount;
                hash = hash * 31 + (_snapshot.Records?.Count ?? -1);
                hash = hash * 31 + (_snapshot.Entry?.GetHashCode() ?? 0);
                hash = hash * 31 + _snapshot.UsedDigits;
                hash = hash * 31 + (_snapshot.CanSubmit ? 1 : 0);
                hash = hash * 31 + _snapshot.LockStreak;
                hash = hash * 31 + _snapshot.BeepCount;
                hash = hash * 31 + _snapshot.DenyRevision;
                hash = hash * 31 + (int)_snapshot.DenyReason;
                if (_snapshot.Stage == SafeStage.Lock)
                {
                    hash = hash * 31 + _snapshot.BarPosition01.GetHashCode();
                    hash = hash * 31 + _snapshot.ZoneCenter01.GetHashCode();
                    hash = hash * 31 + _snapshot.ZoneHalfWidth01.GetHashCode();
                }
                if (_snapshot.Stage == SafeStage.Open) hash = hash * 31 + _snapshot.OpenProgress01.GetHashCode();
                return hash;
            }
        }

        private void OnDenied(int sceneHandle, InteractionDenial denial)
        {
            if (_disposed || sceneHandle != _sceneHandle) return;
            if (denial.Kind != InteractionDenialKind.SafeOperation) return;
            var reason = denial.ReasonAs<SafeOperationDenyReason>();
            // 알릴 것이 없는 사유는 띄우지 않는다(중복 요청·모르는 값).
            if (string.IsNullOrEmpty(SafeMinigameTextKeys.DenyKey(reason))) return;
            _denyReason = reason;
            _denyUntil = _clock() + DenySeconds;
            _denyRevision++;   // 같은 사유가 연달아 와도 다시 띄운다
            Refresh();
        }

        private void ResetEntry() { _entry.Length = 0; _usedDigits = 0; }

        private string Text(string key)
        {
            if (_copy == null || string.IsNullOrEmpty(key)) return string.Empty;
            return _copy.GetEntry(key)?.LocalizedValue ?? string.Empty;
        }

        /// <summary>표 문구에 값을 끼운다. 문구가 없으면 빈 문자열이다 — 키를 화면에 내보이지 않는다.</summary>
        public string Format(string key, params object[] args)
        {
            string template = Text(key);
            if (string.IsNullOrEmpty(template)) return string.Empty;
            if (args == null || args.Length == 0) return template;
            try { return string.Format(template, args); }
            catch (FormatException) { return template; }   // 번역이 자리표시자를 잃어도 화면은 선다
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            InteractionDenialFeed.Denied -= OnDenied;
            Changed = null;
            Submitted = null;
        }
    }
}
