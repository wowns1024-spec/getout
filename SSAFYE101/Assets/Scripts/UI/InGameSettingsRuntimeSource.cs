using System;
using System.Linq;
using GetOut.Core;
using UnityEngine;
using UnityEngine.Localization.Tables;

namespace GetOut.UI
{
    public sealed partial class InGameSettingsRuntimeSource : IInGameSettingsSource, IDisposable
    {
        private readonly UiPreferencesService _service;
        private readonly StringTable _ko, _en;
        private readonly Func<bool> _ready, _focused;
        private readonly int _scene;
        private readonly string _context;
        private long _revision;

        /// 저장된 음량을 이미 밀어 넣은 통로. <b>통로가 갈릴 때만 다시 민다</b> —
        /// 매 새로고침마다 밀면 사용자가 방금 움직인 슬라이더를 저장값으로 되돌린다.
        private IVolumeControl _volumeApplied;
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
        public void CloseSession() { StopRebinding(); _service?.CancelSensitivityPreview(); _service?.Revert(_service.DisplayToken); _session = null; Refresh(); }
        public void Refresh()
        {
            if (!_ready() || !_focused() || _session == null) StopRebinding();
            var value = _service?.Current;
            bool available = Ready && _ready() && _session != null;
            bool editable = available && _service.CanSave && !_service.Restoring;
            var graphics = Category("graphics", "settings-monitor", editable);
            var gameplay = Category("gameplay", "settings-gamepad-2", editable);
            // 기본값을 받아(2026-09-17 Player/Sound) 초기화를 연다. 되돌릴 값이 없을 때는 열지 않았다.
            // 읽을 수 있는 채널이 하나도 없으면 되돌릴 대상도 없으므로 닫아 둔다.
            bool soundReady = LocalSoundControl.TryGet(_scene, out IVolumeControl volume);
            if (soundReady && !ReferenceEquals(volume, _volumeApplied)) { ApplySavedVolumes(volume); }
            else if (!soundReady) { _volumeApplied = null; }
            bool anyReadable = soundReady &&
                (volume.TryGetVolume(VolumeChannel.Master, out _) ||
                 volume.TryGetVolume(VolumeChannel.Bgm, out _) ||
                 volume.TryGetVolume(VolumeChannel.Sfx, out _));
            var audio = Category("audio", "settings-volume-2", available && anyReadable);
            var controls = Category("controls", "settings-keyboard", editable);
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
            // 음량은 Sound 가 씬 핸들로 게시한 통로에서 읽는다(위에서 조회). FindObjectOfType 금지(-91).
            // 아직 없으면 다음 프레임에 다시 물으면 된다 — Multi-Peer 에서 Fusion 이 Awake 뒤에 씬 오브젝트를
            // 러너 씬으로 옮기므로 세션 시작 직후 한 프레임은 거짓이다(공급자 실측). 그래서 없음을 오류로 만들지 않는다.
            bool hasSound = soundReady;
            audio.Rows = new[]
            {
                // <b>editable 이 아니라 available 로 연다.</b> editable 은 설정 파일을 쓸 수 있는가인데
                // 음량은 그 파일에 저장되지 않는다(저장 형식 확장은 D3·기본값 미수신). 저장이 막혔다고
                // 소리까지 못 줄이면, 막힌 이유와 상관없는 조작이 같이 죽는다.
                Volume("master", VolumeChannel.Master, volume, hasSound, available),
                Volume("music", VolumeChannel.Bgm, volume, hasSound, available),
                Volume("sfx", VolumeChannel.Sfx, volume, hasSound, available),
                Unavailable("subtitles", "accessibility", InGameSettingKind.Switch)
            };
            controls.Rows = new[] { Sensitivity(value?.mouseSensitivity ?? LocalLookSensitivity.Default, editable) }
                .Concat(BindingRows(editable)).ToArray();
            CurrentSnapshot = new InGameSettingsSnapshot
            {
                Available = available, InputEnabled = available && _focused(), InputSceneHandle = _scene, ContextId = _context, MenuSessionId = _session,
                Revision = ++_revision, InitialCategoryId = "graphics", Title = Text("title"), BackLabel = Text("back"), BackAccessibleName = Text("back-accessible"),
                Warning = Text("warning"), ResetLabel = Text("reset"), CancelLabel = Text("cancel"), RetryLabel = Text("retry"),
                CountdownLabel = Text("countdown"), SecondsFormat = Text("seconds"), PausedLabel = Text("paused"),
                Categories = new[] { graphics, audio, controls, gameplay },
                ToastId = _service?.Notice, ToastText = Text(_service?.Notice), ToastDuration = 3
            };
            CurrentSnapshot.RebindingRowId = _rebindRow;
            CurrentSnapshot.RebindingLabel = Text("binding-listening");
            CurrentSnapshot.Dialog = _bindingDialog;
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
        /// Music = BGM 확정(-390). 다시 묻지 않는다.
        private static bool TryVolumeChannel(string id, out VolumeChannel channel)
        {
            switch (id)
            {
                case "master": channel = VolumeChannel.Master; return true;
                case "music": channel = VolumeChannel.Bgm; return true;
                case "sfx": channel = VolumeChannel.Sfx; return true;
                default: channel = default; return false;
            }
        }

        private string DisplayLabel(UiPreferencesData value) => value.width + " × " + value.height + " · " + Text(value.mode.ToString());
        private InGameSettingsCategory Category(string id, string icon, bool reset) => new()
        {
            Id = id, Label = Text(id), IconResource = icon, CanReset = reset, ResetTitle = Text("reset-title"),
            ResetDescription = Text(id == "graphics" ? "reset-graphics" : id == "audio" ? "reset-audio" : id == "controls" ? "reset-controls" : "reset-language"),
            ResetDisabledReason = Text(_service?.Error ?? (_service?.Restoring == true ? "restoring" : !reset ? "unsupported" : _service?.Notice == "future" ? "future" : null))
        };
        private InGameSettingRow Unavailable(string id, string section, InGameSettingKind kind) => new()
        { Id = id, Section = Text(section), Label = Text(id), Description = Text(id + "-description"), Kind = kind, DisabledReason = Text("unsupported"), HasValue = false, Enabled = false, ValueLabel = Text("unavailable") };
        private InGameSettingRow Sensitivity(float value, bool editable) => new()
        {
            Id = "sensitivity", Section = Text("mouse"), Label = Text("sensitivity"), Description = Text("sensitivity-description"),
            Kind = InGameSettingKind.Slider, HasValue = true, Enabled = editable, Value = value,
            Minimum = LocalLookSensitivity.Minimum, Maximum = LocalLookSensitivity.Maximum, Step = .01, LargeStep = .1,
            ValueLabel = value.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
            DisabledReason = editable ? "" : Text(_service?.CanSave == false ? "future" : "restoring"),
            FeedbackId = _lastRow == "sensitivity" ? _revision.ToString() : null,
            Success = _lastRow == "sensitivity" && _service?.Notice == "saved" ? Text("saved") : "",
            Error = _lastRow == "sensitivity" ? Text(_service?.Error) : ""
        };
        /// <summary>
        /// 음량 한 줄. <b>값은 언제나 공급자에게 묻는다</b> — UI 가 마지막으로 보낸 값을 기억해 두면
        /// 클램프된 실제 값과 갈린다.
        ///
        /// <para>
        /// 못 읽을 때 줄을 숨기지 않는다. 계약 주석이 「그때 value01 은 0 — 슬라이더가 바닥에 있어
        /// 이상이 눈에 띈다」고 적어 둔 대로, <b>보이되 못 만지게</b> 하고 사유를 붙인다.
        /// 숨기면 소리가 안 나는 이유를 사용자도 QA 도 화면에서 찾을 수 없다.
        /// </para>
        ///
        /// <para>
        /// <b>기본값은 아직 없다.</b> 채널별 기본 음량을 못 받아서 이 범주는 초기화를 못 연다(-390).
        /// </para>
        /// </summary>
        private InGameSettingRow Volume(string id, VolumeChannel channel, IVolumeControl control, bool hasSound, bool usable)
        {
            // 못 읽으면 0 이다. 계약이 그렇게 정했고, 바닥에 붙은 슬라이더가 곧 증상이다.
            float value01 = 0;
            bool read = hasSound && control.TryGetVolume(channel, out value01);

            return new InGameSettingRow
            {
                Id = id, Section = Text("volume"), Label = Text(id), Description = Text(id + "-description"),
                Kind = InGameSettingKind.Slider,
                Enabled = usable && read,
                HasValue = read,
                Value = value01,
                Minimum = 0, Maximum = 1,
                // 화살표 5%, 큰 걸음 25%. 1% 로 두면 키보드로 끝에서 끝까지 백 번을 눌러야 한다.
                Step = .05, LargeStep = .25,
                ValueLabel = read ? Percent(value01) : Text("unavailable"),
                DisabledReason = read ? "" : Text(hasSound ? "sound-unreadable" : "sound-missing")
            };
        }

        /// <summary>
        /// 저장된 음량을 새 통로에 민다. <b>한 통로에 한 번만</b> 한다.
        ///
        /// <para>
        /// Multi-Peer 에서 Fusion 이 씬 오브젝트를 러너 씬으로 옮기면 통로가 새로 서는데, 그때
        /// 저장값을 다시 밀지 않으면 <b>사용자가 저장해 둔 음량이 그 판에만 적용되지 않는다.</b>
        /// 반대로 매번 밀면 방금 움직인 슬라이더를 되돌린다 — 그래서 통로가 갈릴 때만 민다.
        /// </para>
        ///
        /// <para>
        /// 저장된 적이 없는 채널은 건드리지 않는다. <b>공급자의 현재 값이 그대로 선다</b> —
        /// 기본값을 UI 가 밀어 넣으면 공급자가 정한 시작값을 덮는다.
        /// </para>
        /// </summary>
        private void ApplySavedVolumes(IVolumeControl control)
        {
            _volumeApplied = control;
            if (_service == null) { return; }
            foreach (var channel in new[] { VolumeChannel.Master, VolumeChannel.Bgm, VolumeChannel.Sfx })
            {
                if (!_service.TryGetSavedVolume(channel, out float saved)) { continue; }
                // 못 읽는 채널에는 쓰지 않는다 — 믹서가 안 붙은 자리다.
                if (!control.TryGetVolume(channel, out _)) { continue; }
                control.TrySetVolume(channel, saved, out _);
            }
        }

        /// 0~1 을 사람이 읽는 값으로. 반올림해 표시하지만 <b>보관하는 값은 건드리지 않는다.</b>
        private string Percent(double value01)
        {
            string format = Text("percent");
            int percent = (int)Math.Round(value01 * 100);
            return string.IsNullOrEmpty(format) ? percent + "%" : string.Format(format, percent);
        }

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
            if (HandleBindingRequest(request)) return;
            if (snapshot.Dialog != null) return;
            if (request.Action == InGameSettingsAction.ResetCategory)
            {
                if (!snapshot.Categories.Any(c => c.Id == request.TargetId && c.CanReset)) { return; }
                if (request.TargetId == "audio")
                {
                    // 음량은 설정 파일에 저장되지 않으므로 _service 를 거치지 않는다.
                    // 읽지 못하는 채널은 건너뛴다 — 되돌릴 대상이 아니다.
                    if (LocalSoundControl.TryGet(_scene, out IVolumeControl control))
                    {
                        foreach (var target in new[] { VolumeChannel.Master, VolumeChannel.Bgm, VolumeChannel.Sfx })
                        {
                            if (!control.TryGetVolume(target, out _)) { continue; }
                            control.TrySetVolume(target, VolumeDefaults.For(target), out float reset);
                            _service?.SaveVolume(target, reset);
                        }
                    }
                    Refresh();
                    return;
                }
                _lastRow = request.TargetId == "graphics" ? "quality" : request.TargetId == "controls" ? "sensitivity" : "language"; _lastOption = null; _service.ResetCategory(request.TargetId);
                return;
            }
            var row = snapshot.Categories.SelectMany(c => c.Rows).FirstOrDefault(r => r.Id == request.TargetId);

            if (request.Action == InGameSettingsAction.Change && row?.Id == "sensitivity")
            {
                if (!row.Enabled || double.IsNaN(request.Number) || double.IsInfinity(request.Number)) return;
                _lastRow = row.Id;
                bool applied = _service.ChangeSensitivity((float)request.Number, request.InteractionEnded);
                if (applied && !request.InteractionEnded)
                {
                    // 드래그/키 반복은 같은 요청 버전을 유지하되 표시값은 갱신한다.
                    // 값이 옛날 그대로면 다음 키 입력과 EndAdjustment가 이전 감도를 다시 보낸다.
                    row.Value = LocalLookSensitivity.Current;
                    row.ValueLabel = LocalLookSensitivity.Current.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
                    row.Editing = true;
                    row.Error = row.Success = "";
                    Changed?.Invoke();
                }
                return;
            }

            // 음량은 아래 선택지 경로를 타지 않는다 — OptionIds 가 없고, 드래그 중에도 적용돼야 한다.
            if (request.Action == InGameSettingsAction.Change && row != null &&
                row.Kind == InGameSettingKind.Slider && TryVolumeChannel(row.Id, out VolumeChannel channel))
            {
                if (!row.Enabled || !LocalSoundControl.TryGet(_scene, out IVolumeControl control)) { return; }
                control.TrySetVolume(channel, (float)request.Number, out float applied);
                // <b>끌고 있는 동안에는 저장도 다시 그리기도 하지 않는다.</b> 매 틱 저장하면 파일을
                // 수십 번 쓰고, 매 틱 Refresh 하면 Revision 이 올라가 아직 옛 값을 든 화면의 다음 요청이
                // 튕긴다. 손을 뗄 때 한 번만 한다.
                if (request.InteractionEnded)
                {
                    // 요청값이 아니라 공급자가 돌려준 applied 를 저장한다.
                    _service?.SaveVolume(channel, applied);
                    Refresh();
                }
                return;
            }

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
        public void Dispose() { StopRebinding(); if (_service != null) _service.Changed -= Refresh; UiLanguage.Changed -= LocaleChanged; _service?.CancelSensitivityPreview(); _service?.Revert(_service.DisplayToken); }
    }
}
