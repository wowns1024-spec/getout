# 프로세스/네트워크를 실행하지 않고 실제 프로브 스크립트의 판정 함수·단계 조건만 검사한다.
$ErrorActionPreference = 'Stop'
$tokens = $null
$parseErrors = $null
$scriptPath = Join-Path $PSScriptRoot 'Run-BootstrapPeerProbe.ps1'
$tree = [Management.Automation.Language.Parser]::ParseFile($scriptPath, [ref]$tokens, [ref]$parseErrors)
if ($parseErrors.Count) { throw ($parseErrors | Out-String) }
foreach ($name in @('Test-ConsistentLobby', 'Test-StartPermissions', 'Test-RestoredMenu')) {
    $definition = $tree.Find({ param($node)
        $node -is [Management.Automation.Language.FunctionDefinitionAst] -and $node.Name -eq $name
    }, $true)
    if (-not $definition) { throw "판정 함수 누락: $name" }
    . ([scriptblock]::Create($definition.Extent.Text))
}

function Get-PhaseCheck([string]$Label) {
    $command = $tree.Find({ param($node)
        $node -is [Management.Automation.Language.CommandAst] -and
        $node.GetCommandName() -eq 'Wait-Phase' -and $node.CommandElements[1].Value -eq $Label
    }, $true)
    if (-not $command) { throw "단계 누락: $Label" }
    return $command.CommandElements[2].ScriptBlock.GetScriptBlock()
}

$RequireAvatars = $false
$commandSequence = 7
$checks = 0
function Assert-Check([bool]$Condition, [string]$Message) {
    if (-not $Condition) { throw "FAIL $Message" }
    $script:checks++
}

function New-LobbyStates([int]$Count) {
    foreach ($peer in 0..($Count - 1)) {
        [pscustomobject]@{
            peer = $peer; inLobby = $true; count = $Count; max = 5; phase = 'Waiting'
            uiControllers = 1; localPreview = $false; uiRoomMatches = $true; uiCountMatches = $true
            uiMarkers = 0; roomHash = 'same-room'; rosterHash = 'same-roster'; allReady = $true
            canStart = ($Count -ge 2 -and $peer -eq 0); uiStartEnabled = ($Count -ge 2 -and $peer -eq 0)
            uiRoleEnabled = $false; sequence = $commandSequence
            avatarCount = $Count; localAvatarCount = 1; avatarPositionsDistinct = $true; avatarAboveGround = $true
            localAvatarCameraReady = $true; enabledCameraCount = 1; enabledAudioListenerCount = 1; environmentCameraEnabled = $false
            players = @(foreach ($id in 0..($Count - 1)) {
                [pscustomobject]@{ id = $id; self = ($id -eq $peer); host = ($id -eq 0); ready = 'Ready'; role = $(if ($id -eq 0) { 'Homeowner' } else { 'Thief' }) }
            })
        }
    }
}

$readyCheck = Get-PhaseCheck '03-all-ready'
$restoredCheck = Get-PhaseCheck '05-ready-restored'
$leftCheck = Get-PhaseCheck '06-client-left'
foreach ($Peers in 2..5) {
    $states = @(New-LobbyStates $Peers)
    Assert-Check (Test-ConsistentLobby $states $Peers) "$Peers 명 명단/화면"
    Assert-Check (& $readyCheck $states) "$Peers 명 준비 완료 시 Host 시작 가능"
    Assert-Check (& $restoredCheck $states) "$Peers 명 준비 복구"
    $states[0].uiStartEnabled = $false
    Assert-Check (-not (& $readyCheck $states)) "$Peers 명 UI 시작 버튼 미반영 감지"
    Assert-Check (-not (& $restoredCheck $states)) "$Peers 명 준비 복구 UI 미반영 감지"
    $states[0].uiStartEnabled = $true
    $states[1].canStart = $true
    $states[1].uiStartEnabled = $true
    Assert-Check (-not (Test-StartPermissions $states $Peers)) "$Peers 명 Client 시작 권한 오류 감지"

    $remaining = @(New-LobbyStates ($Peers - 1))
    $left = [pscustomobject]@{
        peer = $Peers - 1; inLobby = $false; sessionReady = $true; uiControllers = 1; localPreview = $false
        uiMainMenu = $true; uiCreateEnabled = $true; uiJoinEnabled = $true
        exitReason = 'SelfLeft'; uiExitToastReason = 'SelfLeft'
    }
    Assert-Check (& $leftCheck @($remaining + $left)) "$Peers 명에서 한 명 이탈 후 남은 인원 권한"
    $remaining[0].canStart = -not $remaining[0].canStart
    $remaining[0].uiStartEnabled = $remaining[0].canStart
    Assert-Check (-not (& $leftCheck @($remaining + $left))) "$Peers 명 이탈 후 잘못된 Host 권한 감지"
}

$states = @(New-LobbyStates 2)
$states[0].uiMarkers = 2
Assert-Check (-not (Test-ConsistentLobby $states 2)) '폐기된 참가자 마커 재등장 감지'
$states = @(New-LobbyStates 2)
$states[0].uiCountMatches = $false
Assert-Check (-not (Test-ConsistentLobby $states 2)) '인원 라벨 불일치 감지'
$states = @(New-LobbyStates 2)
$states[1].rosterHash = 'different-roster'
Assert-Check (-not (Test-ConsistentLobby $states 2)) '피어 명단 불일치 감지'
$states = @(New-LobbyStates 2)
$states[0].uiControllers = 2
Assert-Check (-not (Test-ConsistentLobby $states 2)) '중복 UI 컨트롤러 감지'
$states = @(New-LobbyStates 2)
$RequireAvatars = $true
Assert-Check (Test-ConsistentLobby $states 2) '아바타 검사 정상 조건'
$states[0].enabledCameraCount = 2
Assert-Check (-not (Test-ConsistentLobby $states 2)) '중복 카메라 검사 유지'
$states[0].enabledCameraCount = 1
$states[0].avatarAboveGround = $false
Assert-Check (-not (Test-ConsistentLobby $states 2)) '지면 아래 아바타 검사 유지'

Write-Host "PASS $checks offline checks (게임 프로세스 실행 없음)"
