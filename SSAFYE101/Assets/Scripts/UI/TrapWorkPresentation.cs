using System;
using System.Globalization;
using GetOut.Interaction;
using UnityEngine;
using UnityEngine.Localization.Tables;

namespace GetOut.UI
{
    /// <summary>같은 Runtime의 재활성에서도 이미 표시한 결과를 다시 알리지 않는다.</summary>
    public sealed class TrapWorkFeedbackMemory
    {
        public int Sequence;
        public long Revision;
        public bool HadPublisher;
    }

    /// <summary>S401 읽기 전용 소비자. 진행 100%와 수량 변화로 성공을 추측하지 않는다.</summary>
    public sealed class TrapWorkPresentation : IDisposable
    {
        private readonly int _scene;
        private readonly TrapWorkFeedbackMemory _memory;
        private readonly Func<double> _clock;
        private TrapWorkResult _result;
        private double _endsAt;
        private bool _allowed, _disposed;
        private TrapWork _work;
        private AimState _aim;
        private TrapPlacementPreview _preview;
        private PlacedTrapView _target;
        private bool _hasTarget, _full;
        private int _quantity;
        public int Revision { get; private set; }
        public const float FeedbackSeconds = 2f;

        public TrapWorkPresentation(int scene, TrapWorkFeedbackMemory memory, Func<double> clock = null)
        {
            _scene = scene; _memory = memory; _clock = clock ?? (() => Time.unscaledTimeAsDouble);
            TrapWorkFeed.Completed += Completed;
        }

        private void Completed(int scene, TrapWorkResult result)
        {
            if (_disposed || scene != _scene) return;
            Accept(result, _allowed && TrapLoadoutFeed.Get(_scene).IsShown);
        }

        private void Accept(TrapWorkResult result, bool show)
        {
            if (!result.HasValue || result.Sequence <= _memory.Sequence) return;
            _memory.Sequence = result.Sequence; _memory.Revision++;
            _result = show ? result : default; _endsAt = _clock() + FeedbackSeconds; Revision++;
        }

        public void Refresh(bool allowed)
        {
            if (_disposed) return;
            var work = TrapWorkFeed.Get(_scene);
            var aim = AimStateFeed.Get(_scene);
            var preview = TrapPreviewFeed.Get(_scene);
            var loadout = TrapLoadoutFeed.Get(_scene);
            bool shown = allowed && loadout.IsShown;
            // 실제 공급 중단을 관측하면 다음 배우의 Sequence=1을 받을 수 있다.
            if (!work.IsShown && _memory.HadPublisher && !work.LastResult.HasValue)
            { _memory.Sequence = 0; _result = default; Revision++; }
            _memory.HadPublisher = work.IsShown;
            if (_allowed != shown) { _allowed = shown; if (!shown) _result = default; Revision++; }
            Accept(work.LastResult, shown);
            if (_result.HasValue && _clock() >= _endsAt) { _result = default; Revision++; }
            bool hasTarget = aim.IsShown && aim.HasInteractable && aim.Interactable == InteractableKind.PlacedTrap &&
                PlacedTrapsFeed.TryGet(_scene, aim.InteractableId, out _);
            var target = hasTarget && PlacedTrapsFeed.TryGet(_scene, aim.InteractableId, out var value) ? value : default;
            bool full = loadout.MaxCarried > 0 && loadout.TotalCount >= loadout.MaxCarried;
            if (_work.IsShown != work.IsShown || _work.Kind != work.Kind || _work.Progress01 != work.Progress01 ||
                _aim.IsShown != aim.IsShown || _aim.InteractableId != aim.InteractableId ||
                _preview.IsShown != preview.IsShown || _preview.IsLocked != preview.IsLocked ||
                _preview.IsValid != preview.IsValid || _preview.Reason != preview.Reason ||
                _target.IsOwn != target.IsOwn || _target.State != target.State ||
                _hasTarget != hasTarget || _full != full || _quantity != loadout.TotalCount)
            { _work = work; _aim = aim; _preview = preview; _target = target; _hasTarget = hasTarget; _full = full; _quantity = loadout.TotalCount; Revision++; }
        }

        public void Apply(HomeownerTrapHudSnapshot snapshot, StringTable copy, string interact, string fire, string cancel)
        {
            if (!_allowed || copy == null) return;
            string Text(string key) => copy.GetEntry(key)?.LocalizedValue ?? string.Empty;
            snapshot.FeedbackId = _memory.Revision;
            snapshot.FeedbackDurationSeconds = (float)Math.Max(0, _endsAt - _clock());
            if (_work.IsShown && _work.IsWorking)
            {
                bool placing = _work.Kind == TrapWorkKind.Placing;
                snapshot.State = placing ? HomeownerTrapHudState.Placing : HomeownerTrapHudState.Recovering;
                snapshot.ActionLabel = Text(placing ? "work-placing" : "work-retrieving");
                snapshot.ActionBinding = placing ? cancel : interact;
                snapshot.DetailLabel = Text(placing ? "work-cancel-input" : "work-release-cancel");
                snapshot.Progress01 = _work.Progress01;
                snapshot.ProgressLabel = Mathf.RoundToInt(_work.Progress01 * 100).ToString(CultureInfo.InvariantCulture) + "%";
            }
            else if (_result.HasValue)
            {
                bool placing = _result.Kind == TrapWorkKind.Placing;
                if (_result.Outcome == TrapWorkOutcome.Completed)
                {
                    snapshot.State = placing ? HomeownerTrapHudState.PlacementComplete : HomeownerTrapHudState.RecoveryComplete;
                    snapshot.ActionLabel = Text(placing ? "work-placed" : "work-retrieved");
                    // 결과 RPC와 재고 복제 도착 순서를 성공 조건으로 묶지 않는다. 수량은 기존 확정 HUD가 담당한다.
                    snapshot.DetailLabel = Text("trap-" + _result.Trap);
                }
                else
                {
                    snapshot.State = _result.Outcome == TrapWorkOutcome.Canceled ? HomeownerTrapHudState.Cancelled :
                        placing ? HomeownerTrapHudState.PlacementBlocked : HomeownerTrapHudState.RecoveryBlocked;
                    snapshot.ActionLabel = Text(_result.Outcome == TrapWorkOutcome.Canceled ? "work-canceled" : placing ? "work-place-blocked" : "work-retrieve-blocked");
                    snapshot.DetailLabel = Text(_result.Outcome == TrapWorkOutcome.Canceled ? "work-reset" : DenialKey(_result.DenyReason));
                }
            }
            else if (_hasTarget && _target.IsOwn && _target.State != PlacedTrapState.Revealed)
            {
                snapshot.State = _full ? HomeownerTrapHudState.RecoveryBlocked : HomeownerTrapHudState.RecoveryAvailable;
                snapshot.ActionLabel = Text(_full ? "work-retrieve-blocked" : "work-retrieve");
                snapshot.DetailLabel = Text(_full ? "work-full" : "work-hold");
                snapshot.ActionBinding = interact;
            }
            else if (_preview.IsShown && !_preview.IsLocked)
            {
                snapshot.State = _preview.IsValid ? HomeownerTrapHudState.PlacementAvailable : HomeownerTrapHudState.PlacementBlocked;
                snapshot.ActionLabel = Text(_preview.IsValid ? "work-place" : "work-place-blocked");
                snapshot.DetailLabel = Text(_preview.IsValid ? "work-click" : DenialKey(_preview.Reason));
                snapshot.ActionBinding = fire;
            }
            snapshot.AccessibleText += " " + snapshot.ActionLabel + " " + snapshot.ProgressLabel + " " + snapshot.DetailLabel;
        }

        private static string DenialKey(HoldDenyReason reason) => reason switch
        {
            HoldDenyReason.TrapSlotFull => "work-full",
            HoldDenyReason.TooFar => "work-too-far",
            HoldDenyReason.NoLineOfSight => "work-no-sight",
            HoldDenyReason.OutOfTraps => "work-empty",
            HoldDenyReason.TrapTooClose => "work-trap-close",
            HoldDenyReason.PlayerTooClose => "work-player-close",
            HoldDenyReason.TrapDetectionObstructed => "work-obstructed",
            HoldDenyReason.TrapLimitReached => "work-limit",
            HoldDenyReason.CarryingMoneyBag => "work-bag",
            HoldDenyReason.AlreadyInProgress => "work-busy",
            HoldDenyReason.InvalidTrapSurface or HoldDenyReason.NoPlacementSite or HoldDenyReason.NoSpaceBelowTrap or
                HoldDenyReason.TrapZoneBlocked or HoldDenyReason.TrapOverhangsSurface or HoldDenyReason.TrapWouldUndermineWall => "work-surface",
            _ => "work-unavailable"
        };

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true; TrapWorkFeed.Completed -= Completed; _result = default;
        }
    }
}
