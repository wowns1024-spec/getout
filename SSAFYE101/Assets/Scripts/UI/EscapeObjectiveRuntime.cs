using System;
using UnityEngine;
using UnityEngine.Localization.Tables;

namespace GetOut.UI
{
    /// <summary>S370 표시를 실제 경기 조회와 번역에 연결한다. 공지 요청은 이벤트 순간에만 공급한다.</summary>
    [DisallowMultipleComponent]
    public sealed class EscapeObjectiveRuntime : MonoBehaviour, IEscapeObjectiveHudSource
    {
        private Func<EscapeObjectiveMatchState> _read;
        private readonly EscapeObjectiveBinding _binding = new();
        private StringTable _ko, _en;
        private bool _subscribed, _pulse, _viewBound, _dirty = true;
        private bool _lastVisible, _lastKorean;
        private string _lastContext, _lastObjective, _lastNotice;
        public EscapeObjectiveHudView View { get; private set; }
        public event Action Changed;

        public EscapeObjectiveHudSnapshot CurrentSnapshot => new()
        {
            Visible = isActiveAndEnabled && _binding.Visible,
            ContextId = _binding.ContextId,
            EscapeNoticeId = _binding.NoticeId,
            RequestEscapeNotice = _pulse,
            ObjectiveLabel = Text("objective-label"),
            ObjectiveText = Text(_binding.ObjectiveKey),
            ObjectiveDuringNotice = Text(_binding.PreviousObjectiveKey),
            NoticeCategory = Text("notice-category"),
            NoticeTitle = Text(_binding.NoticeTitleKey),
            NoticeDetail = Text(_binding.NoticeDetailKey),
            NoticeIcon = _binding.NoticeIcon
        };

        public void Initialize(Func<EscapeObjectiveMatchState> read)
        {
            if (_read != null) throw new InvalidOperationException("탈출 목표 HUD는 한 번만 초기화합니다.");
            _read = read ?? throw new ArgumentNullException(nameof(read));
            _ko = Resources.Load<StringTable>("UI/EscapeObjectiveKo");
            _en = Resources.Load<StringTable>("UI/EscapeObjectiveEn");
            if (_ko == null || _en == null) throw new InvalidOperationException("탈출 목표 언어 테이블이 없습니다.");
            UiLanguage.Initialize();
            if (isActiveAndEnabled) Connect();
        }

        private string Text(string key) => string.IsNullOrEmpty(key) ? "" :
            (UiLanguage.IsKorean ? _ko : _en)?.GetEntry(key)?.LocalizedValue ?? "";

        private void Connect()
        {
            if (_read == null || _subscribed) return;
            UiLanguage.Changed += LanguageChanged;
            _subscribed = true;
            _dirty = true;
            Refresh();
        }

        private void LanguageChanged(bool korean) => _dirty = true;
        private void OnEnable() => Connect();
        private void Update() => Refresh();

        public void Refresh()
        {
            if (_read == null || !isActiveAndEnabled) return;
            _binding.Observe(_read(), UiLanguage.IsReady);
            bool created = View == null;
            if (created)
            {
                View = gameObject.AddComponent<EscapeObjectiveHudView>();
                _viewBound = false;
            }
            if (!_viewBound) { View.Bind(this); _viewBound = true; }
            View.enabled = true;
            bool changed = _dirty || _lastVisible != _binding.Visible || _lastKorean != UiLanguage.IsKorean ||
                _lastContext != _binding.ContextId || _lastObjective != _binding.ObjectiveKey || _lastNotice != _binding.NoticeId;
            if (!changed && !_binding.RequestNotice) return;
            _dirty = false;
            _lastVisible = _binding.Visible; _lastKorean = UiLanguage.IsKorean;
            _lastContext = _binding.ContextId; _lastObjective = _binding.ObjectiveKey; _lastNotice = _binding.NoticeId;
            // View를 새로 만든 프레임은 이미 현재 상태를 읽었다. 과거 전환을 따라 재생하지 않는다.
            _pulse = !created && _binding.RequestNotice;
            try { Changed?.Invoke(); }
            finally { _pulse = false; }
        }

        private void OnDisable() => Disconnect();
        private void OnDestroy() => Disconnect();
        private void Disconnect()
        {
            if (_subscribed) UiLanguage.Changed -= LanguageChanged;
            _subscribed = false;
            _binding.Suspend();
            _pulse = false;
            if (View != null) { View.Bind(null); View.enabled = false; }
            _viewBound = false;
            _dirty = true;
        }
    }
}
