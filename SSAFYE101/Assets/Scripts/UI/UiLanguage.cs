using System;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace GetOut.UI
{
    /// <summary>기존 로비의 언어 선택을 Localization과 잇는다. 씬 전환은 선택을 초기화하지 않는다.</summary>
    public static class UiLanguage
    {
        private static bool _isKorean = true;
        private static bool _initializing;
        private static LocalizationSettings _settings;
        private static AsyncOperationHandle<LocalizationSettings> _initialization;

        public static bool IsKorean => _isKorean;
        public static bool IsReady { get; private set; }
        public static event Action<bool> Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            if (_settings != null) _settings.OnSelectedLocaleChanged -= HandleLocaleChanged;
            if (_initialization.IsValid()) _initialization.Completed -= HandleInitialized;
            _settings = null;
            _initialization = default;
            _initializing = false;
            IsReady = false;
            _isKorean = true;
            Changed = null;
        }

        public static void SetKorean(bool korean)
        {
            SetValue(korean);
            Initialize();
            if (IsReady) ApplySelection();
        }

        public static void Initialize()
        {
            if (_initializing || IsReady) return;
            _initializing = true;
            _settings = LocalizationSettings.Instance;
            _initialization = LocalizationSettings.InitializationOperation;
            if (_initialization.IsDone) HandleInitialized(_initialization);
            else _initialization.Completed += HandleInitialized;
        }

        private static void HandleInitialized(AsyncOperationHandle<LocalizationSettings> operation)
        {
            operation.Completed -= HandleInitialized;
            _initializing = false;
            if (operation.Status != AsyncOperationStatus.Succeeded)
            {
                Debug.LogError("[GetOut.UI] 언어 테이블 초기화 실패: " + operation.OperationException);
                return;
            }
            IsReady = true;
            _settings.OnSelectedLocaleChanged += HandleLocaleChanged;
            // 로딩 중 여러 번 선택했어도 마지막 요청만 적용한다.
            ApplySelection();
        }

        private static void ApplySelection()
        {
            Locale locale = LocalizationSettings.AvailableLocales.GetLocale(_isKorean ? "ko" : "en");
            if (locale == null)
            {
                Debug.LogError("[GetOut.UI] 요청한 Locale 에셋이 빌드에 없습니다.");
                return;
            }
            if (LocalizationSettings.SelectedLocale != locale) LocalizationSettings.SelectedLocale = locale;
        }

        private static void HandleLocaleChanged(Locale locale)
        {
            if (locale == null) return;
            if (locale.Identifier.Code == "ko") SetValue(true);
            else if (locale.Identifier.Code == "en") SetValue(false);
        }

        private static void SetValue(bool korean)
        {
            if (_isKorean == korean) return;
            _isKorean = korean;
            Changed?.Invoke(korean);
        }
    }
}
