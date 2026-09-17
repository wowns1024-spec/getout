using System;
using GetOut.Network;
using UnityEngine;
using UnityEngine.Localization.Tables;

namespace GetOut.UI
{
    /// <summary>B7의 실제 관전 진입/카메라 연결부가 명시적으로 생성한다. 자체 탈출 판정이나 자동 생성은 하지 않는다.</summary>
    public sealed class SpectatorHudRuntime : MonoBehaviour
    {
        private NetworkServices _services;
        private string _context;
        private StringTable _ko, _en;
        private SpectatorHudSource _source;
        private bool _active, _rail, _input, _reduceMotion;
        public SpectatorHudView View { get; private set; }
        public PlayerId SelectedTarget => _source?.SelectedTarget ?? PlayerId.None;
        public event Action<PlayerId> SelectionChanged;
        public SpectatorHudSnapshot CurrentSnapshot => _source?.CurrentSnapshot ?? default;
        public void Initialize(NetworkServices services, string contextId)
        {
            if (_context != null) throw new InvalidOperationException("관전 HUD 중복 초기화");
            if (services == null || string.IsNullOrEmpty(contextId)) throw new ArgumentException("관전 서비스/경기 문맥이 필요합니다.");
            _services = services; _context = contextId;
            _ko = Resources.Load<StringTable>("UI/SpectatorKo"); _en = Resources.Load<StringTable>("UI/SpectatorEn");
            if (_ko == null || _en == null) throw new InvalidOperationException("관전 번역 테이블이 없습니다.");
            View = gameObject.AddComponent<SpectatorHudView>(); UiLanguage.Initialize();
            if (isActiveAndEnabled) Connect();
        }
        public void SetPresentation(bool active, bool railVisible, bool inputEnabled, bool reduceMotion = false)
        {
            _active = active; _rail = railVisible; _input = inputEnabled; _reduceMotion = reduceMotion; Refresh();
        }
        private void Connect()
        {
            if (_source != null || _context == null || _services == null) return;
            _source = new SpectatorHudSource(_services, gameObject.scene.handle, _context);
            _source.SelectionChanged += ForwardSelection;
            UiLanguage.Changed += OnLanguage;
            View.Bind(_source); Refresh();
        }
        private void Refresh()
        {
            if (_source == null) return;
            _source.SetCopy(UiLanguage.IsKorean ? _ko : _en);
            _source.SetPresentation(_active && UiLanguage.IsReady, _rail, _input, _reduceMotion);
        }
        private void OnLanguage(bool korean) => Refresh();
        private void ForwardSelection(PlayerId id) => SelectionChanged?.Invoke(id);
        private void OnEnable() => Connect();
        private void OnDisable() => Disconnect();
        private void OnDestroy() { Disconnect(); SelectionChanged = null; }
        private void Disconnect()
        {
            UiLanguage.Changed -= OnLanguage;
            if (View != null) View.Bind(null);
            _source?.Dispose(); _source = null;
        }
    }
}
