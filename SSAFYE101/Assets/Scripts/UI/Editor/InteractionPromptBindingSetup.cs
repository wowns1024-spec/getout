using System;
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
                Add(table, "money-bag", ko ? "· 돈보따리" : "· Money bag");
                Add(table, "safe", ko ? "· 금고" : "· Safe");
                Add(table, "car", ko ? "· 자동차" : "· Car");
                Add(table, "sewer", ko ? "· 하수구" : "· Sewer");
                Add(table, "player", ko ? "· 플레이어" : "· Player");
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
        private static void Add(StringTable table, string key, string value)
        {
            if (table.GetEntry(key) == null) table.AddEntry(key, value);
        }
    }
}
