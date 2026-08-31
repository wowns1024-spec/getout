using TMPro;
using UnityEngine;

namespace GetOut.UI
{
    /// <summary>
    /// OS 폰트와 에디터 내장 경로 대신 빌드에 포함된 로비 리소스를 사용한다.
    /// </summary>
    public static class LobbyUiResources
    {
        public const string FontResourcePath = "UI/Fonts/NotoSansKR-Regular SDF";
        public const string PanelResourcePath = "UI/Sprites/RoundedPanel";

        public static bool TryLoad(out TMP_FontAsset font, out Sprite panel)
        {
            font = null;
            panel = null;

            // defaultFontAsset 등의 TMP 전역 프로퍼티는 Settings 자체가 없으면 예외를 낸다.
            if (Resources.Load<TMP_Settings>("TMP Settings") == null)
            {
                Debug.LogError("[GetOut.UI] TMP Settings가 없습니다. 저장소의 Assets/TextMesh Pro를 확인하고 " +
                    "누락 시 Window > TextMeshPro > Import TMP Essential Resources를 실행하세요.");
                return false;
            }

            font = Resources.Load<TMP_FontAsset>(FontResourcePath);
            if (font == null || font.material == null || font.material.shader == null ||
                font.atlasTextures == null || font.atlasTextures.Length == 0 || font.atlasTextures[0] == null ||
                (font.atlasPopulationMode != AtlasPopulationMode.Static && font.sourceFontFile == null))
            {
                Debug.LogError("[GetOut.UI] Noto Sans KR 폰트 리소스가 누락되었거나 불완전합니다. " +
                    "Assets/UI와 .meta 파일을 함께 받아주세요. 에디터 복구: GetOut > UI > Prepare Lobby Resources.");
                return false;
            }

            panel = Resources.Load<Sprite>(PanelResourcePath);
            if (panel == null)
            {
                // 폰트와 달리 패널 장식 누락은 클릭·텍스트 표시를 막지 않는다.
                Debug.LogWarning("[GetOut.UI] RoundedPanel이 없어 단색 사각형으로 표시합니다. " +
                    "Assets/UI 리소스를 확인하세요. 에디터 복구: GetOut > UI > Prepare Lobby Resources.");
            }

            return true;
        }
    }
}
