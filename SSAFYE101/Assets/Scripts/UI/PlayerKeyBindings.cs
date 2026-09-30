using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GetOut.UI
{
    /// <summary>플레이어가 공유하는 액션의 키보드/마우스 바인딩만 변경한다. UI와 패드 입력은 보존한다.</summary>
    public sealed class PlayerKeyBindings
    {
        public sealed class Entry
        {
            public string Id => Action.bindings[Index].id.ToString();
            public string LabelKey { get; internal set; }
            public InputAction Action { get; internal set; }
            public int Index { get; internal set; }
            public string DefaultPath => Action.bindings[Index].path;
            public string Path => Action.bindings[Index].effectivePath;
            public string Display => DisplayPath(Path);
        }
        public IReadOnlyList<Entry> Entries { get; }
        private static readonly string[] Actions =
            { "Move", "Interact", "Jump", "Sprint", "Fire", "AltFire", "Drop", "Slot1", "Slot2", "Slot3", "Slot4", "TrapWheel" };
        private readonly Dictionary<string, string> _paths;
        public static PlayerKeyBindings Load() => new(Resources.Load<InputActionReference>("UI/InteractionInput")?.action?.actionMap?.asset);
        public PlayerKeyBindings(InputActionAsset asset)
        {
            _paths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var control in InputSystem.LoadLayout("Keyboard").controls)
                // F1은 현재 PlayerLookController의 커서/포커스 토글과 겹친다.
                if (control.layout.ToString() == "Key" && control.name.ToString() != "escape" && control.name.ToString() != "f1")
                {
                    string path = "<Keyboard>/" + control.name;
                    _paths[path] = path;
                }
            foreach (string name in new[] { "leftButton", "rightButton", "middleButton", "backButton", "forwardButton" })
                _paths["<Mouse>/" + name] = "<Mouse>/" + name;
            var entries = new List<Entry>();
            var map = asset?.FindActionMap("Player", false);
            foreach (string name in Actions)
            {
                var action = map?.FindAction(name, false);
                if (action == null) continue;
                var parts = new HashSet<string>();
                for (int i = 0; i < action.bindings.Count; i++)
                {
                    var binding = action.bindings[i];
                    if (binding.isComposite || Normalize(binding.path) == null) continue;
                    string label = "binding-" + name;
                    if (binding.isPartOfComposite)
                        label += "-" + binding.name + (parts.Add(binding.name) ? "" : "-alt");
                    entries.Add(new Entry { Action = action, Index = i, LabelKey = label });
                }
            }
            Entries = entries;
        }
        public Entry Find(string id) => Entries.FirstOrDefault(e => e.Id == id);
        public string Normalize(string path) => path != null && _paths.TryGetValue(path, out string value) ? value : null;
        public static string DisplayPath(string path) => InputControlPath.ToHumanReadableString(path,
            InputControlPath.HumanReadableStringOptions.OmitDevice);
        public Entry Conflict(string id, string path) => Entries.FirstOrDefault(e => e.Id != id && string.Equals(e.Path, path, StringComparison.OrdinalIgnoreCase));
        public UiPreferencesBinding[] Capture() => Entries.Where(e => !string.Equals(e.Path, e.DefaultPath, StringComparison.OrdinalIgnoreCase))
            .Select(e => new UiPreferencesBinding { id = e.Id, path = e.Path }).ToArray();
        public bool Validate(UiPreferencesBinding[] values)
        {
            var seen = new HashSet<string>();
            foreach (var value in values ?? Array.Empty<UiPreferencesBinding>())
                if (value == null || Find(value.id) == null || Normalize(value.path) == null || !seen.Add(value.id)) return false;
            var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            return Entries.All(e => paths.Add(values?.FirstOrDefault(v => v.id == e.Id)?.path ?? e.DefaultPath));
        }
        public void Apply(UiPreferencesBinding[] values)
        {
            // 바인딩 GUID로 저장하므로 액션 순서가 바뀌어도 다른 동작에 붙지 않는다.
            foreach (var entry in Entries)
            {
                var value = values?.FirstOrDefault(v => v.id == entry.Id);
                if (value == null) entry.Action.RemoveBindingOverride(entry.Index);
                else entry.Action.ApplyBindingOverride(entry.Index, Normalize(value.path));
            }
        }
        public UiPreferencesBinding[] Propose(string id, string path, bool swap)
        {
            var entry = Find(id); path = Normalize(path);
            if (entry == null || path == null) return null;
            var conflict = Conflict(id, path);
            if (conflict != null && !swap) return null;
            var values = Capture().ToDictionary(v => v.id, v => v.path);
            values[id] = path;
            if (conflict != null) values[conflict.Id] = entry.Path;
            var result = values.Select(v => new UiPreferencesBinding { id = v.Key, path = v.Value }).ToArray();
            return Validate(result) ? result : null;
        }
    }
}
