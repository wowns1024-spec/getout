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
                { "notice-detail", "위치는 직접 찾아야 합니다.", "Find the routes yourself." },
                // 역할×국면 목표(2026-09-18 팀 테스트 후속) — 준비·본게임에도 역할별 한 줄.
                { "homeowner-preparation", "함정을 설치하세요", "Set your traps." },
                { "homeowner-intrusion", "금고를 지키세요", "Guard the safe." },
                { "thief-preparation", "침입을 준비하세요", "Prepare to break in." },
                { "thief-intrusion", "침입해서 금고를 터세요", "Break in and crack the safe." },
                // 본게임 시작 공지 — 역할별 제목·설명.
                { "intrusion-title-homeowner", "도둑들이 침입합니다", "THE THIEVES ARE COMING" },
                { "intrusion-detail-homeowner", "금고를 지키세요.", "Guard the safe." },
                { "intrusion-title-thief", "본게임 시작", "THE HEIST BEGINS" },
                { "intrusion-detail-thief", "침입해서 금고를 터세요.", "Break in and crack the safe." }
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
