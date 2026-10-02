using UnityEditor;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;

namespace GetOut.UI.Editor
{
    /// <summary>
    /// 개인 상태 표시 한영 문구 표(B4a). <b>기존 번역은 덮어쓰지 않는다.</b>
    ///
    /// <para>
    /// 상태 이름 넷은 <c>PersonalStatusHudCheck</c> 가 승인 시안과 맞춰 쓰던 문구를 그대로 옮긴 것이다 —
    /// 그 하네스의 캡처 96장이 이 문구로 검수를 통과했다.
    /// </para>
    /// </summary>
    public static class PersonalStatusLocalizationSetup
    {
        [MenuItem("GetOut/UI/S481/Prepare Personal Status Copy")]
        public static void Prepare()
        {
            const string root = "Assets/UI/Resources/UI/";
            var shared = AssetDatabase.LoadAssetAtPath<SharedTableData>(root + "PersonalStatusShared.asset");
            if (shared == null)
            {
                shared = ScriptableObject.CreateInstance<SharedTableData>();
                shared.TableCollectionName = "PersonalStatus";
                AssetDatabase.CreateAsset(shared, root + "PersonalStatusShared.asset");
            }

            string[,] entries =
            {
                // 상태 이름 — 승인 시안 문구.
                { PersonalStatusTextKeys.Sleep,     "수면",      "Asleep" },
                { PersonalStatusTextKeys.Taser,     "행동 불가", "Actions disabled" },
                { PersonalStatusTextKeys.Knockdown, "기절",      "Knocked down" },
                { PersonalStatusTextKeys.Bound,     "포박",      "Bound" },

                // 원인. 마취총만 시안 근거가 있다 — 「수면 진입」 시안의 둘째 줄이 그것이고,
                // 원인 줄을 그리는 승인 시안은 그 하나뿐이다. 나머지는 같은 어투로 맞췄다.
                { PersonalStatusTextKeys.CauseTranquilizer, "마취총 피격",   "Tranquilizer hit" },
                { PersonalStatusTextKeys.CauseTaser,        "테이저건 피격", "Taser hit" },
                { PersonalStatusTextKeys.CauseCableTie,     "케이블타이 포박", "Restrained with a cable tie" },

                // 함정별 원인(사용자 요청 2026-09-21). 어투는 <b>「무엇이 어떻게 했다」</b>로 맞췄다 —
                // 「피격」은 맞힌 사람이 있는 무기 쪽 어투라 밟거나 걸린 함정에 붙지 않는다.
                //
                // 「함정 작동」은 이제 <b>칸을 내지 않은 함정</b>의 문구다. 새 함정이 뭉뚱그려
                // 뜨는 자리이고, 그 상태로 검수를 통과하면 표를 안 고친 것이다.
                { PersonalStatusTextKeys.CauseTrap,       "함정 작동",       "Trap triggered" },
                { PersonalStatusTextKeys.CauseTrapLego,   "블록 밟음",       "Stepped on bricks" },
                { PersonalStatusTextKeys.CauseTrapPunch,  "주먹 기계 작동",  "Punched by a wall trap" },
                { PersonalStatusTextKeys.CauseTrapFlour,  "밀가루 포대 명중", "Hit by a flour sack" },
                // 밟은 것이 아니라 <b>천장에 부딪힌</b> 것이 기절의 원인이다 — 패드는 쏘아 올리기만 한다.
                { PersonalStatusTextKeys.CauseTrapBounce, "천장에 부딪힘",   "Slammed into the ceiling" },

                // 남은 시간. 하네스가 「3.4초」·「3.4s」로 쓰고 있어 같은 모양을 쓴다.
                { PersonalStatusTextKeys.Seconds, "{0}초", "{0}s" },
            };

            foreach (bool ko in new[] { true, false })
            {
                string path = root + (ko ? "PersonalStatusKo.asset" : "PersonalStatusEn.asset");
                var table = AssetDatabase.LoadAssetAtPath<StringTable>(path);
                if (table == null)
                {
                    table = ScriptableObject.CreateInstance<StringTable>();
                    table.SharedData = shared;
                    table.LocaleIdentifier = new LocaleIdentifier(ko ? "ko" : "en");
                    AssetDatabase.CreateAsset(table, path);
                }

                for (int i = 0; i < entries.GetLength(0); i++)
                {
                    if (table.GetEntry(entries[i, 0]) == null) { table.AddEntry(entries[i, 0], entries[i, ko ? 1 : 2]); }
                }

                EditorUtility.SetDirty(table);
            }

            EditorUtility.SetDirty(shared);
            AssetDatabase.SaveAssets();
            Debug.Log("[UI-481] 개인 상태 문구 표 준비 완료");
        }
    }
}
