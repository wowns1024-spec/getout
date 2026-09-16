using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace GetOut.UI.Editor
{
    /// <summary>씬·Prefab·프로젝트 빌드 목록을 저장 변경하지 않는 S346 전용 Windows 검증 빌드.</summary>
    public static class CombatHealthPeerBuild
    {
        public static void RunBatch()
        {
            string output = Environment.GetEnvironmentVariable("GETOUT_UI_HEALTH_BUILD");
            if (string.IsNullOrEmpty(output) || !Path.IsPathRooted(output) ||
                (Directory.Exists(output) && Directory.GetFileSystemEntries(output).Length > 0))
                throw new InvalidOperationException("비어 있는 전용 빌드 폴더가 필요합니다.");
            BootstrapSceneSetup.ValidateEntryScene();
            Directory.CreateDirectory(output);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { BootstrapSceneSetup.BootstrapPath, BootstrapSceneSetup.LobbyPath, BootstrapSceneSetup.GamePath },
                locationPathName = Path.Combine(output, "GetOutHealthProbe.exe"), target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development,
                extraScriptingDefines = new[] { "GETOUT_BOOTSTRAP_PEER_SMOKE", "GETOUT_UI_HEALTH_PEER" }
            });
            Debug.Log("[HealthPeerBuild] " + report.summary.result + ", errors=" + report.summary.totalErrors);
            EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
