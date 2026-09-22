using System;
using GetOut.Core;
using GetOut.Interaction;
using UnityEngine.Localization.Tables;

namespace GetOut.UI
{
    // 같은 경기 Runtime의 비활성/재활성 동안 결과 번호를 유지한다. 씬/경기 교체 시 Runtime과 함께 폐기한다.
    public sealed class InteractionHoldFeedbackMemory { public int AttemptId; }

    /// <summary>조준 후보와 Host가 공급한 홀드 진행률을 표시한다. 행동·성공은 추론하지 않는다.</summary>
    public sealed class InteractionPromptSource : IInteractionPromptSource, IDisposable
    {
        private readonly int _sceneHandle;
        private StringTable _copy;
        private string _binding = string.Empty;
        private bool _allowed, _disposed;
        private InteractableKind _lastKind;
        private int _lastId;
        private string _targetKey;
        private readonly InteractionHoldFeedbackMemory _memory;
        private readonly Func<double> _clock;
        private InteractionHoldResult _result;
        private double _resultUntil;
        private bool _configured;
        private int _notifiedAttempt;
        private bool _localThief;
        private int _progressAttempt;
        private float _progress;
        private int _keyAttempt = -1, _keyId;
        private InteractableKind _keyKind;
        private string _holdKey;
        public bool IsRescueSnapshot { get; private set; }
        public InteractionPromptSnapshot CurrentSnapshot { get; private set; }
        public event Action Changed;
        public event Action<InteractionPromptSnapshot> Feedback;

        public InteractionPromptSource(int sceneHandle, InteractionHoldFeedbackMemory memory = null, Func<double> clock = null)
        {
            _sceneHandle = sceneHandle;
            _memory = memory ?? new InteractionHoldFeedbackMemory();
            _clock = clock ?? (() => UnityEngine.Time.unscaledTimeAsDouble);
            InteractionHoldFeed.Completed += OnResult;
            InputFocus.Changed += OnFocusChanged;
            LocalAvatarCamera.Lost += OnCameraChanged;
            LocalAvatarCamera.Ready += OnCameraChanged;
        }

        public void SetCopy(StringTable copy) { if (_disposed) return; _copy = copy; Refresh(); }
        // 역할은 실제 경기 명부에서 공급한다. 조준 후보만으로 구조 가능/장비 보유를 추론하지 않는다 —
        // 가위 보유는 공개 보유 정보(WeaponLoadoutFeed)를 읽는 것이고, 그 정보가 없으면 중립 안내로 남긴다.
        public void SetLocalThief(bool thief) { if (_disposed || _localThief == thief) return; _localThief = thief; _result = default; Refresh(); }
        public void SetBinding(string binding) { if (_disposed) return; _binding = binding ?? string.Empty; Refresh(); }
        public void SetPresentationAllowed(bool allowed) { if (_disposed) return; _configured = true; _allowed = allowed; Refresh(); }
        private void OnFocusChanged(int scene, bool focused) { if (scene == _sceneHandle) Refresh(); }
        private void OnCameraChanged(int scene) { if (scene == _sceneHandle) Refresh(); }
        private void OnResult(int scene, InteractionHoldResult result)
        {
            if (_disposed || scene != _sceneHandle) return;
            Accept(result);
            Refresh();
        }

        private bool CanPresent => _allowed && _copy != null && LocalAvatarCamera.IsReady(_sceneHandle) &&
            !InputFocus.IsUiFocused(_sceneHandle) && !SafeMinigameFeed.Get(_sceneHandle).IsShown &&
            !TrapPreviewFeed.Get(_sceneHandle).IsShown && !TrapWorkFeed.Get(_sceneHandle).IsWorking;

        private void Accept(InteractionHoldResult result)
        {
            if (!_configured || !result.HasValue || result.AttemptId <= _memory.AttemptId) return;
            _memory.AttemptId = result.AttemptId;
            var hold = InteractionHoldFeed.Get(_sceneHandle);
            // 늦게 온 이전 시도가 현재 새 시도의 게이지를 덮지 않게 한다.
            if (!CanPresent || !SupportsResult(result) ||
                (hold.IsHolding && hold.AttemptId > result.AttemptId)) return;
            _result = result;
            _resultUntil = _clock() + (result.Outcome == HoldOutcome.Denied ? 1.0 : result.Outcome == HoldOutcome.Canceled ? .4 : .6);
        }

        public void Refresh()
        {
            if (_disposed) return;
            var aim = AimStateFeed.Get(_sceneHandle);
            var work = TrapWorkFeed.Get(_sceneHandle);
            var hold = InteractionHoldFeed.Get(_sceneHandle);
            Accept(hold.LastResult);
            if (!CanPresent || (hold.IsHolding && hold.AttemptId > _result.AttemptId)) _result = default;
            if (_result.HasValue && _clock() >= _resultUntil) _result = default;
            if (_result.HasValue)
            {
                var resultKey = TargetCopyKey(_result.Target);
                string stateKey = _result.Outcome == HoldOutcome.Completed ? "hold-complete" :
                    _result.Outcome == HoldOutcome.Canceled ? "hold-canceled" : "hold-denied";
                var state = _result.Outcome == HoldOutcome.Completed ? InteractionPromptState.Complete :
                    _result.Outcome == HoldOutcome.Canceled ? InteractionPromptState.Interrupted : InteractionPromptState.Error;
                bool rescue = _localThief && _result.Target == InteractableKind.RestrainedPlayer;
                string primary = _copy.GetEntry(rescue ? stateKey.Replace("hold-", "rescue-") : stateKey)?.LocalizedValue;
                string secondary = _copy.GetEntry(resultKey)?.LocalizedValue;
                if (_result.Outcome == HoldOutcome.Denied)
                {
                    string reasonKey = _result.DenyReason switch
                    {
                        HoldDenyReason.TooFar => "hold-too-far",
                        HoldDenyReason.NoLineOfSight => "hold-no-sight",
                        HoldDenyReason.TargetBusy or HoldDenyReason.AlreadyInProgress => "hold-busy",
                        HoldDenyReason.MissingEquipment => "hold-equipment",
                        HoldDenyReason.EscapeNotOpen => "hold-not-open",
                        HoldDenyReason.EscapeClosed => "hold-closed",
                        _ => "hold-unavailable"
                    };
                    secondary += " · " + _copy.GetEntry(reasonKey)?.LocalizedValue;
                }
                if (!string.IsNullOrEmpty(primary) && !string.IsNullOrEmpty(secondary))
                {
                    // 결과는 조준 후보가 아니라 Host가 지정한 시도/대상에 붙인다. 구체 행동은 추측하지 않는다.
                    var feedback = new InteractionPromptSnapshot(HoldKey(_result.Target, _result.TargetId, _result.AttemptId),
                        state, string.Empty, primary, secondary,
                        state == InteractionPromptState.Interrupted ? (_progressAttempt == _result.AttemptId ? _progress : (float?)null) : null);
                    Publish(feedback, rescue);
                    if (_notifiedAttempt != _result.AttemptId) { _notifiedAttempt = _result.AttemptId; Feedback?.Invoke(feedback); }
                    return;
                }
            }
            // 종료 결과가 먼저 도착한 뒤 남아 있는 같은 시도의 진행 패킷은 다시 재생하지 않는다.
            bool holding = hold.IsHolding && !(hold.AttemptId > 0 && hold.AttemptId <= _memory.AttemptId);
            // 진행 중에는 움직이는 조준점 대신 실제 예약 대상에 게이지를 고정한다.
            var targetKind = holding ? hold.Target : aim.Interactable;
            int targetId = holding ? hold.TargetId : aim.InteractableId;
            bool validHold = holding && IsCommonHoldTarget(targetKind) &&
                !float.IsNaN(hold.ElapsedSeconds) && !float.IsInfinity(hold.ElapsedSeconds) &&
                !float.IsNaN(hold.TotalSeconds) && !float.IsInfinity(hold.TotalSeconds) && hold.TotalSeconds >= 0f;
            string key = TargetCopyKey(targetKind);
            bool visible = _allowed && _copy != null && LocalAvatarCamera.IsReady(_sceneHandle) &&
                !InputFocus.IsUiFocused(_sceneHandle) && key != null &&
                (holding ? validHold : aim.IsShown && aim.HasInteractable) &&
                !SafeMinigameFeed.Get(_sceneHandle).IsShown && !(work.IsShown && work.IsWorking) &&
                !TrapPreviewFeed.Get(_sceneHandle).IsShown;
            string action = visible ? _copy.GetEntry("interact")?.LocalizedValue : null;
            string target = visible ? _copy.GetEntry(key)?.LocalizedValue : null;
            string hint = null;
            // 바닥 장비는 종류까지 안다 — 「· 장비」 대신 실제 이름을 쓰고 용도 한 줄을 덧붙인다.
            // 번역이 아직 없는 종류는 조용히 종류 단위 안내로 남는다(빈 줄을 그리지 않는다).
            if (visible && !holding && targetKind == InteractableKind.GroundEquipment)
            {
                string namedKey = InteractionPromptCopyKeys.Equipment(aim.InteractableEquipment);
                string named = namedKey != null ? _copy.GetEntry(namedKey)?.LocalizedValue : null;
                if (!string.IsNullOrEmpty(named)) target = named;
                string hintKey = InteractionPromptCopyKeys.EquipmentHint(aim.InteractableEquipment);
                if (hintKey != null) hint = _copy.GetEntry(hintKey)?.LocalizedValue;
                if (string.IsNullOrEmpty(hint)) hint = null;
            }
            // 금고 앞에서 빠루를 들고 있으면 E 는 「조작 진입」이 아니라 「한 단계 생략」이다
            // (NetworkSafeAuthority.HostUseCrowbar — 같은 E 가 권한을 잡고 그 자리에서 빠루를 쓴다).
            // 빠루는 쓰는 순간 사라지므로 누르기 전에 무엇이 일어나는지 적어 준다.
            //
            // 손에 든 것으로 가른다 — 어댑터가 GetHeldItem 으로 갈라서, 가방에 둔 빠루는 이 길을 타지 않는다.
            // 역할은 따로 보지 않는다: 금고는 도둑에게만 후보라(IsCandidateFor) 여기 온 시점에 이미 도둑이다.
            if (visible && !holding && targetKind == InteractableKind.Safe && HoldsCrowbar())
            {
                string use = _copy.GetEntry("safe-use-crowbar")?.LocalizedValue;
                if (!string.IsNullOrEmpty(use))
                {
                    action = use;
                    hint = _copy.GetEntry("safe-crowbar-hint")?.LocalizedValue;
                    if (string.IsNullOrEmpty(hint)) hint = null;
                }
            }
            if (string.IsNullOrEmpty(action) || string.IsNullOrEmpty(target))
            {
                _targetKey = null;
                Publish(default);
                return;
            }
            if (_targetKey == null || _lastKind != targetKind || _lastId != targetId)
            {
                _lastKind = targetKind;
                _lastId = targetId;
                // ID=0인 종류는 종류 단위 안내만 가능하다. 결과 식별용으로 사용하지 않는다.
                _targetKey = _sceneHandle + ":" + (int)_lastKind + ":" + _lastId;
            }
            bool rescueHold = holding && _localThief && targetKind == InteractableKind.RestrainedPlayer;
            if (holding) { _progressAttempt = hold.AttemptId; _progress = hold.Progress01; }
            if (rescueHold) action = _copy.GetEntry("rescue-hold")?.LocalizedValue;
            // 조준 단계 구조 안내(2026-09-18 팀 테스트, 2026-09-19 확정). 묶인 동료에게 다가가 커서를 올리면
            //   가위 없음 → E 빨강 + 「가위 필요」      가위 있음 → E 흰색 + 「상호작용 · 속박 해제」
            // 가위 보유 판정은 <b>Host 가 한 것을 그대로 쓴다</b>(AimState.InteractableDeny) — 그 값이 이 경우
            // (도둑이 묶인 동료 조준)만 MissingEquipment 로 오고, 집주인의 케이블타이 갈래는 None 이다.
            // 눌러 본 뒤의 거절 사유(hold-equipment)는 그대로 남는다 — 이건 그 전 단계의 안내다.
            var aimState = InteractionPromptState.Available;
            if (!holding && targetKind == InteractableKind.RestrainedPlayer && _localThief)
            {
                string rescueTarget = _copy.GetEntry("rescue-target")?.LocalizedValue;
                if (!string.IsNullOrEmpty(rescueTarget)) target = rescueTarget;
                if (aim.InteractableDeny == HoldDenyReason.MissingEquipment)
                {
                    string need = _copy.GetEntry("rescue-need-scissors")?.LocalizedValue;
                    if (!string.IsNullOrEmpty(need)) { action = need; aimState = InteractionPromptState.Disabled; }
                }
            }
            if (string.IsNullOrEmpty(action)) { Publish(default); return; }
            // 100%나 홀드 소멸은 성공 사건이 아니다. 종료 후에는 최신 조준 안내로만 돌아간다.
            Publish(new InteractionPromptSnapshot(holding ? HoldKey(targetKind, targetId, hold.AttemptId) : _targetKey,
                holding ? InteractionPromptState.Hold : aimState, _binding,
                action, target, holding ? hold.Progress01 : (float?)null, hint: hint), rescueHold);
        }

        // 빠루는 <b>손에 든 것</b>이다 — 보유(가위)와 다른 축이다. 금고 어댑터가 Context.GetHeldItem 으로
        // 가르므로 여기도 든 칸을 본다. 손 정보가 아직 안 왔으면(IsShown 거짓) 평소 안내로 남긴다.
        private bool HoldsCrowbar()
        {
            var loadout = WeaponLoadoutFeed.Get(_sceneHandle);
            return loadout.IsShown && loadout.TryGetHeld(out EquipmentSlotView slot)
                && slot.HasItem && slot.Kind == EquipmentKind.Crowbar;
        }


        private string HoldKey(InteractableKind kind, int id, int attempt)
        {
            if (_holdKey == null || _keyKind != kind || _keyId != id || _keyAttempt != attempt)
            {
                _keyKind = kind; _keyId = id; _keyAttempt = attempt;
                _holdKey = _sceneHandle + ":hold:" + (int)kind + ":" + id + ":" + attempt;
            }
            return _holdKey;
        }

        private static bool IsCommonHoldTarget(InteractableKind kind) => kind is
            InteractableKind.Sewer or InteractableKind.EscapeCar or InteractableKind.RestrainedPlayer;

        // 금고는 조준/진입 거절만 여기서 표시한다. 자체 진행은 SafeMinigameFeed 소유다.
        // 탈출 성공은 요청자 Despawn으로 이 피드에서 배달되지 않는다. 개인 결과 통로에서 처리해야 한다.
        private static bool SupportsResult(InteractionHoldResult result) => result.Target switch
        {
            InteractableKind.Safe => result.Outcome == HoldOutcome.Denied,
            InteractableKind.Sewer or InteractableKind.EscapeCar =>
                result.Outcome is HoldOutcome.Canceled or HoldOutcome.Denied,
            InteractableKind.RestrainedPlayer =>
                result.Outcome is HoldOutcome.Completed or HoldOutcome.Canceled or HoldOutcome.Denied,
            _ => false
        };

        private static string TargetCopyKey(InteractableKind kind) => kind switch
        {
            InteractableKind.Door => "door",
            InteractableKind.GroundEquipment => "equipment",
            InteractableKind.MoneyBag => "money-bag",
            InteractableKind.Safe => "safe",
            InteractableKind.EscapeCar => "car",
            InteractableKind.Sewer => "sewer",
            InteractableKind.RestrainedPlayer => "player",
            // 회수 안내는 S362가 소유한다. 알 수 없는 종류도 임의 문구로 대체하지 않는다.
            _ => null
        };

        private void Publish(InteractionPromptSnapshot snapshot, bool rescue = false)
        {
            if (IsRescueSnapshot == rescue && CurrentSnapshot.SameContent(snapshot) && CurrentSnapshot.Progress01 == snapshot.Progress01) return;
            IsRescueSnapshot = rescue;
            CurrentSnapshot = snapshot;
            Changed?.Invoke();
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            InteractionHoldFeed.Completed -= OnResult;
            InputFocus.Changed -= OnFocusChanged;
            LocalAvatarCamera.Lost -= OnCameraChanged;
            LocalAvatarCamera.Ready -= OnCameraChanged;
            Publish(default);
            Changed = null;
            Feedback = null;
            _copy = null;
        }
    }
}
