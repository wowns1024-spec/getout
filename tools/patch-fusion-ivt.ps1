<#
  Fusion.Runtime.dll 에 InternalsVisibleTo 를 추가한다.

  왜 필요한가
  ───────────
  Fusion 위빙이 [Rpc] 메서드 맨 앞에 이 호출을 심는다.

      call Fusion.NetworkBehaviourUtils::CheckInvokeRpc(NetworkBehaviour)

  그런데 그 메서드는 Fusion.Runtime 의 internal 이고, Fusion.Runtime 의
  InternalsVisibleTo 목록에 우리 어셈블리가 없다. 그래서 RPC 를 실제로
  보내는 순간 MethodAccessException 이 난다. 에디터·빌드 모두에서 난다.

  위빙 도우미 중 RPC 관련 3개(CheckInvokeRpc / NotifyRpcError /
  ShouldNotifyRpcError)만 internal 이고 나머지는 전부 public 이다.

  시도했다가 안 된 것
  ───────────────────
  [assembly: IgnoresAccessChecksTo] : 유니티 Mono 가 이 특성을 보지 않는다
  IL2CPP 전환                        : 에디터는 언제나 Mono 라 해결이 안 된다

  주의
  ────
  Fusion 을 업그레이드하면 DLL 이 덮어써져 이 패치가 사라진다.
  그때 이 스크립트를 다시 돌리면 된다. 이미 적용돼 있으면 건너뛴다.

  실행 전에 유니티를 반드시 닫을 것. 열려 있으면 DLL 이 잠겨 실패한다.

  2026-08-27, S15P21E101-73
#>

$ErrorActionPreference = 'Stop'

$repo    = Split-Path $PSScriptRoot -Parent
$asmDir  = Join-Path $repo 'SSAFYE101\Assets\Photon\Fusion\Assemblies'
$backup  = 'C:\ssafy\fusion-backup'

# 위빙 대상 어셈블리 전부. NetworkProjectConfig.fusion 의 AssembliesToWeave 와 같아야 한다.
$friends = @(
    'GetOut.Network',
    'GetOut.Player',
    'GetOut.Interaction.Network',
    'Assembly-CSharp',
    'Assembly-CSharp-firstpass'
)

# 빌드 종류에 따라 Fusion 이 바꿔 끼우므로 세 개를 모두 고친다.
$targets = @(
    'Fusion.Runtime.dll',
    'Debug\Fusion.Runtime.dll.debug',
    'Release\Fusion.Runtime.dll.release'
)

$cecil = Get-ChildItem -Path (Join-Path $repo 'SSAFYE101\Library\PackageCache') -Filter 'Mono.Cecil.dll' -Recurse -ErrorAction SilentlyContinue |
         Select-Object -First 1
if (-not $cecil) { throw 'Mono.Cecil.dll 을 못 찾았다. 유니티를 한 번 열어 패키지를 받게 한 뒤 다시 실행할 것.' }
Add-Type -Path $cecil.FullName

# Cecil 은 저장할 때 참조 어셈블리를 해석해야 한다(Photon.Realtime 등).
# 경로를 안 주면 "Failed to resolve assembly" 로 실패한다.
$unityMgd = Get-ChildItem 'C:\Program Files\Unity\Hub\Editor' -Directory -ErrorAction SilentlyContinue |
            Sort-Object Name -Descending |
            ForEach-Object { Join-Path $_.FullName 'Editor\Data\Managed\UnityEngine' } |
            Where-Object { Test-Path $_ } | Select-Object -First 1
$searchDirs = @($asmDir, (Join-Path $repo 'SSAFYE101\Library\ScriptAssemblies'), $unityMgd) |
              Where-Object { $_ -and (Test-Path $_) }
Write-Host "참조 검색 경로: $($searchDirs -join ' | ')"

if (-not (Test-Path $backup)) { New-Item -ItemType Directory -Path $backup | Out-Null }

foreach ($rel in $targets) {
    $path = Join-Path $asmDir $rel
    if (-not (Test-Path $path)) { Write-Host "건너뜀 (없음)  $rel"; continue }

    # 백업은 한 번만. 이미 있으면 그게 진짜 원본이므로 덮어쓰지 않는다.
    $bak = Join-Path $backup ((Split-Path $rel -Leaf) + '.orig')
    if (-not (Test-Path $bak)) { Copy-Item $path $bak; Write-Host "백업함        $bak" }

    # 파일을 잠그지 않도록 메모리로 읽는다.
    $res = New-Object Mono.Cecil.DefaultAssemblyResolver
    foreach ($d in $searchDirs) { $res.AddSearchDirectory($d) }
    $rp = New-Object Mono.Cecil.ReaderParameters
    $rp.AssemblyResolver = $res
    $bytes  = [System.IO.File]::ReadAllBytes($path)
    $stream = New-Object System.IO.MemoryStream(,$bytes)
    $asm    = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($stream, $rp)
    $module = $asm.MainModule

    $existing = @($asm.CustomAttributes |
        Where-Object { $_.AttributeType.Name -eq 'InternalsVisibleToAttribute' } |
        ForEach-Object { $_.ConstructorArguments[0].Value })

    $missing = @($friends | Where-Object { $existing -notcontains $_ })
    if ($missing.Count -eq 0) { Write-Host "이미 적용됨    $rel"; $asm.Dispose(); continue }

    # corlib 참조는 새로 만들지 않고 이미 있는 InternalsVisibleTo 특성의 것을 그대로 쓴다.
    # 새로 넣으면 대상 프레임워크와 어긋난 참조가 생길 수 있다.
    $sample = $asm.CustomAttributes | Where-Object { $_.AttributeType.Name -eq 'InternalsVisibleToAttribute' } | Select-Object -First 1
    if (-not $sample) { throw "$rel : 기준으로 삼을 InternalsVisibleTo 가 하나도 없다. 수동 확인 필요." }
    $ctor = $sample.Constructor

    foreach ($name in $missing) {
        $attr = New-Object Mono.Cecil.CustomAttribute($ctor)
        $arg  = New-Object Mono.Cecil.CustomAttributeArgument($module.TypeSystem.String, $name)
        $attr.ConstructorArguments.Add($arg)
        $asm.CustomAttributes.Add($attr)
    }

    $out = New-Object System.IO.MemoryStream
    $asm.Write($out)
    $asm.Dispose()
    [System.IO.File]::WriteAllBytes($path, $out.ToArray())
    Write-Host "패치함        $rel   (+ $($missing -join ', '))"
}

Write-Host ''
Write-Host '완료. 유니티를 다시 열면 반영된다.'
