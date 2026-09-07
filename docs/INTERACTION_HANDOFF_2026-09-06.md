# Interaction 인수인계: 2026-09-06 세션

작성일: 2026-09-06. 담당: J3 Interaction(박강원, git author `pkw`/`kw`). 브랜치: `fix/S15P21E101-225-interaction-review-fixes`.

## 다음 세션 시작하기

첫 메시지로 이렇게만 치면 됩니다:

> **인수인계 문서와 메모리 읽고, 다중 아바타 하네스부터 시작해 4단계까지 다 해. 1·2단계 커밋하고, 해야 하면 커밋을 하고 해.**

**9/6 밤 확정 순서 1~4가 전부 끝났다(9/7 새벽, `test/integration-0906`에 커밋 4개).** 1·2 조준층·십자선 `81facad0c`, 두께 캐스트 가림 수정 `7add493a1`, 4 금고 RPC 3종 `4628c1cf3`, 3 다중 아바타 하네스 `832150306`. EditMode **898/898**, 하네스 시나리오 A~G **45/45 PASS**. 아래 "다중 아바타 하네스 세션"·"금고 미니게임 RPC 세션" 절 참조.

남은 것(순서 밖): **정식 반영 완료(9/7 오전)** — MR !174가 Interaction/dev에 병합된 뒤(a0bf3a944) origin/Interaction/dev에서 `feat/S15P21E101-230-aim-layer-safe-minigame`을 파서 이 문서의 Interaction 커밋 14개를 체리픽(충돌 0)하고, Jira Task **230**(조준층·십자선·가림 수정) **232**(금고 미니게임 Host 판정·조회) **233**(근접 사거리·함정 준비 잠금)을 만들어 커밋의 TBD를 교체해 push했다(**231 다중 아바타 하네스는 에디터 전용 검증 도구라 MR에서 제외** — `test/integration-0906`에만 있다). **MR !185 → Interaction/dev**(https://lab.ssafy.com/s15-metaverse-game-sub1/S15P21E101/-/merge_requests/185). 병합 뒤 Task 230~233을 완료로 전환. worktree `C:/Users/User/Desktop/S15P21E101-wt`(이 브랜치), Unity 작업 트리는 `test/integration-0906`(TBD 메시지 그대로, 실험용). 남은 것: 타 파트 요청 표 전달(UI·Sound·Player·Network·Level), GAME_RULES 개정, 준비 구역 논의.

**결정 안건(새로, 9/7 새벽)**
1. ~~근접 손맛 — 좁힐지 결정 대기~~ → **사용자 확정(9/7): 총 사거리 2m 정도, 야구방망이는 더 길게.** 반영 커밋 `c59639cdf`: 근접 사거리를 **공격자 원점 → 상대 원점 거리**로 재정의(다른 규칙의 유효 거리와 같은 잣대)하고 무기별로 나눴다 — `WeaponSettings.FryingPanReach` 2.0 / `BaseballBatReach` 2.6(임시, 컨텍스트 `_fryingPanReach`·`_baseballBatReach`). 사거리 밖의 몸은 근접 목록에서 빠진다(십자선 중립). 두께 0.5(옆 ±1.0m)는 그대로. 하네스 B4가 두 무기 사거리를 실측한다.
2. ~~금고 2단계 자물쇠의 hit 판정은 클라이언트가 한다 — Host 판정으로 옮길지~~ → **사용자 확정(9/7): Host 판정.** 반영 커밋 `3e9fe6c6e` — 2·3단계는 스페이스바(Jump 비트) 입력, 바는 Host 틱에 묶인 삼각파(`SafeLockBar`). 아래 "금고 미니게임 RPC 세션" 절.
3. 이 PC의 에디터 설정 `ScriptCompilationDuringPlay`를 1(Recompile After Finished Playing)로 바꿔 두었다 — 플레이 중 재컴파일이 Fusion 러너를 전부 죽인다. **사용자 9/7: 그대로 둔다.** 되돌리려면 Edit → Preferences → General → Script Changes While Playing.
4. **숫자야구(1단계) 입력은 UI 버튼(키패드)** — 사용자 확정 9/7. 숫자키 1~4는 손 선택과 겹치므로 쓰지 않는다. Interaction 변경 없음(`RequestSafeDialGuess(문자열)` 그대로).
5. **함정은 준비 시간(본게임 시작 전 60초)에 발동하지 않는다** — 사용자 확정 9/7, 도둑 문 잠금과 같은 맥락("준비 시간에는 양측의 공격과 피해 판정을 비활성화한다"). `TrapActivationRule`이 본게임 경과 음수면 `TrapActivationDenyReason.PreparationLocked`로 거부하고 소모하지 않는다(본게임이 시작되면 그대로 터진다). 반영 커밋 `c59639cdf`, EditMode 2건 추가 → 911/911.

미결(논의만): 준비 시간에 집주인이 연 문으로 도둑 진입(준비 구역 물리 분리는 Level). 제외 확정: 문 종속 함정.

## 다중 아바타 하네스 세션 (9/7 새벽, 3단계 — 커밋 `832150306`)

Host(집주인) + 순수 Fusion 클라이언트 러너 2개(도둑 C1·C2)를 한 에디터에서 띄워 아바타 셋으로 실측했다. 코드는 `Assets/Scripts/Interaction/Harness/`(에디터 전용 어셈블리 `GetOut.Interaction.Harness`, 빌드에 안 들어간다).

| 조각 | 내용 |
| --- | --- |
| `MultiPeerHarness` | 프리미티브 — `StartClientAsync`(새 `NetworkRunner` + `HarnessClientCallbacks` + `NetworkSceneManagerDefault`, `StartGame(Client, 방 코드, Scene=로비)`), `InjectRole`(`_roleSnapshot` 리플렉션), `Teleport`/`LookAt`/`LookAtOffset`(Host 사본과 소유 클라 사본을 함께), `PressAsync`/`Hold`(시간 기준 누름), `GrantEquipment`(장부 직접 지급), `ForceIncapacitation`, `JumpMatchClock`(백엔드 시작 틱 되감기), `Denials`(정적 피드 캡처), `AimOf`(입력 권한자 사본의 `Aim`), `GroundAt`, `FindDoorNear`/`FindFirst<T>` |
| `HarnessInput`·`HarnessClientCallbacks` | 클라 피어의 입력 상태와 19개 콜백. `OnInput`이 `PlayerInputData`를 싣는다 |
| `HarnessWatcher` | 에디터 프레임마다 Host 사본 전원의 상태이상·속박·체력·큰 이동을 기록(수면 5초처럼 읽기 전에 끝나는 상태용) |
| `HarnessSession.StartAsync(n, 호스트 역할, 클라 역할)` | 로비 → `RequestCreateRoom` → 클라 n명 참가 → `LoadNetworkScene(2)` 직후 역할 주입 → 아바타 전원·경기 시계 대기 → Host 입력 결속 → 감시자 |
| `HarnessScenarios.StartAndRunAsync()` | A 원거리 · B 근접 · C 닫힌 문 · D 케이블타이 · E 가위 구조 · G 금고 RPC · F 자동차. `Report`에 PASS/FAIL/INFO |

실행: Bootstrap 씬에서 플레이 → MCP `execute_code`로 `GetOut.Interaction.Harness.HarnessScenarios.StartAndRunAsync(2)` → 3~4분 뒤 `HarnessScenarios.ReportText()`. **플레이 중 재컴파일이 일어나면 Fusion 러너가 전부 죽고 하네스 정적 상태가 초기화된다** — 에디터 설정 `ScriptCompilationDuringPlay`를 1(Recompile After Finished Playing)로 바꿔 두었다(EditorPrefs, 이 PC).

### 하네스를 만들며 알게 된 것(플랫폼 사실)

- 클라의 자기 아바타(입력 권한·예측)는 Host 쪽 순간이동을 곧바로 따라오지 않는다 — CharacterController 예측이 서버 보정을 되돌려 수 초 뒤 수렴. 그래서 Teleport/SetLook은 두 사본을 함께 움직인다. 원격 프록시(다른 피어의 아바타)는 즉시 따라온다.
- Fusion `OnInput`은 틱마다가 아니라 프레임마다 불린다(공급 횟수가 틱 수보다 많기도 적기도 했다). 누름 길이는 실시간으로 잰다. 클라 짧은 누름(2~6틱 상당)은 Host에 안 닿는 일이 잦고 10틱 이상은 확실했다 → 클라 누름 최소 12틱.
- 아바타의 `PlayerMovementController.Spawned`가 `NetworkServices.SetInputProvider`를 덮어쓴다 — 클라 아바타(싱글턴은 Host 것)도 덮어쓴다. 전원 스폰 뒤 다시 결속.
- 근접 구 캐스트의 `AimHit.Distance`는 구 중심 이동 거리(표면 거리가 아니다).
- 새 .cs를 Unity가 바쁠 때(플레이 직전) 쓰면 임포트만 되고 어셈블리 소스 목록에 안 들어가는 일이 있었다(HarnessScenarios) — 파일명을 바꿔 재임포트로 해결.

### 실측 결과

| 항목 | 결과 |
| --- | --- |
| A 원거리 | 집주인 마취총 십자선 6m 도둑 Valid → 발사 → C1 Asleep(전이 기록). 도둑 테이저 십자선(클라 사본) 집주인 Valid → 발사(클라 입력) → Host Disabled 3초. 사이에 선 C2가 첫 몸(가림). 사거리 25: 24m Valid / 27m None |
| B 근접(두께 0.5) | 1.5m 정면 Valid. **두께 실측** — 몸 거리 1.5m에서 상대 몸 중심의 옆으로 1.3m 비껴 봐도 Valid, 1.6m부터 None(중심선에서 약 ±1.0m = 캡슐 0.5 + 두께 0.5); 위/아래 ±2.0m까지 Valid(+2.5 None). **사거리(원점 간, 무기별 — 9/7 확정)**: 프라이팬 2.0 → 1.9m Valid · 2.1m None / 야구방망이 2.6 → 2.5m Valid · 2.7m None. (재정의 전 눈→구 중심 2.0m 기준으로는 몸 원점 3.1m까지 닿았다.) 휘두름 → 체력 −25(팬)/−35(방망이), 넉백 1.2~1.3m. 도둑 간 근접 Valid |
| C 닫힌 문 | **버그 발견·수정**: 문 0.9m 앞에서 근접 십자선 Valid·명중(체력 −25)이 났다 — 구 캐스트 `hit.distance`(구 중심 이동)와 중심 광선 거리를 그대로 비교해 문 뒤 0.5m 이내 몸이 문보다 가깝게 읽힘. `AimProbe.SurfaceDistance`(접점의 시선 투영)로 고친 뒤 0.9m·1.4m 모두 None·피해 없음. 집주인 E → 문 열림 → 열린 뒤 십자선은 문짝 위치에 따라 |
| D 케이블타이 | 기절 아닌 도둑에 집주인 E → NoTarget(후보 컷), 안 묶인 도둑에 도둑 E → NoTarget. 기절(ForceIncapacitation) → IsCandidateFor 참 → E 홀드 3초 → IsRestrained, 진행 복제(1.5초 시점 ≈1.6~1.7s), 케이블타이 1개 소모. 묶인 도둑에 마취총·테이저 십자선 Ineffective(클라는 복제 IsRestrained). 이미 묶인 도둑에 집주인 E → NoTarget |
| E 가위 구조 | 가위 없음 → HoldBegin:MissingEquipment. 가위 지급 → E 홀드 3초(클라 입력) → 해제, 가위 비소모 |
| G 금고 RPC(4단계) | E → 조작 권한, 우클릭 → 이탈, 재진입. 비권한자 추측·형식 불량 추측 무시(기록 0). 오답 → 기록 복제(3921 0S4B), 한 프레임 3건 → 1건(틱당 1건). 3미스 → BeepCount 1. 정답 → Lock. 자물쇠 미스 → Beep +1·연속 0, 4연속 → Open. 프레임마다 12탭 → 게이지 0.58(간격 6틱 규칙), 8틱 간격 3탭 → Opened, 돈보따리 OnGround, 권한 해제 |
| F 자동차 | 본게임 305초 점프 → 자동차 스폰. C1 E 탑승(조수석), C2 탑승. C2 출발 홀드 → NoDepartureAuthority. C1 출발 홀드 2초(클라 입력) → 출발, 경기 종료 AllOutcomesSettled, 둘 다 Escaped |

## 탈출 아바타 제거 (9/7 오후, GAME_RULES 222 개정 반영)

MR !176이 "탈출 완료 즉시 해당 캐릭터의 네트워크 월드 오브젝트를 제거한다 / 접속·`PlayerRef`·명부·개인 결과·통계는 유지 / 같은 경기 재스폰 차단"을 명시했다. **Network에 부를 API를 기다리지 않고 Interaction이 직접 구현했다** — 탈출 확정이 Interaction 몫이고, 이미 Host에서 `Runner.Despawn`을 쓰고 있다.

| 조각 | 내용 |
| --- | --- |
| `NetworkMatchAuthority.HostRemoveEscapedAvatar(actorId, delay)` | 하수구(`HostResolveSewerEscape`)·자동차(`HostResolveCarDeparture`, 좌석 전원) 확정 **뒤**에 부른다. 결과가 탈출(`Escaped`·`Victory`)인 배우만, 몸이 있으면 `Runner.Despawn`. 명부 밖(집주인)은 `TryGetOutcome`이 막고, 체포·이탈은 대상이 아니다(체포된 도둑은 맵에 남고 이탈자는 스포너가 이미 걷었다). |
| **시점 — 자동차는 연출 뒤**(사용자 지적 9/7) | 하수구는 즉시(구멍으로 내려간 뒤 `SewerLidView`가 1.5초 뒤 뚜껑을 닫는다). 자동차는 **주행 연출이 끝난 뒤** — `EscapeCarDepartureView.DepartSeconds`(공개 게터 추가, 씬 값 1초·기본값 4초) 동안 Host가 차를 앞으로 보내고 좌석 앵커가 차 뿌리 아래라 탑승자도 함께 간다. 즉시 내리면 **빈 차가 떠나는 그림**이 된다. 미룬 제거는 `_pendingAvatarRemovals`(배우, 내릴 틱)에 담아 `FixedUpdateNetwork`가 처리하고, 연출 시간의 정본은 뷰 하나다(두 곳이면 차와 사람이 따로 사라진다). 판정은 이 지연과 무관하다 — 개인 결과는 출발 확정 순간 이미 확정됐고 좌석도 "떠난 탑승자"로 넘어갔다. |
| 재스폰 차단 | **Network의 `PlayerSpawner.Despawn`을 부르지 않는다** — 그것은 자리 배정과 "이미 세웠다" 표시까지 지워 같은 판에 다시 스폰될 길을 연다. `Runner.Despawn`으로 몸만 내리면 스포너의 재스폰 경로(입장·씬 로드 완료)가 표시를 보고 스스로 건너뛰고, 다음 경기에서 씬이 다시 열릴 때는 표시가 비워져 정상 생성된다. |
| 관전 | 술어(`SpectatorTargetInstaller.CanSpectate`)는 이미 아바타 존재를 마지막 조건으로 본다 — 개정문의 "실제 관전할 아바타가 존재해야 한다"가 그대로 성립. 몸이 사라진 것은 이 어댑터의 복제값 변화가 아니라 알림이 안 나가므로 제거 직후 `NotifySpectatorTargetsChanged`를 한 번 민다. |
| 되돌리는 문 | `[SerializeField] _removeAvatarOnEscape`(기본 참). 관전 카메라(UI·Player)가 오기 전 탈출자 화면이 비는 것이 문제면 끈다. |

부작용 확인: 돈보따리 뷰(`MoneyBagCarryView.TryGetCarrier`)는 운반자 부재를 이미 처리하고, 반출된 뒤에는 `Carried`가 아니라 보이지 않는다. 스냅샷 프로브·상태이상 공급자도 아바타 부재를 "거리 무한대·상태 없음"으로 답한다.

실측(2피어 하네스, 9/7 오후): 도둑이 자동차 탑승 → 출발 홀드 2초 → 결과 `Escaped` → **출발 직후에는 아바타가 남아 있고(주행 연출 중)**, 연출이 끝나자 Host 사본·클라 사본 양쪽에서 사라졌다. 접속은 유지(`IsRunning` 참), 재스폰 없음, 경기 종료 `AllOutcomesSettled`. 하네스 F에 F4 검사(연출 중 남아 있음 → 연출 뒤 제거)를 넣었다. 3피어 전체 실행은 이 PC 메모리(8GB, 여유 500MB)에서 클라 두 개가 씬 전환 중 타임아웃 나 2피어로 좁혀 확인했다. EditMode 911/911.

**연출 중 무적(같이 잡은 버그, 사용자 지적 9/7)**: 몸이 남아 있는 동안 떠나는 차의 탈출자를 쏘거나 때릴 수 있었다 — 출발 순간 좌석 목록이 비워져(`CarSeats.TryMarkDeparted`) "탑승 중"도 아니라 넉백까지 들어갔고, 무기 규칙에는 "결과가 확정된 배우"를 거르는 문이 없었다(`PersonalOutcome`을 릴레이·무기 규칙 어디서도 읽지 않았다). 릴레이에 `IsOutOfMatch(player)`(복제된 개인 결과가 `Undetermined`가 아니면 참)를 두고 **원거리·근접 목록에서 그 몸을 아예 뺀다** — 대상도 가림도 아니라 총알이 지나간다(막힘으로 만들면 벽이 되어 더 나쁘다). E 후보(`CandidateOf`)에서도 뺀다. 복제값이라 Host 명중과 클라 십자선이 같은 답을 낸다. 실측: 탑승 전 `Valid` → 출발 직후(몸 남음) `None`, 발사해도 무변화.

**남은 배선**: 좌석 앵커에 탑승자를 붙이는 것은 Player 몫이라(뷰 주석 "Player가 붙여 둔 탑승자") 지금은 탑승자가 차를 따라가지 않는다 — 실측에서도 차만 5.9m 갔고 아바타는 승차 지점에 서 있었다. 붙는 순간 이 지연이 의미를 갖는다.

## 금고 미니게임 RPC 세션 (9/7 새벽, 4단계 — 커밋 `4628c1cf3` + Host 판정 `3e9fe6c6e`)

조작 방식(사용자 9/7): 1단계 다이얼 = 숫자야구(UI 문자열 입력), 2단계 자물쇠 = **스타포스형 타이밍 바**, 3단계 = **스페이스바 연타**. 판정은 전부 Host.

| 조각 | 내용 |
| --- | --- |
| 1단계 다이얼(RPC) | `InteractionInputRelay.RequestSafeDialGuess(string)`(입력 권한자) → `[Rpc(InputAuthority→StateAuthority)] RpcSafeDialGuess(NetworkString<_16>)` → Host가 `TryGetOperatedSafe`(컨텍스트 `Interactables`에서 `OperatorActorId == 배우`)로 금고를 찾아 `HostSubmitDialGuess`. 틱당 1건(`TryTakeMinigameRequestSlot`). 형식 가드 `SafeCrackingProgress.IsValidCode`(던지지 않는 판 — `ClassifyCode`를 `ValidateCode`와 공유). S/B는 Host가 정답과 비교. |
| 2·3단계(스페이스바 = Jump 비트) | 릴레이가 Jump 상승 에지를 **입력 틱과 함께** `NetworkSafeAuthority.HostPressMinigameKey(requester, tick)`로 배달(조작 중일 때만 — 아니면 점프는 Player 몫). 2단계: `SafeLockBar.Judge(pressTick, LockBarStartTick, TickRate, 설정, LockZoneCenter01)` — 바는 Host 틱에 묶인 삼각파(0→1→0, 주기 `_lockBarPeriodSeconds` 1.6s), 존 반폭 `_lockZoneHalfWidth01` 0.08, 허용 오차 `_lockPressToleranceTicks` 2. 시도마다(성공·실수·교대·재진입) 바 재출발 + 존 중심 새로 뽑음(스타포스). 3단계: `HostTapOpen` — 양 `_openTapAmount` 0.25(12탭 = 게이지 3.0), 간격 `_openTapMinIntervalTicks` 6(≈ 초당 10회, `SafeOpenTapRule`). 클라이언트가 보낸 판정 결과를 믿는 길은 없다. |
| 복제(전 피어) | `DialHistoryState`(`NetworkArray<long>` 32, `SafeDialHistoryCodec`으로 접음, 넘치면 오래된 것 버림)·`DialRecordCount`·`DialTotalGuessCount`·`DialMissCount`·`LockStreakState`·`BeepCount`(다이얼 3미스마다·자물쇠 미스마다 +1)·**`LockBarStartTick`·`LockZoneCenter01`**(+ 게터 `LockBarPeriodSeconds`·`LockZoneHalfWidth01`·`LockBarPosition01`). 읽기 `TryGetDialRecord(i)`. |
| 우클릭 | 조작 중이면 `HostRequestReleaseOperation`(설치 취소 다음, 함정 집어넣기 앞). |
| 코어 | `SafeLockBar`(Position01 삼각파·IsInZone 경계 포함·Judge 허용 오차·RandomZoneCenter), `SafeDialHistoryCodec`, `SafeOpenTapRule`, `SafeCrackingProgress.IsValidCode`. EditMode `SafeMinigameInputTests` 25 + `SafeLockBarTests` 11 → **909/909**. |

UI가 바를 그리는 법: 매 프레임 `SafeLockBar.Position01(Runner.Tick, safe.LockBarStartTick, Runner.TickRate, safe.LockBarPeriodSeconds)`(또는 `safe.LockBarPosition01`)로 마커 위치, 존은 `LockZoneCenter01 ± LockZoneHalfWidth01`. 입력은 스페이스바 그대로(Player 인풋의 Jump) — UI가 보낼 것은 없다. 권한자 아닌 입력·형식 불량 추측은 통지 없이 버린다(UI가 먼저 막는다).

하네스 실측(G, 도둑 C2 조작): 다중 아바타 하네스 절의 "실측 결과" 표 G행.

## 십자선 상태 노출 세션 (9/7 새벽, 커밋 `81facad0c`)

2단계의 Interaction 몫. 컴파일 에러·경고 0, **EditMode 873/873**(신규 5: `AimSelectionTests` 십자선 3, `WeaponUseRuleTests` 정적 파티 2). 결정 반영: **함정 감지 반경은 정의값이 아니라 프리팹 트리거값**(사용자 2026-09-07).

| 조각 | 내용 |
| --- | --- |
| `Network/AimState.cs` | UI가 읽는 십자선 상태 — `IsShown, HasInteractable(E 아이콘), HasWeapon, HeldWeapon, WeaponTarget(None/Valid/Ineffective = 중립/초록/빨강), TargetDistance, TargetActorId, AimPoint`. 릴레이 `Aim` 프로퍼티, 입력 권한자 피어의 `Render()`에서 매 프레임. 함정 손은 여전히 설치 어댑터 `Preview`. |
| 릴레이 | 컨텍스트·조준층을 모든 피어에서 잡는다. `[Networked] HeldWeaponKindState`(종류+1, 0 = 무기 아님 — `EquipmentKind`에 None이 없어서)·`HasHeldWeapon`·`HeldWeaponKind`, Host가 매 틱 `SyncHeldWeaponKind`. `TryResolveHit`이 Host면 장부, 클라면 복제 상태(속박 어댑터 `IsRestrained`, 탑승은 거짓 — 유효성엔 무관)를 읽고 정적 `WeaponUseRule.ResolveHit`으로 판정. 원거리·근접 선택을 `RangedPick`/`MeleePick`으로 뽑아 명중과 십자선이 같은 버퍼를 쓴다. |
| `WeaponUseRule.ResolveHit` 정적 공개 | `(in settings, weapon, attackerRole, victimRole, victimState, aboard, restrained)` — 인스턴스는 위임. |
| `AimCrosshair.Resolve`(코어) | 무기 십자선 규칙: pick이 있으면 그 유효성, 없으면 가림 안에 건너뛴 몸(Passable)이 있었으면 Ineffective, 아니면 None. `AimSelection.AnyPassableWithin` 추가. |
| `IsCandidateFor` 전 피어화 | 설치된 함정: `[Networked] OwnerActorId`(HostInitialize에서 장부값)로 답한다. 속박: Host는 장부, 클라는 씬 컨텍스트 역할·복제 `IsRestrained`·Player 복제 기절. 나머지(문·돈보따리·바닥 장비·금고·하수구·자동차)는 원래 전 피어. `IHostInteractable` 주석에 "모든 피어에서 답한다" 명시. |
| 프리팹 반경 | `NetworkTrapPlacementAuthority.DetectionRadiusFor(kind)` — `_placedTrapPrefabs`의 감지 트리거(`SphereCollider`, isTrigger) 반경×스케일, 종류별 캐시. `TrapSiteProbe.Measure/MeasureFacts`는 `float detectionRadius`를 받는다. 정의 `DetectionRadius`·컨텍스트 `_*DetectionRadius`는 후퇴값·완전성 검사로만 남고 주석에 명시. 프리팹 트리거가 없으면 경고 1회. |

플레이 실측(Host 1인): 문짝 중앙 조준 → `Aim`: interactable=True, hasWeapon=True(TranquilizerGun — 집주인 기본 무기, 복제값 1), target=None, aimPoint=문짝. 함정 손 → hasWeapon=False, 미리보기 반경 **0.54**(Lego 프리팹 트리거). 벽(+x 복도) 조준 → interactable=False, target=None. 거부 없음, 콘솔 에러 없음.

**UI 요청(추가)**: 십자선은 `InteractionInputRelay.Aim`(내 아바타)을 읽는다 — `HasInteractable`이면 E 아이콘, `HasWeapon`이면 `WeaponTarget`으로 색(None 중립·Valid 초록·Ineffective 빨강), `AimPoint`는 히트 마커 자리. 함정 손이면 `NetworkTrapPlacementAuthority.Preview`.

## 조준층 통일 세션 (9/6 밤 ~ 9/7 새벽, 커밋 `81facad0c`)

작업 트리는 `test/integration-0906` 위. 변경은 전부 Interaction 안(스크립트 11개 수정·6개 신규, 프리팹 2개). 컴파일 통과(22:57, 에러·경고 0), **EditMode 868/868**(기존 + `AimSelectionTests` 14 + `TrapPlacementRuleTests` 2). 정식 반영은 Interaction/dev(MR !174 병합 후) 또는 `fix/S15P21E101-225-…`에서 새 Task로.

### 만든 것

| 조각 | 내용 |
| --- | --- |
| `Network/AimProbe.cs` | 아바타 부착 조준층 — 눈(카메라, 비활성 포함)→시선 방향 광선/구 캐스트, 거리순, 자기 콜라이더 제외, 러너 물리 씬(조회 시점마다 `NetworkObject.Runner`/`GetRunnerForGameObject`). 프리팹에 없으면 릴레이·설치 어댑터가 `GetOrAttach`로 붙인다(J2 부착 불필요). |
| `AimSelection.cs`(코어) | 순수 규칙. `AimHitKind {Target, Passable, Blocking}`, `SelectFirst`(두께 0), `OcclusionDistance` + `SelectFirst(…, occlusionDistance)`(두께 있음 — **가림은 중심 광선이 정하고 두께는 고르는 여유만**), 분류표 `AimClassification.Ranged/Melee/Interact/TrapSite`. |
| 릴레이 원거리 | `AimProbe.CastAll(0, 사거리)` — 첫 몸이 대상(면역이어도, 탄약 소비), 나머지 막힘. 로직은 이전과 같고 조준층 위로 옮겼다. |
| 릴레이 근접 | 부채꼴 폐기 → 구 캐스트(`WeaponSettings.MeleeCastRadius` 0.5 — `MeleeArcDegrees` 대체, 컨텍스트 `_meleeCastRadius`). 무효한 몸(면역·규칙 미정)은 통과, 환경은 중심 광선 가림. `HasLineOfSight` 호출 삭제(캐스트가 대체). |
| 릴레이 E | 레지스트리 원뿔 최근접 폐기 → 구 캐스트(두께 `_interactCastRadius` 0.35, 사거리 `_interactCastRange` 4, 트리거 포함). 히트 뿌리의 `IHostInteractable`이 `IsCandidateFor(역할)`이면 대상, 다른 플레이어 몸·트리거는 통과, 나머지 고정 콜라이더는 막힘. `_candidateRadius`·`_aimConeDegrees`·`_candidateMaxHeightDifference`·`IsAimedAt` 삭제. |
| 사이트 소스 실물 | `NetworkTrapPlacementAuthority`가 `ITrapSiteSource`를 자기 배우 전용으로 구현하고 컨텍스트에 배우별 등록(`RegisterTrapSiteSource`). 컨텍스트 `LiveSites` 전달자는 덮어쓰기(setter) → 배우별 실물 → 스텁 순. 같은 틱의 스냅샷 대상점·규칙 질문·잠금이 한 측정을 본다(틱 캐시). 잠기는 것은 좌표·표면, 사실은 매 틱 `MeasureFacts`. `HostBeginPlacement(kind)`로 시그니처 축소(릴레이 `TryProbeGround`는 드롭 전용으로 남음). 잠긴 포즈 `[Networked] LockedPosition/LockedRotation`. |
| `Network/TrapSiteProbe.cs` | 측정: 시선 광선(전 레이어, 트리거 제외, ~4m) 첫 표면(플레이어 몸이면 지점 없음) → `TrapSurface.Resolve` → 법선 정렬 포즈 → 사실: 다른 함정 경계(트리거 `ClosestPoint` − 내 반경), 다른 플레이어(`ClosestPoint`, 겹치면 0), 금지 영역(`ITrapExclusionZone` 콜라이더 표면 여유), 관통(감지 구를 법선으로 반경+여유 띄워 Environment 겹침, 표면 콜라이더 제외). 조정값은 컨텍스트 `TrapSiteProbeSettings`(사거리 4·탐색 3·여유 0.05). |
| `Network/ITrapExclusionZone.cs` | 금고·하수구(`NetworkHoldAuthority`)·자동차 어댑터가 구현, `_trapExclusionMargin` 0.5(직렬화, 프리팹 수정 없음). |
| `TrapPlacementRule.JudgeSite` 정적 공개 | `JudgeSite(in definition, in settings, in actor, in site)` — 인스턴스는 위임. 클라 미리보기가 같은 판정. 파티 테스트 추가. |
| 클라 미리보기 | `NetworkTrapPlacementAuthority.Render()`(입력 권한자 피어)가 매 프레임 같은 측정·같은 판정 → `Preview {IsShown, IsValid, IsLocked, Reason, Kind, Position, Rotation, DetectionRadius}`. 진행 중이면 복제된 잠긴 포즈. 배우 쪽 조건(재고·한도·운반)은 미리보기에 없음(손에 든 사실이 재고·운반은 답한다; 한도 6은 Host 거부로만). |
| `Network/TrapPlacementPreviewView.cs` | **임시 고스트**(감지 반경 원반, 초록/빨강, URP Unlit). 어댑터 `_attachPlaceholderPreview`(기본 참)면 입력 권한자 피어에서 자동 부착. UI 실물이 오면 끄면 된다. |
| 프리팹 | `MoneyBag.prefab`·`GroundItem.prefab` 루트에 **트리거 SphereCollider**(0.4/0.35) 추가 — 콜라이더가 없어 E 캐스트가 못 맞히던 것. 트리거라 물리 차단·함정 발동(권한자 없음)·스포너 겹침(Ignore)에 영향 없음. |

### 플레이 실측 (Host 1인, Game Main, 멀티피어)

| 시나리오 | 결과 |
| --- | --- |
| 함정 손(Lego) + 금고 쪽 벽을 본다 | 미리보기 빨강 `InvalidTrapSurface`(첫 히트 = 벽 Walls_011, 분류 없음). Host 사이트 소스도 같은 답 |
| 바닥(집 안 `Visual`, Environment)을 본다 | **초록**. 좌클릭 → `IsPlacing`, 잠긴 포즈 (-123.44, 0.04, -63.76)/(0,0,0) → 2초 뒤 `PlacedTrap_Lego` 스폰(같은 포즈, armed), 재고 4→3, 장부 1 |
| 같은 자리 다시 조준 | 빨강 `TrapTooClose`(설치된 함정 트리거 경계) |
| 설치된 함정에 E(집주인) | 캐스트가 트리거를 맞혀 회수 홀드 → 1초 뒤 실물 소멸, 재고 4, 거부 없음 |
| 합성 측정: 금고 콜라이더 표면 0.3m / 1.0m | `TrapZoneBlocked` 참 / 거짓. 벽 0.2m 앞 관통 참, 열린 바닥 거짓 |
| 문짝 중앙에 E | 문 열림, 거부 없음 |
| **경첩 이음새 근처(x −121.5)에 E** | 두께 캐스트는 옆 벽(1.238)을 문짝(1.322)보다 먼저 스침 → **처음 구현(두께 목록의 Blocking이 가림)에서는 `NoTarget`**. 가림을 중심 광선으로 옮긴 뒤 재실측: 문 닫힘(토글), 거부 없음 |
| 문 위 벽을 보며 좌클릭 | `TrapPlacement:InvalidTrapSurface`(17) |
| 집 밖에서 하늘 | 미리보기 `NoPlacementSite`, 고스트는 사거리 끝(눈에서 4.00m). 좌클릭 → `TrapPlacement:NoPlacementSite`(16) |

`TrapSurface` 현황 정정: Game Main 집 안 바닥(`Visual`, Environment)은 부모에 `TrapSurface(Floor)`가 있어 **이미 Floor로 분류된다**(9/6 오후 "1개만 쓰인다"는 프리팹 수 기준이었고, 씬 실측으로는 집 바닥 설치가 된다). 벽·계단·마당(Terrain, Default)은 None.

### 남은 것·주의

- **원거리·근접 플레이 미실측**(아바타 1개). 로직은 `AimSelectionTests`로 고정. 3단계 하네스에서 `MeleeCastRadius`·`_interactCastRadius` 손맛 조정.
- 함정 프리팹의 감지 트리거 반경이 정의값과 다르다: Lego 0.54·Banana 0.3·Slime 1.38 vs 카탈로그 `DetectionRadius` 0.5(셋 다). 간격 판정은 실제 트리거(진실)를, 미리보기 반경·내 반경은 정의값을 쓴다 — **한쪽으로 맞춰야 한다**(정의를 프리팹에 맞추거나 프리팹을 정의에). 결정 필요.
- UI 요청: 설치 미리보기 실물(고스트·감지 링·사유 아이콘)은 `NetworkTrapPlacementAuthority.Preview`를 읽는다. 붙이면 `_attachPlaceholderPreview`를 끈다.
- E 캐스트는 콜라이더가 있어야 맞힌다 — 새 상호작용 실물에는 콜라이더(트리거 가능)를 둔다.
- 방 트리거 볼륨(`Room_1F_*`)이 E 캐스트에 잡히지만 후보가 아닌 트리거라 통과한다(정상).
- `WeaponSettings` 생성자 인자 `meleeArcDegrees` → `meleeCastRadius`(구조 변경, 외부 호출자 없음).

## 결론

- Interaction/dev(9/4, 220까지)에서 분기한 브랜치에 **리뷰 반영 13건**(`067e852ee`)과 **손 선택(숫자키·함정 휠, A안)**(`9632c41ce`)이 로컬 커밋으로 올라가 있다. push 전이다.
- 컴파일 선행 조건으로 `origin/Network/dev`(216·202)를 이 브랜치에 병합했다(`9f381b9f7`). 그 전에는 Interaction/dev 자체도 Safe Mode(에러 15건)였다.
- 작업 트리에 Unity가 만든 미커밋 변경이 남아 있다: `Packages/manifest.json`·`packages-lock.json`(MCP for Unity 패키지 추가), `ProjectSettings/ProjectSettings.asset`, `ShaderGraphSettings.asset`, ProBuilder `Settings.json`. MCP 패키지를 팀에 공유할지는 결정이 필요하고, 나머지는 줄바꿈·설정 잡음이라 커밋하지 않았다.
- 병합 후 트리(리뷰 커밋 포함)는 Unity가 Safe Mode를 벗어나며 **컴파일 통과**했다(14:06, Editor.log 에러 0). 손 선택 커밋도 **컴파일 통과**했다(15:06 재컴파일, 에러·경고 0, `GetOut.Interaction*.dll`에 `HandSelection`·`HeldSlotState`·`RpcHoldTrap`·`HandSelectionTests` 포함 확인). **EditMode 820/820 통과**(15:09, 기존 790 + Network/dev 16 + 신규 14, 실패 0). 결과 파일 `%LOCALAPPDATA%Low\DefaultCompany\SSAFYE101\TestResults.xml`.
- 티켓 번호가 없어 브랜치·커밋에 Jira Task 223(리뷰 13건)·224(손 선택)·225(2차·러너·종료 가드)·226(변이 검사)로 교체해 push했다(2026-09-06 저녁).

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

### 적대적 리뷰 2차 반영 (9/6 오후, 미커밋 — 작업 트리)

리뷰 13건과 손 선택 커밋을 다시 적대적으로 읽어 문제 7건을 찾고 사용자 결정대로 반영했다. 컴파일 통과(16:52, Editor.log 에러·경고 0), **EditMode 831/831 통과**(기존 820 + 신규 11). 파일 30개, 코드 변경은 전부 Interaction 안이다.

| 결정 | 반영 |
| --- | --- |
| **상호작용 대상을 역할별로 나눈다**(H1 재발 방지) | `IHostInteractable.IsCandidateFor(requester, requesterRole)` — 릴레이가 E마다 역할을 한 번 해석해 넘기고, 어댑터마다 "내 역할로 성립하는 행위가 있는가"로 답한다. 홀드 베이스에서는 **추상**이라 새 어댑터가 빠뜨릴 수 없다. 하수구·자동차·금고 = 도둑, 설치된 함정 = 설치자(`OwnerId`), 바닥 장비 = `EquipmentInventory.IsRoleAllowed`(획득 판정과 같은 표), 속박 = 집주인이면 "안 묶인 기절 도둑", 도둑이면 "묶인 도둑", 문·돈보따리 = 양쪽. 역할 미확정이면 무응답. 걸러진 대상은 `NoTarget`으로 떨어진다(은닉 함정의 존재를 사유로 누설하지 않기 위해 역할 불일치 사유를 따로 두지 않았다). |
| H2 수면<테이저 우선순위 | **Player 파트가 고친다**(Core enum 순서). Interaction 변경 없음 — Interaction은 enum 순서 비교를 하지 않는다. |
| H3 근접 벽 관통·면역 낭비 | `FindMeleeVictim`이 시야(`ActorSnapshotProbe.HasLineOfSight` 공개, 스냅샷과 같은 기준)와 `ResolveHit.Applies`를 통과한 최근접만 고른다. 원거리는 그대로 첫 몸에서 멈춘다(240행: 면역에 맞아도 탄약 소비). |
| M1 숫자키 비트 | 값이 아니라 **이름**으로 착륙을 확인한다(`SlotButtonMask` — `Enum.GetName(PlayerInputButton, 6)=="Slot1"`일 때만 6번 비트를 읽는다). Network가 요청대로 append하면 코드 수정 없이 켜지고, 6번을 다른 버튼으로 쓰면 꺼진 채로 남는다. 착륙 전 숫자키는 `RequestHoldSlot`(RPC)뿐. |
| M3 손 잠금·함정 슬롯 잠금 | `HandSelection.CanChangeHand`(수면·행동 불가·기절·속박이면 숫자키·휠·집어넣기 거부, `InputDenyReason.ActorIncapacitated/ActorRestrained`), `CanHoldTrap(traps, moneyBag, …)`(운반 중 `CarryingMoneyBag`), `Revalidate`가 운반 시작 시 함정 손을 기본 무기로 되돌림. 설치 규칙 `TrapPlacementRule`도 `MoneyBagLedger`를 받아 `HoldDenyReason.CarryingMoneyBag`(진행 중 획득 → `EligibilityLost` 취소). 우클릭 **취소**는 상태와 무관하게 받는다(행위가 아니라 접는 것). |
| M4 수면 중 Q 하차 | `CarSeats.TryDisembark(in snapshot, out reason)` — 상태이상이면 `ActorIncapacitated`, 미탑승 `NotAboard`(append), 출발 후 `AlreadyDeparted`. 강제 하차(기절·끈·이탈)는 기존 `Disembark`. 통지 종류 `InteractionDenialKind.CarDisembark`(append). |
| M5 취소 사유 | `HoldCancelReason.Abandoned`(append) — 우클릭·손 바꿈 취소. `HostAbandonPlacement`의 기본 인자를 없애 사유를 빠뜨릴 수 없게 했다. |
| M6 진행 중 재클릭 무응답 | `HoldDenyReason.AlreadyInProgress`(append)로 통지. 미등록 종류는 경고 로그. 스냅샷 실패는 `EligibilityLost`로 통지 후 정리. |
| M7 사이트 소스 캐시 | 컨텍스트 `TrapSiteSource` getter가 언제나 같은 **전달자**(`LiveSites`)를 준다 — 규칙이 생성 시점에 붙잡아도 호출 시점의 실물(없으면 스텁)로 넘긴다. setter는 그대로. |

| RPC 손 요청 증폭(스팸) | 릴레이가 RPC 손 요청(`RpcHoldSlot`·`RpcHoldTrap`)을 **틱당 1건**만 받고 초과분은 통지 없이 버린다(`TryTakeHandRequestSlot`). 거부마다 `RpcDenied`를 되돌리던 증폭이 사라진다. 숫자키 비트의 "한 틱에 한 손"과 같은 규칙. Host CPU 부하는 원래 없었고(사전 조회 몇 번) 문제는 되쏘기·신뢰 채널 큐였다. |
| 닫힌 문 너머 시야 | 문 프리팹 9개(`Prefabs/Interaction/Doors`)의 문짝 `MeshCollider`를 **Environment 레이어(3)** 로 옮겼다(중첩 모델 인스턴스의 `m_Layer` 오버라이드 — 우리 프리팹 안). 그 전엔 문이 Default라 시야 마스크(Environment)에 안 걸려 닫힌 문 너머로 E·근접이 통했다. 스포너 후보 겹침 검사(Default+Environment)·문 여닫기·원거리 광선(전 레이어)에는 영향 없음. 저장 시 Fusion 백킹 필드 `_OpenerPosition` 한 줄이 함께 직렬화됐다(잡음, 무해). |

신규·수정 테스트: `HandSelectionTests` 22건(손 잠금 3·운반 2·재검증 1 추가), `TrapPlacementRuleTests` 운반 중 시작·지속·완료 거부 1건, `CarSeatsTests` 자발 하차 3건, `HoldReasonMappingTests` 분류 갱신. UI 계약에 append된 값: `InputDenyReason` 3, `HoldDenyReason` 2, `HoldCancelReason` 1, `CarBoardingDenyReason` 1, `InteractionDenialKind` 1 — UI 문구 표에 추가 요청.

`TrapSurface` 현황(9/6 실측): 표면 분류 컴포넌트(`Network/TrapSurface.cs`, 우리 코드)가 붙은 프리팹은 28개 — ithappy `floor_cube` 18개(Floor)와 `GistLevelDesigner/Sample/PrefabsSources` 10개(Floor 5·Wall 5), Level의 189 커밋. 그런데 **Game Main이 실제로 쓰는 것은 그중 1개뿐**이라 집의 바닥·벽·문에는 분류가 없다 — 사이트 소스 실물이 붙어도 설치가 전부 `InvalidTrapSurface`로 거부된다. 집 바닥·벽 묶음에 붙이는 것은 Level 몫(덩어리마다 하나면 된다 — 부모 조회). 문은 "문 종속 함정 제외" 결정이라 붙이지 않는다. `PlayerSpawnPoint`(Network 마커)는 Game Main에 0개 — 배치는 Level 몫.

남은 설계 메모(M2): 설치 포즈는 릴레이 `TryProbeGround`(전방 1m 하향 광선)이고 9/5 결정대로 이 광선이 곧 사이트 소스의 입력이다 — 실물은 이 지점·콜라이더를 받아 사실을 재고 잠그며, 릴레이 포즈도 같은 잠긴 지점에서 받는다(두 측정이 되지 않게). 미리보기 색(초록·빨강)은 클라이언트가 `TrapPlacementRule.JudgeSite`와 같은 판정을 돌려야 하는데 규칙이 Host 장부에 묶여 있다 — 판정 함수를 순수 정적으로 뽑는 것을 그때 검토.

### 변이 검사 (9/6 저녁, 커밋 `82aea77f4` 다음 커밋)

"실패 상황에서도 못 잡는 검사는 검사가 아니다"(사용자) — 규칙 26곳을 일부러 깨고(`false &&`, 경계 `<`↔`<=`, 역할 검사 제거 등) EditMode를 돌려 기대한 테스트가 실패하는지 봤다. 러너 스크립트는 세션 스크래치(`mutate.py`)에 있고 스펙은 파일·원문·치환·기대 테스트 4열이라 다시 돌리기 쉽다. 되돌린 뒤 전체 838/838.

| 결과 | 내용 |
| --- | --- |
| 잡힘 24 | 손 잠금(상태이상·속박), 함정 들기·재검증·설치 규칙의 운반 검사, 자발 하차 상태이상, 수면 좌석 유지, CarryingMoneyBag 취소 변환, 다음 종류 재고 0 건너뛰기, 속박 면역, 준비 시간 공격 잠금, 속박자 돈보따리 획득, 집주인 함정 발동, 남의 함정 회수, 운반자 장비 획득, 묶인 도둑의 구조 시도, 경계 6곳(재획득 0.5초 정각·홀드 거리 정각·케이블타이 잔여 3초 정각·함정 간격 0.5 정각·플레이어 1m 정각·탈출 마감 정각) |
| **살아남음 2 → 보강** | ① 숫자 3이 자유 칸으로 통해도 통과 — 테스트가 빈 자유 칸으로 검사해 "예약"과 "빔"을 구분 못 했다 → 자유 칸을 채운 뒤 3·4 검사. ② 준비 시간 도둑 문 잠금(`DoorLedger` PreparationLocked)은 **테스트 자체가 없었다** → 도둑 −30초 거부·집주인 허용·0초 허용 추가. 둘 다 재변이로 잡힘 확인 |
| 순수 규칙으로 뺌 | 숫자키 비트 착륙 감지 → `Network/SlotButtonContract.cs`(EditMode 6건). "6번이 앉기로 먼저 오면 안 읽는다"를 가짜 enum으로 고정. 값→이름 변이 2곳 잡힘 |
| **EditMode로 못 잡는 것** | Fusion에 묶인 릴레이·어댑터: 역할별 후보 컷(`IsCandidateFor` — H1의 핵심), 근접 시야·유효 대상 필터, RPC 틱당 1건, 하차 RPC 경로, 문 Environment 레이어 효과. 아바타 프리팹이 붙은 뒤 **플레이 검증 항목**: 도둑이 은닉 함정 옆 문에 E → 문이 열린다 / 집주인이 금고 옆 문에 E → 문이 열린다 / 자는 도둑 Q → 좌석 유지 / 닫힌 문 너머 근접·E 실패 / 숫자키는 계약 착륙 전엔 무반응(RPC만) |

### 플레이 검증 (9/6 저녁, `test/integration-0906`)

실험 브랜치 `test/integration-0906` = `origin/test/integration-latest` + 이 브랜치 + `origin/Player/Sound/dev`(212 enum 순서 정정 포함) + **실험용 커밋**(아바타 `Capsule.prefab`에 릴레이·속박·설치 어댑터 부착, 함정 실물 3종 배선 — test/*는 병합 금지, 정식 부착은 J2). Bootstrap → 로비에서 Host 1인 세션 → 역할 스냅샷을 리플렉션으로 주입 → `LoadNetworkScene(2)`. 키 입력은 `NetworkServices.SetInputProvider`로 비트를 직접 넣었고(릴레이의 실제 GetInput 경로), 결과는 복제 상태·`InteractionDenialFeed`로 읽었다. 멀티피어 모드(PeerMode Multiple).

| 시나리오 | 결과 |
| --- | --- |
| 도둑 E → 문(본게임) | 열림, 거부 없음 |
| **H1** 은닉·활성 함정(1.4m)이 문(2.6m)보다 가까울 때 도둑 E | 문이 닫힘(토글), 거부 없음, 함정 미발동·미노출. 후보 탐색 리플렉션: 도둑 → 문, 집주인 → 함정 |
| 집주인 금고 앞 E | 후보에서 금고 제외(도둑이면 금고) — 돈보따리가 후보가 되어 `StillInSafe` 거부(정상) |
| 닫힌 문 시야 | `HasLineOfSight` 문짝 양쪽 → 닫힘 false, 열림 true(Environment 마스크 8) |
| RPC 틱당 1건 | 같은 프레임 `RequestHoldTrap`+`RequestHoldSlot(1)` → 손 Trap 유지, 두 번째 무응답 |
| 숫자키 착륙 전 | `SlotButtonMask=0`, `RequestHoldSlot(2)` 빈 자유 칸 → `EmptySlot` |
| 돈보따리 운반 ↔ 함정 손 | E로 주우면 손이 Trap→BasicWeapon, 운반 중 휠 → `CarryingMoneyBag`, Q로 놓으면 다시 Trap |
| **수면 중 손 잠금** | **처음엔 실패** — 숫자키·우클릭이 통과해 BasicWeapon이 됐다. 원인은 아래 버그. 수정 뒤 재실측: 숫자키 1·우클릭 모두 `ActorIncapacitated` 거부, 손 Trap/Lego 유지 |

**플레이로만 잡힌 버그**: `RoleSourceInstaller.Start`가 `gameObject.scene` 핸들을 붙잡아 `IncapacitationQuerySource`에 넘겼는데, 멀티피어에서 Fusion이 로드된 오브젝트를 러너 씬으로 옮겨 그 핸들에 러너가 없었다(`_runner()` = null → 공급자가 항상 "상태 없음"). 손 잠금뿐 아니라 수면·기절으로 홀드를 끊는 것, 케이블타이 기절 대상 판정, 강제 드롭·강제 하차, 속박 후보 컷이 전부 멀티피어에서 죽어 있었다. EditMode는 스텁 공급자라 못 잡는 종류. 수정: 조회 시점마다 `NetworkRunner.GetRunnerForGameObject(gameObject)`. 기능 브랜치·실험 브랜치 양쪽에 같은 커밋.

2차 세션(시계 조작 — `FusionMatchBackend.StoredSessionStartTick`을 리플렉션으로 되감아 본게임 305초로 점프, 자동차 스폰):

| 시나리오 | 결과 |
| --- | --- |
| 도둑 E → 자동차 탑승 | 좌석 0, 복제 일치 |
| **수면 중 Q 하차** | `CarDisembark:ActorIncapacitated` 거부, 좌석 유지 |
| 좌석 끈 4m | 차에서 6m 이동 → 다음 틱 강제 하차(수면 중이어도) |
| 돈보따리 운반 중 수면 | 운반자 어댑터가 매 틱 상태를 읽어 강제 드롭 — 고친 공급자로 동작 확인 |
| 도둑 E → 금고 | 조작 시작(내 배치 실수로 우연히 검증됨 — 금고가 돈보따리보다 가까웠다) |
| 홀드 도중 수면 취소 | **확정 못 함** — 입력 공급자 틱과 편집기 프레임의 타이밍을 못 맞춰 홀드가 시작되기 전에 수면이 걸렸다(`HoldBegin:ActorIncapacitated`는 정상). 같은 공급자·같은 `CommonHoldChecks`를 지나는 강제 드롭·탑승 거부는 실측됐고 취소 분기는 EditMode(CanContinue) 고정 |

**플레이로 잡힌 두 번째 문제**: 시계를 마감 뒤로 보냈다 되돌린 인위적 상황에서 하수구 홀드가 완주하자 `MatchResolution.RequireRunning`이 "이미 종료된 경기" 예외를 던졌고, `FixedUpdateNetwork` 안이라 홀드 어댑터가 Completed 상태로 굳어 Holder가 안 비워졌다(하수구도 소모 안 됨). 코어는 순서 위반을 던지는 계약이므로 어댑터가 걸러야 한다 — `NetworkMatchAuthority.HostResolveSewerEscape/HostResolveCarDeparture`에 `Match.IsEnded` 가드 추가(금고 어댑터와 같은 문법).

안 한 것: 준비 시간 도둑 문 잠금(세션 준비 60초가 지나 못 돌림 — EditMode로 고정됨), **아바타 2개가 필요한 것**(근접 유효 대상·벽 너머 근접·속박 후보 컷·케이블타이) — `NetworkServices`가 싱글턴이라 같은 에디터에서 두 번째 피어를 그 흐름으로는 못 붙인다. 순수 Fusion 클라이언트 러너를 따로 띄우는 하네스가 필요하다(다음 세션 후보). 설치 확정(사이트 소스 스텁이라 `NoPlacementSite`). 플레이 스크립트 절차는 세션 기록·메모리 참고 — 아바타 프리팹에 어댑터가 붙어야 시작된다.

**준비 시간 문 규칙 — 결정 안건**: 도둑 문 잠금은 "도둑의 여닫기"만 막는다. 집주인이 준비 시간에 문을 열어 두면 도둑이 그 문으로 들어오는 것을 막는 건 원문 340행의 **준비 구역 물리 분리**(Level)다. Game Main에는 아직 준비 구역·`PlayerSpawnPoint`가 없어 현재 상태로는 열린 문을 지나갈 수 있다. 코드로 막으려면 (a) 준비 시간 동안 도둑 전용 차단 콜라이더(Level 트리거 + 레이어), (b) 준비 종료 시점에 집 안의 도둑을 준비 구역으로 되돌리는 규칙 중 하나가 필요 — **논의 필요로 기록만(9/6 사용자)**, 다음 세션 이후.

## 다른 파트에 요청할 것

| 파트 | 요청 | 근거 |
| --- | --- | --- |
| Network | `PlayerInputButton`에 `Slot1 = 6, Slot2 = 7, Slot3 = 8, Slot4 = 9, TrapWheel = 10` append (계약 v1.2) | 129 때와 같은 문법. Interaction은 6~9만 읽고 10은 UI용 |
| Player(J2) | 인풋 에셋: 1~4 → Slot1~4, G → TrapWheel, **Drop을 G에서 Q로**. `PlayerInputAdapter.Set` 5줄 | 1·2가 지금 Previous·Next에 묶여 있으나 쓰는 곳 없음 |
| Player(J2) | 아바타 프리팹에 `InteractionInputRelay`·`NetworkRestraintAuthority`·`NetworkTrapPlacementAuthority` 부착 | 9/2 요청, **9/6 오후 J2가 붙이기로 확정**. 없으면 E·Q·클릭 전부 무반응 |
| Player(J2)·Core | `IncapacitationKind` 우선순위를 GAME_RULES 213행(기절 > 수면 > 테이저)에 맞춘다 — 현재 `Asleep=1 < Disabled=2`라 수면 중 테이저가 덮어쓰고 테이저 중 마취총이 안 먹는다 | **9/6 오후 Player 파트가 고치기로 확정**(H2). Interaction은 순서 비교를 안 해 영향 없음 |
| UI | 통지 문구 표에 append된 값 추가: `InputDenyReason.ActorIncapacitated/ActorRestrained/CarryingMoneyBag`, `HoldDenyReason.CarryingMoneyBag/AlreadyInProgress`, `HoldCancelReason.Abandoned`, `CarBoardingDenyReason.NotAboard`, `InteractionDenialKind.CarDisembark` | 적대적 리뷰 2차 |
| UI | 로비의 `Overlay_TrapRadialWheel`(G 홀드, 뗌 확정)을 인게임 HUD로 이식. 뗌 순간 `InteractionInputRelay.RequestHoldTrap(kind)` 호출. 손 표시는 `HeldSlot`·`HeldTrapKind` | `LobbyUiViewFactory.BuildRadialWheel` |
| Network | 216(Network/dev)을 Network/main → main으로 승격 | Interaction/dev가 220으로 216에 의존. 승격 전엔 dev가 컴파일 안 됨 |
| Level | Game Main의 집 바닥·벽 묶음에 `TrapSurface`(Floor·Wall·Stairs…) 부착 — 지금은 분류된 프리팹 28개 중 1개만 씬에 쓰인다. `PlayerSpawnPoint`(Network 마커) 배치 0개 | 사이트 소스가 붙어도 설치할 표면이 없음. 문은 종속 함정 제외 결정이라 대상 아님 |
| Level(씬 병합 주의) | MR !181(로비 맵 스타디움 배치, Leveldesign/dev·main)이 그 브랜치의 Game Main에서 `InteractionSystems` 프리팹 인스턴스(컨텍스트·역할/경기 브리지·경기 스포너·장비 매니저·종료 판정·관전 술어 7종)를 뺐다. **내 작업 트리(test/integration-0906)의 Game Main에는 그대로 루트에 있다** — 내가 씬을 올리면 덮이므로 실무상 문제 없다. 다만 씬은 한 파일이라 두 브랜치가 같이 고치면 병합에서 한쪽이 지워진다 → **씬 병합 시 `InteractionSystems`가 루트에 살아 있는지 확인**. 스타디움 (1511, 0, 576)·로비 (1395, 0, 293)라 집·지형과는 안 겹친다 |
| UI·Player | **탈출자 관전 카메라** — 탈출 즉시 아바타가 사라지므로(아래 구현) 탈출한 본인 화면이 빈다. 관전 대상은 `NetworkServices.CanSpectate`(Interaction 술어가 아바타 존재까지 본다). 카메라가 올 때까지는 `NetworkMatchAuthority._removeAvatarOnEscape`를 꺼서 예전 동작으로 되돌릴 수 있다 | GAME_RULES 222 개정 |
| UI | 금고 미니게임 화면: 1단계 입력은 조작자 아바타의 `InteractionInputRelay.RequestSafeDialGuess(문자열)`, 2·3단계는 스페이스바(UI가 보낼 것 없음). 표시는 `NetworkSafeAuthority`의 `Stage`·`OperatorActorId`·`TryGetDialRecord(i)`/`DialRecordCount`(추측 기록)·`DialMissCount`·2단계 바 `LockBarStartTick`/`LockZoneCenter01`/`LockBarPeriodSeconds`/`LockZoneHalfWidth01`(`SafeLockBar.Position01`로 마커)·`LockStreakState`·3단계 `OpenProgress01`. 조작 이탈은 우클릭(릴레이가 처리) | 4단계 `4628c1cf3` + Host 판정 `3e9fe6c6e` |
| Player(J2) | 금고 조작 중에는 스페이스바를 점프로 쓰지 않는다 — 지금은 연타할 때마다 아바타가 뛴다. 조회는 Core의 `IInteractionStateQuery.IsOperatingSafe`(아바타에서 `GetComponent<IInteractionStateQuery>()`, 릴레이가 구현, 복제값이라 클라 자기 아바타에서도 읽힌다) | 2·3단계 입력이 Jump 비트. 조회 커밋 `63c1ffd18` |
| Sound | `NetworkSafeAuthority.BeepCount`가 바뀌면 금고 위치에서 실패음 1회 — 미니게임 안 실수(다이얼 3미스마다·자물쇠 미스마다)에만 는다 | GAME_RULES 금고 절 "미니게임 자체에 실패했을 때만 … 큰 공간 음향" |
| UI | 십자선 `AimState.TargetDistance`는 이제 표면까지의 거리다(두께 캐스트도) | 가림 수정 `7add493a1` |

## 검증 방법

1. Unity 6000.3.22f1로 `SSAFYE101` 열기. Safe Mode가 뜨면 Safe Mode 선택 후 재컴파일을 기다린다(병합 뒤라 통과해야 정상).
2. Test Runner → EditMode 전체. 신규 `HandSelectionTests` 14건, `TrapSelectionTests` 7건 포함.
3. 배치 모드로 돌리려면(Unity 닫은 상태):
   ```
   "C:\Program Files\Unity\Hub\Editor\6000.3.22f1\Editor\Unity.exe" -batchmode -nographics -projectPath C:\Users\User\Desktop\S15P21E101\SSAFYE101 -runTests -testPlatform EditMode -testResults C:\Temp\editmode.xml -logFile C:\Temp\unity.log
   ```
4. 플레이 검증은 Player 비트가 오기 전이라 `RequestHoldSlot`·`RequestHoldTrap`을 에디터 스크립트나 임시 키로 불러 손 복제와 좌클릭 분기를 본다.
5. **다중 아바타 하네스**(9/7): Bootstrap 씬에서 플레이 → MCP `execute_code`로 `GetOut.Interaction.Harness.HarnessScenarios.StartAndRunAsync(2)` → 3~5분 뒤 `HarnessScenarios.ReportText()`. 플레이 전에 컴파일이 끝났는지(`EditorApplication.isCompiling` false) 확인. MCP가 "no_unity_session"이면 Unity의 MCP for Unity 창에서 Connect.

## 남은 일 (우선순위)

> 9/7 새벽: 아래 확정 순서 1~4는 **전부 완료**(문서 맨 위 참조). 이 절은 기록용이고 남은 것은 순서 밖 항목만이다.
> 9/6 밤 순서 확정(사용자): **조준층 먼저, 다중 아바타 실험은 그 다음** — 하네스가 검증할 것이 바로 무기 명중·시야라 조준층을 바꾸고 한 번에 본다.
> 1. `AimProbe`(아바타 부착, Host·클라 공용: 눈→시선 광선 → 점·법선·콜라이더·NetworkObject·거리) + 함정 사이트 소스(Host, 잠금) + `TrapPlacementRule.JudgeSite` 정적화 + 클라 미리보기(초록/빨강 고스트 + 감지 반경). 함정 광선에 플레이어가 걸리면 "지점 없음"(빨강).
> 2. 원거리(`FindRangedVictim`)·근접(부채꼴 유지, 십자선 아래 유효 대상 우선)을 `AimProbe` 위로 옮기고, 클라 십자선 상태(사거리 안 유효 대상 — 마취총은 도둑만, 테이저는 누구나, 면역 제외)를 UI에 노출. 실물 투사체가 와도 발사 원점·방향은 이 층.
> 3. 아바타 여러 개 하네스(순수 Fusion 클라이언트 러너) → 1·2 + 근접 벽 너머·케이블타이·구조·속박 후보 컷·출발 홀드.
> 4. 금고 미니게임 클라→Host RPC 3종.


1. ~~적대적 리뷰 2차 반영분 커밋~~ → `82aea77f4`(39파일) + 변이 검사 커밋. 이 문서는 사용자 결정으로 커밋하지 않는다.
2. ~~Jira Task 생성 → TBD 교체 → push → MR~~ → 완료: Task 223·224·225·226(진행 중), 브랜치 `fix/S15P21E101-225-interaction-review-fixes`(48f83fdd3), MR !174 → Interaction/dev (https://lab.ssafy.com/s15-metaverse-game-sub1/S15P21E101/-/merge_requests/174). 병합 후 Task를 완료로 전환.
3. Network 계약 v1.2 요청, Player 바인딩 요청, UI 휠 이식 요청(위 표).
4. `ITrapSiteSource` 실물 — **처음부터 시선 광선 버전으로 만든다(9/6 밤 사용자: "결국 벽·천장까지 간다")**. 9/5의 "하향 광선만" 결론은 바닥 한정 전제였고 그 전제가 바뀌었다. 눈에서 시선 방향 광선(Environment, ~4m) → 맞은 점·법선·콜라이더 → `TrapSurface.Resolve(hit)` 분류 → 포즈는 법선 정렬 → 사실(플레이어·함정 거리, 금지 영역 = 스폰된 금고·하수구·자동차 반경, 감지 구의 관통 = 접촉면 제외 Environment 겹침) → 잠금. 정의는 Level이 벽·천장 묶음에 `TrapSurface`를 붙일 때까지 Floor만 두고, 그때 데이터만 바꾼다. 문 종속 함정은 계속 제외. 미리보기(초록/빨강)는 `JudgeSite`를 순수 정적으로 뽑아 클라이언트가 같은 계산을 매 프레임 하는 별도 티켓.
5. GAME_RULES 개정: 함정 비소모, 도둑 간 근접 유효, 소지 한도 28, 문 종속 함정 제외, 키 배치 A안.

## 환경 메모

- 이 PC의 `HOME`이 `C:\Users\User\AppData\Roaming\SPB_Data`로 잡혀 있다. Git Bash의 `.gitconfig`·`.ssh`가 거기 있으니 바꾸지 말 것.
- Claude Code CLI: `C:\Users\User\AppData\Roaming\SPB_Data\.local\bin\claude.exe` (2.1.263). 사용자 PATH에 추가함.
- uv: `C:\Users\User\.local\bin\uv.exe`.
- MCP for Unity 패키지 URL: `https://github.com/CoplayDev/unity-mcp.git?path=/MCPForUnity#v10.0.0`. 설치 후 Window → MCP for Unity → Configure All Detected Clients, Claude 앱 재시작.
- Editor.log: `C:\Users\User\AppData\Local\Unity\Editor\Editor.log`.
- GitLab·Jira는 SSAFY SSO 뒤라 브라우저 로그인이 필요. MR 목록은 `git ls-remote origin 'refs/merge-requests/*/head'`로 대신 볼 수 있다.
