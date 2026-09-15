using TMPro;
using UnityEngine;
using UnityEngine.Localization;

namespace GetOut.UI
{
    /// <summary>테이블 로딩과 언어 변경을 구독하며, 비활성화 시 구독을 해제하는 HUD 라벨.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TextMeshProUGUI))]
    public sealed class HudLocalizedLabel : MonoBehaviour
    {
        private readonly LocalizedString _text = new();
        private TMP_Text _label;
        private string _key;
        private bool _subscribed;

        public void SetKey(string key)
        {
            if (_key == key) return;
            Unsubscribe();
            _key = key;
            if (_label == null) _label = GetComponent<TMP_Text>();
            // 이전 국면의 문구를 새 데이터와 섞어 표시하지 않는다.
            _label.text = string.Empty;
            _text.SetReference(HudTextKeys.Table, key);
            Subscribe();
        }

        /// <summary>다음 경기나 공급자 연결 전에 이전 문구와 번역 구독을 함께 비운다.</summary>
        public void Clear()
        {
            Unsubscribe();
            _key = null;
            if (_label == null) _label = GetComponent<TMP_Text>();
            _label.text = string.Empty;
        }

        private void OnEnable()
        {
            _label = GetComponent<TMP_Text>();
            Subscribe();
        }

        private void OnDisable() => Unsubscribe();

        private void Subscribe()
        {
            if (!isActiveAndEnabled || _subscribed || string.IsNullOrEmpty(_key)) return;
            UiLanguage.Initialize();
            _subscribed = true;
            _text.StringChanged += Present;
        }

        private void Unsubscribe()
        {
            if (!_subscribed) return;
            _text.StringChanged -= Present;
            _subscribed = false;
        }

        private void Present(string text)
        {
            if (_subscribed && isActiveAndEnabled && _label != null) _label.text = text;
        }
    }
}
