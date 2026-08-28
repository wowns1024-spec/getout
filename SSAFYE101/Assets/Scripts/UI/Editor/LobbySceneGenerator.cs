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

        [MenuItem("GetOut/UI/Rebuild Lobby Scene")]
        public static void RebuildLobbyScene()
        {
            if (!Directory.Exists(SceneDirectory))
            {
                Directory.CreateDirectory(SceneDirectory);
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject root = new GameObject("LobbyUiRoot");
            root.AddComponent<LobbyUiController>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[GetOut.UI] Lobby scene generated: {ScenePath}");
        }
    }
}
