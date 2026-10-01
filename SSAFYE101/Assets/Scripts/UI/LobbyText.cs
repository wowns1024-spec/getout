using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Localization.Tables;

namespace GetOut.UI
{
    /// <summary>기존 로비의 언어 선택을 Resources의 Localization 표에 연결한다.</summary>
    public static class LobbyText
    {
        private static StringTable _ko, _en;
        private static readonly HashSet<string> Warned = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { _ko = _en = null; Warned.Clear(); }

        public static string Get(string key, bool korean, params object[] arguments)
        {
            // 동적으로 채우는 라벨은 생성 시 빈 키를 사용한다.
            if (string.IsNullOrEmpty(key)) return string.Empty;
            if (_ko == null) _ko = Resources.Load<StringTable>("UI/LobbyKo");
            if (_en == null) _en = Resources.Load<StringTable>("UI/LobbyEn");
            string value = (korean ? _ko : _en)?.GetEntry(key)?.LocalizedValue;
            if (TryFormat(value, arguments, out string text)) return text;
            Warn(key, korean);
            // 누락/형식 오류가 있어도 메뉴 조작은 유지한다. 다른 언어도 없으면 키로 누락 위치를 드러낸다.
            value = (korean ? _en : _ko)?.GetEntry(key)?.LocalizedValue;
            return TryFormat(value, arguments, out text) ? text : key;
        }
        private static bool TryFormat(string value, object[] arguments, out string text)
        {
            text = null;
            if (string.IsNullOrEmpty(value)) return false;
            try
            {
                text = string.Format(CultureInfo.InvariantCulture, value, arguments ?? Array.Empty<object>());
                return true;
            }
            catch (FormatException) { return false; }
        }
        private static void Warn(string key, bool korean)
        {
            string identifier = (korean ? "ko:" : "en:") + key;
            if (Warned.Add(identifier)) Debug.LogWarning("[GetOut.UI] 로비 번역이 없거나 자리표시자가 올바르지 않습니다: " + identifier);
        }
    }
}
