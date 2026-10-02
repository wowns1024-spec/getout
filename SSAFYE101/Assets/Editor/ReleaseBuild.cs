using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// 출시용 Windows 빌드. 직접 부르지 말고 tools/Build-Release.ps1 로 돌린다 —
// 그쪽이 커밋된 상태 그대로의 작업 트리를 따로 만들어 로컬 전용 패키지(unity-mcp)가 섞이지 않게 한다.
//   Unity.exe -batchmode -quit -projectPath <proj> -executeMethod ReleaseBuild.RunBatch
//             -releaseOutput <빈 폴더> -releaseVersion <1.2.3>
//             [-releaseProductName <창 제목·저장 폴더>] [-releaseCompanyName <저장 폴더>] -logFile <log>
//
// 개발 빌드와 다른 점
// - Development·디버거·프로파일러 옵션 없음 → DEVELOPMENT_BUILD 로 잠긴 프로브·디버그 GUI·개발용 신원이 빠진다.
// - 검사용 GETOUT_* 컴파일 기호가 프로젝트 설정에 남아 있으면 빌드하지 않는다.
// - 버전·제품명·회사명은 이번 빌드에만 넣는다. 개발 빌드와 에디터의 저장 경로(persistentDataPath)는 그대로다.
// - 산출물에서 배포하면 안 되는 것을 지우고(steam_appid.txt, *_DoNotShip), 섞이면 안 되는 것이 있으면 실패한다.
public static class ReleaseBuild
{
    public const string ExeName = "GetOut.exe";

    private static readonly Regex VersionPattern = new Regex(@"^\d+\.\d+\.\d+$");

    public static void RunBatch()
    {
        int exitCode = 1;
        try
        {
            Run(ReadArg("-releaseOutput"), ReadArg("-releaseVersion"),
                ReadArg("-releaseProductName"), ReadArg("-releaseCompanyName"));
            exitCode = 0;
        }
        catch (Exception exception)
        {
            Debug.LogError("[ReleaseBuild] 실패 — " + exception.Message);
        }
        EditorApplication.Exit(exitCode);
    }

    private static void Run(string output, string version, string productName, string companyName)
    {
        if (!Application.isBatchMode)
            throw new InvalidOperationException("배치 모드에서만 돌린다(tools/Build-Release.ps1).");
        if (string.IsNullOrEmpty(output) || !Path.IsPathRooted(output))
            throw new InvalidOperationException("-releaseOutput 에 절대 경로가 필요하다.");
        if (Directory.Exists(output) && Directory.GetFileSystemEntries(output).Length > 0)
            throw new InvalidOperationException("-releaseOutput 폴더가 비어 있지 않다: " + output);
        if (string.IsNullOrEmpty(version) || !VersionPattern.IsMatch(version))
            throw new InvalidOperationException("-releaseVersion 은 1.2.3 꼴이어야 한다: " + version);

        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length == 0)
            throw new InvalidOperationException("Build Settings 에 켜진 씬이 없다.");
        foreach (string scene in scenes)
        {
            if (!File.Exists(scene)) throw new InvalidOperationException("Build Settings 의 씬 파일이 없다: " + scene);
        }

        string defines = PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Standalone);
        string[] testDefines = defines.Split(';').Where(d => d.Trim().StartsWith("GETOUT_", StringComparison.Ordinal)).ToArray();
        if (testDefines.Length > 0)
            throw new InvalidOperationException("검사용 컴파일 기호가 프로젝트 설정에 남아 있다: " + string.Join(";", testDefines));

        string previousVersion = PlayerSettings.bundleVersion;
        string previousProduct = PlayerSettings.productName;
        string previousCompany = PlayerSettings.companyName;
        BuildReport report;
        try
        {
            PlayerSettings.bundleVersion = version;
            if (!string.IsNullOrEmpty(productName)) PlayerSettings.productName = productName;
            if (!string.IsNullOrEmpty(companyName)) PlayerSettings.companyName = companyName;
            Debug.Log("[ReleaseBuild] " + PlayerSettings.companyName + "/" + PlayerSettings.productName + " " + version + " · 씬 " + string.Join(", ", scenes));
            // Addressables(Localization 테이블) 콘텐츠는 설정의 Build Addressables on Player Build 로 함께 빌드된다.
            report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = Path.Combine(output, ExeName),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.StrictMode
            });
        }
        finally
        {
            // 작업 트리를 더럽히지 않는다.
            PlayerSettings.bundleVersion = previousVersion;
            PlayerSettings.productName = previousProduct;
            PlayerSettings.companyName = previousCompany;
            AssetDatabase.SaveAssets();
        }

        Debug.Log("[ReleaseBuild] " + report.summary.result + " errors=" + report.summary.totalErrors + " size=" + report.summary.totalSize);
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException("빌드 결과 " + report.summary.result);

        CleanAndVerifyOutput(output);
        Debug.Log("[ReleaseBuild] PASS " + output);
    }

    /// <summary>배포하면 안 되는 것은 지우고, 섞이면 안 되는 것이 있으면 던진다.</summary>
    public static void CleanAndVerifyOutput(string output)
    {
        // 개발용 AppID 파일. 출시본에 있으면 Steam 이 아닌 경로로 실행해도 그 AppID 로 붙는다.
        string appIdFile = Path.Combine(output, "steam_appid.txt");
        if (File.Exists(appIdFile)) File.Delete(appIdFile);

        // 유니티가 산출물 옆에 만드는 디버그 기호 폴더. 이름 그대로 배포 금지다.
        foreach (string dir in Directory.GetDirectories(output, "*DoNotShip*"))
            Directory.Delete(dir, true);
        foreach (string dir in Directory.GetDirectories(output, "*DontShip*"))
            Directory.Delete(dir, true);

        // 로컬 전용 에디터 도구(unity-mcp)의 런타임 DLL. 09-28 빌드에 실제로 섞였다.
        string[] mcp = Directory.GetFiles(output, "*MCPForUnity*", SearchOption.AllDirectories);
        if (mcp.Length > 0)
            throw new InvalidOperationException("산출물에 unity-mcp 가 섞였다: " + string.Join(", ", mcp));

        string dataDir = Path.Combine(output, Path.GetFileNameWithoutExtension(ExeName) + "_Data");
        string notices = Path.Combine(dataDir, "StreamingAssets", "ThirdPartyNotices");
        if (!Directory.Exists(notices) || Directory.GetFiles(notices, "*.txt").Length == 0)
            throw new InvalidOperationException("라이선스 고지문이 산출물에 없다: " + notices);

        string catalogDir = Path.Combine(dataDir, "StreamingAssets", "aa");
        if (!Directory.Exists(catalogDir) || Directory.GetFiles(catalogDir, "catalog*").Length == 0)
            throw new InvalidOperationException("Addressables 카탈로그가 산출물에 없다(현지화 문자열이 안 뜬다): " + catalogDir);
    }

    private static string ReadArg(string name)
    {
        string[] args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, name);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }
}
