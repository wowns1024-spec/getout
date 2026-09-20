using System;
using System.Linq;
using UnityEngine;

namespace GetOut.UI
{
    public sealed class UnityUiPreferencesPlatform : IUiPreferencesPlatform
    {
        public string[] Qualities => QualitySettings.names;
        public Vector2Int[] Resolutions => Screen.resolutions.Select(r => new Vector2Int(r.width, r.height))
            .Append(new Vector2Int(Screen.width, Screen.height)).Where(r => r.x > 0 && r.y > 0).Distinct().OrderBy(r => r.x).ThenBy(r => r.y).ToArray();
        // Editor Game View는 운영체제의 게임 창 모드 전환을 검증하지 못한다.
        public bool SupportsDisplay => !Application.isEditor && Application.platform == RuntimePlatform.WindowsPlayer;
        public UiPreferencesData Read() => new()
        {
            quality = QualitySettings.names[QualitySettings.GetQualityLevel()], language = UiLanguage.IsKorean ? "ko" : "en",
            width = Screen.width, height = Screen.height, mode = Screen.fullScreenMode
        };
        public void ApplyQuality(string quality)
        {
            int index = Array.IndexOf(Qualities, quality);
            if (index < 0) throw new ArgumentException("현재 빌드에 없는 품질입니다.");
            QualitySettings.SetQualityLevel(index, true);
            if (QualitySettings.GetQualityLevel() != index) throw new InvalidOperationException("품질 적용 확인에 실패했습니다.");
        }
        public void ApplyLanguage(string language)
        {
            if (language != "ko" && language != "en") throw new ArgumentException("지원하지 않는 언어입니다.");
            UiLanguage.SetKorean(language == "ko");
        }
        public void ApplyDisplay(UiPreferencesData value)
        {
            if (!SupportsDisplay) throw new InvalidOperationException("Windows 실행 파일에서 화면 변경을 지원합니다.");
            Screen.SetResolution(value.width, value.height, value.mode);
        }
    }
}
