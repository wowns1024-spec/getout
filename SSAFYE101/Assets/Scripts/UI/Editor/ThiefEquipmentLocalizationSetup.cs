using UnityEditor;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;

namespace GetOut.UI.Editor
{
    public static class ThiefEquipmentLocalizationSetup
    {
        public static void Prepare()
        {
            const string root = "Assets/UI/Resources/UI/";
            var shared = AssetDatabase.LoadAssetAtPath<SharedTableData>(root + "ThiefEquipmentShared.asset");
            if (shared == null)
            {
                shared = ScriptableObject.CreateInstance<SharedTableData>();
                shared.TableCollectionName = "ThiefEquipment";
                AssetDatabase.CreateAsset(shared, root + "ThiefEquipmentShared.asset");
            }
            string[,] entries = {
                { "role", "도둑", "Thief" },
                { "bag-unknown", "소유 확인 중", "Awaiting ownership" },
                { "empty", "장비 없음", "No equipment" },
                { "usage-unknown", "사용 상태 확인 중", "Awaiting use status" },
                { "ammo-format", "{0} / {1} · {2}", "{0} / {1} · {2}" }
            };
            foreach (bool ko in new[] { true, false })
            {
                string path = root + (ko ? "ThiefEquipmentKo.asset" : "ThiefEquipmentEn.asset");
                var table = AssetDatabase.LoadAssetAtPath<StringTable>(path);
                if (table == null)
                {
                    table = ScriptableObject.CreateInstance<StringTable>();
                    table.SharedData = shared; table.LocaleIdentifier = new LocaleIdentifier(ko ? "ko" : "en");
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
