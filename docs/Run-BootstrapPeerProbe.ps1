param(
    [Parameter(Mandatory = $true)][string]$Executable,
    [Parameter(Mandatory = $true)][string]$RunDirectory,
    [ValidateSet(2, 5)][int]$Peers = 2,
    [switch]$HostLeavesFirst
)

$ErrorActionPreference = 'Stop'
$probeExecutable = (Resolve-Path -LiteralPath $Executable).Path
$probeRunPath = [IO.Path]::GetFullPath($RunDirectory)
if (Test-Path -LiteralPath $probeRunPath) { throw '기존 결과를 보존하기 위해 새 실행 폴더를 지정하세요.' }
New-Item -ItemType Directory -Path $probeRunPath | Out-Null
$peerProcesses = @()
$checkpoints = @()
$commandSequence = 0
$runFailure = $null
$peerIndexes = @(0..($Peers - 1))

function Read-PeerStates {
    $states = @()
    foreach ($index in $peerIndexes) {
        $path = Join-Path $probeRunPath "peer-$index.state.json"
        if (-not (Test-Path -LiteralPath $path)) { return @() }
        try { $states += Get-Content -LiteralPath $path -Raw | ConvertFrom-Json }
        catch { return @() } # 플레이어가 JSON을 쓰는 순간에는 다음 폴링에서 재시도한다.
    }
    return $states
}

function Save-Checkpoint([string]$Label, $States) {
    $script:checkpoints += $Label
    $States | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $probeRunPath "$Label.json") -Encoding utf8
    Write-Host "PASS $Label"
}

function Wait-Phase([string]$Label, [scriptblock]$Check, [int]$Timeout = 45) {
    $until = [DateTime]::UtcNow.AddSeconds($Timeout)
    while ([DateTime]::UtcNow -lt $until) {
        $states = @(Read-PeerStates)
        if ($states.Count -eq $Peers) {
            foreach ($state in $states) { if ($state.error) { throw "peer $($state.peer): $($state.error)" } }
            if (& $Check $states) {
                Save-Checkpoint $Label $states
                return $states
            }
        }
        foreach ($process in $peerProcesses) {
            if ($process.HasExited) { throw "시험 중 프로세스가 종료됐습니다: $($process.Id)" }
        }
        Start-Sleep -Milliseconds 250
    }
    $states | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $probeRunPath "$Label-timeout.json") -Encoding utf8
    throw "단계 제한 시간 초과: $Label"
}

function Send-Command([int[]]$Indexes, [string]$Action) {
    $script:commandSequence++
    foreach ($index in $Indexes) {
        @{ sequence = $commandSequence; action = $Action } | ConvertTo-Json -Compress |
            Set-Content -LiteralPath (Join-Path $probeRunPath "peer-$index.command.json") -Encoding utf8
    }
}

function Test-ConsistentLobby($States, [int]$Expected) {
    if (@($States | Where-Object {
        -not $_.inLobby -or $_.count -ne $Expected -or $_.max -ne 5 -or
        $_.uiControllers -ne 1 -or $_.localPreview -or -not $_.uiRoomMatches -or
        -not $_.uiCountMatches -or $_.uiMarkers -ne $Expected -or $_.phase -ne 'Waiting' -or
        $_.players.Count -ne $Expected -or @($_.players | Where-Object host).Count -ne 1 -or
        @($_.players | Where-Object self).Count -ne 1
    }).Count -ne 0) { return $false }
    if (@($States.roomHash | Select-Object -Unique).Count -ne 1) { return $false }
    if (@($States.rosterHash | Select-Object -Unique).Count -ne 1) { return $false }
    $selfIds = @($States | ForEach-Object { ($_.players | Where-Object self).id })
    return @($selfIds | Select-Object -Unique).Count -eq $States.Count
}

try {
    foreach ($index in $peerIndexes) {
        $arguments = @('-batchmode', '-nographics', '-logFile', ('"{0}"' -f (Join-Path $probeRunPath "peer-$index.log")),
            '-getoutPeerRun', ('"{0}"' -f $probeRunPath), '-getoutPeerId', "$index")
        $peerProcesses += Start-Process -FilePath $probeExecutable -ArgumentList $arguments -WindowStyle Hidden -PassThru
    }
    $states = Wait-Phase '01-connected' { param($s) Test-ConsistentLobby $s $Peers } 90
    if (-not ($states[0].players | Where-Object self).host) { throw 'peer 0이 Host가 아닙니다.' }
    if (@($states | Where-Object { $_.canStart -or $_.uiStartEnabled }).Count -ne 0) { throw '준비 전 시작 권한이 열렸습니다.' }

    Send-Command $peerIndexes 'roles'
    $states = Wait-Phase '02-roles' {
        param($s)
        (Test-ConsistentLobby $s $Peers) -and
        @($s | Where-Object { $_.sequence -ne $commandSequence }).Count -eq 0 -and
        @($s[0].players | Where-Object { ($_.host -and $_.role -ne 'Homeowner') -or (-not $_.host -and $_.role -ne 'Thief') }).Count -eq 0
    }

    Send-Command $peerIndexes 'ready'
    $states = Wait-Phase '03-all-ready' {
        param($s)
        (Test-ConsistentLobby $s $Peers) -and @($s | Where-Object { -not $_.allReady -or $_.sequence -ne $commandSequence }).Count -eq 0 -and
        @($s[0].players | Where-Object { $_.ready -ne 'Ready' }).Count -eq 0 -and
        @($s | Where-Object { $_.uiRoleEnabled -or $_.uiStartEnabled -ne $_.canStart -or $_.canStart -ne ($Peers -eq 5 -and $_.peer -eq 0) }).Count -eq 0
    }

    Send-Command @($Peers - 1) 'unready'
    $states = Wait-Phase '04-client-unready' {
        param($s)
        (Test-ConsistentLobby $s $Peers) -and @($s | Where-Object { $_.allReady -or $_.canStart -or $_.uiStartEnabled }).Count -eq 0 -and
        @($s[0].players | Where-Object { $_.ready -eq 'Waiting' }).Count -eq 1
    }
    Send-Command @($Peers - 1) 'ready'
    $states = Wait-Phase '05-ready-restored' {
        param($s)
        (Test-ConsistentLobby $s $Peers) -and @($s | Where-Object { -not $_.allReady -or $_.canStart -ne ($Peers -eq 5 -and $_.peer -eq 0) }).Count -eq 0
    }

    if (-not $HostLeavesFirst) {
        Send-Command @($Peers - 1) 'leave'
        $states = Wait-Phase '06-client-left' {
            param($s)
            $remaining = @($s | Where-Object { $_.peer -ne ($Peers - 1) })
            (Test-ConsistentLobby $remaining ($Peers - 1)) -and -not $s[$Peers - 1].inLobby -and
            $s[$Peers - 1].exitReason -eq 'SelfLeft' -and @($remaining | Where-Object canStart).Count -eq 0
        }
    }
    Send-Command @(0) 'leave'
    $states = Wait-Phase '07-host-disconnected' {
        param($s)
        @($s | Where-Object { $_.inLobby -or -not $_.sessionReady }).Count -eq 0
    }
    $affectedClients = @($states | Where-Object { $_.peer -gt 0 -and ($HostLeavesFirst -or $_.peer -lt ($Peers - 1)) })
    if (@($affectedClients | Where-Object { $_.exitReason -ne 'HostLeft' }).Count -ne 0) {
        $reasons = ($affectedClients | ForEach-Object { "peer$($_.peer)=$($_.exitReason)" }) -join ','
        throw "Host 이탈 사유 계약 불일치: $reasons (기대 HostLeft)"
    }
    Save-Checkpoint '08-host-left-reason' $states
    Write-Host '접속/동기화/이탈 검사 통과. 이탈 후 메뉴 복구는 별도 결함으로 기록합니다.'
}
catch {
    $runFailure = $_.Exception.Message
    Write-Host "FAIL $runFailure"
}
finally {
    Send-Command $peerIndexes 'quit'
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
        if ($process.HasExited -and $process.ExitCode -ne 0 -and -not $runFailure) {
            $runFailure = "시험 프로세스의 종료 코드가 0이 아닙니다: $($process.Id)=$($process.ExitCode)"
        }
    }
    # 새 실행 폴더 안에서 이 시험이 생성한 일회성 방 코드만 삭제한다. 검증 결과/로그는 보존한다.
    $secretPath = Join-Path $probeRunPath 'session.secret'
    if (Test-Path -LiteralPath $secretPath) { Remove-Item -LiteralPath $secretPath }
    @{
        peers = $Peers; hostLeavesFirst = [bool]$HostLeavesFirst; passed = [string]::IsNullOrEmpty($runFailure); failure = $runFailure
        checkpoints = $checkpoints; knownSeparateIssue = '세션 종료 후 메뉴 씬 복구 누락'
        processes = @($peerProcesses | ForEach-Object { @{ pid = $_.Id; exited = $_.HasExited; exitCode = $(if ($_.HasExited) { $_.ExitCode } else { $null }) } })
    } | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $probeRunPath 'summary.json') -Encoding utf8
}
if ($runFailure) { exit 1 }
exit 0
