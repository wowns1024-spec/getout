using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GetOut.Network;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GetOut.UI.Editor
{
    /// <summary>서비스 원본을 변경하지 않고 앱 진입 씬만 조립한다.</summary>
    public static class BootstrapSceneSetup
    {
        public const string BootstrapPath = "Assets/Scenes/Bootstrap.unity";
        public const string LobbyPath = "Assets/Scenes/UI/Lobby.unity";
        public const string GamePath = "Assets/Scenes/LevelDesign/Game Main.unity";
        private const string ServicesPath = "Assets/Prefabs/Network/NetworkServices.prefab";
        private const string LegacyGamePath = "Assets/Scenes/LevelDesign/GAME.unity";

        [MenuItem("GetOut/UI/Bootstrap/Create Entry Scene")]
        public static void CreateEntryScene()
        {
            EnsureEditModeAndSavedScenes();
            // 다시 실행해도 제작된 씬이나 사용자 오버라이드를 덮어쓰지 않는다.
            if (File.Exists(BootstrapPath))
            {
                ValidateEntryScene();
                Debug.Log("[BootstrapSetup] 기존 씬을 보존했습니다. 연결 검증만 수행했습니다.");
                return;
            }

            Require(AssetDatabase.LoadAssetAtPath<SceneAsset>(LobbyPath) != null, "Lobby 씬이 없습니다.");
            Require(AssetDatabase.LoadAssetAtPath<SceneAsset>(GamePath) != null, "Game Main 씬이 없습니다.");
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(ServicesPath);
            Require(source != null && source.GetComponent<NetworkServices>() != null, "NetworkServices 원본이 없습니다.");
            ValidateServiceReferences(source.GetComponent<NetworkServices>());

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(source, scene);
            Require(instance != null, "NetworkServices 인스턴스 생성에 실패했습니다.");
            var loader = instance.AddComponent<BootstrapSceneLoader>();
            var settings = new SerializedObject(loader);
            settings.FindProperty("lobbySceneBuildIndex").intValue = 1;
            settings.FindProperty("gameSceneBuildIndex").intValue = 2;
            settings.FindProperty("spawnPlayersInLobby").boolValue = true;
            settings.FindProperty("showForceTransitionButton").boolValue = false;
            settings.ApplyModifiedPropertiesWithoutUndo();

            Require(EditorSceneManager.SaveScene(scene, BootstrapPath), "Bootstrap 씬 저장에 실패했습니다.");
            AssetDatabase.ImportAsset(BootstrapPath, ImportAssetOptions.ForceSynchronousImport);
            // 씬 저장 후 GUID가 생긴 다음 빌드 항목을 생성한다.
            EditorBuildSettings.scenes = ComposeBuildScenes();
            ValidateEntryScene();
            Debug.Log("[BootstrapSetup] PASS: Bootstrap(0) -> Lobby(1) -> Game Main(2), 기존 프리팹 원본 유지");
        }

        [MenuItem("GetOut/UI/Bootstrap/Validate Entry Scene")]
        public static void ValidateEntryScene()
        {
            EnsureEditModeAndSavedScenes();
            var enabled = EditorBuildSettings.scenes.Where(item => item.enabled).ToArray();
            string[] required = { BootstrapPath, LobbyPath, GamePath };
            Require(enabled.Length >= required.Length, "빌드 목록에 시작 씬 3개가 필요합니다.");
            for (var i = 0; i < required.Length; i++)
            {
                Require(enabled[i].path == required[i], $"빌드 인덱스 {i}의 씬이 다릅니다.");
                Require(AssetDatabase.LoadAssetAtPath<SceneAsset>(required[i]) != null, $"씬 파일이 없습니다: {required[i]}");
            }

            var previous = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                var scene = EditorSceneManager.OpenScene(BootstrapPath, OpenSceneMode.Single);
                var roots = scene.GetRootGameObjects();
                Require(roots.Length == 1, "Bootstrap 루트는 NetworkServices 인스턴스 하나여야 합니다.");
                var root = roots[0];
                Require(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(root) == ServicesPath,
                    "NetworkServices 프리팹 연결이 유지되어야 합니다.");
                Require(root.GetComponents<NetworkServices>().Length == 1, "서비스가 정확히 하나여야 합니다.");
                Require(root.GetComponents<BootstrapSceneLoader>().Length == 1, "같은 루트에 로더가 하나 필요합니다.");
                foreach (var transform in root.GetComponentsInChildren<Transform>(true))
                {
                    Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject) == 0,
                        "Bootstrap 씬에 Missing Script가 있습니다.");
                }

                ValidateServiceReferences(root.GetComponent<NetworkServices>());
                var loader = new SerializedObject(root.GetComponent<BootstrapSceneLoader>());
                Require(loader.FindProperty("lobbySceneBuildIndex").intValue == 1, "로비 인덱스는 1이어야 합니다.");
                Require(loader.FindProperty("gameSceneBuildIndex").intValue == 2, "게임 인덱스는 2여야 합니다.");
                Require(loader.FindProperty("spawnPlayersInLobby").boolValue,
                    "S136 통합 로비에서는 플레이어 스폰이 활성화되어야 합니다.");
                Require(!loader.FindProperty("showForceTransitionButton").boolValue, "강제 전환 디버그 버튼은 꺼두어야 합니다.");

                LobbySceneValidator.ValidateLobbyScene();
                Debug.Log("[BootstrapSetup] PASS: 빌드 순서, 프리팹 연결, 서비스 참조, 로더 설정, 기존 로비 바인더");
            }
            finally
            {
                // 배치 시작 직후에는 복구할 저장 씬이 하나도 없을 수 있다.
                if (previous.Any(item => item.isActive && item.isLoaded && !string.IsNullOrEmpty(item.path)))
                    EditorSceneManager.RestoreSceneManagerSetup(previous);
                else
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        private static EditorBuildSettingsScene[] ComposeBuildScenes()
        {
            var result = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(BootstrapPath, true),
                new EditorBuildSettingsScene(LobbyPath, true),
                new EditorBuildSettingsScene(GamePath, true)
            };
            // 이미 등록된 다른 테스트/후속 씬은 순서와 활성 여부를 보존한다.
            foreach (var scene in EditorBuildSettings.scenes)
            {
                if (scene.path == BootstrapPath || scene.path == LobbyPath ||
                    scene.path == GamePath || scene.path == LegacyGamePath) continue;
                result.Add(scene);
            }
            return result.ToArray();
        }

        private static void ValidateServiceReferences(NetworkServices service)
        {
            var serialized = new SerializedObject(service);
            Require(serialized.FindProperty("lobbyBackendPrefab").objectReferenceValue != null,
                "NetworkServices의 Lobby Backend 참조가 없습니다.");
            Require(serialized.FindProperty("playerPrefab").objectReferenceValue != null,
                "NetworkServices의 Player 참조가 없습니다.");
        }

        private static void EnsureEditModeAndSavedScenes()
        {
            Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Play Mode에서는 실행할 수 없습니다.");
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                Require(!SceneManager.GetSceneAt(i).isDirty, "현재 씬 변경사항을 먼저 저장해주세요.");
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
