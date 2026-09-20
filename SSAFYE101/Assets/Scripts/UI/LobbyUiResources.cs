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
        public const string MediumFontResourcePath = "UI/Fonts/NotoSansKR-Medium SDF";
        public const string BoldFontResourcePath = "UI/Fonts/NotoSansKR-Bold SDF";
        public const string DisplayFontResourcePath = "UI/Fonts/BlackHanSans-Regular SDF";
        public const string PanelResourcePath = "UI/Sprites/RoundedPanel";
        public const string TranquilizerIconResourcePath = "UI/Icons/weapon-tranquilizer-v4";
        public const string LegoIconResourcePath = "UI/Icons/trap-lego-blocks-v6";
        public const string BananaIconResourcePath = "UI/Icons/trap-banana-v3";
        public const string SlimeIconResourcePath = "UI/Icons/trap-slime-v3";

        public static Texture2D LoadUiIcon(string name) => Resources.Load<Texture2D>("UI/Icons/" + name);

        private static Material _iconSilhouetteMaterial;
        public static Material LoadIconSilhouetteMaterial()
        {
            if (_iconSilhouetteMaterial == null)
                _iconSilhouetteMaterial = new Material(Resources.Load<Shader>("UI/Icons/LobbyIconSilhouette"))
                { hideFlags = HideFlags.HideAndDontSave };
            return _iconSilhouetteMaterial;
        }

        public static Texture2D LoadRoleIcon(bool homeowner, bool compact = false) =>
            LoadUiIcon("role-" + (homeowner ? "homeowner" : "thief") + (compact ? "-compact" : "-standard"));

        public static string GetFontResourcePath(LobbyUiTokens.FontFace face)
        {
            return face switch
            {
                LobbyUiTokens.FontFace.NotoRegular => FontResourcePath,
                LobbyUiTokens.FontFace.NotoMedium => MediumFontResourcePath,
                LobbyUiTokens.FontFace.NotoBold => BoldFontResourcePath,
                LobbyUiTokens.FontFace.BlackHanRegular => DisplayFontResourcePath,
                _ => throw new System.ArgumentOutOfRangeException(nameof(face), face, "정의되지 않은 폰트입니다.")
            };
        }

        public static TMP_FontAsset LoadFont(LobbyUiTokens.FontFace face)
        {
            return Resources.Load<TMP_FontAsset>(GetFontResourcePath(face));
        }

        public static Texture2D LoadWeaponIcon(string weaponId)
        {
            return weaponId == "TranquilizerGun"
                ? Resources.Load<Texture2D>(TranquilizerIconResourcePath)
                : null;
        }

        public static Texture2D LoadTrapIcon(string trapId)
        {
            return trapId switch
            {
                "Lego" => Resources.Load<Texture2D>(LegoIconResourcePath),
                "Banana" => Resources.Load<Texture2D>(BananaIconResourcePath),
                "Slime" => Resources.Load<Texture2D>(SlimeIconResourcePath),
                "Punch" => LoadUiIcon("trap-punch-model"),
                "Collapse" => LoadUiIcon("trap-collapse-model"),
                "Flour" => LoadUiIcon("trap-flour-model"),
                "Bounce" => LoadUiIcon("trap-bounce-model"),
                _ => null
            };
        }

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

            foreach (LobbyUiTokens.FontFace face in System.Enum.GetValues(typeof(LobbyUiTokens.FontFace)))
            {
                TMP_FontAsset candidate = LoadFont(face);
                if (candidate == null || candidate.material == null || candidate.material.shader == null ||
                    candidate.atlasTextures == null || candidate.atlasTextures.Length == 0 || candidate.atlasTextures[0] == null ||
                    candidate.atlasPopulationMode != AtlasPopulationMode.Dynamic || candidate.sourceFontFile == null)
                {
                    Debug.LogError("[GetOut.UI] 폰트 리소스가 누락되었거나 불완전합니다: " + GetFontResourcePath(face) +
                        ". Assets/UI와 .meta 파일을 함께 받아주세요. 복구: GetOut > UI > Prepare Lobby Resources.");
                    return false;
                }
            }
            font = LoadFont(LobbyUiTokens.FontFace.NotoRegular);

            panel = Resources.Load<Sprite>(PanelResourcePath);
            if (panel == null)
            {
                // 폰트와 달리 패널 장식 누락은 클릭·텍스트 표시를 막지 않는다.
                Debug.LogWarning("[GetOut.UI] RoundedPanel이 없어 단색 사각형으로 표시합니다. " +
                    "Assets/UI 리소스를 확인하세요. 에디터 복구: GetOut > UI > Prepare Lobby Resources.");
            }

            foreach (string iconPath in new[]
                     {
                         TranquilizerIconResourcePath,
                         LegoIconResourcePath,
                         BananaIconResourcePath,
                         SlimeIconResourcePath
                     })
            {
                if (Resources.Load<Texture2D>(iconPath) != null) continue;

                Debug.LogError("[GetOut.UI] 승인된 로비 HUD 아이콘이 누락되었습니다: " + iconPath +
                    ". Assets/UI/Resources/UI/Icons와 .meta 파일을 함께 받아주세요.");
                return false;
            }

            foreach (string icon in new[] { "action-copy", "action-leave", "action-settings", "role-homeowner-standard",
                         "role-thief-standard", "role-homeowner-compact", "role-thief-compact",
                         "ready-on", "ready-off", "radial-selection-arrow", "button-hover-arrow" })
            {
                if (LoadUiIcon(icon) != null) continue;
                Debug.LogError("[GetOut.UI] Figma 로비 공통 아이콘 누락: " + icon);
                return false;
            }

            return true;
        }
    }
}
