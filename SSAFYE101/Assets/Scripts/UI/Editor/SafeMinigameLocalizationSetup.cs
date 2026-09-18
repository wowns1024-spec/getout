using UnityEditor;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;

namespace GetOut.UI.Editor
{
    /// <summary>
    /// 금고 미니게임 한영 문구 표를 만든다. <b>기존 번역은 덮어쓰지 않는다.</b>
    /// 키는 <see cref="SafeMinigameTextKeys"/> 상수를 그대로 쓴다 — 양쪽에 따로 적으면
    /// 한쪽만 고쳐져도 화면에 빈 문자열이 조용히 나간다.
    /// </summary>
    public static class SafeMinigameLocalizationSetup
    {
        public static void Prepare()
        {
            const string root = "Assets/UI/Resources/UI/";
            var shared = AssetDatabase.LoadAssetAtPath<SharedTableData>(root + "SafeMinigameShared.asset");
            if (shared == null)
            {
                shared = ScriptableObject.CreateInstance<SharedTableData>();
                shared.TableCollectionName = "SafeMinigame";
                AssetDatabase.CreateAsset(shared, root + "SafeMinigameShared.asset");
            }

            string[,] entries =
            {
                // 공통 프레임
                { SafeMinigameTextKeys.StageStep,   "{0}/3",                        "{0}/3" },
                { SafeMinigameTextKeys.StageDial,   "다이얼",                        "Dial" },
                { SafeMinigameTextKeys.StageLock,   "자물쇠",                        "Lock" },
                { SafeMinigameTextKeys.StageOpen,   "개방",                          "Open" },
                { SafeMinigameTextKeys.BeepLabel,   "삑 {0}회",                      "Beeps {0}" },
                { SafeMinigameTextKeys.ReleaseHint, "Esc 또는 우클릭으로 나가기",      "Esc or right-click to leave" },
                { SafeMinigameTextKeys.TeamHint,    "나가도 추리 기록은 팀에 남습니다", "Your team keeps the guess log." },

                // 1단계
                { SafeMinigameTextKeys.DialMiss,      "미스 {0} · 다음 삑까지 {1}회",  "Misses {0} · {1} to next beep" },
                { SafeMinigameTextKeys.DialTotal,     "총 {0}회",                     "{0} guesses" },
                { SafeMinigameTextKeys.DialTruncated, "총 {0}회 중 최근 {1}회",        "Last {1} of {0} guesses" },
                { SafeMinigameTextKeys.DialEmpty,     "아직 추측이 없습니다",           "No guesses yet" },
                { SafeMinigameTextKeys.DialRecord,    "{0}  {1}S {2}B",               "{0}  {1}S {2}B" },

                // 2·3단계
                { SafeMinigameTextKeys.LockHint,     "존 안에서 Space", "Press Space inside the zone" },
                { SafeMinigameTextKeys.LockStreak,   "연속 {0}/{1}",    "Streak {0}/{1}" },
                { SafeMinigameTextKeys.OpenHint,     "Space 연타",      "Mash Space" },
                { SafeMinigameTextKeys.OpenProgress, "{0}%",           "{0}%" },

                // 거부 사유 — 문서 §6 문구 제안 그대로
                { SafeMinigameTextKeys.DenyWrongRole,       "집주인은 금고를 열 수 없습니다",       "The homeowner cannot open the safe." },
                { SafeMinigameTextKeys.DenyAlreadyOpened,   "이미 열린 금고입니다",                "This safe is already open." },
                { SafeMinigameTextKeys.DenyAlreadyReserved, "다른 도둑이 조작 중입니다",            "Another thief is working on it." },
                { SafeMinigameTextKeys.DenyTooFar,          "너무 멉니다",                        "Too far away." },
                { SafeMinigameTextKeys.DenyNoLineOfSight,   "금고가 보이지 않습니다",              "You cannot see the safe." },
                { SafeMinigameTextKeys.DenyIncapacitated,   "지금은 조작할 수 없습니다",            "You cannot do that right now." },
                { SafeMinigameTextKeys.DenyRestrained,      "포박된 상태에서는 조작할 수 없습니다",  "You cannot do that while restrained." },
            };

            foreach (bool ko in new[] { true, false })
            {
                string path = root + (ko ? "SafeMinigameKo.asset" : "SafeMinigameEn.asset");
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
