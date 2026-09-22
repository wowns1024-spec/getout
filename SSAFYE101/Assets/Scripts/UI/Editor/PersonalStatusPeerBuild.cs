using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace GetOut.UI.Editor
{
    /// <summary>
    /// 개인 상태 알약의 멀티피어 검증 빌드 — 씬·Prefab·프로젝트 빌드 목록을 저장 변경하지 않는다.
    ///
    /// <para>
    /// <b>로비 프로브를 같이 넣는다.</b> 방 생성·입장·역할·준비는 <c>BootstrapPeerProbe</c> 가 하고
    /// (<c>GETOUT_BOOTSTRAP_PEER_SMOKE</c>), 경기 시작 뒤 함정·알약만 <c>PersonalStatusPeerProbe</c>
    /// 가 맡는다(<c>GETOUT_UI_STATUS_PEER</c>). 둘 다 없으면 방까지도 못 간다.
    /// </para>
    ///
    /// <para>
    /// <b>Development 빌드여야 한다.</b> 프로브가 <c>DEVELOPMENT_BUILD</c> 로 잠겨 있다 —
    /// 제품 빌드에 검증 도구가 섞여 나가지 않게 하는 잠금이라 풀지 않는다.
    /// </para>
    /// </summary>
    public static class PersonalStatusPeerBuild
    {
        public static void RunBatch()
        {
            string output = Environment.GetEnvironmentVariable("GETOUT_UI_STATUS_BUILD");
            if (string.IsNullOrEmpty(output) || !Path.IsPathRooted(output) ||
                (Directory.Exists(output) && Directory.GetFileSystemEntries(output).Length > 0))
            {
                throw new InvalidOperationException(
                    "비어 있는 전용 빌드 폴더가 필요합니다. 환경 변수 GETOUT_UI_STATUS_BUILD 에 절대 경로를 주세요.");
            }
            BootstrapSceneSetup.ValidateEntryScene();
            Directory.CreateDirectory(output);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { BootstrapSceneSetup.BootstrapPath, BootstrapSceneSetup.LobbyPath, BootstrapSceneSetup.GamePath },
                locationPathName = Path.Combine(output, "GetOutStatusProbe.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development,
                extraScriptingDefines = new[] { "GETOUT_BOOTSTRAP_PEER_SMOKE", "GETOUT_UI_STATUS_PEER" },
            });
            Debug.Log("[StatusPeerBuild] " + report.summary.result + ", errors=" + report.summary.totalErrors);
            EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
