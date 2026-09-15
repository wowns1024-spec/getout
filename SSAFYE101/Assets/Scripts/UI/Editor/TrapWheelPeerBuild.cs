using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
namespace GetOut.UI.Editor
{
    public static class TrapWheelPeerBuild
    {
        public static void RunBatch()
        {
            string output=Environment.GetEnvironmentVariable("GETOUT_UI_TRAP_BUILD");
            if(string.IsNullOrEmpty(output)||!Path.IsPathRooted(output)||(Directory.Exists(output)&&Directory.GetFileSystemEntries(output).Length>0))
                throw new InvalidOperationException("비어 있는 전용 출력 폴더가 필요합니다.");
            BootstrapSceneSetup.ValidateEntryScene(); Directory.CreateDirectory(output);
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes=new[]{BootstrapSceneSetup.BootstrapPath,BootstrapSceneSetup.LobbyPath,BootstrapSceneSetup.GamePath},
                locationPathName=Path.Combine(output,"GetOutTrapProbe.exe"),target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development,
                extraScriptingDefines=new[]{"GETOUT_BOOTSTRAP_PEER_SMOKE","GETOUT_UI_HEALTH_PEER","GETOUT_UI_TRAP_PEER"}
            });
            Debug.Log("[TrapPeerBuild] "+report.summary.result+", errors="+report.summary.totalErrors);
            EditorApplication.Exit(report.summary.result==BuildResult.Succeeded?0:1);
        }
    }
}
