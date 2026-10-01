<#
  출시용 Windows 빌드를 뽑는다.

  왜 작업 트리를 따로 만드나
  ─────────────────────────
  평소 작업 트리에는 커밋하지 않는 로컬 변경이 있다. 대표적인 것이
  Packages/manifest.json 의 unity-mcp 인데, 09-28 빌드에 그 런타임 DLL
  (MCPForUnity.Runtime.dll)이 실제로 들어갔다. 그래서 출시 빌드는 커밋된 상태
  그대로를 꺼낸 별도 작업 트리(git worktree)에서만 뽑는다.
  작업 트리는 지우지 않고 다음 빌드에 다시 쓴다 — Library 를 남겨 두면 두 번째부터
  임포트가 짧다. Library 말고는 매번 커밋 상태로 되돌린다.

  쓰는 법
  ───────
    tools\Build-Release.ps1 -Version 0.1.0
    tools\Build-Release.ps1 -Version 0.1.0 -Ref origin/Interaction/dev

  -ProductName / -CompanyName 은 창 제목과 저장 폴더(AppData\LocalLow\<회사>\<제품>)가 된다.
  이번 빌드에만 넣고 ProjectSettings 는 건드리지 않는다 — 팀의 개발 빌드·에디터 저장 경로는 그대로다.

  산출물은 <저장소 상위>\Builds\release\GetOut-<Version>\ 아래에 생긴다.
  같은 버전 폴더가 이미 있으면 덮어쓰지 않고 멈춘다.

  평소 에디터가 켜져 있어도 된다 — 다른 프로젝트 경로라 서로 잠그지 않는다.
#>
param(
    [Parameter(Mandatory = $true)][ValidatePattern('^\d+\.\d+\.\d+$')][string]$Version,
    [string]$Ref = 'origin/main',
    [string]$ProductName = 'GetOut',
    [string]$CompanyName = 'GetOut',
    [string]$OutputRoot,
    [string]$WorktreePath,
    [string]$UnityPath
)

$ErrorActionPreference = 'Stop'
$RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$Workspace = Split-Path $RepoRoot -Parent
if (-not $OutputRoot) { $OutputRoot = Join-Path $Workspace 'Builds\release' }
if (-not $WorktreePath) { $WorktreePath = Join-Path $Workspace 'GetOut_release_worktree' }

function Invoke-Git {
    & git -C $RepoRoot @args
    if ($LASTEXITCODE -ne 0) { throw "git $($args -join ' ') 실패 ($LASTEXITCODE)" }
}

# ── 1. 빌드할 커밋을 고정한다 ──
if ($Ref -like 'origin/*') { Invoke-Git fetch --quiet origin }
$Commit = (& git -C $RepoRoot rev-parse --verify "$Ref^{commit}").Trim()
if ($LASTEXITCODE -ne 0) { throw "커밋을 찾지 못했다: $Ref" }
$Output = Join-Path $OutputRoot "GetOut-$Version"
if ((Test-Path $Output) -and (Get-ChildItem $Output -Force | Select-Object -First 1)) {
    throw "산출물 폴더가 이미 있다: $Output"
}
Write-Host "[Release] $Ref = $Commit → $Output"

# ── 2. 커밋 상태 그대로의 작업 트리 ──
if (Test-Path (Join-Path $WorktreePath '.git')) {
    & git -C $WorktreePath checkout --quiet --force --detach $Commit
    if ($LASTEXITCODE -ne 0) { throw "작업 트리 전환 실패: $WorktreePath" }
    # -x 로 무시 규칙까지 무시하고 지우되, 임포트 캐시인 Library 만 남긴다.
    & git -C $WorktreePath clean -ffdxq -e /SSAFYE101/Library/
    if ($LASTEXITCODE -ne 0) { throw "작업 트리 정리 실패: $WorktreePath" }
} else {
    if (Test-Path $WorktreePath) { throw "작업 트리 자리에 다른 폴더가 있다: $WorktreePath" }
    Invoke-Git worktree add --detach $WorktreePath $Commit
}
& git -C $WorktreePath lfs pull
if ($LASTEXITCODE -ne 0) { throw "git lfs pull 실패" }
$Dirty = & git -C $WorktreePath status --porcelain
if ($Dirty) { throw "작업 트리가 커밋 상태와 다르다:`n$($Dirty -join "`n")" }

$Project = Join-Path $WorktreePath 'SSAFYE101'
$Manifest = Get-Content (Join-Path $Project 'Packages\manifest.json') -Raw
if ($Manifest -match 'unity-mcp|coplaydev') { throw "커밋된 manifest.json 에 unity-mcp 가 들어 있다 — 커밋에서 빼야 한다." }

# ── 3. 유니티 배치 빌드 ──
if (-not $UnityPath) {
    $EditorVersion = ((Get-Content (Join-Path $Project 'ProjectSettings\ProjectVersion.txt')) |
        Where-Object { $_ -like 'm_EditorVersion:*' }) -replace '^m_EditorVersion:\s*', ''
    $UnityPath = Join-Path $env:ProgramFiles "Unity\Hub\Editor\$EditorVersion\Editor\Unity.exe"
}
if (-not (Test-Path $UnityPath)) { throw "Unity.exe 가 없다: $UnityPath (-UnityPath 로 지정)" }

New-Item -ItemType Directory -Force $OutputRoot | Out-Null
$Log = Join-Path $OutputRoot "GetOut-$Version.log"
Write-Host "[Release] 유니티 빌드 시작 — 로그 $Log (처음이면 임포트로 오래 걸린다)"
# -Wait 는 쓰지 않는다. 5.1 의 -Wait 는 자식 프로세스까지 기다려, 유니티가 남기는
# 라이선스·셰이더 컴파일러 프로세스 때문에 끝나지 않을 수 있다.
$Unity = Start-Process -FilePath $UnityPath -PassThru -NoNewWindow -ArgumentList @(
    '-batchmode', '-quit',
    '-projectPath', "`"$Project`"",
    '-executeMethod', 'ReleaseBuild.RunBatch',
    '-releaseOutput', "`"$Output`"",
    '-releaseVersion', $Version,
    '-releaseProductName', "`"$ProductName`"",
    '-releaseCompanyName', "`"$CompanyName`"",
    '-logFile', "`"$Log`""
)
$null = $Unity.Handle  # 핸들을 잡아 두지 않으면 5.1 에서 ExitCode 가 비어 나온다
$Unity.WaitForExit()
if ($Unity.ExitCode -ne 0) {
    Get-Content $Log | Select-String '\[ReleaseBuild\]|error CS|Exception' | Select-Object -Last 20 | ForEach-Object { Write-Host $_ }
    throw "유니티 빌드 실패 (exit $($Unity.ExitCode)) — $Log"
}

# ── 4. 산출물 재확인 (유니티 쪽 검사와 같은 것을 바깥에서 한 번 더) ──
$Leaks = @(Get-ChildItem $Output -Recurse -Force | Where-Object {
    $_.Name -like '*MCPForUnity*' -or $_.Name -eq 'steam_appid.txt' -or $_.Name -like '*DoNotShip*' -or $_.Name -like '*DontShip*'
})
if ($Leaks.Count -gt 0) { throw "배포하면 안 되는 파일이 남았다:`n$($Leaks.FullName -join "`n")" }

$SizeMb = [math]::Round((Get-ChildItem $Output -Recurse -File | Measure-Object Length -Sum).Sum / 1MB, 1)
Set-Content -Path (Join-Path $OutputRoot "GetOut-$Version.commit.txt") -Value "$Commit $Ref" -Encoding ascii
Write-Host "[Release] PASS GetOut $Version ($Commit) $SizeMb MB → $Output"
