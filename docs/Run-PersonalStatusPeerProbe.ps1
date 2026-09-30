<#
.SYNOPSIS
    개인 상태 알약의 멀티피어 Play 검증 — 함정별 원인 표시(!623)와 행동 불가 타이머(!625).

.DESCRIPTION
    피어 2개를 띄워 실제 방을 만들고 경기를 시작한 뒤, Host 가 함정을 하나씩 세우고
    도둑에게 겹침을 보고한다. 도둑 피어가 자기 알약을 읽어 아이콘·원인·남은 시간을 남긴다.

    오프라인 하네스(PersonalStatusHudCheck)와 무엇이 다른가:
      하네스는 스냅샷을 주입한다 — 화면 치수·문구 넘침을 본다.
      이 검증은 Host 판정 → 원인 장부 → 복제 → 피드 → 알약 사슬을 본다.

    빌드:
      $env:GETOUT_UI_STATUS_BUILD = 'C:\some\empty\dir'
      & 'C:\Program Files\Unity\Hub\Editor\6000.3.22f1\Editor\Unity.exe' -batchmode -nographics -quit `
        -projectPath <warm>\SSAFYE101 -executeMethod GetOut.UI.Editor.PersonalStatusPeerBuild.RunBatch `
        -logFile <build.log>

    실행:
      .\Run-PersonalStatusPeerProbe.ps1 -Executable C:\some\empty\dir\GetOutStatusProbe.exe `
                                        -RunDirectory C:\runs\status-0922

.NOTES
    Photon 클라우드에 실제로 접속한다. 방 코드는 실행 폴더에만 남고 끝나면 지운다.

    바운스 패드는 기본 목록에서 빠져 있다. 그 기절은 밟는 순간이 아니라 머리가 천장에 닿을 때
    걸리므로(ApplyLaunchStun), 도둑 위에 천장이 있어야만 알약이 뜬다. -IncludeBounce 로 넣을 수
    있지만 실패하면 맵 자리 탓일 수 있다.
#>
param(
    [Parameter(Mandatory = $true)][string]$Executable,
    [Parameter(Mandatory = $true)][string]$RunDirectory,
    [string[]]$Traps = @('Lego', 'Punch', 'Flour'),
    [switch]$IncludeBounce,
    [switch]$KeepEnglish
)

$ErrorActionPreference = 'Stop'
$probeExecutable = (Resolve-Path -LiteralPath $Executable).Path
$probeRunPath = [IO.Path]::GetFullPath($RunDirectory)
if (Test-Path -LiteralPath $probeRunPath) { throw '기존 결과를 보존하기 위해 새 실행 폴더를 지정하세요.' }
New-Item -ItemType Directory -Path $probeRunPath | Out-Null

if ($IncludeBounce) { $Traps += 'Bounce' }

$peerIndexes = @(0, 1)      # 0 = Host/집주인, 1 = Client/도둑
$hostPeer = 0
$thiefPeer = 1
$peerProcesses = @()
$checkpoints = @()
$findings = @()
$commandSequence = 0
$runFailure = $null

# 기대값 — 커밋 !623 의 문구·아이콘 표와 InteractionSystems.prefab 의 직렬화 값.
$expected = @{
    Lego   = @{ icon = 'trap-lego-blocks-v6'; cause = '레고 밟음';       seconds = 0.3 }
    Punch  = @{ icon = 'trap-punch-model';    cause = '주먹 기계 작동';  seconds = 0.9 }
    Flour  = @{ icon = 'trap-flour-model';    cause = '밀가루 포대 명중'; seconds = 1.0 }
    Bounce = @{ icon = 'trap-bounce-model';   cause = '천장에 부딪힘';   seconds = 1.0 }
}

# 상태 파일이 둘이다. 로비 진행은 Bootstrap 프로브(peer-N)가, 경기 이후는 이 프로브(status-N)가 쓴다.
# ⚠️ status-N 은 접속 전부터 쓴다 — 로비 진입을 그것으로 기다리면 방이 서기 전에 명령을 보낸다.
function Read-States([string]$Prefix) {
    $states = @()
    foreach ($index in $peerIndexes) {
        $path = Join-Path $probeRunPath "$Prefix-$index.state.json"
        if (-not (Test-Path -LiteralPath $path)) { return @() }
        try { $states += Get-Content -LiteralPath $path -Raw | ConvertFrom-Json }
        catch { return @() }   # 플레이어가 JSON 을 쓰는 순간에는 다음 폴링에서 재시도한다.
    }
    return $states
}

function Read-PeerStates { return Read-States 'status' }
function Read-LobbyStates { return Read-States 'peer' }

function Save-Checkpoint([string]$Label, $States) {
    $script:checkpoints += $Label
    $States | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $probeRunPath "$Label.json") -Encoding utf8
    Write-Host "PASS $Label"
}

function Wait-Lobby([string]$Label, [scriptblock]$Check, [int]$Timeout = 120) {
    $until = [DateTime]::UtcNow.AddSeconds($Timeout)
    $states = @()
    while ([DateTime]::UtcNow -lt $until) {
        $states = @(Read-LobbyStates)
        if ($states.Count -eq $peerIndexes.Count) {
            foreach ($state in $states) { if ($state.error) { throw "peer $($state.peer): $($state.error)" } }
            if (& $Check $states) { Save-Checkpoint $Label $states; return $states }
        }
        foreach ($process in $peerProcesses) {
            if ($process.HasExited) { throw "시험 중 프로세스가 종료됐습니다: $($process.Id)" }
        }
        Start-Sleep -Milliseconds 250
    }
    $states | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $probeRunPath "$Label-timeout.json") -Encoding utf8
    throw "로비 단계 제한 시간 초과: $Label"
}

function Wait-Phase([string]$Label, [scriptblock]$Check, [int]$Timeout = 60) {
    $until = [DateTime]::UtcNow.AddSeconds($Timeout)
    $states = @()
    while ([DateTime]::UtcNow -lt $until) {
        $states = @(Read-PeerStates)
        if ($states.Count -eq $peerIndexes.Count) {
            foreach ($state in $states) { if ($state.error) { throw "peer $($state.peer): $($state.error)" } }
            if (& $Check $states) { Save-Checkpoint $Label $states; return $states }
        }
        foreach ($process in $peerProcesses) {
            if ($process.HasExited) { throw "시험 중 프로세스가 종료됐습니다: $($process.Id)" }
        }
        Start-Sleep -Milliseconds 250
    }
    $states | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $probeRunPath "$Label-timeout.json") -Encoding utf8
    throw "단계 제한 시간 초과: $Label"
}

# 로비 프로브와 개인 상태 프로브는 명령 파일이 다르다(peer-N / status-N). 둘 다 쓴다.
function Send-LobbyCommand([int[]]$Indexes, [string]$Action) {
    $script:commandSequence++
    foreach ($index in $Indexes) {
        @{ sequence = $commandSequence; action = $Action } | ConvertTo-Json -Compress |
            Set-Content -LiteralPath (Join-Path $probeRunPath "peer-$index.command.json") -Encoding utf8
    }
}

function Send-StatusCommand([int]$Index, [string]$Action, [string]$Label = '', [int]$Actor = 0) {
    $script:commandSequence++
    @{ sequence = $commandSequence; action = $Action; label = $Label; actor = $Actor } | ConvertTo-Json -Compress |
        Set-Content -LiteralPath (Join-Path $probeRunPath "status-$Index.command.json") -Encoding utf8
    return $commandSequence
}

function Get-Thief($States) { return $States | Where-Object { $_.peer -eq $thiefPeer } }
function Get-HostState($States) { return $States | Where-Object { $_.peer -eq $hostPeer } }

try {
    foreach ($index in $peerIndexes) {
        $arguments = @('-batchmode', '-nographics', '-logFile', ('"{0}"' -f (Join-Path $probeRunPath "peer-$index.log")),
            '-getoutPeerRun', ('"{0}"' -f $probeRunPath), '-getoutPeerId', "$index")
        $peerProcesses += Start-Process -FilePath $probeExecutable -ArgumentList $arguments -WindowStyle Hidden -PassThru
    }

    # 1) 로비까지 — BootstrapPeerProbe 가 방을 만들고 입장시킨다(명령 없이 자동).
    Wait-Lobby '01-connected' {
        param($s)
        @($s | Where-Object { $_.inLobby -and $_.count -eq $peerIndexes.Count }).Count -eq $peerIndexes.Count
    } 150

    Send-LobbyCommand $peerIndexes 'roles'
    Wait-Lobby '02-roles' {
        param($s)
        @($s | Where-Object { $_.sequence -ne $commandSequence }).Count -eq 0
    } 45

    Send-LobbyCommand $peerIndexes 'ready'
    Wait-Lobby '03-all-ready' {
        param($s)
        @($s | Where-Object { -not $_.allReady -or $_.sequence -ne $commandSequence }).Count -eq 0
    } 45

    # 2) 경기 시작 — 알약 런타임은 Game Main 씬에만 선다.
    Send-StatusCommand $hostPeer 'start' | Out-Null
    $states = Wait-Phase '04-match-started' {
        param($s)
        @($s | Where-Object { $_.phaseReady -and $_.viewExists -and $_.runtimes -eq 1 }).Count -eq $peerIndexes.Count
    } 120

    $thief = Get-Thief $states
    if ($thief.role -ne 'Thief') { throw "peer $thiefPeer 의 역할이 Thief 가 아닙니다: $($thief.role)" }
    $thiefActor = $thief.self
    if (-not $thiefActor) { throw '도둑 배우 번호를 못 읽었습니다.' }

    if (-not $thief.feed.ready) { throw '도둑 피어의 ActorStatusFeed 가 준비되지 않았습니다.' }
    if ($thief.pill.visible) { throw '경기 시작 직후인데 알약이 이미 떠 있습니다.' }
    Save-Checkpoint '05-clean-start' $states

    # 2-b) 준비 60초를 기다린다. TrapActivationRule 은 경과가 음수면
    #      PreparationLocked 로 발동을 거부한다 — 설계대로다. 그걸 몰라 누르면
    #      함정은 서 있는데 triggers 가 0 으로 남는다(2026-09-22 실측).
    Wait-Phase '06-intrusion' {
        param($s)
        @($s | Where-Object { $_.phase -eq 'Intrusion' -and $_.elapsed -ge 0 }).Count -eq $peerIndexes.Count
    } 150

    # 3) 함정마다 — 세우고, 무장을 기다리고, 발동시키고, 알약을 읽는다.
    foreach ($trap in $Traps) {
        $want = $expected[$trap]
        if (-not $want) { throw "기대값 표에 없는 함정: $trap" }

        Send-StatusCommand $hostPeer 'place' $trap $thiefActor | Out-Null
        Wait-Phase "04-$trap-placed" {
            param($s)
            $h = Get-HostState $s
            @($h.traps | Where-Object { $_.kind -eq $trap }).Count -ge 1 -and $h.sequence -eq $commandSequence
        } 30

        # 무장 시간은 함정마다 다르다 — 상태에서 armed 가 참이 될 때까지 기다린다.
        Wait-Phase "05-$trap-armed" {
            param($s)
            $h = Get-HostState $s
            @($h.traps | Where-Object { $_.kind -eq $trap -and $_.armed }).Count -ge 1
        } 45

        # 사건 번호를 적어 둔다 — 발동 뒤 이 번호가 올라야 새 상태다.
        $beforeCount = (Get-Thief (Read-PeerStates)).observed.episodes
        Send-StatusCommand $hostPeer 'trigger' '' $thiefActor | Out-Null

        # 발동의 증거는 도둑 알약이지 Host 의 TriggerCount 가 아니다 — 그쪽은 복제 지연에
        # 흔들려 이미 뜬 알약을 두고 헛기다렸다(2026-09-22). 사건이 오르는 것으로 본다.

        # 알약은 짧게 뜬다(레고 0.3초). 순간 표본이 아니라 프로브가 걸어 둔 사건(observed)을 읽는다.
        $states = Wait-Phase "07-$trap-pill" {
            param($s)
            (Get-Thief $s).observed.episodes -gt $beforeCount
        } 20

        $t = Get-Thief $states
        $seen = $t.observed
        Send-StatusCommand $thiefPeer 'capture' "trap-$trap" | Out-Null
        Start-Sleep -Milliseconds 700

        # 4) 판정 — 기대와 다르면 기록만 하고 계속한다(한 함정 때문에 나머지를 못 보면 손해다).
        $problems = @()
        if ($seen.kind -ne 'Disabled') { $problems += "상태 $($seen.kind) (기대 Disabled)" }
        if ($seen.cause -ne "Trap$trap") { $problems += "원인 $($seen.cause) (기대 Trap$trap)" }
        if ($seen.remainingMax -le 0) { $problems += '남은 시간이 오지 않음 (!625 회귀)' }
        elseif ([Math]::Abs($seen.remainingMax - $want.seconds) -gt 0.35) {
            $problems += "남은 시간 $($seen.remainingMax) (기대 ~$($want.seconds))"
        }
        # 알약 그림·문구는 뜨는 순간을 잡았을 때만 잰다 — 못 잡은 것을 실패로 읽지 않는다.
        if ($seen.sawPill) {
            if ($seen.pill.icon -ne $want.icon) { $problems += "아이콘 $($seen.pill.icon) (기대 $($want.icon))" }
            if ($seen.pill.cause -ne $want.cause) { $problems += "문구 '$($seen.pill.cause)' (기대 '$($want.cause)')" }
            if ($seen.pill.label -ne '행동 불가') { $problems += "이름 '$($seen.pill.label)' (기대 '행동 불가')" }
        }

        $hostTriggers = @((Get-HostState $states).traps | Where-Object { $_.kind -eq $trap } | ForEach-Object { $_.triggers })
        $findings += @{
            trap = $trap; ok = ($problems.Count -eq 0); problems = $problems
            hostTriggers = $hostTriggers
            sawPill = [bool]$seen.sawPill
            icon = $(if ($seen.sawPill) { $seen.pill.icon } else { '' })
            pillCause = $(if ($seen.sawPill) { $seen.pill.cause } else { '' })
            kind = $seen.kind; cause = $seen.cause; remainingMax = $seen.remainingMax
        }
        if ($problems.Count -eq 0) {
            $shown = $(if ($seen.sawPill) { "$($seen.pill.icon) / $($seen.pill.cause)" } else { '알약 순간 미포착' })
            Write-Host "PASS $trap - $($seen.cause) / $($seen.remainingMax)s / $shown"
        }
        else { Write-Host "FAIL $trap - $($problems -join '; ')" }

        # 다음 함정 전에 상태가 풀리기를 기다린다 — 겹치면 어느 원인인지 갈리지 않는다.
        Wait-Phase "08-$trap-cleared" { param($s) (Get-Thief $s).feed.kind -eq 'None' } 20
    }

    # 5) 다섯 갈래가 서로 다른 아이콘이었나 — 이 검증의 핵심 주장.
    $causes = @($findings | ForEach-Object { $_.cause })
    if (@($causes | Select-Object -Unique).Count -ne $causes.Count) {
        throw "함정별 원인이 겹칩니다: $($causes -join ', ')"
    }
    $icons = @($findings | Where-Object { $_.sawPill } | ForEach-Object { $_.icon })
    if ($icons.Count -gt 1 -and @($icons | Select-Object -Unique).Count -ne $icons.Count) {
        throw "함정별 아이콘이 겹칩니다: $($icons -join ', ')"
    }

    if (-not $KeepEnglish) {
        Send-StatusCommand $thiefPeer 'english' | Out-Null
        Start-Sleep -Seconds 1
        Send-StatusCommand $thiefPeer 'capture' 'english' | Out-Null
        Start-Sleep -Milliseconds 700
    }

    if (@($findings | Where-Object { -not $_.ok }).Count -gt 0) {
        throw "함정별 기대와 다른 항목이 있습니다 — summary.json 의 findings 를 보세요."
    }
    Write-Host '함정별 원인 표시·타이머 실경기 검증 통과.'
}
catch {
    $runFailure = $_.Exception.Message
    Write-Host "FAIL $runFailure"
}
finally {
    foreach ($index in $peerIndexes) { Send-StatusCommand $index 'quit' | Out-Null }
    $cleanupUntil = [DateTime]::UtcNow.AddSeconds(15)
    while ([DateTime]::UtcNow -lt $cleanupUntil -and @($peerProcesses | Where-Object { -not $_.HasExited }).Count -gt 0) {
        Start-Sleep -Milliseconds 250
    }
    foreach ($process in $peerProcesses) {
        if (-not $process.HasExited) {
            $identity = Get-CimInstance Win32_Process -Filter "ProcessId = $($process.Id)"
            if ($identity.ExecutablePath -eq $probeExecutable -and $identity.CommandLine.Contains($probeRunPath)) {
                Stop-Process -Id $process.Id
                if (-not $runFailure) { $runFailure = '정상 종료 제한 시간을 넘겨 시험 프로세스만 종료했습니다.' }
            }
        }
    }
    # 이 시험이 만든 일회성 방 코드만 지운다. 검증 결과·로그·캡처는 보존한다.
    $secretPath = Join-Path $probeRunPath 'session.secret'
    if (Test-Path -LiteralPath $secretPath) { Remove-Item -LiteralPath $secretPath }
    @{
        traps = $Traps; passed = [string]::IsNullOrEmpty($runFailure); failure = $runFailure
        checkpoints = $checkpoints; findings = $findings
        processes = @($peerProcesses | ForEach-Object {
            @{ pid = $_.Id; exited = $_.HasExited; exitCode = $(if ($_.HasExited) { $_.ExitCode } else { $null }) } })
    } | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $probeRunPath 'summary.json') -Encoding utf8
}
if ($runFailure) { exit 1 }
exit 0
