using System;
using System.Collections.Generic;
using UnityEngine.InputSystem;

namespace GetOut.UI
{
    public sealed partial class InGameSettingsRuntimeSource
    {
        private InputActionRebindingExtensions.RebindingOperation _rebind;
        private string _rebindRow, _candidatePath, _bindingError;
        private InGameSettingsDialog _bindingDialog;
        private IEnumerable<InGameSettingRow> BindingRows(bool editable)
        {
            if (_service == null || _service.Bindings.Entries.Count == 0)
            {
                yield return Unavailable("bindings", "keyboard", InGameSettingKind.Key);
                yield break;
            }
            foreach (var entry in _service.Bindings.Entries)
                yield return new InGameSettingRow
                {
                    Id = entry.Id, Section = Text("bindings"), Label = Text(entry.LabelKey),
                    Description = Text("binding-description"), Kind = InGameSettingKind.Key,
                    Enabled = editable, HasValue = true, ValueLabel = entry.Display,
                    DisabledReason = editable ? "" : Text(_service.CanSave ? "restoring" : "future"),
                    FeedbackId = _lastRow == entry.Id ? _revision.ToString() : null,
                    Error = _lastRow == entry.Id ? Text(_bindingError ?? _service.Error) : "",
                    Success = _lastRow == entry.Id && _bindingError == null && _service.Notice == "saved" ? Text("saved") : ""
                };
        }
        private bool HandleBindingRequest(InGameSettingsRequest request)
        {
            if (request.Action == InGameSettingsAction.CancelRebind)
            { StopRebinding(); Refresh(); return true; }
            if (_bindingDialog != null)
            {
                if (request.Token != _bindingDialog.Token || request.TargetId != _bindingDialog.RowId) return true;
                if (request.Action == InGameSettingsAction.SwapKeys)
                {
                    string row = _bindingDialog.RowId, path = _candidatePath;
                    StopRebinding(); _service.ChangeBinding(row, path, true);
                }
                else if (request.Action == InGameSettingsAction.CancelConflict) { StopRebinding(); Refresh(); }
                return true;
            }
            if (_rebind != null) return true;
            if (request.Action != InGameSettingsAction.BeginRebind) return false;
            if (!_service.CanSave || _service.Restoring || CurrentSnapshot.Dialog != null || _service.Bindings.Find(request.TargetId) == null) return true;
            _lastRow = _rebindRow = request.TargetId; _bindingError = null;
            // 공유 Player 액션을 Disable하지 않는다. 별도 캡처가 입력 이벤트를 소비하고 확정 때만 override한다.
            _rebind = new InputActionRebindingExtensions.RebindingOperation()
                .WithExpectedControlType("Button")
                .WithControlsHavingToMatchPath("<Keyboard>")
                .WithControlsHavingToMatchPath("<Mouse>")
                .WithControlsExcluding("<Keyboard>/anyKey")
                .WithCancelingThrough("<Keyboard>/escape")
                .WithMatchingEventsBeingSuppressed()
                .OnMatchWaitForAnother(.1f)
                .OnApplyBinding((operation, path) => _candidatePath =
                    (operation.selectedControl.device is Keyboard ? "<Keyboard>/" : "<Mouse>/") + operation.selectedControl.name)
                .OnCancel(operation => { StopRebinding(); Refresh(); })
                .OnComplete(operation => CompleteRebinding());
            _rebind.Start(); Refresh();
            return true;
        }
        private void CompleteRebinding()
        {
            string row = _rebindRow, path = _service.Bindings.Normalize(_candidatePath);
            _rebind?.Dispose(); _rebind = null; _rebindRow = null;
            if (!_ready() || !_focused() || _session == null) { StopRebinding(); Refresh(); return; }
            if (path == null) { _bindingError = "binding-invalid"; Refresh(); return; }
            var entry = _service.Bindings.Find(row);
            var conflict = _service.Bindings.Conflict(row, path);
            if (conflict == null) { _service.ChangeBinding(row, path); return; }
            _candidatePath = path;
            _bindingDialog = new InGameSettingsDialog
            {
                Token = Guid.NewGuid().ToString("N"), RowId = row, CanConfirm = true,
                Title = Text("binding-conflict-title"), Description = Text("binding-conflict-description"),
                CancelLabel = Text("cancel"), ConfirmLabel = Text("binding-swap"),
                BeforeLabel = Text("binding-before"), AfterLabel = Text("binding-after"),
                FirstAction = Text(entry.LabelKey), FirstBefore = entry.Display, FirstAfter = PlayerKeyBindings.DisplayPath(path),
                SecondAction = Text(conflict.LabelKey), SecondBefore = conflict.Display, SecondAfter = entry.Display
            };
            Refresh();
        }
        private void StopRebinding()
        {
            _rebind?.Dispose(); _rebind = null; _rebindRow = _candidatePath = null; _bindingDialog = null;
        }
    }
}
