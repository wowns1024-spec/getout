param([string[]]$Only = @(), [string]$RunTag = 'r1')
$ErrorActionPreference = 'Stop'
$project = 'C:/w397-ui-bindings/SSAFYE101'
$unity = 'C:/Program Files/Unity/Hub/Editor/6000.3.22f1/Editor/Unity.com'
$evidence = 'C:/w397-ui-bindings/docs/ui_ux/S397_bindings_review'
$env:GETOUT_UI_PREFERENCES_TEST_PATH = "$evidence/preferences-test.json"
$env:GETOUT_UI_WORK_REVIEW = "$evidence/s401-$RunTag"
$cases = @(
    'InteractionPromptBindingCheck',
    'TrapLoadoutBindingCheck',
    'TrapWorkBindingCheck',
    'ThiefEquipmentBindingCheck',
    'EscapeObjectiveBindingCheck',
    'InteractionPromptCheck',
    'HomeownerTrapHudCheck',
    'EscapeObjectiveHudCheck',
    'ThiefHudCheck'
)
$results = @()
foreach ($case in $cases) {
    if ($Only.Count -gt 0 -and $case -notin $Only) { continue }
    $log = "C:/w397-ui-bindings/$RunTag-$case.log"
    if (Test-Path -LiteralPath $log) { throw "기존 로그 보존: $log" }
    $started = Get-Date
    Write-Output "START $case $($started.ToString('o'))"
    & $unity -batchmode -projectPath $project -executeMethod "GetOut.UI.Editor.$case.RunBatch" -logFile $log
    $code = $LASTEXITCODE
    $results += [pscustomobject]@{ name=$case; started=$started.ToString('o'); ended=(Get-Date -Format o); exitCode=$code; log=$log }
    $results | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath "$evidence/regressions-$RunTag.json" -Encoding utf8
    Write-Output "END $case exit=$code"
    if ($code -ne 0) { throw "검사 실패. 후속 실행을 중단함: $case" }
}
