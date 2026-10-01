using UnityEditor;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;

namespace GetOut.UI.Editor
{
    /// <summary>
    /// 결과 화면 한영 문구 표. 문구는 <c>GetOut_AlphaResult_v1_spec.md</c> §4 승인본 그대로다.
    /// <b>기존 번역은 덮어쓰지 않는다.</b>
    /// </summary>
    public static class ResultScreenLocalizationSetup
    {
        public static void Prepare()
        {
            const string root = "Assets/UI/Resources/UI/";
            var shared = AssetDatabase.LoadAssetAtPath<SharedTableData>(root + "ResultShared.asset");
            if (shared == null)
            {
                shared = ScriptableObject.CreateInstance<SharedTableData>();
                shared.TableCollectionName = "Result";
                AssetDatabase.CreateAsset(shared, root + "ResultShared.asset");
            }

            string[,] entries =
            {
                { ResultScreenTextKeys.StatisticsRestrain, "속박 성공", "RESTRAINTS APPLIED" },
                { ResultScreenTextKeys.StatisticsRestrained, "속박당한 횟수", "TIMES RESTRAINED" },
                { ResultScreenTextKeys.StatisticsRescue, "동료 구조", "TEAMMATES RESCUED" },
                { ResultScreenTextKeys.StatisticsAtEnd, "종료 시 속박", "RESTRAINED AT END" },
                { ResultScreenTextKeys.StatisticsYes, "예", "Yes" },
                { ResultScreenTextKeys.StatisticsNo, "아니요", "No" },
                { ResultScreenTextKeys.StatisticsCount, "{0}회", "{0}" },
                { ResultScreenTextKeys.StatisticsCountAtLeast, "{0}회 이상", "{0}+" },
                { ResultScreenTextKeys.MatchEnded,    "전체 경기 종료", "MATCH ENDED" },
                { ResultScreenTextKeys.PersonalTitle, "내 결과",       "YOUR RESULT" },

                // 승인본 §4 표에 없는 항목 — 시안 PNG 4장에서 글자를 직접 읽어 맞췄다(2026-09-17 대조).
                // <b>라벨은 대문자, 값은 첫 글자만이 이 시안의 규칙이다.</b> 여기 여섯은 전부 라벨이다.
                { ResultScreenTextKeys.Context,            "경기 결과", "MATCH RESULTS" },
                { ResultScreenTextKeys.ContextHost,        "방장",     "HOST" },
                { ResultScreenTextKeys.ContextParticipant, "참가자",   "PLAYER" },
                { ResultScreenTextKeys.RoleThief,          "도둑",     "THIEF" },
                // 집주인 캡션만 시안 근거가 없다 — 8장이 전부 도둑 시점이다. §4 표가 결과 줄에서
                // 이미 「집주인」·「Homeowner」를 쓰고 있어 용어를 그대로 따랐다(2026-09-17 확정).
                { ResultScreenTextKeys.RoleHomeowner,      "집주인",   "HOMEOWNER" },
                { ResultScreenTextKeys.RoleYou,            "나",       "YOU" },

                { ResultScreenTextKeys.ReturnTitle,  "같은 파티로 한 판 더",
                                                     "Another round with the same party" },
                { ResultScreenTextKeys.ReturnBody,   "현재 방을 유지한 채 모두 함께 돌아갑니다.",
                                                     "Everyone returns together. The current room is kept." },
                { ResultScreenTextKeys.ReturnAction, "파티 로비로 돌아가기", "Return to party lobby" },

                { ResultScreenTextKeys.WaitingTitle, "방장의 파티 로비 복귀를 기다리고 있습니다.",
                                                     "Waiting for the host to return to the party lobby." },
                { ResultScreenTextKeys.WaitingBody,  "연결을 유지하면 같은 파티로 함께 돌아갑니다.",
                                                     "Stay connected to return together." },

                { ResultScreenTextKeys.LeaveNotice,  "경기를 나가면 파티를 떠나 메인 메뉴로 이동합니다.",
                                                     "Leaving the match takes you out of the party and to the main menu." },
                { ResultScreenTextKeys.LeaveAction,  "경기 나가기", "Leave match" },

                // C7 실패 진단 — 승인본에 없다. 계약 주석의 뜻만 옮겼고 승패를 말하지 않는다.
                { ResultScreenTextKeys.FailureTitle, "경기 결과를 아직 받지 못했습니다.",
                                                     "The match result has not arrived yet." },
                { ResultScreenTextKeys.FailureBody,  "경기는 끝났습니다. 결과가 도착하면 이 화면에 표시됩니다.",
                                                     "The match has ended. The result will appear here once it arrives." },

                { ResultScreenTextKeys.ConfirmTitle,      "경기에서 나갈까요?", "Leave the match?" },
                { ResultScreenTextKeys.ConfirmHostImpact, "방장이 나가면 현재 세션이 종료됩니다.",
                                                          "If you leave as host, the current session will end." },
                { ResultScreenTextKeys.ConfirmBody,       "파티를 떠나 메인 메뉴로 이동합니다.",
                                                          "You will leave the party and go to the main menu." },
                { ResultScreenTextKeys.ConfirmCancel,     "취소", "Cancel" },

                // --- C6 공급값 매핑 --- 승인본 §4 표에 없다. 이유 4종은 2026-09-17 Interaction 승인.
                // 승패: HomeownerWins 를 그대로 옮긴다. 시안 예시 「집주인 패배」·「Homeowner defeated」와
                // 같은 주어·같은 대소문자를 쓴다 — 값은 첫 글자만 대문자다(§4 표).
                { ResultScreenTextKeys.OutcomeHomeownerWin,  "집주인 승리", "Homeowner wins" },
                { ResultScreenTextKeys.OutcomeHomeownerLose, "집주인 패배", "Homeowner defeated" },

                // 반출 여부 — 이유 줄의 앞 문장. 반출된 쪽은 승인본 §4 표 그대로다.
                { ResultScreenTextKeys.ExtractionDone, "돈보따리가 반출되었습니다.",
                                                       "The money bag was taken out." },
                { ResultScreenTextKeys.ExtractionNone, "돈보따리가 반출되지 않았습니다.",
                                                       "The money bag was not taken out." },

                // 이유: MatchEndReason 4종. 문장은 열거형 주석의 GAME_RULES 인용을 옮긴 것이고
                // 그대로 승인받았다. 반출은 여기 오지 않는다 — 종료 이유와 다른 축이다.
                { ResultScreenTextKeys.ReasonEscapeRoutesExhausted, "자동차와 하수구가 모두 사용되었습니다.",
                                                                    "The car and the sewer have both been used." },
                { ResultScreenTextKeys.ReasonAllThievesRestrained,  "남은 도둑이 모두 포박되었습니다.",
                                                                    "Every remaining thief was restrained." },
                { ResultScreenTextKeys.ReasonAllOutcomesSettled,    "모든 도둑의 결과가 확정되었습니다.",
                                                                    "Every thief's outcome was settled." },
                { ResultScreenTextKeys.ReasonPoliceArrived,         "제한 시간이 끝나 경찰이 도착했습니다.",
                                                                    "Time ran out and the police arrived." },

                // 개인 결과: PersonalOutcome 4종. 「탈출함」은 시안 예시와 같은 글자다.
                { ResultScreenTextKeys.PersonalVictory,      "승리",   "Victory" },
                { ResultScreenTextKeys.PersonalEscaped,      "탈출함", "Escaped" },
                { ResultScreenTextKeys.PersonalArrested,     "체포됨", "Arrested" },
                { ResultScreenTextKeys.PersonalDisconnected, "이탈",   "Disconnected" },

                // 집주인 개인 결과 — 도둑 결과 목록에 집주인이 없어 같은 공급값을 다시 쓴다.
                { ResultScreenTextKeys.PersonalHomeownerWin,  "승리", "Victory" },
                { ResultScreenTextKeys.PersonalHomeownerLose, "패배", "Defeat" },
            };

            foreach (bool ko in new[] { true, false })
            {
                string path = root + (ko ? "ResultKo.asset" : "ResultEn.asset");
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
