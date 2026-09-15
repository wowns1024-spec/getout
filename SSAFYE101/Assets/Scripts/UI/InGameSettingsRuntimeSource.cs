using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Localization.Tables;

namespace GetOut.UI
{
    public sealed class InGameSettingsRuntimeSource : IInGameSettingsSource, IDisposable
    {
        private readonly UiPreferencesService _service;
        private readonly StringTable _ko, _en;
        private readonly Func<bool> _ready, _focused;
        private readonly int _scene;
        private readonly string _context;
        private long _revision;
        private string _session, _lastRow, _lastOption;
        public event Action Changed;
        public InGameSettingsSnapshot CurrentSnapshot { get; private set; }
        public bool Ready => _service != null && _ko != null && _en != null && UiLanguage.IsReady;
        public InGameSettingsRuntimeSource(UiPreferencesService service, Func<bool> ready, Func<bool> focused, int scene, string context)
        {
            _service = service; _ready = ready; _focused = focused; _scene = scene; _context = context;
            _ko = Resources.Load<StringTable>("UI/SettingsKo"); _en = Resources.Load<StringTable>("UI/SettingsEn");
            if (_service != null) _service.Changed += Refresh;
            UiLanguage.Changed += LocaleChanged; Refresh();
        }
        private string Text(string key) => string.IsNullOrEmpty(key) ? "" : (UiLanguage.IsKorean ? _ko : _en)?.GetEntry(key)?.LocalizedValue ?? "";
        private void LocaleChanged(bool value) => Refresh();
        public void OpenSession() { _session = Guid.NewGuid().ToString("N"); Refresh(); }
        public void CloseSession() { _service?.Revert(_service.DisplayToken); _session = null; Refresh(); }
        public void Refresh()
        {
            var value = _service?.Current;
            bool available = Ready && _ready() && _session != null;
            bool editable = available && _service.CanSave && !_service.Restoring;
            var graphics = Category("graphics", "settings-monitor", editable);
            var gameplay = Category("gameplay", "settings-gamepad-2", editable);
            var audio = Category("audio", "settings-volume-2", false);
            var controls = Category("controls", "settings-keyboard", false);
            if (value != null)
            {
                string[] sizes = _service.Resolutions.Select(r => r.x + "x" + r.y).ToArray();
                graphics.Rows = new[]
                {
                    Select("resolution", "display", value.width + "x" + value.height, sizes, sizes.Select(s => s.Replace("x", " × ")).ToArray(), editable && _service.SupportsDisplay),
                    Select("mode", "display", value.mode.ToString(), new[]{"Windowed","FullScreenWindow","ExclusiveFullScreen"}, new[]{Text("Windowed"),Text("FullScreenWindow"),Text("ExclusiveFullScreen")}, editable && _service.SupportsDisplay),
                    Select("quality", "render", value.quality, _service.Qualities, _service.Qualities.Select(q => string.IsNullOrEmpty(Text("quality-" + q)) ? q : Text("quality-" + q)).ToArray(), editable),
                    Unavailable("motion-blur", "render", InGameSettingKind.Switch)
                };
                foreach (var row in graphics.Rows.Take(2)) if (!_service.SupportsDisplay) row.DisabledReason = Text("display-build");
                gameplay.Rows = new[] { Select("language", "interface", value.language, new[]{"ko","en"}, new[]{Text("ko"),Text("en")}, editable),
                    Unavailable("fov", "camera", InGameSettingKind.Slider), Unavailable("shake", "camera", InGameSettingKind.Slider) };
            }
            audio.Rows = new[] { Unavailable("master", "volume", InGameSettingKind.Slider), Unavailable("music", "volume", InGameSettingKind.Slider), Unavailable("sfx", "volume", InGameSettingKind.Slider), Unavailable("subtitles", "accessibility", InGameSettingKind.Switch) };
            controls.Rows = new[] { Unavailable("sensitivity", "mouse", InGameSettingKind.Slider), Unavailable("bindings", "keyboard", InGameSettingKind.Key) };
            CurrentSnapshot = new InGameSettingsSnapshot
            {
                Available = available, InputEnabled = available && _focused(), InputSceneHandle = _scene, ContextId = _context, MenuSessionId = _session,
                Revision = ++_revision, InitialCategoryId = "graphics", Title = Text("title"), BackLabel = Text("back"), BackAccessibleName = Text("back-accessible"),
                Warning = Text("warning"), ResetLabel = Text("reset"), CancelLabel = Text("cancel"), RetryLabel = Text("retry"),
                CountdownLabel = Text("countdown"), SecondsFormat = Text("seconds"), PausedLabel = Text("paused"),
                Categories = new[] { graphics, audio, controls, gameplay },
                ToastId = _service?.Notice, ToastText = Text(_service?.Notice), ToastDuration = 3
            };
            if (_service?.DisplayToken != null)
            {
                var before = _service.Before; var after = _service.Preview;
                CurrentSnapshot.Dialog = new InGameSettingsDialog
                {
                    Token = _service.DisplayToken, RowId = _lastRow ?? "resolution", IsDisplay = true, DisplayReady = _service.DisplayReady,
                    CanConfirm = _service.DisplayReady, Title = Text("display-title"),
                    Description = string.Format(Text("display-description"), DisplayLabel(before), DisplayLabel(after)),
                    CancelLabel = Text("revert"), ConfirmLabel = Text("keep")
                };
            }
            Changed?.Invoke();
        }
        private string DisplayLabel(UiPreferencesData value) => value.width + " × " + value.height + " · " + Text(value.mode.ToString());
        private InGameSettingsCategory Category(string id, string icon, bool reset) => new()
        {
            Id = id, Label = Text(id), IconResource = icon, CanReset = reset, ResetTitle = Text("reset-title"),
            ResetDescription = Text(id == "graphics" ? "reset-graphics" : "reset-language"),
            ResetDisabledReason = Text(_service?.Error ?? (_service?.Restoring == true ? "restoring" : !reset ? "unsupported" : _service?.Notice == "future" ? "future" : null))
        };
        private InGameSettingRow Unavailable(string id, string section, InGameSettingKind kind) => new()
        { Id = id, Section = Text(section), Label = Text(id), Description = Text(id + "-description"), Kind = kind, DisabledReason = Text("unsupported"), HasValue = false, Enabled = false, ValueLabel = Text("unavailable") };
        private InGameSettingRow Select(string id, string section, string selected, string[] ids, string[] labels, bool enabled)
        {
            int index = Array.IndexOf(ids, selected);
            return new InGameSettingRow
            {
                Id = id, Section = Text(section), Label = Text(id), Description = Text(id + "-description"), Kind = InGameSettingKind.Select,
                Enabled = enabled, HasValue = index >= 0, OptionId = selected, OptionIds = ids, OptionLabels = labels,
                ValueLabel = index >= 0 ? labels[index] : Text("unavailable"), DisabledReason = enabled ? "" : Text(_service?.CanSave == false ? "future" : "restoring"),
                FeedbackId = _lastRow == id ? _revision.ToString() : null, Success = _lastRow == id && _service.Notice == "saved" ? Text("saved") : "",
                Error = _lastRow == id ? Text(_service.Error) : "",
                CanRetry = enabled && _lastRow == id && !string.IsNullOrEmpty(_service.Error) && ids.Contains(_lastOption)
            };
        }
        public void Request(InGameSettingsRequest request)
        {
            var snapshot = CurrentSnapshot;
            if (!Ready || !_ready() || _session == null || request.ContextId != _context || request.Revision != snapshot.Revision ||
                (request.Action != InGameSettingsAction.RevertDisplay && !_focused())) return;
            if (request.Action == InGameSettingsAction.RevertDisplay) { _service.Revert(request.Token); return; }
            if (request.Action == InGameSettingsAction.KeepDisplay) { _service.Keep(request.Token); return; }
            if (snapshot.Dialog != null) return;
            if (request.Action == InGameSettingsAction.ResetCategory)
            {
                if (snapshot.Categories.Any(c => c.Id == request.TargetId && c.CanReset)) { _lastRow = request.TargetId == "graphics" ? "quality" : "language"; _lastOption = null; _service.ResetCategory(request.TargetId); }
                return;
            }
            var row = snapshot.Categories.SelectMany(c => c.Rows).FirstOrDefault(r => r.Id == request.TargetId);
            bool retry = request.Action == InGameSettingsAction.Retry;
            string option = retry ? _lastOption : request.OptionId;
            if ((!retry && request.Action != InGameSettingsAction.Change) || !request.InteractionEnded || row == null || !row.Enabled ||
                (retry && !row.CanRetry) || !row.OptionIds.Contains(option)) return;
            _lastRow = row.Id; _lastOption = option;
            if (row.Id == "quality" || row.Id == "language") _service.Change(row.Id, option);
            else
            {
                var next = _service.Current;
                if (row.Id == "resolution") { var parts = option.Split('x'); next.width = int.Parse(parts[0]); next.height = int.Parse(parts[1]); }
                else if (row.Id == "mode") next.mode = (FullScreenMode)Enum.Parse(typeof(FullScreenMode), option);
                else return;
                _service.BeginDisplay(next);
            }
        }
        public void Dispose() { if (_service != null) _service.Changed -= Refresh; UiLanguage.Changed -= LocaleChanged; _service?.Revert(_service.DisplayToken); }
    }
}
