<#
  출시 빌드(tools\Build-Release.ps1 산출물)를 SteamPipe 로 올린다.

  하는 일
  ───────
  1. 산출물 폴더를 다시 검사한다 — 배포하면 안 되는 파일이 있으면 멈춘다.
  2. app_build VDF 를 산출물 옆(<저장소 상위>\Builds\steam\GetOut-<버전>\)에 만든다.
     디포는 하나(Windows 64비트), 산출물 폴더 전체를 디포 뿌리에 그대로 싣는다.
  3. steamcmd 로 그 VDF 를 돌린다.

  쓰는 법
  ───────
    # VDF 만 만들어 본다 (AppID 전에도 된다)
    tools\Upload-Steam.ps1 -BuildDir ..\Builds\release\GetOut-0.1.0 -AppId 480 -GenerateOnly

    # 올리지 않고 무엇이 올라갈지만 본다 (Steam 로그인 필요)
    tools\Upload-Steam.ps1 -BuildDir ... -AppId <AppID> -Login <빌드 계정> -Preview

    # 올리고 beta 브랜치에 건다
    tools\Upload-Steam.ps1 -BuildDir ... -AppId <AppID> -Login <빌드 계정> -SetLive beta

  알아 둘 것
  ──────────
  - default 브랜치는 steamcmd 로 라이브에 걸 수 없다(Valve 제한). 올린 뒤
    Steamworks 의 SteamPipe → Builds 화면에서 직접 건다. -SetLive 는 beta 같은 다른 브랜치용이다.
  - 첫 로그인은 비밀번호와 Steam Guard 코드를 물어본다. 그 뒤로는 steamcmd 폴더의
    config\config.vdf 에 남은 토큰으로 비밀번호 없이 들어간다. 비밀번호를 명령에 쓰지 않는다.
  - Valve 는 빌드 전용 Steam 계정(Edit App Metadata · Publish App Changes To Steam 권한만)을 권한다.
  - steamcmd 는 Steamworks SDK 의 tools\ContentBuilder\builder\steamcmd.exe 다.
    기본 경로는 <저장소 상위>\steamworks_sdk\tools\ContentBuilder\builder\steamcmd.exe, 다르면 -SteamCmd.
#>
param(
    [Parameter(Mandatory = $true)][string]$BuildDir,
    [Parameter(Mandatory = $true)][ValidateRange(1, [int]::MaxValue)][int]$AppId,
    # Steamworks 가 앱을 만들 때 붙여 주는 첫 디포 번호가 AppID+1 이다.
    [int]$DepotId = 0,
    [string]$Login,
    [string]$SetLive,
    [string]$Description,
    [switch]$Preview,
    [switch]$GenerateOnly,
    [string]$SteamCmd
)

$ErrorActionPreference = 'Stop'
$RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$Workspace = Split-Path $RepoRoot -Parent
if ($DepotId -eq 0) { $DepotId = $AppId + 1 }
if ($SetLive -eq 'default') { throw "default 브랜치는 steamcmd 로 라이브에 걸 수 없다 — Steamworks 화면에서 건다." }
if ($SetLive -and $Preview) { throw "-Preview 와 -SetLive 는 같이 쓸 수 없다." }

# ── 1. 산출물 검사 ──
$BuildDir = (Resolve-Path $BuildDir).Path
if (-not (Test-Path (Join-Path $BuildDir 'GetOut.exe'))) { throw "GetOut.exe 가 없다: $BuildDir" }
$Leaks = @(Get-ChildItem $BuildDir -Recurse -Force | Where-Object {
    $_.Name -like '*MCPForUnity*' -or $_.Name -eq 'steam_appid.txt' -or $_.Name -like '*DoNotShip*' -or $_.Name -like '*DontShip*'
})
if ($Leaks.Count -gt 0) { throw "배포하면 안 되는 파일이 있다 — Build-Release.ps1 로 다시 뽑을 것:`n$($Leaks.FullName -join "`n")" }

$BuildName = Split-Path $BuildDir -Leaf
if (-not $Description) {
    $CommitFile = Join-Path (Split-Path $BuildDir -Parent) "$BuildName.commit.txt"
    $Commit = if (Test-Path $CommitFile) { ((Get-Content $CommitFile -TotalCount 1) -split ' ')[0].Substring(0, 9) } else { 'unknown' }
    $Description = "$BuildName ($Commit)"
}
if ($Description -match '"') { throw "-Description 에 큰따옴표를 쓸 수 없다." }

# ── 2. VDF ──
$SteamDir = Join-Path $Workspace "Builds\steam\$BuildName"
$OutputDir = Join-Path $SteamDir 'output'
New-Item -ItemType Directory -Force $OutputDir | Out-Null
$PreviewFlag = if ($Preview) { '1' } else { '0' }
$Vdf = Join-Path $SteamDir "app_build_$AppId.vdf"
$Content = @"
"AppBuild"
{
	"AppID" "$AppId"
	"Desc" "$Description"
	"ContentRoot" "$BuildDir\"
	"BuildOutput" "$OutputDir\"
	"Preview" "$PreviewFlag"
	"SetLive" "$SetLive"
	"Depots"
	{
		"$DepotId"
		{
			"FileMapping"
			{
				"LocalPath" "*"
				"DepotPath" "."
				"Recursive" "1"
			}
			"FileExclusion" "*.pdb"
			"FileExclusion" "steam_appid.txt"
		}
	}
}
"@
Set-Content -Path $Vdf -Value $Content -Encoding ascii
Write-Host "[Steam] VDF $Vdf (AppID $AppId, Depot $DepotId, Preview $PreviewFlag, SetLive '$SetLive')"
if ($GenerateOnly) { return }

# ── 3. steamcmd ──
if (-not $Login) { throw "-Login 에 빌드용 Steam 계정 이름이 필요하다." }
if (-not $SteamCmd) { $SteamCmd = Join-Path $Workspace 'steamworks_sdk\tools\ContentBuilder\builder\steamcmd.exe' }
if (-not (Test-Path $SteamCmd)) { throw "steamcmd.exe 가 없다: $SteamCmd (-SteamCmd 로 지정)" }

# 비밀번호와 Steam Guard 를 콘솔에서 받아야 해서 창을 가로채지 않고 그대로 돌린다.
& $SteamCmd +login $Login +run_app_build $Vdf +quit
if ($LASTEXITCODE -ne 0) { throw "steamcmd 실패 (exit $LASTEXITCODE) — 로그는 $OutputDir" }
Write-Host "[Steam] 완료 — $Description. default 브랜치에 걸려면 Steamworks → SteamPipe → Builds 에서 직접 건다."
