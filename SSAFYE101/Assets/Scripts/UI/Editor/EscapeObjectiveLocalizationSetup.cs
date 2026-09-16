using UnityEditor;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;

namespace GetOut.UI.Editor
{
    /// <summary>기존 승인 문구를 한영 테이블로 저장한다. 기존 번역은 덮어쓰지 않는다.</summary>
    public static class EscapeObjectiveLocalizationSetup
    {
        public static void Prepare()
        {
            const string root = "Assets/UI/Resources/UI/";
            var shared = AssetDatabase.LoadAssetAtPath<SharedTableData>(root + "EscapeObjectiveShared.asset");
            if (shared == null)
            {
                shared = ScriptableObject.CreateInstance<SharedTableData>();
                shared.TableCollectionName = "EscapeObjective";
                AssetDatabase.CreateAsset(shared, root + "EscapeObjectiveShared.asset");
            }
            string[,] entries = {
                { "objective-label", "현재 목표", "CURRENT OBJECTIVE" },
                { "role-objective", "역할 목표를 수행하세요", "Work toward your role objective." },
                { "homeowner-escape", "돈보따리 반출을 막으세요", "Stop the Money Bag from escaping." },
                { "awaiting-objective", "목표 정보를 확인하고 있습니다", "Awaiting objective information" },
                { "notice-category", "안내", "NOTICE" },
                { "notice-title", "탈출 경로 활성화", "ESCAPE ROUTES ACTIVE" },
                { "notice-detail", "위치는 직접 찾아야 합니다.", "Find the routes yourself." }
            };
            foreach (bool ko in new[] { true, false })
            {
                string path = root + (ko ? "EscapeObjectiveKo.asset" : "EscapeObjectiveEn.asset");
                var table = AssetDatabase.LoadAssetAtPath<StringTable>(path);
                if (table == null)
                {
                    table = ScriptableObject.CreateInstance<StringTable>();
                    table.SharedData = shared;
                    table.LocaleIdentifier = new LocaleIdentifier(ko ? "ko" : "en");
                    AssetDatabase.CreateAsset(table, path);
                }
                for (int i = 0; i < entries.GetLength(0); i++)
                    if (table.GetEntry(entries[i, 0]) == null) table.AddEntry(entries[i, 0], entries[i, ko ? 1 : 2]);
                EditorUtility.SetDirty(table);
            }
            EditorUtility.SetDirty(shared);
            AssetDatabase.SaveAssets();
        }
    }
}
