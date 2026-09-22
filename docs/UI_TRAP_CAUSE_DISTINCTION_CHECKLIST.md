# 함정별 피격 원인 표시 — 행동 불가 다섯 갈래 구분

## 무엇이었나
- `IncapacitationKind.Disabled`(행동 불가)로 오는 길이 **다섯**인데 화면은 하나였다.
  - 테이저건 3초 / 레고 0.3초 / 주먹 기계 0.9초 / 밀가루 포대 1초 / 바운스 천장 박치기 1초
  - 전부 같은 알약(`status-taser` 전기 아이콘 + 「행동 불가」)에 같은 전기 테두리 VFX.
- 원인 값(`IncapacitationCause`)은 **이미 네트워크로 오고 있었으나**, 함정은 전부 `Trap` 하나로 뭉쳐 있었고
  UI는 그마저 **수면 진입 1.1초**에서만 그렸다 — 행동 불가에는 원인 줄이 나갈 경로가 없었다.

## 결정 (사용자, 2026-09-21)
- **표시 시간: 지속 내내.** 2줄 알약 — 1줄 상태 이름+남은시간, 2줄 원인. 레고 0.3초도 뜨는 동안 원인이 보인다.
  (진입 1.1초 창으로 끊으면 레고 0.3초·주먹 0.9초는 아무것도 못 읽는다.)
- **아이콘: 함정별 교체.** 설치 바퀴가 이미 쓰는 `trap-*` 아이콘 재사용 — 새 아트 없음. 테이저만 `status-taser` 유지.
- 가장자리 VFX 분기는 **이번 범위 아님**(신규 아트 필요).

## 커밋·MR (2026-09-22) — 셋으로 갈라 올림, 전부 대상 `UX/UI/dev`
> 기점은 `origin/UX/UI/dev` = `98c378e44`. 세 브랜치는 **파일이 겹치지 않아** 병합 순서가 자유롭다.

| MR | 브랜치 / 커밋 | 내용 | 규모 |
|---|---|---|---|
| [!623](https://lab.ssafy.com/s15-metaverse-game-sub1/S15P21E101/-/merge_requests/623) | `feat/uxui-trap-cause-distinction` · `de1298150` | 함정별 피격 원인 표시 | 23파일 |
| [!624](https://lab.ssafy.com/s15-metaverse-game-sub1/S15P21E101/-/merge_requests/624) | `fix/uxui-lobby-validator-practice-range` · `e053d55cd` | 로비 가드 — 하네스 36개 복구 | 1파일 |
| [!625](https://lab.ssafy.com/s15-metaverse-game-sub1/S15P21E101/-/merge_requests/625) | `fix/uxui-incapacitation-timer` · `303b00cab` | 행동 불가·수면 타이머 복구 | 5파일 |

- `glab`/`gh` 가 없어 **push option**(`merge_request.create`)으로 push와 동시에 생성했다.
  단일 커밋이라 제목·설명은 커밋 본문이 그대로 들어간다.
- ⚠️ **push option 은 개행을 못 담는다**(`fatal: push options must not have new line characters`).
  그래서 MR 설명을 따로 못 넣었고 커밋 본문 자동 채움에 맡겼다.
- **!624 는 다른 둘과 무관하게 먼저 병합할 값이 있다** — 하네스 36개와 배치 빌드 5종이 막혀 있다.
- 병합은 [[gitlab-mr-via-user-chrome]] 대로 사용자 Chrome 에서. 대상 브랜치가 `UX/UI/dev` 로 잡혔는지 확인할 것.

## 코드 변경 (완료)
### Interaction
- [x] `Interaction/IncapacitationCause.cs` — 맨 뒤에 4칸 append. `Trap`은 **칸 없는 함정의 폴백으로 남김**.
      `TrapLego=5, TrapPunch=6, TrapFlour=7, TrapBounce=8` (복제 바이트라 순서가 계약)
- [x] `Interaction/TrapCauseMapping.cs` (신규) — `TrapKind → IncapacitationCause` 대응 한 자리.
      바나나·슬라임·붕괴는 행동 불가를 걸지 않아 칸이 없고, 칸 없는 종류는 `Trap`으로 떨어진다.
- [x] `Interaction/Network/NetworkPlacedTrapAuthority.cs` — 원인 기록 2곳이 `Kind`로 적는다.
      `HostApplyStatus`(레고·주먹·밀가루) / `ApplyLaunchStun`(바운스 천장 박치기)

### UI
- [x] `UI/PersonalStatusMapping.cs` — `ShowCause` 추가. **행동 불가 + 원인 Known 일 때만 참.**
      수면(진입이 이미 말함)·기절·포박은 승인 시안대로 원인 줄 없음.
- [x] `UI/PersonalStatusIcons.cs` (신규) — 아이콘 표 한 자리. 상태가 기본을 정하고 **행동 불가일 때만** 원인이 덮는다.
- [x] `UI/PersonalStatusHudSnapshot.cs` — `ShowCause`, `IconName` 추가 (아이콘 선택을 공급자 소유로 이동)
- [x] `UI/NetworkPersonalStatusSource.cs` — 새 원인 4종 키 매핑, `Cause`/`IconName` 공급, `Same()` 비교에 포함
- [x] `UI/PersonalStatusHudView.cs` — 2줄 레이아웃(`tall`), 두 줄 중 넓은 쪽이 알약 너비 결정,
      타이머를 상태 이름과 같은 줄에 정렬, `AccessibleText`에 원인 포함
- [x] `UI/PersonalStatusTextKeys.cs` — `CauseTrapLego/Punch/Flour/Bounce` 추가
- [x] `UI/Editor/PersonalStatusLocalizationSetup.cs` — 한/영 문구 4쌍 추가

### 문구 (한/영)
| 원인 | 한국어 | English |
|---|---|---|
| 테이저건 | 테이저건 피격 | Taser hit |
| 레고 | 레고 밟음 | Stepped on bricks |
| 주먹 기계 | 주먹 기계 작동 | Punched by a wall trap |
| 밀가루 포대 | 밀가루 포대 명중 | Hit by a flour sack |
| 바운스 | 천장에 부딪힘 | Slammed into the ceiling |
| (칸 없는 함정) | 함정 작동 | Trap triggered |

> 어투를 「무엇이 어떻게 했다」로 맞췄다 — 「피격」은 맞힌 사람이 있는 무기 쪽 어투라
> 밟거나 걸린 함정에 붙지 않는다. 바운스는 **밟은 것이 아니라 천장에 부딪힌 것**이 기절의 원인이다.

### 에셋 (완료 — 생성해서 본 저장소에 반영함)
- [x] `Assets/UI/Resources/UI/PersonalStatusShared.asset` — 키 9 → **13**
- [x] `Assets/UI/Resources/UI/PersonalStatusKo.asset` — 항목 9 → **13**
- [x] `Assets/UI/Resources/UI/PersonalStatusEn.asset` — 항목 9 → **13**
- 생성 방법: `-executeMethod GetOut.UI.Editor.PersonalStatusLocalizationSetup.Prepare` (기존 번역 덮어쓰지 않음)

## 테스트 (완료)
- [x] `Interaction/Tests/TrapCauseMappingTests.cs` (신규, +.meta) — 대응·고유성·폴백·**원인 번호 계약 고정**
- [x] `UI/Tests/PersonalStatusMappingTests.cs` — 지속 원인 줄 5건 추가
- [x] **Unity EditMode 31/31 통과** (`C:/w-ui-0918`, Unity 6000.3.22f1, 컴파일 오류 0)
      → 뷰·소스·에디터 하네스까지 전부 컴파일됨을 확인
- [x] 순수 C# 31/31 통과 (dotnet, 참고용 선검증)

## 곁가지로 고친 것 ② — 행동 불가 타이머가 제품에서 아예 안 떴다
> 사용자 질문(「왜 전부 1.8초냐」)에서 드러남. **살리기로 결정(사용자, 2026-09-21).**
- **증상:** 테이저·함정 4종 = 다섯 갈래 전부 알약에 **숫자가 없었다.** 캡처의 「1.8초」는
  `PersonalStatusHudCheck` 의 고정 픽스처 값이라 제품과 무관했다.
- **원인:** `InteractionInputRelay.SyncActorStatus` 가 `TryGetKnockoutRemaining` 을 읽는데,
  `PlayerHealthController` 의 그 메서드는 `kind != KnockedOut` 이면 거짓을 준다.
  → `ActorStatusState.HasRemaining` 거짓 → `hasTimer` 거짓 → 타이머 영구 비표시.
  (UI 는 이미 그릴 준비가 돼 있었다 — 테이저용 노란색 스타일까지 있다.)
- **⚠️ 그 메서드를 넓히면 안 된다.** 이름과 달리 **케이블타이 규칙의 판정식**이다 —
  `CableTieRestrainRule` 69·94행, `NetworkRestraintAuthority` 122·134행이 「기절했는가」로 쓴다.
  넓히면 **테이저 맞은 도둑을 포박**할 수 있게 된다.
- **고친 방식:** 판정용은 그대로 두고 **표시용 질의를 따로** 냈다.
  - `Core/IIncapacitationQuery.cs` — `TryGetIncapacitationRemaining(out float)` 추가 (구현체는 하나뿐)
  - `Player/PlayerHealthController.cs` — 구현. 종류가 None 만 아니면 답한다.
  - `Interaction/Network/InteractionInputRelay.cs` — 표시 피드가 새 질의를 읽는다
  - `Interaction/ActorStatusState.cs` — `HasRemaining` 주석 갱신
  - `Tests/EditMode/HealthCalculatorTests.cs` — 전제(모든 종류에 ccDuration 이 적힌다) 3건 고정
- 데이터는 원래 있었다 — `HealthCalculator.ApplyIncapacitation` 이 종류와 무관하게
  `ccDuration`/`timeSinceCc` 를 적는다. 막혀 있던 건 **내주는 입구 하나**였다.

## 팩트체크 — 실제 값 (InteractionSystems.prefab 직렬화 + WeaponSettings, 2026-09-21 대조)
| 맞은 것 | 상태 | 지속 | 그 외 |
|---|---|---|---|
| 테이저건 | Disabled | **3.0초** (하드코딩) | 돈보따리 즉시 드롭 |
| 레고(블럭) | Disabled | **0.3초** | 이동 70% 3초, 피해 5 |
| 주먹 기계 | Disabled | **0.9초** | 넉백 6m(벽 법선), 피해 10 |
| 밀가루 포대 | Disabled | **1.0초** | 피해 10, 구름 15초(시야) |
| 점프대(천장) | Disabled | **1.0초** | 발사 12m/s, 피해 15, 천장 없으면 무효 |
| 마취총 | Asleep | **5.0초** | 돈보따리 드롭 |
| 슬라임 | 없음 | — | 이동 50% 1.5초 갱신 |
| 바나나 | 없음 | — | 넉백 6m |
| 낙하함정 | 없음 | — | 바닥 붕괴(월드) |
| 프라이팬 / 야구방망이 | 없음 | — | 피해 25 / 35, 넉백 1m / 3m |

> `Game Main.unity` 와 `MatchHudGameProbe.unity` 가 같은 프리팹을 쓰므로 위 값이 제품 값이다.
> 로비(연습장) 인스턴스도 동일. 하네스 캡처의 남은 시간은 이제 이 표를 그대로 쓴다.

## 곁가지로 고친 것 ① — `LobbySceneValidator` (하네스 36개가 막혀 있었다)
> 캡처를 뽑으려다 발견. **이 브랜치에서 같이 고치기로 결정(사용자, 2026-09-21).**
- **증상:** `PersonalStatusHudCheck.RunBatch` 가 Play 진입 전에 즉사.
  `InvalidOperationException: Lobby 씬에 UI 소유권 밖의 네트워크 컴포넌트가 있습니다: LobbyInteractionSystems: Fusion.NetworkObject`
- **원인:** `4516386b0` 「[S15P21E101-463] 대기방을 연습장으로 — 로비에서 무한탄창 사격」(2026-09-18)이
  로비 씬에 복제 개체를 들였는데, 로비의 NetworkObject 를 금지하던 가드를 같이 고치지 않았다.
- **영향 범위:** `BootstrapSceneSetup.ValidateEntryScene` → `LobbySceneValidator.ValidateLobbyScene` 을 타는
  **Editor 하네스 36개 전부** + 배치 빌드(`UiIntegrationBuild`, `BootstrapPeerBuild`, `CombatHealthPeerBuild`,
  `TrapWheelPeerBuild`, `UiPreferencesWindowsBuild`). 2026-09-18 이후 UI 검수·빌드 게이트가 통째로 멈춰 있었다.
- **고친 방식:** `UI/Editor/LobbySceneValidator.cs`
  - `NetworkRunner`·`NetworkServices` 는 **예외 없이 금지 유지** — Bootstrap 소유 단일 개체라, 로비에 또 있으면
    그것이 이 가드가 원래 잡으려던 사고다.
  - `NetworkObject` 는 **`LobbyPracticeIssuer` 를 단 노드에서만 허용.**
    오브젝트 이름(`"LobbyInteractionSystems"`) 문자열이 아니라 **타입**으로 가른다 — 이름을 바꾸면
    조용히 통과하거나 조용히 막히기 때문.
- ⚠️ **성격이 다른 변경이 한 MR에 섞인다.** 리뷰어에게 따로 짚어 주거나, 커밋을 갈라 두는 편이 좋다.

## 검수 하네스 (코드는 완료, 실행은 남음)
- [x] `UI/Editor/PersonalStatusHudCheck.cs` — 캡처 케이스 6종 추가
      (`taser-cause`, `trap-lego`, `trap-punch`, `trap-flour`, `trap-bounce`, `trap-unknown`)
      + 「행동 불가 다섯 갈래가 서로 다른 아이콘」 / 「칸 없는 함정은 전기 그림」 / 원인 줄 표시·원문 보존 검사
- [x] **`PersonalStatusHudCheck.RunBatch` 실행 완료** — `[UI-373] PASS 1592 checks, 132 captures`
      (한/영 × 22케이스 × 3해상도). `-batchmode`, `-nographics`·`-quit` 제외(GPU 렌더 필요).
      → `docs/ui_ux/S373_review/captures/` 132장 + `checks.txt`
      → 리뷰용 대조 시트: `docs/ui_ux/S373_review/trap-cause-pills-ko.png`, `...-en-1440.png`
- [x] 캡처 확인 — 다섯 갈래가 아이콘·문구 모두 갈린다. 영어 최장 문구("Slammed into the ceiling")도
      1440 에서 넘치지 않는다(알약 폭이 두 줄 중 긴 쪽에 맞춰 늘어남). 하네스가 넘침·경계도 자동 검사.

## Play 검증 — 피어 프로브 (2026-09-22 추가)
오프라인 하네스는 스냅샷을 주입한다. 그래서 **Host 판정 → 원인 장부 → 복제 → 피드 → 알약**
사슬이 한 번도 검증되지 않았다. 그 사슬만 보는 프로브를 만들었다.

| 파일 | 역할 |
|---|---|
| `Assets/Scripts/UI/PersonalStatusPeerProbe.cs` | 관찰·자극. `GETOUT_UI_STATUS_PEER && DEVELOPMENT_BUILD` 로 잠김 |
| `Assets/Scripts/UI/Editor/PersonalStatusPeerBuild.cs` | 전용 Development 빌드(로비 프로브 define 도 같이 넣는다) |
| `docs/Run-PersonalStatusPeerProbe.ps1` | 피어 2개 구동·판정·요약 |

**설계에서 지킨 것**
- **자극은 제품 입구로.** 함정 실물을 실제로 스폰하고 `HostReportOverlap` 으로 발동시킨다 →
  `TrapActivationRule` · `HostApplyStatus` 가 실제로 돌고 그 안의 `TrapCauseMapping` 이 검증 대상이 된다.
  원인을 프로브가 만들어 넣으면 검증하려던 그 줄을 건너뛴다.
- **설치 조작은 흉내 내지 않는다.** 조준·2초 홀드·표면 판정은 이 검증 대상이 아니다. 장부 기록 +
  실물 스폰으로 **설치 완료 시점의 상태**만 만든다(제품 완료 경로가 하는 것과 같은 둘).
- **알약은 렌더된 것을 읽는다.** 스냅샷이 아니라 화면에 선 TMP 글자와 RawImage 텍스처 이름이다.
- **어셈블리 경계를 넘지 않는다.** `GetOut.UI` 는 Fusion·`Interaction.Network` 를 참조하지 않는다 —
  그 단절이 `ActorStatusFeed` 가 존재하는 이유다. 검증 도구 때문에 참조를 늘리지 않고
  `CombatHealthPeerProbe` 처럼 이름으로 찾는다.

**쓰는 법**
```
$env:GETOUT_UI_STATUS_BUILD = 'C:\empty\dir'
Unity.exe -batchmode -nographics -quit -projectPath <warm>\SSAFYE101 `
  -executeMethod GetOut.UI.Editor.PersonalStatusPeerBuild.RunBatch -logFile <build.log>

.\docs\Run-PersonalStatusPeerProbe.ps1 -Executable C:\empty\dir\GetOutStatusProbe.exe `
                                        -RunDirectory C:\runs\status-0922
```

**프로브가 판정하는 것** (함정마다)
- 아이콘 텍스처 이름이 `trap-*` 로 갈리는가 (`status-taser` 면 분기 실패)
- 둘째 줄 원인 문구가 기대와 같은가
- 상태 이름이 「행동 불가」인가
- **남은 시간이 오는가** — 안 오면 !625 회귀
- 피드의 원인이 `TrapLego`/`TrapPunch`/… 인가
- 마지막에 **아이콘이 전부 서로 다른가**

### 실행 결과 (2026-09-22) — **사슬 검증 통과, 3회 재현**
실제 Photon 방, 피어 2개(집주인 host / 도둑), 실제 경기에서 레고를 발동시킨 순간
**도둑 피어의 알약에 그려진 것**:

| 실행 | 상태 | 원인 | 남은시간 | 아이콘 | 알약 문구 |
|---|---|---|---|---|---|
| 8차 | Disabled | **TrapLego** | 0.269 | `trap-lego-blocks-v6` | 행동 불가 / 레고 밟음 |
| 9차 | Disabled | **TrapLego** | 0.238 | `trap-lego-blocks-v6` | 행동 불가 / 레고 밟음 |
| 10차 | Disabled | **TrapLego** | 0.238 | `trap-lego-blocks-v6` | 행동 불가 / 레고 밟음 |

원본: `docs/ui_ux/S373_review/trap-cause-play-evidence.json`

이것이 증명하는 것:
- `HostReportOverlap` → `TrapActivationRule` → `HostApplyStatus` → **`TrapCauseMapping.CauseOf(Lego)`** 가 실제로 돌았다.
- 원인이 `Trap` 이 아니라 **`TrapLego`** 로 복제돼 도둑 피드까지 왔다 (!623).
- 아이콘이 전기(`status-taser`)가 아니라 **레고 그림**이었다 (!623).
- **남은 시간이 실제로 렌더됐다** — 내 변경 전이면 `hasRemaining` 이 거짓이라 숫자가 아예 없었다 (!625).
- 접근성 문구까지 붙었다: `행동 불가 0.0초 레고 밟음`

### 가는 길에 알아낸 것 (제품 쪽, 버그 아님)
- **준비 60초 동안은 함정이 발동하지 않는다.** `TrapActivationRule` 이 경과 음수를
  `PreparationLocked` 로 거부한다 — 설계대로다. 경기 시작 직후에 밟게 한 첫 시나리오가 틀렸다.
- **씬 핸들은 음수다**(실측 -1102502203). `-1` 을 「못 찾음」 표시로 쓰면 멀쩡한 씬이 걸러진다.
- **PowerShell 5.1 은 BOM 없는 UTF-8 을 ANSI 로 읽는다.** `.ps1` 은 BOM 을 붙여야 한글 비교가 산다.
- **PowerShell 의 `.count` 는 내장 멤버와 충돌한다.** JSON 필드를 `count` 로 두면
  `1 -gt 1` 을 비교하며 영영 기다린다 — 그래서 `episodes` 로 이름을 바꿨다.
- **짧은 상태는 매 프레임 + LateUpdate 로 봐야 잡힌다.** 0.2초 폴링으로는 0.3초짜리가 빠지고,
  같은 프레임 Update 에서 읽으면 알약 갱신 전 화면을 본다.

### ⚠️ 알려진 결함 — 구동 스크립트가 아직 초록이 아니다
- **프로브는 진실을 정확히 기록한다.** 위 표가 그 기록이다. 흔들리는 것은 구동 스크립트의
  체크포인트 게이트다 — 실행마다 다른 단계에서 멈춘다(무장 / Host `TriggerCount` 복제 /
  상태 파일 읽기 경합).
- **근본 원인:** 프로브가 Host 자극(`Runner.Spawn`, `HostReportOverlap`)을 **Fusion 틱이 아니라
  `Update()` 에서** 부른다. 제품의 설치 완료 경로는 `FixedUpdateNetwork` 안에서 스폰한다.
- **제대로 고치려면** 자극을 네트워크 틱 안으로 옮겨야 한다 — `GetOut.Interaction.Network` 에
  작은 `NetworkBehaviour` 를 하나 두고 프로브가 요청만 거는 구조. 설계 변경이라 별건으로 남긴다.
- **지금 쓰는 법:** 실행 뒤 `status-1.state.json` 의 `observed` 를 직접 읽으면 판정이 된다.
  「자동 초록/빨강」이 아직 아닐 뿐 증거는 남는다.

**한계 — 알고 남김**
- **바운스는 기본 목록에서 뺐다.** 그 기절은 밟는 순간이 아니라 머리가 천장에 닿을 때 걸린다
  (`ApplyLaunchStun`). 도둑 위에 천장이 있어야 알약이 뜨므로 `-IncludeBounce` 로만 넣는다.
- **레고 0.3초는 놓칠 수 있다.** 폴링이 0.2초라 알약이 뜬 순간을 놓치면 피드로만 확인된다.
- Photon 클라우드에 실제 접속한다 — 내 변경과 무관한 이유로 실패할 수 있다.
- 조준·홀드·표면 판정, 실제 밟기 동작은 검증하지 않는다.

## 남은 일
- [ ] **시안 확인 (디자인 판단 — 사용자):** 캡처를 보면 다섯이 확실히 갈리고 읽힌다. 다만 남는 것:
      - `trap-*-model` 은 **컬러 모델 렌더**, `status-taser` 는 **납작한 노란 글리프** — 한 자리에 두 화풍.
      - **밀가루 포대**가 제일 약하다. 베이지색이라 남색 알약 위에서 대비가 낮다.
      - **주먹 기계**는 회색 벽판 + 빨간 장갑이라 32px 에서 형태가 뭉친다.
      - 그대로 갈지, 트랩 아이콘을 단색 실루엣으로 통일할지(`LobbyIconSilhouette.shader` 가 이미 있다) 결정 필요.
- [ ] Play 확인: 레고·주먹·밀가루·바운스를 실제로 맞아 원인 줄·아이콘이 각각 다르게 뜨는지.
      특히 **레고 0.3초**가 읽히는 길이인지(안 읽히면 표시 최소 시간을 별도로 논의).
- [ ] 커밋 → push option MR → `UX/UI/dev`
- [ ] 승격 MR `UX/UI/dev` → `UX/UI/main` (Delete source branch 해제·squash 해제)

## 이번 범위 밖 (알고 남김)
- **가장자리 VFX는 여전히 전기 하나** — 함정별로 나누려면 `status-vfx-*` 신규 아트가 필요하다.
- **기절(케이블타이) 원인 줄 없음** — `IncapacitationCause.CableTie` 값은 오고 있고 문구도 있으나,
  승인 시안에 원인 줄이 없어 그리지 않는다. 켜려면 `PersonalStatusMapping`의 `showCause` 조건 한 줄.
- **슬라임·낙하함정·바나나는 여전히 HUD 표시 0** — 행동 불가를 걸지 않아 알약 자체가 안 뜬다.
  둔화(`moveSpeedMultiplier`)를 그리는 UI가 아예 없는 것은 별건.
- **근접 무기(야구방망이·프라이팬)는 체력바만** — 상태이상이 없어 이 축에 올라오지 않는다.

## 캡처 커밋 범위 — 미정
- `RunBatch` 산출물은 **132장 / 125MB**. `*.png` 는 LFS 대상(`.gitattributes`)이라 통째로 넣으면 비싸다.
- 저장소 관례는 **전량이 아니라 추린 것**이다: `S297_review` 30장, `S397_bindings_review` 18장.
  반대로 `S373_review`·`S362_preview_review`·`verify_0920` 은 **아예 추적하지 않는다**(로컬 검토물).
- 결정 필요: ① 대조 시트 2장 + `checks.txt` 만(≈0.6MB) ② + 신규 6케이스 한/영 1920 12장(≈11MB) ③ 전량 ④ 미커밋.

## 참고
- 검증 워크트리: `C:/w-ui-0918` (수정 파일 13개가 내용 동일해 오버레이 가능했음). 실행 후 원복 완료.
  단, Unity가 그 워크트리의 미추적 빌드 산출물 `AddressableAssetsData/link.xml(.meta)` 2개를 정리했다(추적 파일 영향 없음).
