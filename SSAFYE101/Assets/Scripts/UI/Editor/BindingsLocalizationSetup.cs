using UnityEditor;
using UnityEngine.Localization.Tables;

namespace GetOut.UI.Editor
{
    public static class BindingsLocalizationSetup
    {
        public static void Prepare()
        {
            foreach (bool ko in new[] { true, false })
            {
                var table = AssetDatabase.LoadAssetAtPath<StringTable>("Assets/UI/Resources/UI/Settings" + (ko ? "Ko" : "En") + ".asset");
                void Add(string key, string korean, string english)
                {
                    var entry = table.GetEntry(key) ?? table.AddEntry(key, "");
                    entry.Value = ko ? korean : english;
                }
                Add("reset-controls", "마우스 감도와 키 설정을 기본값으로 복원합니다.", "Restore mouse sensitivity and key bindings to defaults.");
                Add("binding-description", "선택한 뒤 키보드 키 또는 마우스 버튼을 누르세요. Esc로 취소합니다.", "Select, then press a keyboard key or mouse button. Esc cancels.");
                Add("binding-listening", "키 입력 대기 · Esc 취소", "Press a key · Esc to cancel");
                Add("binding-invalid", "F1은 커서 전환에 사용됩니다. 다른 키나 마우스 버튼을 선택해 주세요.", "F1 is reserved for cursor control. Choose another key or mouse button.");
                Add("bindings-recovered", "저장된 키 설정이 유효하지 않아 기본 키를 사용합니다.", "Saved key bindings are invalid. Using default keys.");
                Add("binding-conflict-title", "이미 사용 중인 키입니다", "This key is already in use");
                Add("binding-conflict-description", "두 동작의 키를 서로 바꿀까요?", "Swap the keys for these two actions?");
                Add("binding-swap", "키 교환", "Swap keys");
                Add("binding-before", "현재", "Current"); Add("binding-after", "변경 후", "After");
                Add("binding-Move-up", "앞으로 이동", "Move forward");
                Add("binding-Move-down", "뒤로 이동", "Move backward");
                Add("binding-Move-left", "왼쪽으로 이동", "Move left");
                Add("binding-Move-right", "오른쪽으로 이동", "Move right");
                Add("binding-Move-up-alt", "앞으로 이동 · 보조", "Move forward · alternate");
                Add("binding-Move-down-alt", "뒤로 이동 · 보조", "Move backward · alternate");
                Add("binding-Move-left-alt", "왼쪽으로 이동 · 보조", "Move left · alternate");
                Add("binding-Move-right-alt", "오른쪽으로 이동 · 보조", "Move right · alternate");
                Add("binding-Interact", "상호작용", "Interact"); Add("binding-Jump", "점프", "Jump");
                Add("binding-Sprint", "달리기", "Sprint"); Add("binding-Fire", "주 동작", "Primary action");
                Add("binding-AltFire", "보조 동작", "Secondary action"); Add("binding-Drop", "아이템 버리기", "Drop item");
                Add("binding-Slot1", "아이템 슬롯 1", "Item slot 1"); Add("binding-Slot2", "아이템 슬롯 2", "Item slot 2");
                Add("binding-Slot3", "아이템 슬롯 3", "Item slot 3"); Add("binding-Slot4", "아이템 슬롯 4", "Item slot 4");
                Add("binding-TrapWheel", "함정 선택", "Select trap");
                EditorUtility.SetDirty(table); EditorUtility.SetDirty(table.SharedData);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
