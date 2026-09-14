using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GetOut.UI.Editor
{
    /// <summary>S325 승인된 게임 복사본과 검증 전용 Windows 빌드. 원본/제품 빌드 목록은 보존한다.</summary>
    public static class MatchHudPeerBuild
    {
        public const string GamePath = "Assets/Scenes/UI/MatchHudGameProbe.unity";

        public static void CreateGameCopy()
        {
            if (!Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("전용 편집 모드 배치에서 실행하세요.");
            if (File.Exists(GamePath)) throw new InvalidOperationException("기존 게임 복사본을 덮어쓰지 않습니다.");
            BootstrapSceneSetup.ValidateEntryScene();
            MatchHudPreviewSetup.Validate();
            string sourceHash = Hash(BootstrapSceneSetup.GamePath);
            string settingsHash = Hash("ProjectSettings/EditorBuildSettings.asset");
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                if (!AssetDatabase.CopyAsset(BootstrapSceneSetup.GamePath, GamePath))
                    throw new InvalidOperationException("게임 Scene 복사 실패");
                var scene = EditorSceneManager.OpenScene(GamePath, OpenSceneMode.Single);
                if (scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MatchPhaseHud>(true)).Any())
                    throw new InvalidOperationException("복사본에 HUD가 이미 존재합니다.");
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MatchHudPreviewSetup.PrefabPath);
                if (PrefabUtility.InstantiatePrefab(prefab, scene) == null || !EditorSceneManager.SaveScene(scene))
                    throw new InvalidOperationException("게임 복사본 HUD 연결/저장 실패");
                Debug.Log("[UI-325-PEER] 게임 복사본 + HUD 생성 PASS. 원본 SHA256=" + sourceHash);
            }
            finally
            {
                Restore(setup);
                RequirePreserved(sourceHash, settingsHash);
            }
        }

        public static void BuildWindows()
        {
            if (!Application.isBatchMode || !BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
                throw new InvalidOperationException("Windows 빌드 지원이 있는 전용 배치가 필요합니다.");
            string output = Environment.GetEnvironmentVariable("GETOUT_HUD_PEER_OUTPUT");
            if (string.IsNullOrWhiteSpace(output) || !Path.IsPathRooted(output) ||
                (Directory.Exists(output) && Directory.EnumerateFileSystemEntries(output).Any()))
                throw new InvalidOperationException("GETOUT_HUD_PEER_OUTPUT은 비어 있는 전용 폴더 절대 경로여야 합니다.");
            BootstrapSceneSetup.ValidateEntryScene();
            MatchHudPreviewSetup.Validate();
            string sourceHash = Hash(BootstrapSceneSetup.GamePath);
            string settingsHash = Hash("ProjectSettings/EditorBuildSettings.asset");
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                var scene = EditorSceneManager.OpenScene(GamePath, OpenSceneMode.Single);
                var hud = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MatchPhaseHud>(true)).Single();
                if (PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(hud.gameObject) != MatchHudPreviewSetup.PrefabPath)
                    throw new InvalidOperationException("게임 검증 Scene의 HUD Prefab 연결이 필요합니다.");
                if (EditorBuildSettings.scenes.Any(item => item.path == GamePath))
                    throw new InvalidOperationException("게임 복사본은 제품 빌드 목록에서 제외해야 합니다.");
                // 번역 콘텐츠 빌드 실패를 성공한 Windows 빌드로 숨기지 않는다.
                HudLocalizationCheck.BuildContent();
                Directory.CreateDirectory(output);
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    // 검증 빌드에서만 2번을 복사본으로 지정한다. Bootstrap의 인덱스 계약은 유지한다.
                    scenes = new[] { BootstrapSceneSetup.BootstrapPath, BootstrapSceneSetup.LobbyPath, GamePath },
                    locationPathName = Path.Combine(output, "GetOutHudProbe.exe"),
                    target = BuildTarget.StandaloneWindows64,
                    options = BuildOptions.Development
                });
                Debug.Log($"[UI-325-PEER] Build={report.summary.result}, errors={report.summary.totalErrors}, warnings={report.summary.totalWarnings}, bytes={report.summary.totalSize}");
                if (report.summary.result != BuildResult.Succeeded)
                    throw new InvalidOperationException("HUD 경기 검증용 Windows 빌드 실패");
            }
            finally
            {
                Restore(setup);
                RequirePreserved(sourceHash, settingsHash);
            }
        }

        private static string Hash(string path)
        {
            using var sha = SHA256.Create();
            using var input = File.OpenRead(path);
            return BitConverter.ToString(sha.ComputeHash(input)).Replace("-", "");
        }

        private static void RequirePreserved(string sourceHash, string settingsHash)
        {
            if (sourceHash != Hash(BootstrapSceneSetup.GamePath) || settingsHash != Hash("ProjectSettings/EditorBuildSettings.asset"))
                throw new InvalidOperationException("원본 게임 Scene 또는 제품 빌드 설정이 달라졌습니다. 확인이 필요합니다.");
            Debug.Log("[UI-325-PEER] 원본 게임 Scene·제품 빌드 설정 해시 보존 PASS");
        }

        private static void Restore(SceneSetup[] setup)
        {
            if (setup.Any(item => item.isActive && item.isLoaded && !string.IsNullOrEmpty(item.path)))
                EditorSceneManager.RestoreSceneManagerSetup(setup);
            else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }
    }
}
