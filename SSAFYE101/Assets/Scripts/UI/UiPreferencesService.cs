using System;
using System.Collections.Generic;
using System.Linq;
using GetOut.Core;
using UnityEngine;

namespace GetOut.UI
{
    /// <summary>적용과 저장을 한 결과로 보고하며 화면 변경은 별도 확정 단계로 처리한다.</summary>
    public sealed class UiPreferencesService
    {
        private readonly IUiPreferencesPlatform _platform;
        private readonly UiPreferencesStore _store;
        private readonly UiPreferencesData _defaults;
        private UiPreferencesData _confirmed, _preview, _before, _restore;
        private float _elapsed;
        private float _stableElapsed;
        private int _stableSamples;
        public event Action Changed;
        public string Error { get; private set; }
        public string Notice { get; private set; }
        public string DisplayToken { get; private set; }
        public bool DisplayReady { get; private set; }
        public bool Restoring => _restore != null;
        public bool CanSave => !_store.FutureVersion;
        public bool SupportsDisplay => _platform.SupportsDisplay;
        public string[] Qualities => _platform.Qualities;
        public PlayerKeyBindings Bindings { get; }
        public Vector2Int[] Resolutions => _platform.Resolutions;
        public UiPreferencesData Current
        {
            get { var value = _platform.Read(); value.mouseSensitivity = LocalLookSensitivity.Current; value.bindings = Bindings.Capture(); return value; }
        }
        public UiPreferencesData Preview => _preview?.Copy();
        public UiPreferencesData Before => _before?.Copy();
        public UiPreferencesService(IUiPreferencesPlatform platform, UiPreferencesStore store, PlayerKeyBindings bindings = null)
        {
            _platform = platform; _store = store; _defaults = platform.Read();
            _defaults.mouseSensitivity = LocalLookSensitivity.Default;
            _defaults.bindings = Array.Empty<UiPreferencesBinding>();
            Bindings = bindings ?? PlayerKeyBindings.Load();
            Bindings.Apply(null);
            LocalLookSensitivity.Reset();
            _confirmed = _defaults.Copy();
            var loaded = store.Load();
            if (store.FutureVersion) Notice = "future";
            else if (store.Recovered) Notice = "recovered";
            if (loaded == null) return;
            if (Bindings.Validate(loaded.bindings))
            {
                Bindings.Apply(loaded.bindings);
                _confirmed.bindings = Bindings.Capture();
            }
            else Notice = "bindings-recovered";
            LocalLookSensitivity.TrySet(loaded.mouseSensitivity);
            _confirmed.mouseSensitivity = loaded.mouseSensitivity;
            try
            {
                if (Qualities.Contains(loaded.quality)) { platform.ApplyQuality(loaded.quality); _confirmed.quality = loaded.quality; }
                else Notice = "recovered";
                platform.ApplyLanguage(loaded.language); _confirmed.language = loaded.language;
                if (SupportsDisplay && SupportedDisplay(loaded))
                {
                    // 저장된 화면도 모니터 변경 등으로 적용되지 않으면 시작 화면으로 복구한다.
                    _restore = loaded.Copy(); _before = _defaults.Copy(); platform.ApplyDisplay(loaded);
                }
                else if (SupportsDisplay) Notice = "recovered";
            }
            catch (Exception) { Error = "apply-error"; }
        }
        private bool SupportedDisplay(UiPreferencesData data) => data != null &&
            (data.mode == FullScreenMode.Windowed || data.mode == FullScreenMode.FullScreenWindow || data.mode == FullScreenMode.ExclusiveFullScreen) &&
            Resolutions.Any(r => r.x == data.width && r.y == data.height);

        // 드래그 중에는 적용만 하고, 손을 떼면 한 번 저장한다. 저장 실패/닫기에는 확정값으로 복구한다.
        public bool ChangeSensitivity(float value, bool commit)
        {
            if (!CanSave || DisplayToken != null || Restoring || !LocalLookSensitivity.IsValid(value)) return false;
            LocalLookSensitivity.TrySet(value);
            if (!commit) return true;
            var next = _confirmed.Copy();
            next.mouseSensitivity = value;
            Error = Notice = null;
            bool saved = Commit(next);
            if (!saved) LocalLookSensitivity.TrySet(_confirmed.mouseSensitivity);
            Publish();
            return saved;
        }
        public void CancelSensitivityPreview() => LocalLookSensitivity.TrySet(_confirmed.mouseSensitivity);
        public bool ChangeBinding(string id, string path, bool swap = false)
        {
            if (!CanSave || DisplayToken != null || Restoring) return false;
            var proposed = Bindings.Propose(id, path, swap);
            if (proposed == null) return false;
            var next = _confirmed.Copy(); next.bindings = proposed;
            bool saved = CommitBindings(next);
            Publish(); return saved;
        }
        private bool CommitBindings(UiPreferencesData next)
        {
            var before = Bindings.Capture();
            Error = Notice = null;
            try
            {
                Bindings.Apply(next.bindings);
                if (Commit(next)) return true;
            }
            catch (Exception) { Error = "apply-error"; }
            Bindings.Apply(before);
            return false;
        }
        private void Publish() => Changed?.Invoke();
        private bool Commit(UiPreferencesData next)
        {
            try { _store.Save(next); _confirmed = next.Copy(); Error = null; Notice = "saved"; return true; }
            catch (Exception) { Error = "save-error"; return false; }
        }
        /// <summary>
        /// 저장된 음량. 저장된 적이 없으면 거짓 — <b>0 을 「무음으로 저장됨」과 헷갈리지 않게</b> 값과 유무를 나눈다.
        /// </summary>
        public bool TryGetSavedVolume(VolumeChannel channel, out float value01)
        {
            value01 = 0f;
            if (_confirmed?.volumes == null) { return false; }
            foreach (var entry in _confirmed.volumes)
            {
                if (entry != null && entry.channel == channel.ToString()) { value01 = entry.value; return true; }
            }
            return false;
        }

        /// <summary>
        /// 음량을 저장한다. <b>넘기는 값은 공급자가 돌려준 <c>applied</c> 여야 한다</b> —
        /// 요청값을 저장하면 공급자가 클램프한 실제 값과 갈려, 다음 실행에 다른 소리로 선다.
        ///
        /// <para>
        /// 분담은 그대로다 — <b>검증·적용은 공급자, 저장은 UI.</b> 여기서는 값을 판단하지 않는다.
        /// </para>
        /// </summary>
        public bool SaveVolume(VolumeChannel channel, float applied)
        {
            if (!CanSave || Restoring) { return false; }
            var next = _confirmed.Copy();
            next.quality = Current.quality; next.language = Current.language;
            var list = next.volumes.Where(v => v != null && v.channel != channel.ToString()).ToList();
            list.Add(new UiPreferencesVolume { channel = channel.ToString(), value = applied });
            next.volumes = list.ToArray();
            Error = Notice = null;
            bool saved = Commit(next);
            Publish();
            return saved;
        }

        public bool Change(string id, string option)
        {
            if (!CanSave || DisplayToken != null || Restoring) return false;
            var before = Current;
            var next = _confirmed.Copy();
            next.quality = before.quality; next.language = before.language;
            Error = Notice = null;
            try
            {
                if (id == "quality" && Qualities.Contains(option))
                {
                    _platform.ApplyQuality(option); next.quality = Current.quality;
                    if (!Commit(next)) _platform.ApplyQuality(before.quality);
                }
                else if (id == "language" && (option == "ko" || option == "en"))
                {
                    _platform.ApplyLanguage(option); next.language = Current.language;
                    if (!Commit(next)) _platform.ApplyLanguage(before.language);
                }
                else return false;
            }
            catch (Exception) { Error = "apply-error"; }
            Publish(); return Error == null;
        }
        public bool BeginDisplay(UiPreferencesData next)
        {
            if (!CanSave || !SupportsDisplay || DisplayToken != null || Restoring || !SupportedDisplay(next)) return false;
            _before = Current; _preview = next.Copy(); _elapsed = _stableElapsed = 0; _stableSamples = 0; DisplayReady = false;
            // 마지막 정상 화면을 먼저 저장한다. 강제 종료되어도 임시 화면은 다음 실행에 복원되지 않는다.
            var checkpoint = _confirmed.Copy(); checkpoint.width = _before.width; checkpoint.height = _before.height; checkpoint.mode = _before.mode;
            if (!Commit(checkpoint)) { _preview = _before = null; Publish(); return false; }
            DisplayToken = Guid.NewGuid().ToString("N"); Notice = null;
            try { _platform.ApplyDisplay(_preview); }
            catch (Exception) { Revert(DisplayToken); Error = "apply-error"; }
            Publish(); return DisplayToken != null;
        }
        public bool Keep(string token)
        {
            if (token == null || token != DisplayToken || !DisplayReady || !Current.SameDisplay(_preview)) return false;
            var next = _confirmed.Copy(); next.width = _preview.width; next.height = _preview.height; next.mode = _preview.mode;
            bool saved = Commit(next);
            if (!saved) { Revert(token); Error = "save-error"; }
            else { DisplayToken = null; _preview = _before = null; DisplayReady = false; }
            Publish(); return saved;
        }
        public void Revert(string token)
        {
            if (token == null || token != DisplayToken) return;
            _restore = _before.Copy(); _elapsed = _stableElapsed = 0; _stableSamples = 0; DisplayToken = null; DisplayReady = false; _preview = null; Notice = null;
            try { _platform.ApplyDisplay(_restore); }
            catch (Exception) { _restore = null; Error = "restore-error"; }
            Publish();
        }
        public void Tick(float delta)
        {
            if (DisplayToken == null && !Restoring) return;
            _elapsed += Mathf.Max(0, delta);
            if (Restoring)
            {
                if (StableDisplay(_restore, delta))
                {
                    _confirmed.width = _restore.width; _confirmed.height = _restore.height; _confirmed.mode = _restore.mode;
                    _restore = _before = null; if (Error == null) Notice = "restored"; Publish();
                }
                else if (_elapsed >= 10)
                {
                    var fallback = _before; _restore = _before = null; Error = "restore-error";
                    try { if (fallback != null) _platform.ApplyDisplay(fallback); } catch (Exception) { }
                    Publish();
                }
                return;
            }
            bool ready = StableDisplay(_preview, delta);
            if (ready != DisplayReady) { DisplayReady = ready; Publish(); }
            if (!ready && _elapsed >= 10) { Revert(DisplayToken); Error = "apply-error"; Publish(); }
        }
        private bool StableDisplay(UiPreferencesData target, float delta)
        {
            // OS가 요청값을 잠시 보고한 뒤 실패/대체 해상도로 바꾸는 경우를 걸러낸다.
            if (!Current.SameDisplay(target)) { _stableElapsed = 0; _stableSamples = 0; return false; }
            _stableElapsed += Mathf.Max(0, delta); _stableSamples++;
            return _stableSamples >= 2 && _stableElapsed >= .5f;
        }
        public void ResetCategory(string category)
        {
            if (DisplayToken != null || Restoring || !CanSave) return;
            if (category == "gameplay") Change("language", _defaults.language);
            else if (category == "controls")
            {
                var next = _confirmed.Copy(); next.bindings = Array.Empty<UiPreferencesBinding>();
                next.mouseSensitivity = LocalLookSensitivity.Default;
                if (CommitBindings(next)) LocalLookSensitivity.TrySet(next.mouseSensitivity);
                else CancelSensitivityPreview();
                Publish();
            }
            else if (category == "graphics")
            {
                if (!Change("quality", _defaults.quality)) return;
                if (SupportsDisplay && !Current.SameDisplay(_defaults)) BeginDisplay(_defaults);
            }
        }
    }
}
