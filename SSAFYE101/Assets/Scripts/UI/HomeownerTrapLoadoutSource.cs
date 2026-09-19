using System;
using System.Collections.Generic;
using System.Globalization;
using GetOut.Interaction;
using UnityEngine.Localization.Tables;

namespace GetOut.UI
{
    /// <summary>S299의 로컬 씬별 최신값만 읽는다. 장부·수량·선택 요청을 변경하지 않는다.</summary>
    public sealed class HomeownerTrapLoadoutSource : IHomeownerTrapHudSource, IDisposable
    {
        private readonly int _sceneHandle;
        private readonly List<TrapLoadoutEntry> _previous = new();
        private TrapKind _selected;
        private bool _shown, _allowed, _dirty = true, _disposed;
        private StringTable _copy;
        private string _binding = string.Empty;
        private bool _wheelOpen;
        private int _anchor, _candidate = -1;
        private readonly TrapWorkPresentation _work;
        private int _workRevision = -1;
        private string _interact = string.Empty, _fire = string.Empty, _cancel = string.Empty;
        public HomeownerTrapHudSnapshot CurrentSnapshot { get; private set; } = new();
        public event Action Changed;

        public HomeownerTrapLoadoutSource(int sceneHandle, TrapWorkFeedbackMemory memory = null)
        { _sceneHandle = sceneHandle; _work = new TrapWorkPresentation(sceneHandle, memory ?? new TrapWorkFeedbackMemory()); }
        public void SetWorkBindings(string interact, string fire, string cancel)
        { _interact = interact; _fire = fire; _cancel = cancel; _dirty = true; }
        public void SetCopy(StringTable table) { _copy = table; _dirty = true; Refresh(); }
        public void SetPresentationAllowed(bool allowed)
        {
            if (_allowed == allowed) return;
            _allowed = allowed; _dirty = true; Refresh();
        }
        private string Text(string key) => _copy?.GetEntry(key)?.LocalizedValue ?? string.Empty;
        public void SetInputPresentation(string binding, bool open, int anchor, int candidate)
        {
            if (_binding == binding && _wheelOpen == open && _anchor == anchor && _candidate == candidate) return;
            _binding = binding; _wheelOpen = open; _anchor = anchor; _candidate = candidate;
            _dirty = true; Refresh();
        }

        // Feed는 이벤트 없는 최신값 계약이다. 변경되지 않은 프레임에는 표시 객체를 다시 만들지 않는다.
        private int _cableTies;
        public void Refresh()
        {
            if (_disposed) return;
            var data = TrapLoadoutFeed.Get(_sceneHandle);
            bool visible = _allowed && _copy != null && data.IsShown;
            _work.Refresh(visible && (!GetOut.Core.InputFocus.IsUiFocused(_sceneHandle) || _wheelOpen));
            var entries = data.Entries;
            int count = visible ? entries?.Count ?? 0 : 0;
            var selected = visible ? data.Selected : TrapKind.None;
            // 케이블타이 보유 수 — 같은 피드에 같은 틱으로 온다(Interaction 회신 09-18). 자기 값만, 집주인만.
            int ties = visible ? data.CableTieCount : 0;
            bool same = !_dirty && _workRevision == _work.Revision && _shown == visible && _selected == selected && _cableTies == ties && _previous.Count == count;
            for (int i = 0; same && i < count; i++)
                same = _previous[i].Kind == entries[i].Kind && _previous[i].Count == entries[i].Count;
            if (same) return;
            _dirty = false; _shown = visible; _selected = selected; _cableTies = ties; _previous.Clear();
            _workRevision = _work.Revision;
            var items = new List<HomeownerTrapHudItem>(count);
            int selectedIndex = -1;
            for (int i = 0; i < count; i++)
            {
                var entry = entries[i]; _previous.Add(entry);
                if (entry.Kind == TrapKind.None || entry.Count <= 0) continue;
                string id = entry.Kind.ToString();
                string name = Text("trap-" + id);
                if (string.IsNullOrEmpty(name)) name = Text("unknown");
                if (entry.Kind == selected) selectedIndex = items.Count;
                // MaxCarried는 총 소지 한도다. 종류별 최대나 설치 가능 여부로 해석하지 않는다.
                items.Add(new HomeownerTrapHudItem(id, name, entry.Count.ToString(CultureInfo.InvariantCulture),
                    string.Empty, LobbyUiResources.LoadTrapIcon(id)));
            }
            var next = new HomeownerTrapHudSnapshot
            {
                Visible = visible, Items = items.ToArray(), SelectedIndex = selectedIndex,
                RoleLabel = Text("homeowner"), EmptyLabel = Text(items.Count == 0 ? "empty" : "not-selected"),
                State = HomeownerTrapHudState.Idle,
                // 0 도 보인다 — 다 쓴 것과 미수신을 화면에서 가른다(미수신이면 띠 전체가 숨는다).
                CableTieQuantity = visible ? ties.ToString(CultureInfo.InvariantCulture) : string.Empty
            };
            next.SelectionBinding = _binding;
            next.SelectionHint = Text("selection"); next.ReleaseHint = Text("release"); next.CancelHint = Text("cancel");
            next.WheelOpen = visible && _wheelOpen; next.WheelAnchorIndex = _anchor; next.CandidateIndex = _candidate;
            // 후보는 로컬 표시다. SelectedIndex와 수량은 계속 확정 피드만 따른다.
            next.AccessibleText = visible ? next.RoleLabel + " " + (items.Count == 0 ? next.EmptyLabel :
                string.Join(", ", items.ConvertAll(item => item.Name + " " + item.Quantity))) : string.Empty;
            _work.Apply(next, _copy, _interact, _fire, _cancel);
            CurrentSnapshot = next;
            Changed?.Invoke();
        }
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true; _work.Dispose(); _previous.Clear(); CurrentSnapshot = new HomeownerTrapHudSnapshot();
            Changed?.Invoke(); Changed = null;
        }
    }
}
