using System;
using UnityEditor;
using UnityEngine;

namespace GetOut.UI.Editor
{
    public static class MatchHudIntegrationSetup
    {
        public const string BindingPath = "Assets/UI/Resources/UI/MatchHudSceneBinding.asset";
        public const string GameScenePath = "Assets/Scenes/LevelDesign/Game Main.unity";

        public static void Prepare()
        {
            MatchHudPreviewSetup.Validate();
            var binding = AssetDatabase.LoadAssetAtPath<MatchHudSceneBinding>(BindingPath);
            if (binding != null)
            {
                if (binding.GameScenePath != GameScenePath || binding.Prefab == null ||
                    AssetDatabase.GetAssetPath(binding.Prefab) != MatchHudPreviewSetup.PrefabPath)
                    throw new InvalidOperationException("기존 HUD 연결 에셋이 다릅니다. 덮어쓰지 않습니다.");
                return;
            }
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(GameScenePath) == null)
                throw new InvalidOperationException("본게임 Scene이 없습니다.");
            binding = ScriptableObject.CreateInstance<MatchHudSceneBinding>();
            var serialized = new SerializedObject(binding);
            serialized.FindProperty("gameScenePath").stringValue = GameScenePath;
            serialized.FindProperty("prefab").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>(MatchHudPreviewSetup.PrefabPath).GetComponent<MatchPhaseHud>();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(binding, BindingPath);
            AssetDatabase.SaveAssets();
            Debug.Log("[UI-325-INTEGRATION] PASS 실제 게임 Scene의 HUD Prefab 연결. Scene 원본 변경 없음.");
        }
    }
}
