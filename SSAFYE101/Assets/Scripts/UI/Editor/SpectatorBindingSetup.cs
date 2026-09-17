using UnityEditor;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;

namespace GetOut.UI.Editor
{
    public static class SpectatorBindingSetup
    {
        public static void Prepare()
        {
            const string root = "Assets/UI/Resources/UI/";
            var shared = AssetDatabase.LoadAssetAtPath<SharedTableData>(root + "SpectatorShared.asset");
            if (shared == null)
            {
                shared = ScriptableObject.CreateInstance<SharedTableData>(); shared.TableCollectionName = "Spectator";
                AssetDatabase.CreateAsset(shared, root + "SpectatorShared.asset");
            }
            foreach (bool ko in new[] { true, false })
            {
                string path = root + (ko ? "SpectatorKo.asset" : "SpectatorEn.asset");
                var table = AssetDatabase.LoadAssetAtPath<StringTable>(path);
                if (table == null)
                {
                    table = ScriptableObject.CreateInstance<StringTable>(); table.SharedData = shared;
                    table.LocaleIdentifier = new LocaleIdentifier(ko ? "ko" : "en"); AssetDatabase.CreateAsset(table, path);
                }
                void Add(string key, string value) { if (table.GetEntry(key) == null) table.AddEntry(key, value); }
                Add("watching", ko ? "관전 중" : "WATCHING"); Add("unready", ko ? "관전 준비 중" : "NOT READY");
                Add("none", ko ? "관전 대상 없음" : "NO TARGETS"); Add("previous", ko ? "이전" : "PREV"); Add("next", ko ? "다음" : "NEXT");
                EditorUtility.SetDirty(table);
            }
            EditorUtility.SetDirty(shared); AssetDatabase.SaveAssets();
        }
    }
}
