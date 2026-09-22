using System;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;

namespace GetOut.UI
{
    /// <summary>명시된 로컬 씬의 체력만 기존 S345 표시와 언어 테이블에 연결한다.</summary>
    [DisallowMultipleComponent]
    public sealed class CombatHealthRuntime : MonoBehaviour
    {
        private int? _sceneHandle;
        private bool _presentationAllowed;
        private CombatHealthSource _source;
        private CombatEquipmentSource _equipment;
        private StringTable _ko, _en;
        public CombatHudView View { get; private set; }
        public CombatHudSnapshot CurrentSnapshot => _equipment?.CurrentSnapshot ?? default;

        public void Initialize(int sceneHandle)
        {
            if (_sceneHandle.HasValue) throw new InvalidOperationException("체력 HUD를 중복 초기화할 수 없습니다.");
            _sceneHandle = sceneHandle;
            _ko = Resources.Load<StringTable>("UI/CombatKo");
            _en = Resources.Load<StringTable>("UI/CombatEn");
            if (_ko == null || _en == null) throw new InvalidOperationException("체력 HUD 언어 테이블이 없습니다.");
            View = gameObject.AddComponent<CombatHudView>();
            UiLanguage.Initialize();
            if (isActiveAndEnabled) Connect();
            else View.enabled = false;
        }

        public void SetPresentationAllowed(bool allowed)
        {
            _presentationAllowed = allowed;
            RefreshPresentation();
        }

        private void Connect()
        {
            if (!_sceneHandle.HasValue || _source != null) return;
            _source = new CombatHealthSource(_sceneHandle.Value);
            _equipment = new CombatEquipmentSource(_sceneHandle.Value, _source);
            UiLanguage.Changed += OnLanguageChanged;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
            View.enabled = true;
            ApplyCopy();
            View.Bind(_equipment);
            RefreshPresentation();
        }

        private void ApplyCopy()
        {
            var table = UiLanguage.IsKorean ? _ko : _en;
            View.SetCopy(new CombatHudCopy(table.GetEntry("health")?.LocalizedValue,
                table.GetEntry("waiting")?.LocalizedValue, table.GetEntry("no-weapon")?.LocalizedValue));
            _equipment?.SetCopy(table);
        }
        private void OnLanguageChanged(bool korean) { ApplyCopy(); RefreshPresentation(); }
        private void RefreshPresentation() => _source?.SetPresentationAllowed(_presentationAllowed && UiLanguage.IsReady);
        private void Update() => RefreshPresentation(); // 언어 초기화 완료는 언어 변경 이벤트 없이도 일어날 수 있다.
        private void LateUpdate() => _equipment?.Refresh();
        private void OnEnable() { if (_sceneHandle.HasValue) Connect(); }
        private void OnDisable() => Disconnect();
        private void OnDestroy() => Disconnect();
        private void OnSceneUnloaded(Scene scene)
        {
            if (_sceneHandle != scene.handle) return;
            _presentationAllowed = false;
            Disconnect();
            enabled = false;
            _sceneHandle = null;
        }
        private void Disconnect()
        {
            UiLanguage.Changed -= OnLanguageChanged;
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
            if (View != null) { View.Bind(null); View.enabled = false; }
            _equipment?.Dispose(); _equipment = null;
            _source?.Dispose();
            _source = null;
        }
    }
}
