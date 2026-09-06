# Interaction 인수인계: 2026-09-06 세션

작성일: 2026-09-06. 담당: J3 Interaction(박강원, git author `pkw`/`kw`). 브랜치: `feat/S15P21E101-TBD-interaction-review-fixes`.

## 결론

- Interaction/dev(9/4, 220까지)에서 분기한 브랜치에 **리뷰 반영 13건**(`067e852ee`)과 **손 선택(숫자키·함정 휠, A안)**(`9632c41ce`)이 로컬 커밋으로 올라가 있다. push 전이다.
- 컴파일 선행 조건으로 `origin/Network/dev`(216·202)를 이 브랜치에 병합했다(`9f381b9f7`). 그 전에는 Interaction/dev 자체도 Safe Mode(에러 15건)였다.
- 작업 트리에 Unity가 만든 미커밋 변경이 남아 있다: `Packages/manifest.json`·`packages-lock.json`(MCP for Unity 패키지 추가), `ProjectSettings/ProjectSettings.asset`, `ShaderGraphSettings.asset`, ProBuilder `Settings.json`. MCP 패키지를 팀에 공유할지는 결정이 필요하고, 나머지는 줄바꿈·설정 잡음이라 커밋하지 않았다.
- 병합 후 트리(리뷰 커밋 포함)는 Unity가 Safe Mode를 벗어나며 **컴파일 통과**했다(14:06, Editor.log 에러 0). 손 선택 커밋도 **컴파일 통과**했다(15:06 재컴파일, 에러·경고 0, `GetOut.Interaction*.dll`에 `HandSelection`·`HeldSlotState`·`RpcHoldTrap`·`HandSelectionTests` 포함 확인). **EditMode 820/820 통과**(15:09, 기존 790 + Network/dev 16 + 신규 14, 실패 0). 결과 파일 `%LOCALAPPDATA%Low\DefaultCompany\SSAFYE101\TestResults.xml`.
- 티켓 번호가 없어 브랜치·커밋에 `TBD` 자리표시가 들어 있다. Jira Task를 만든 뒤 이름을 고쳐 push하고 Interaction/dev로 MR을 올린다.

## 이 세션에서 한 일 (시간순)

1. 이전 세션(9/5 21:40~9/6 01:41) 기록을 훑어 상태를 복원했다. 로컬에 세션은 하나뿐이고 압축 1회.
2. Unity Safe Mode 원인을 Editor.log에서 찾았다. `NetworkServices`에 `MatchParticipants`(202)·`RegisterSpectatorTargetCheck`·`NotifySpectatorTargetsChanged`(216)가 없어서다. 5종 중 3종은 리뷰 커밋이 아니라 Interaction/dev에 이미 들어간 220이 원인이다.
3. `origin/Network/dev`를 병합했다(충돌 0, 18파일). 이 브랜치의 MR에는 Network/dev 커밋 12개가 함께 실린다.
4. 리뷰 커밋 `067e852ee`의 diff를 리뷰 원문 13건과 대조했다. 전부 반영돼 있고, diff가 참조하는 메서드·필드·enum 30여 개가 실제 존재하고 시그니처가 맞는지 확인했다(정적 대조, 컴파일 아님).
5. 키 배정을 다시 정했다(아래 "결정"). 우클릭 순환 설치 모드는 폐기했다.
6. Interaction 쪽 손 선택을 구현했다(아래 "코드 변경").
7. 환경: Unity 6000.3.22f1·6000.6.0f1 설치 확인, MCP for Unity 패키지 URL 정정, uv 설치, Claude Code CLI 설치(경로 아래).

## 결정 사항

### 키 배치 (A안, 2026-09-06 확정)

| 키 | 동작 | 비고 |
| --- | --- | --- |
| 1 | 기본 무기(마취총·테이저) 손에 | 지급 전이면 EmptySlot |
| 2 | 자유 칸 장비 손에 | 도구(빠루·락픽·가위)도 들 수 있으나 좌클릭은 NoWeapon |
| 3·4 | 예약 | 일반 칸이 늘면 배정. 지금은 EmptySlot |
| G 길게 | 함정 휠, 떼면 확정 → 손에 함정 | **G 짧게 탭은 하지 않는다**(사용자 결정) |
| Q | 드롭·하차·보따리 내려놓기 | 현재 인풋 에셋은 Drop이 G에 묶여 있음 → Q로 옮겨야 함 |
| E | 상호작용 | 함정 설치 진입에는 쓰지 않는다 |
| 좌클릭 | 손에 함정이면 설치 확정, 무기면 공격 | |
| 우클릭 | 설치 진행 중이면 취소, 아니면 함정 집어넣기(기본 무기로) | |

- **A안**: 함정을 꺼내면(손에 들면) 그 순간이 설치 미리보기(설치 모드)다. E 진입 단계가 없다. B안(꺼낸 뒤 E로 진입)은 문·금고와 E가 충돌해 폐기.
- Tab은 쓰지 않는다. 장비 휠도 없다. 도둑은 자유 칸이 하나라 휠이 과하다.
- "손에 든 것"은 좌클릭의 뜻만 가른다. E 계열 도구(빠루·락픽·가위·케이블타이)는 손과 무관하게 지금처럼 E로 쓴다.
- 손이 함정에서 떠나거나 종류가 바뀌면 진행 중이던 설치는 취소된다. 자유 칸을 떨구면 기본 무기로, 든 함정 종류가 떨어지면 다음 보유 종류로, 다 떨어지면 기본 무기로 자동 복귀한다.

### 인벤토리 현황 (코드 기준)

일반 칸 2(`_generalSlots = 2`), 기본 무기 고정 1 → 자유 1. 돈보따리 별도 슬롯. 함정 별도 슬롯 `_trapMaxCarried = 28`(문서는 아직 4). 케이블타이 별도 스택 4.

## 코드 변경 (이 세션)

### 손 선택 커밋

- 신규 `Interaction/HandSlot.cs` — `enum HandSlot : byte { BasicWeapon, FreeSlot, Trap }`.
- 신규 `Interaction/HandSelection.cs` — 순수 규칙 4개: `TrySelectSlot`(숫자키), `CanHoldTrap`(휠 결과), `Revalidate`(재고 변화 뒤 복귀), `TryGetHeldWeapon`(좌클릭 무기).
- 신규 `Interaction/Tests/HandSelectionTests.cs` — 14건.
- `Interaction/InputDenyReason.cs` — `EmptySlot` 추가(맨 뒤 append).
- `Interaction/EquipmentInventory.cs` — `TryGetActiveWeapon` 삭제(손 기준으로 대체).
- `Interaction/TrapSelection.cs` — 역할이 "우클릭 순환"에서 "재고 소진 뒤 다음 종류"로 바뀜. 테스트 7건 그대로 유효.
- `Interaction/Network/InteractionInputRelay.cs`
  - `[Networked] HeldSlotState`·`HeldTrapKindState` 복제. HUD는 `HeldSlot`·`HeldTrapKind`를 읽는다.
  - 숫자키 비트는 **로컬 상수** `Slot1Button = 6`(Slot1~4 = 6~9). Network 계약 v1.2가 붙으면 enum으로 교체.
  - `RequestHoldSlot(int)`·`RequestHoldTrap(TrapKind)` — 입력 권한자가 부르는 공개 입구, RPC로 Host에 간다. 함정 휠 UI가 부를 자리이고, Player 비트가 오기 전까지 숫자키 검증도 이 길로 한다.
  - 매 Host 틱 `RevalidateHand()`. 우클릭은 `HandleAltFire()`.
- `Interaction/Network/NetworkTrapPlacementAuthority.cs` — `IsTrapModeActive`·`SelectedKind`·`HostCycleTrapMode`·`TryGetKindToPlace` 삭제. 배치 판정과 2초 타이머만 남았다.

### 리뷰 반영 커밋 `067e852ee` (9/6 00:38, 이전 세션)

설치 모드(이번에 폐기)·클라 은닉·E 가로채기·기절 연쇄·좌석 끈·피격 취소·벽 드롭·디스폰 뗌 차단·규칙 지연 생성·간격 0.5·시계 없음 −1·빠루 이중 호출·주석, 프리팹 레고 배수 0.7. 상세는 커밋 메시지와 이 문서 이전 세션 기록.

## 다른 파트에 요청할 것

| 파트 | 요청 | 근거 |
| --- | --- | --- |
| Network | `PlayerInputButton`에 `Slot1 = 6, Slot2 = 7, Slot3 = 8, Slot4 = 9, TrapWheel = 10` append (계약 v1.2) | 129 때와 같은 문법. Interaction은 6~9만 읽고 10은 UI용 |
| Player(J2) | 인풋 에셋: 1~4 → Slot1~4, G → TrapWheel, **Drop을 G에서 Q로**. `PlayerInputAdapter.Set` 5줄 | 1·2가 지금 Previous·Next에 묶여 있으나 쓰는 곳 없음 |
| Player(J2) | 아바타 프리팹에 `InteractionInputRelay`·`NetworkRestraintAuthority`·`NetworkTrapPlacementAuthority` 부착 | 9/2 요청, 아직 미반영. 없으면 E·Q·클릭 전부 무반응 |
| UI | 로비의 `Overlay_TrapRadialWheel`(G 홀드, 뗌 확정)을 인게임 HUD로 이식. 뗌 순간 `InteractionInputRelay.RequestHoldTrap(kind)` 호출. 손 표시는 `HeldSlot`·`HeldTrapKind` | `LobbyUiViewFactory.BuildRadialWheel` |
| Network | 216(Network/dev)을 Network/main → main으로 승격 | Interaction/dev가 220으로 216에 의존. 승격 전엔 dev가 컴파일 안 됨 |
| Level | 씬에 `TrapSurface` 0개, `PlayerSpawnPoint` 0개 | 사이트 소스가 붙어도 설치할 표면이 없음 |

## 검증 방법

1. Unity 6000.3.22f1로 `SSAFYE101` 열기. Safe Mode가 뜨면 Safe Mode 선택 후 재컴파일을 기다린다(병합 뒤라 통과해야 정상).
2. Test Runner → EditMode 전체. 신규 `HandSelectionTests` 14건, `TrapSelectionTests` 7건 포함.
3. 배치 모드로 돌리려면(Unity 닫은 상태):
   ```
   "C:\Program Files\Unity\Hub\Editor\6000.3.22f1\Editor\Unity.exe" -batchmode -nographics -projectPath C:\Users\User\Desktop\S15P21E101\SSAFYE101 -runTests -testPlatform EditMode -testResults C:\Temp\editmode.xml -logFile C:\Temp\unity.log
   ```
4. 플레이 검증은 Player 비트가 오기 전이라 `RequestHoldSlot`·`RequestHoldTrap`을 에디터 스크립트나 임시 키로 불러 손 복제와 좌클릭 분기를 본다. 사이트 소스가 스텁이라 설치 시작은 여전히 `NoPlacementSite`로 거부된다.

## 남은 일 (우선순위)

1. 컴파일·EditMode 확인 → 실패분 수정.
2. Jira Task 생성(에픽 S15P21E101-3) → 브랜치·커밋 메시지의 TBD 교체 → push → Interaction/dev로 MR.
3. Network 계약 v1.2 요청, Player 바인딩 요청, UI 휠 이식 요청(위 표).
4. `ITrapSiteSource` 실물(바닥·벽·문틀 법선 분류 안은 9/5 세션 기록 참고).
5. GAME_RULES 개정: 함정 비소모, 도둑 간 근접 유효, 소지 한도 28, 문 종속 함정 제외, 키 배치 A안.

## 환경 메모

- 이 PC의 `HOME`이 `C:\Users\User\AppData\Roaming\SPB_Data`로 잡혀 있다. Git Bash의 `.gitconfig`·`.ssh`가 거기 있으니 바꾸지 말 것.
- Claude Code CLI: `C:\Users\User\AppData\Roaming\SPB_Data\.local\bin\claude.exe` (2.1.263). 사용자 PATH에 추가함.
- uv: `C:\Users\User\.local\bin\uv.exe`.
- MCP for Unity 패키지 URL: `https://github.com/CoplayDev/unity-mcp.git?path=/MCPForUnity#v10.0.0`. 설치 후 Window → MCP for Unity → Configure All Detected Clients, Claude 앱 재시작.
- Editor.log: `C:\Users\User\AppData\Local\Unity\Editor\Editor.log`.
- GitLab·Jira는 SSAFY SSO 뒤라 브라우저 로그인이 필요. MR 목록은 `git ls-remote origin 'refs/merge-requests/*/head'`로 대신 볼 수 있다.
