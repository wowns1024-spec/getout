using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GetOut.UI.Editor
{
    /// <summary>사용자 승인된 S325 전용 에셋만 생성한다. 기존 에셋은 덮어쓰지 않는다.</summary>
    public static class MatchHudPreviewSetup
    {
        public const string PrefabPath = "Assets/Prefabs/UI/MatchPhaseHud.prefab";
        public const string ScenePath = "Assets/Scenes/UI/MatchPhaseHudPreview.unity";

        [MenuItem("GetOut/UI/Create Match HUD Preview Assets")]
        public static void Create()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Play 종료 후 실행하세요.");
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
                if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("열린 Scene의 변경을 먼저 저장하거나 취소하세요.");
            if (File.Exists(PrefabPath) || File.Exists(ScenePath))
                throw new InvalidOperationException("대상 에셋이 이미 있습니다. 기존 파일은 덮어쓰지 않습니다.");

            var setup = EditorSceneManager.GetSceneManagerSetup();
            bool emptyStart = setup.Length == 0 || (setup.Length == 1 && string.IsNullOrEmpty(setup[0].path));
            if (emptyStart && UnityEngine.SceneManagement.SceneManager.GetActiveScene().rootCount != 0)
                throw new InvalidOperationException("이름 없는 Scene에 객체가 있습니다. 먼저 별도 저장하세요.");
            // 새 배치 에디터는 빈 무제 Scene으로 시작하므로 이 경우에만 안전하게 교체한다.
            var preview = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,
                emptyStart ? NewSceneMode.Single : NewSceneMode.Additive);
            UnityEngine.SceneManagement.SceneManager.SetActiveScene(preview);
            try
            {
                var root = new GameObject("MatchPhaseHud", typeof(MatchPhaseHud));
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                UnityEngine.Object.DestroyImmediate(root);
                if (prefab == null) throw new InvalidOperationException("HUD Prefab 저장 실패");
                PrefabUtility.InstantiatePrefab(prefab, preview);
                var camera = new GameObject("PreviewCamera", typeof(Camera)).GetComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = LobbyUiTokens.InkNavy;
                camera.transform.position = new Vector3(0, 0, -10);
                // 오프라인 표시 검증 전용. Network/아바타/리스너/입력 객체는 생성하지 않는다.
                if (!EditorSceneManager.SaveScene(preview, ScenePath))
                    throw new InvalidOperationException("HUD 검증 Scene 저장 실패");
                Debug.Log("[UI-325-ASSET] PASS 새 HUD Prefab 및 검증 Scene 생성. 빌드 씬 목록 변경 없음.");
            }
            finally
            {
                if (emptyStart) EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                else
                {
                    EditorSceneManager.CloseScene(preview, true);
                    EditorSceneManager.RestoreSceneManagerSetup(setup);
                }
            }
        }

        public static void Validate()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null || prefab.GetComponentsInChildren<MatchPhaseHud>(true).Length != 1 ||
                prefab.transform.childCount != 0)
                throw new InvalidOperationException("표시 컴포넌트 하나인 HUD Prefab이 필요합니다.");
            if (EditorBuildSettings.scenes.Any(scene => scene.path == ScenePath))
                throw new InvalidOperationException("오프라인 검증 Scene은 제품 빌드 목록에 넣지 않습니다.");
            Debug.Log("[UI-325-ASSET] PASS Prefab 구조 및 빌드 제외 확인");
        }
    }
}
