using System;
using System.IO;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace GetOut.UI.Editor
{
    /// <summary>처음에 누락된 에셋만 보완하며 기존 번역을 덮어쓰지 않는다.</summary>
    public static class HudLocalizationSetup
    {
        public const string Root = "Assets/UI/Localization";

        [MenuItem("GetOut/UI/Prepare HUD Localization")]
        public static void Prepare()
        {
            Directory.CreateDirectory(Root);
            AssetDatabase.Refresh();
            var settings = LocalizationEditorSettings.ActiveLocalizationSettings;
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<LocalizationSettings>();
                AssetDatabase.CreateAsset(settings, Root + "/LocalizationSettings.asset");
                LocalizationEditorSettings.ActiveLocalizationSettings = settings;
                settings.GetStartupLocaleSelectors().Clear();
                settings.GetStartupLocaleSelectors().Add(new SpecificLocaleSelector { LocaleId = "ko" });
                EditorUtility.SetDirty(settings);
            }
            Locale korean = EnsureLocale("ko");
            EnsureLocale("en");
            LocalizationSettings.ProjectLocale = korean;
            EditorUtility.SetDirty(settings);
            var collection = LocalizationEditorSettings.GetStringTableCollection(HudTextKeys.Table);
            if (collection == null) collection = LocalizationEditorSettings.CreateStringTableCollection(HudTextKeys.Table, Root);
            foreach (var table in collection.StringTables)
            {
                bool ko = table.LocaleIdentifier.Code == "ko";
                if (!ko && table.LocaleIdentifier.Code != "en") continue;
                if (table.GetEntry(HudTextKeys.Preparation) == null)
                    table.AddEntry(HudTextKeys.Preparation, ko ? "준비" : "PREPARATION");
                if (table.GetEntry(HudTextKeys.Match) == null)
                    table.AddEntry(HudTextKeys.Match, ko ? "본게임" : "MATCH");
                LocalizationEditorSettings.SetPreloadTableFlag(table, true);
                EditorUtility.SetDirty(table);
            }
            EditorUtility.SetDirty(collection.SharedData);
            EditorUtility.SetDirty(collection);
            var addressables = AddressableAssetSettingsDefaultObject.Settings;
            if (addressables == null)
                throw new InvalidOperationException("Localization 빌드용 Addressables 설정이 없습니다.");
            // 개발자별 Editor Preferences에 따라 번역이 빌드에서 빠지지 않게 프로젝트에 고정한다.
            addressables.BuildAddressablesWithPlayerBuild = AddressableAssetSettings.PlayerBuildOption.BuildWithPlayer;
            EditorUtility.SetDirty(addressables);
            AssetDatabase.SaveAssets();
            Debug.Log("[UI-325] Localization 설정·ko/en·HUD 테이블 준비 완료");
        }

        private static Locale EnsureLocale(string code)
        {
            foreach (var locale in LocalizationEditorSettings.GetLocales())
                if (locale.Identifier.Code == code) return locale;
            var result = Locale.CreateLocale(code);
            AssetDatabase.CreateAsset(result, Root + "/" + code + ".asset");
            LocalizationEditorSettings.AddLocale(result);
            return result;
        }
    }
}
