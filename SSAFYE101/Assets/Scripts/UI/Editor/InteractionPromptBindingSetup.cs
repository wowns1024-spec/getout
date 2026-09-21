using System;
using GetOut.Interaction;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;

namespace GetOut.UI.Editor
{
    public static class InteractionPromptBindingSetup
    {
        public const string Root = "Assets/UI/Resources/UI/";

        // 배치 검사(InteractionPromptBindingCheck.RunBatch) 없이도 번역 테이블만 갱신할 수 있게 둔다.
        // 문구를 추가한 뒤 이걸 한 번 돌려야 .asset 에 항목이 생긴다 — 기존 번역은 덮어쓰지 않는다.
        [MenuItem("GetOut/UI/Prepare Interaction Prompt Copy")]
        public static void PrepareMenu() => Prepare();

        public static void Prepare()
        {
            var shared = AssetDatabase.LoadAssetAtPath<SharedTableData>(Root + "InteractionShared.asset");
            if (shared == null)
            {
                shared = ScriptableObject.CreateInstance<SharedTableData>();
                shared.TableCollectionName = "InteractionPrompt";
                AssetDatabase.CreateAsset(shared, Root + "InteractionShared.asset");
            }
            foreach (bool ko in new[] { true, false })
            {
                string path = Root + (ko ? "InteractionKo.asset" : "InteractionEn.asset");
                var table = AssetDatabase.LoadAssetAtPath<StringTable>(path);
                if (table == null)
                {
                    table = ScriptableObject.CreateInstance<StringTable>();
                    table.SharedData = shared;
                    table.LocaleIdentifier = new LocaleIdentifier(ko ? "ko" : "en");
                    AssetDatabase.CreateAsset(table, path);
                }
                // 세부 행동은 공급 계약이 없어 중립적인 안내를 사용한다. 기존 번역은 덮어쓰지 않는다.
                Add(table, "interact", ko ? "상호작용" : "Interact");
                Add(table, "door", ko ? "· 문" : "· Door");
                Add(table, "equipment", ko ? "· 장비" : "· Equipment");
                AddEquipmentCopy(table, ko);
                Add(table, "money-bag", ko ? "· 돈보따리" : "· Money bag");
                Add(table, "safe", ko ? "· 금고" : "· Safe");
                Add(table, "car", ko ? "· 자동차" : "· Car");
                Add(table, "sewer", ko ? "· 하수구" : "· Sewer");
                Add(table, "player", ko ? "· 플레이어" : "· Player");
                Add(table, "hold-complete", ko ? "상호작용 완료" : "Interaction completed");
                Add(table, "hold-canceled", ko ? "상호작용 취소" : "Interaction canceled");
                Add(table, "hold-denied", ko ? "상호작용 거절" : "Interaction denied");
                Add(table, "hold-too-far", ko ? "거리가 멉니다" : "Too far away");
                Add(table, "hold-no-sight", ko ? "시야가 가려졌습니다" : "Line of sight blocked");
                Add(table, "hold-busy", ko ? "이미 진행 중입니다" : "Already in progress");
                Add(table, "hold-equipment", ko ? "필요한 장비가 없습니다" : "Required equipment missing");
                Add(table, "hold-not-open", ko ? "탈출이 개방되지 않았습니다" : "Escape is not open");
                Add(table, "hold-closed", ko ? "탈출이 마감되었습니다" : "Escape is closed");
                Add(table, "hold-unavailable", ko ? "현재 조건에서 진행할 수 없습니다" : "Cannot proceed in the current state");
                Add(table, "rescue-hold", ko ? "길게 누르기 · 동료 구조" : "Hold · Rescue teammate");
                Add(table, "rescue-complete", ko ? "구조 완료" : "Rescue complete");
                Add(table, "rescue-canceled", ko ? "구조 취소" : "Rescue canceled");
                Add(table, "rescue-denied", ko ? "구조 거절" : "Rescue denied");
                // 조준 단계 안내 — 가위 없는 도둑이 묶인 동료를 볼 때(2026-09-18 팀 테스트 후속).
                Add(table, "rescue-need-scissors", ko ? "가위 필요" : "Scissors required");
                Add(table, "rescue-target", ko ? "· 속박 해제" : "· Free teammate");
                // 빠루를 들고 금고를 볼 때 — 같은 E 가 단계 생략으로 갈린다(2026-09-20).
                Add(table, "safe-use-crowbar", ko ? "빠루 사용하기" : "Use crowbar");
                Add(table, "safe-crowbar-hint",
                    ko ? "단계 하나를 건너뛴다. 빠루는 사라진다." : "Skips one stage. The crowbar is used up.");
                EditorUtility.SetDirty(table);
            }
            EditorUtility.SetDirty(shared);
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Prefab/InputSystem_Actions.inputactions");
            var action = actions?.FindAction("Player/Interact", true);
            if (action == null) throw new InvalidOperationException("Player Interact Action이 없습니다.");
            var reference = AssetDatabase.LoadAssetAtPath<InputActionReference>(Root + "InteractionInput.asset");
            if (reference == null)
            {
                reference = InputActionReference.Create(action);
                AssetDatabase.CreateAsset(reference, Root + "InteractionInput.asset");
            }
            if (reference.action != action) throw new InvalidOperationException("기존 상호작용 입력 참조가 다릅니다. 자동 교체하지 않습니다.");
            AssetDatabase.SaveAssets();
            Debug.Log("[UI-359] 상호작용 번역 테이블·실제 입력 참조 준비 완료");
        }
        // 바닥 장비 이름과 둘째 줄 용도 안내.
        //
        // 이름은 종류마다 반드시 있어야 한다 — 없으면 프롬프트가 「· 장비」로 되돌아가 무엇을 줍는지 못 읽는다.
        // 용도 안내는 문안이 확정된 종류만 있고(2026-09-20 사용자 확정: 가위·빠루·프라이팬·야구방망이·케이블타이),
        // 나머지는 이름만 뜬다. 규칙이 아니라 처음 하는 사람을 위한 짐작조라 조건을 약속하지 않는다.
        //
        // 키는 표시 층과 같은 표(InteractionPromptCopyKeys)에서 받는다 — 여기서 손으로 적지 않는다.
        private static void AddEquipmentCopy(StringTable table, bool ko)
        {
            foreach ((EquipmentKind kind, string koName, string enName, string koHint, string enHint) in EquipmentCopy)
            {
                Add(table, InteractionPromptCopyKeys.Equipment(kind), ko ? koName : enName);
                string hintKey = InteractionPromptCopyKeys.EquipmentHint(kind);
                if (hintKey != null) Add(table, hintKey, ko ? koHint : enHint);
            }
        }

        private static readonly (EquipmentKind Kind, string Ko, string En, string KoHint, string EnHint)[] EquipmentCopy =
        {
            (EquipmentKind.TranquilizerGun, "· 마취총", "· Tranquilizer gun", null, null),
            (EquipmentKind.TaserGun, "· 테이저건", "· Taser", null, null),
            (EquipmentKind.Scissors, "· 가위", "· Scissors",
                "묶여있는 동료에게 도움을 줄 수 있을 것 같다.", "Might help a teammate who is tied up."),
            (EquipmentKind.Crowbar, "· 빠루", "· Crowbar",
                "금고를 터는데 도움이 될 것 같다.", "Might help with cracking the safe."),
            (EquipmentKind.Lockpick, "· 락픽", "· Lockpick", null, null),
            (EquipmentKind.FryingPan, "· 프라이팬", "· Frying pan",
                "세계 최고의 요리도구.", "The world's finest cooking tool."),
            (EquipmentKind.BaseballBat, "· 야구방망이", "· Baseball bat",
                "호신용 야구배트.", "A baseball bat, for self-defense."),
            (EquipmentKind.CableTie, "· 케이블타이", "· Cable tie",
                "기절한 도둑에게 사용할 수 있을 것 같다.", "Might work on a knocked-out thief.")
        };

        private static void Add(StringTable table, string key, string value)
        {
            if (table.GetEntry(key) == null) table.AddEntry(key, value);
        }
    }
}
