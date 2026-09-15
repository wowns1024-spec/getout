using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace GetOut.UI.Editor
{
    /// <summary>실제 Bootstrap 진입용 통합 빌드. 상태 주입용 컴파일 기호를 추가하지 않는다.</summary>
    public static class UiIntegrationBuild
    {
        public static void RunBatch()
        {
            string output = Environment.GetEnvironmentVariable("GETOUT_UI_INTEGRATION_BUILD");
            if (string.IsNullOrEmpty(output) || !Path.IsPathRooted(output) ||
                (Directory.Exists(output) && Directory.GetFileSystemEntries(output).Length > 0))
                throw new InvalidOperationException("비어 있는 전용 빌드 폴더가 필요합니다.");
            BootstrapSceneSetup.ValidateEntryScene();
            HudLocalizationCheck.BuildContent();
            Directory.CreateDirectory(output);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { BootstrapSceneSetup.BootstrapPath, BootstrapSceneSetup.LobbyPath, BootstrapSceneSetup.GamePath },
                locationPathName = Path.Combine(output, "GetOut.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development
            });
            Debug.Log("[UiIntegrationBuild] " + report.summary.result + ", errors=" + report.summary.totalErrors);
            EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
