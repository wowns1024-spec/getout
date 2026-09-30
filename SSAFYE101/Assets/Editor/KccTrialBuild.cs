using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// KCC 실험 브랜치 전용 — 배치 모드에서 Windows 빌드를 뽑는다(MCP 없이 명령줄로 빌드하려고).
//   Unity.exe -batchmode -quit -projectPath <proj> -executeMethod KccTrialBuild.BuildWin64 -logFile <log>
// 출력 폴더는 환경 변수 KCC_BUILD_DIR, 없으면 C:/Users/SSAFY/pkw/Builds/kcc-trial.
public static class KccTrialBuild
{
    public static void BuildWin64()
    {
        string outDir = Environment.GetEnvironmentVariable("KCC_BUILD_DIR");
        if (string.IsNullOrEmpty(outDir))
        {
            outDir = "C:/Users/SSAFY/pkw/Builds/kcc-trial";
        }
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        BuildReport report = BuildPipeline.BuildPlayer(scenes, outDir + "/GetOut.exe", BuildTarget.StandaloneWindows64, BuildOptions.None);
        Debug.Log("[KccTrialBuild] " + report.summary.result + " errors=" + report.summary.totalErrors + " size=" + report.summary.totalSize);
        if (report.summary.result != BuildResult.Succeeded)
        {
            EditorApplication.Exit(1);
        }
    }
}
