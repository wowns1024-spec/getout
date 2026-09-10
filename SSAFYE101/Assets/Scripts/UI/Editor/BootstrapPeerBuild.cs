using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace GetOut.UI.Editor
{
    public static class BootstrapPeerBuild
    {
        public static void BuildWindowsLobbyProbe()
        {
            BootstrapSceneSetup.ValidateEntryScene();
            string output = Environment.GetEnvironmentVariable("GETOUT_PEER_BUILD_OUTPUT");
            if (string.IsNullOrWhiteSpace(output) || !Path.IsPathRooted(output))
                throw new InvalidOperationException("GETOUT_PEER_BUILD_OUTPUT에 전용 빌드 폴더 절대 경로가 필요합니다.");
            if (Directory.Exists(output) && Directory.GetFileSystemEntries(output).Length != 0)
                throw new InvalidOperationException("기존 산출물을 보존하기 위해 비어 있는 폴더에만 빌드합니다.");
            Directory.CreateDirectory(output);
            // 프로젝트의 빌드 목록/플레이어 설정은 바꾸지 않는다. 본게임 미포함인 로비 검증 전용이다.
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { BootstrapSceneSetup.BootstrapPath, BootstrapSceneSetup.LobbyPath },
                locationPathName = Path.Combine(output, "GetOutLobbyProbe.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development,
                extraScriptingDefines = new[] { "GETOUT_BOOTSTRAP_PEER_SMOKE" }
            });
            Debug.Log($"[PeerBuild] result={report.summary.result}, errors={report.summary.totalErrors}, warnings={report.summary.totalWarnings}");
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("로비 전용 개발 빌드에 실패했습니다.");
        }
    }
}
