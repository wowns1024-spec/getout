using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GetOut.UI.Editor
{
    public static class LobbySceneGenerator
    {
        private const string SceneDirectory = "Assets/Scenes/UI";
        private const string ScenePath = SceneDirectory + "/Lobby.unity";
        private const string PrefabDirectory = "Assets/Prefabs/UI";
        private const string PrefabPath = PrefabDirectory + "/LobbyUiRoot.prefab";

        [MenuItem("GetOut/UI/Rebuild Lobby Scene")]
        public static void RebuildLobbyScene()
        {
            if (!Directory.Exists(SceneDirectory))
            {
                Directory.CreateDirectory(SceneDirectory);
            }

            if (!Directory.Exists(PrefabDirectory))
            {
                Directory.CreateDirectory(PrefabDirectory);
            }

            GameObject prefabSource = new GameObject("LobbyUiRoot");
            LobbyUiController controller = prefabSource.AddComponent<LobbyUiController>();
            LobbyUiIntegrationSlot integrationSlot = prefabSource.AddComponent<LobbyUiIntegrationSlot>();
            integrationSlot.Configure(controller);
            PrefabUtility.SaveAsPrefabAsset(prefabSource, PrefabPath);
            Object.DestroyImmediate(prefabSource);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            PrefabUtility.InstantiatePrefab(prefab, scene);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[GetOut.UI] Lobby scene and prefab generated: {ScenePath}, {PrefabPath}");
        }
    }
}
