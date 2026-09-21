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

                // 돈보따리 상태 다섯. 승인 시안의 「돈보따리 보유」·「돈보따리 없음」을 따르고,
                // 시안에 글자가 없는 셋(바닥·남이 듦·반출)은 같은 어투로 맞췄다.
                { "bag-in-safe", "돈보따리 없음", "No money bag" },
                { "bag-on-ground", "돈보따리 떨어짐", "Money bag dropped" },
                { "bag-carried-me", "돈보따리 보유", "Carrying money bag" },
                { "bag-carried-other", "동료가 운반 중", "A teammate is carrying it" },
                { "bag-extracted", "돈보따리 반출됨", "Money bag taken out" },
                { "empty", "장비 없음", "No equipment" },
                { "usage-unknown", "사용 상태 확인 중", "Awaiting use status" },
                { "ammo-format", "{0} / {1} · {2}", "{0} / {1} · {2}" },
                { "carry-restriction", "공격·장비 불가", "Attack/equipment blocked" },
                // 운반 둔화 — GAME_RULES 상수를 옮겨 적은 값이다(2026-09-18 기준 25%).
                { "carry-speed", "-25%", "-25%" },
                // 탈출 마감 1분 미만 재촉(도둑 전용 안내) — 디자인 결정 2026-09-18.
                { "escape-closing-title", "지금 탈출하세요", "Escape now" },
                { "escape-closing-detail", "탈출 마감 1분 전", "Less than a minute until escape closes" },
                // 금고 발견 안내 — 다른 도둑이 금고를 처음 조작하면 팀에게 뜬다(발견자 본인 제외, 금고당 1회).
                // named 는 발견자 이름을 안다(({0}). 「이름 님이」는 조사 없이 붙어 이름 끝 글자에 상관없이 읽힌다.
                // 이름을 못 찾으면(단독 검증 등) named 대신 익명 문안으로 되돌아간다.
                { "safe-discovered-title", "금고 발견!", "Safe found!" },
                { "safe-discovered-detail", "동료가 금고를 발견했습니다", "A teammate found a safe" },
                { "safe-discovered-detail-named", "{0} 님이 금고를 발견했습니다", "{0} found a safe" }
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
