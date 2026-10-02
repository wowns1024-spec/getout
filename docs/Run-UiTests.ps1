<#
.SYNOPSIS
UI EditMode와 PlayMode 검사를 순서대로 실행하고 누락/실패를 확인한다.
.DESCRIPTION
Unity Editor를 닫은 프로젝트에서 실행한다. 게임 창 여러 개나 네트워크 피어를 실행하지 않는다.
PlayMode로 이동한 검사도 실행해야 하므로 EditMode 결과만으로 완료 판정하지 않는다.
결과는 매 실행마다 새 하위 폴더에 저장해 이전 XML을 성공으로 오인하지 않는다.
.EXAMPLE
./docs/Run-UiTests.ps1 -UnityPath 'C:/Program Files/Unity/Hub/Editor/6000.3.22f1/Editor/Unity.exe'
#>
[CmdletBinding()]
param(
    [string]$UnityPath = 'C:/Program Files/Unity/Hub/Editor/6000.3.22f1/Editor/Unity.exe',
    [string]$ProjectPath = (Join-Path $PSScriptRoot '../SSAFYE101'),
    [string]$OutputDirectory = (Join-Path $ProjectPath 'Logs/UI.Tests')
)

$ErrorActionPreference = 'Stop'
$unityExecutable = (Resolve-Path -LiteralPath $UnityPath).Path
$unityProject = (Resolve-Path -LiteralPath $ProjectPath).Path
if (-not (Test-Path -LiteralPath (Join-Path $unityProject 'ProjectSettings/ProjectVersion.txt'))) {
    throw "Unity 프로젝트가 아닙니다: $unityProject"
}
$runDirectory = Join-Path ([IO.Path]::GetFullPath($OutputDirectory)) (
    (Get-Date -Format 'yyyyMMdd-HHmmss') + '-' + [Guid]::NewGuid().ToString('N').Substring(0, 8))
New-Item -ItemType Directory -Path $runDirectory -Force | Out-Null
$reports = @()
foreach ($platform in @('EditMode', 'PlayMode')) {
    $assembly = if ($platform -eq 'EditMode') { 'GetOut.UI.Tests' } else { 'GetOut.UI.PlayTests' }
    $xmlPath = Join-Path $runDirectory "$platform.xml"
    $logPath = Join-Path $runDirectory "$platform.log"
    # Start-Process는 인수를 문자열로 합치므로 공백이 있는 경로를 명시적으로 감싼다.
    $arguments = @('-batchmode', '-projectPath', ('"' + $unityProject + '"'),
        '-runTests', '-testPlatform', $platform, '-assemblyNames', $assembly,
        '-testResults', ('"' + $xmlPath + '"'), '-logFile', ('"' + $logPath + '"'))
    Write-Host "$platform UI 검사 실행: $assembly"
    # Start-Process -Wait는 하위 보조 프로세스까지 기다려 Editor 종료 후에도 멈출 수 있다.
    # 검사 결과를 기록한 Unity 본체의 종료만 기다린다.
    $process = Start-Process -FilePath $unityExecutable -ArgumentList $arguments -WindowStyle Hidden -PassThru
    $process.WaitForExit()
    $process.Refresh()
    $problems = @()
    $total = 0
    $passed = 0
    $failed = 0
    if ($process.ExitCode -ne 0) { $problems += "Unity 종료 코드 $($process.ExitCode)" }
    if (-not (Test-Path -LiteralPath $xmlPath)) {
        $problems += '이번 실행의 결과 XML 없음'
    } else {
        try {
            [xml]$result = Get-Content -LiteralPath $xmlPath -Raw -Encoding UTF8
            $cases = @($result.SelectNodes('//test-case'))
            $total = $cases.Count
            $passed = @($cases | Where-Object { $_.result -eq 'Passed' }).Count
            $failed = $total - $passed
            $targetAssembly = $result.SelectSingleNode("//test-suite[@type='Assembly' and @name='$assembly.dll']")
            if ($null -eq $targetAssembly) { $problems += "대상 어셈블리 결과 누락: $assembly" }
            if ($total -eq 0) { $problems += '실행된 테스트 없음' }
            if ($result.'test-run'.result -ne 'Passed' -or $failed -gt 0) {
                $problems += '실패/건너뜀/미완료 테스트 존재'
            }
            if ($platform -eq 'PlayMode') {
                # 이동한 원래 27건, 구독 해제 1건, 중복 식별자 안내 회귀 4건을 확인한다.
                foreach ($expected in @(
                    @{ Class = 'GetOut.Tests.LobbyLocalizationTests'; Count = 13 },
                    @{ Class = 'GetOut.Tests.SettingsBindingsTests'; Count = 19 }
                )) {
                    $actual = @($cases | Where-Object { $_.classname -eq $expected.Class }).Count
                    if ($actual -lt $expected.Count) {
                        $problems += "$($expected.Class) 검사 누락: $actual / 최소 $($expected.Count)"
                    }
                }
            }
        } catch {
            $problems += "결과 XML 해석 실패: $($_.Exception.Message)"
        }
    }
    $reports += [pscustomobject]@{
        platform = $platform; assembly = $assembly; total = $total
        passed = $passed; failedOrSkipped = $failed; exitCode = $process.ExitCode
        problems = @($problems); xml = $xmlPath; log = $logPath
    }
    Write-Host "$platform : $passed / $total 통과"
}
$summaryPath = Join-Path $runDirectory 'summary.json'
$reports | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $summaryPath -Encoding UTF8
$errors = @($reports | ForEach-Object { $_.problems })
if ($errors.Count -gt 0) { throw (($errors -join [Environment]::NewLine) + "`n결과: $summaryPath") }
Write-Host "UI EditMode/PlayMode 모두 통과. 결과: $summaryPath"
