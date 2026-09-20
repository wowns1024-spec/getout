using System;
using System.Collections.Generic;
using GetOut.Core;
using GetOut.Network;
using UnityEngine.Localization.Tables;

namespace GetOut.UI
{
    /// <summary>공개 명부와 적격성만 소비한다. 선택은 로컬 표현이며 카메라 전환/관전 진입 판정이 아니다.</summary>
    public sealed class SpectatorHudSource : ISpectatorHudSource, IDisposable
    {
        private readonly NetworkServices _services;
        private readonly int _scene;
        private readonly string _context;
        private readonly List<MatchParticipant> _candidates = new(4);
        private StringTable _copy;
        private bool _active, _rail, _input, _reduceMotion, _disposed, _ended;
        private PlayerId _selected, _previous;
        private string _previousBinding = "", _nextBinding = "";
        public SpectatorHudSnapshot CurrentSnapshot { get; private set; }
        public PlayerId SelectedTarget => _selected;
        public event Action Changed;
        public event Action<PlayerId> SelectionChanged;

        public SpectatorHudSource(NetworkServices services, int sceneHandle, string contextId)
        {
            if (services == null) throw new ArgumentNullException(nameof(services));
            if (string.IsNullOrEmpty(contextId)) throw new ArgumentException("관전 경기 문맥이 필요합니다.", nameof(contextId));
            _services = services; _scene = sceneHandle; _context = contextId;
            // 알림을 먼저 구독하고 현재값을 읽어 등록 직후의 변화를 놓치지 않는다.
            _services.SpectatorTargetsChanged += Refresh;
            _services.MatchPhaseChanged += OnPhase;
            InputFocus.Changed += OnFocus;
            _ended = _services.CurrentMatchPhase == MatchPhase.Ended;
            Refresh();
        }

        public void SetCopy(StringTable copy) { if (_disposed) return; _copy = copy; Refresh(); }
        public void SetPresentation(bool active, bool railVisible, bool inputEnabled, bool reduceMotion)
        {
            if (_disposed) return;
            _active = active; _rail = railVisible; _input = inputEnabled; _reduceMotion = reduceMotion; Refresh();
        }
        public void SetBindings(string previous, string next)
        {
            if (_disposed) return;
            _previousBinding = previous ?? ""; _nextBinding = next ?? ""; Refresh();
        }
        private void OnFocus(int scene, bool focused) { if (scene == _scene) Refresh(); }
        private void OnPhase(MatchPhase phase) { if (phase == MatchPhase.Ended) _ended = true; Refresh(); }

        public void Refresh()
        {
            if (_disposed) return;
            var old = _selected;
            _candidates.Clear();
            var roster = _services != null ? _services.MatchParticipants : null;
            int selves = 0; bool thief = false;
            if (roster != null)
                foreach (var member in roster)
                    if (member.IsSelf) { selves++; thief = member.Role == FinalRole.Thief; }
            bool ready = _services != null && _services.IsSpectatorTargetCheckReady && roster != null &&
                roster.Count > 0 && selves == 1 && thief;
            if (_active && !_ended && ready)
                foreach (var member in roster)
                    if (!member.IsSelf && member.Role == FinalRole.Thief && member.Id.IsValid &&
                        _services.CanSpectate(member.Id) && IndexOf(member.Id) < 0) _candidates.Add(member);
            if (!_active || _ended || !ready || _candidates.Count == 0) _selected = PlayerId.None;
            else if (IndexOf(_selected) < 0) _selected = NextAfter(old, roster);
            if (_selected != old) _previous = old;
            Publish(ready);
            if (_selected != old) SelectionChanged?.Invoke(_selected);
        }

        // 현재 대상이 무효화되면 원래 명부 순서의 다음 유효 대상을 택한다. 명부에서 사라졌으면 첫 유효 대상이다.
        private PlayerId NextAfter(PlayerId old, IReadOnlyList<MatchParticipant> roster)
        {
            int start = -1;
            for (int i = 0; i < roster.Count; i++) if (roster[i].Id == old) { start = i; break; }
            for (int n = 1; n <= roster.Count; n++)
            {
                var id = roster[(start + n) % roster.Count].Id;
                if (IndexOf(id) >= 0) return id;
            }
            return PlayerId.None;
        }
        private int IndexOf(PlayerId id)
        {
            for (int i = 0; i < _candidates.Count; i++) if (_candidates[i].Id == id) return i;
            return -1;
        }

        public void RequestSwitch(SpectatorSwitchDirection direction)
        {
            if (_disposed || (direction != SpectatorSwitchDirection.Previous && direction != SpectatorSwitchDirection.Next)) return;
            var before = _selected;
            Refresh();
            // 클릭 직전 대상이 무효화됐다면 자동 대체까지만 한다. 새 대상을 한 번 더 건너뛰지 않는다.
            var s = CurrentSnapshot;
            if (before != _selected || !s.Active || !s.RailVisible || !s.InputEnabled || !s.HasTarget || _candidates.Count < 2) return;
            int index = IndexOf(_selected);
            int offset = direction == SpectatorSwitchDirection.Next ? 1 : _candidates.Count - 1;
            _previous = _selected; _selected = _candidates[(index + offset) % _candidates.Count].Id;
            Publish(true);
            SelectionChanged?.Invoke(_selected);
        }

        private void Publish(bool ready)
        {
            bool active = _active && !_ended && _copy != null;
            int index = IndexOf(_selected);
            var availability = !ready ? SpectatorTargetAvailability.Unready : index < 0 ? SpectatorTargetAvailability.NoTargets : SpectatorTargetAvailability.Ready;
            string Key(string key) => _copy?.GetEntry(key)?.LocalizedValue ?? "";
            var next = new SpectatorHudSnapshot
            {
                Active = active, RailVisible = active && _rail, InputEnabled = active && _input && !InputFocus.IsUiFocused(_scene),
                CanPrevious = _candidates.Count > 1, CanNext = _candidates.Count > 1, ReduceMotion = _reduceMotion,
                ContextId = _context, TargetId = index >= 0 ? _context + ":" + _selected.Value : "",
                Nickname = index >= 0 ? _candidates[index].DisplayName : "", Availability = availability,
                WatchingLabel = Key(availability == SpectatorTargetAvailability.Unready ? "unready" : availability == SpectatorTargetAvailability.NoTargets ? "none" : "watching"),
                PreviousLabel = Key("previous"), NextLabel = Key("next"), PreviousBinding = _previousBinding, NextBinding = _nextBinding,
                PreviousTargetStillValid = _previous.IsValid && IndexOf(_previous) >= 0
            };
            if (CurrentSnapshot.Equals(next)) return;
            CurrentSnapshot = next; Changed?.Invoke();
        }
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            if (_services != null) { _services.SpectatorTargetsChanged -= Refresh; _services.MatchPhaseChanged -= OnPhase; }
            InputFocus.Changed -= OnFocus;
            bool hadTarget = _selected.IsValid;
            _selected = _previous = PlayerId.None; _candidates.Clear(); CurrentSnapshot = default;
            Changed?.Invoke(); if (hadTarget) SelectionChanged?.Invoke(PlayerId.None);
            Changed = null; SelectionChanged = null;
        }
    }
}
