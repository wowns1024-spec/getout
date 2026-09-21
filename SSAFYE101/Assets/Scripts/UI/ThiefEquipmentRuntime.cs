using System;
using GetOut.Network;
using UnityEngine;
using UnityEngine.Localization.Tables;

namespace GetOut.UI
{
    /// <summary>씬 수명 동안 S367 View를 공개 장비 표면과 연결한다.</summary>
    [DisallowMultipleComponent]
    public sealed class ThiefEquipmentRuntime : MonoBehaviour
    {
        private Func<bool> _isReady;
        private Func<MatchPhaseSnapshot> _match;
        private Func<int, string> _resolveName;
        private ThiefEquipmentSource _source;
        private StringTable _ko, _en, _namesKo, _namesEn;
        public ThiefHudView View { get; private set; }
        public ThiefHudSnapshot CurrentSnapshot => _source?.CurrentSnapshot;

        public void Initialize(Func<bool> isReady, Func<MatchPhaseSnapshot> match = null, Func<int, string> resolveName = null)
        {
            if (_isReady != null) throw new InvalidOperationException("장비 HUD를 중복 초기화할 수 없습니다.");
            _isReady = isReady ?? throw new ArgumentNullException(nameof(isReady));
            _match = match;
            _resolveName = resolveName;
            _ko = Resources.Load<StringTable>("UI/ThiefEquipmentKo");
            _en = Resources.Load<StringTable>("UI/ThiefEquipmentEn");
            _namesKo = Resources.Load<StringTable>("UI/CombatKo");
            _namesEn = Resources.Load<StringTable>("UI/CombatEn");
            if (_ko == null || _en == null || _namesKo == null || _namesEn == null)
                throw new InvalidOperationException("도둑 장비 HUD 언어 테이블이 없습니다.");
            UiLanguage.Initialize();
            if (isActiveAndEnabled) Connect();
        }
        private void Connect()
        {
            if (_isReady == null || _source != null) return;
            _source = new ThiefEquipmentSource(gameObject.scene.handle, _match, _resolveName);
            UiLanguage.Changed += LanguageChanged;
            ApplyCopy();
            EnsureView();
            View.Bind(_source);
            Refresh();
        }
        private void EnsureView()
        {
            if (View != null) return;
            // View의 Canvas까지 함께 파괴되도록 별도 자식 수명을 둔다.
            var child = new GameObject("ThiefEquipmentView");
            child.transform.SetParent(transform, false);
            View = child.AddComponent<ThiefHudView>();
            View.Bind(_source);
        }
        private void ApplyCopy() => _source?.SetCopy(UiLanguage.IsKorean ? _ko : _en, UiLanguage.IsKorean ? _namesKo : _namesEn);
        private void LanguageChanged(bool korean) { ApplyCopy(); Refresh(); }
        public void Refresh()
        {
            if (!isActiveAndEnabled || _source == null) return;
            EnsureView();
            View.enabled = true;
            _source.SetPresentationAllowed(UiLanguage.IsReady && _isReady());
        }
        private void LateUpdate() => Refresh();
        private void OnEnable() => Connect();
        private void OnDisable() => Disconnect();
        private void OnDestroy() => Disconnect();
        private void Disconnect()
        {
            UiLanguage.Changed -= LanguageChanged;
            if (View != null) { View.Bind(null); View.enabled = false; }
            _source?.Dispose(); _source = null;
        }
    }
}
