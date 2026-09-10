# Bootstrap 씬 조립 및 로비 진입 검증

## 범위와 상태

- Jira: S15P21E101-133, 관련 Story S15P21E101-81, 환경 준비 Task S15P21E101-131.
- 브랜치: `feat/S15P21E101-133-bootstrap-scene`, UI 보완 `fcf9b13d`, Network/dev 병합본 `01b48800`.
- 작업 환경: `C:/w131-bootstrap/SSAFYE101`, Unity `6000.3.22f1`.
- 2026-08-31 후속: 초기 키보드 포커스 수정 및 오프라인 smoke 통과. 실제 Host 방 생성/UI 데이터 반영도 성공했다. **방 종료 후 메뉴 씬이 사라지는 문제로 온라인 Host 전체 smoke는 실패 상태**이며 병합/온라인 통합 QA 완료를 의미하지 않는다.
- 추가 승인 후 독립 Windows 프로세스 2인/5인 접속을 실행했다. **5인 접속·로비 상태 동기화는 통과했지만, Host 이탈 사유 불일치 때문에 5인 전체 검증은 실패**다. 아래 다중 피어 결과를 참고한다.
- 담당자에게 전달할 재현 절차·보완 요청·완료 기준은 [NETWORK_BOOTSTRAP_FIX_HANDOFF.md](NETWORK_BOOTSTRAP_FIX_HANDOFF.md)에 정리했다. 이번 묶음은 미해결 문제를 포함한 공유용이며, 안정화 브랜치 병합본이 아니다.
- 2026-09-01 Network는 메뉴 씬 복구를 Task 142/MR !95, HostLeft 판정을 Task 143/MR !96에서 보완했다. 두 MR과 역할별 스폰 지점 보완이 포함된 `Network/dev` `3196e1ee`를 UI 기능 브랜치에 병합했다.
- UI는 사라지는 Binder가 받은 `LobbyExitReason`을 `NetworkServices` 인스턴스별 일회성 상태로 보존하고, 새 Binder가 한 번만 소비하도록 보완했다. 정적 전역 사유를 공유하지 않아 Multiple Peer의 피어별 상태를 섞지 않는다.
- 병합 조합으로 정적 검사·오프라인 smoke·새 Windows Development 빌드가 통과했다. 실제 Photon 2인 Host 선이탈, 5인 Client 선이탈, 5인 Host 선이탈도 메뉴 복구·토스트·재입장을 포함해 전부 통과했다.

## 연결 구성

| 빌드 인덱스 | 씬 경로 |
| --- | --- |
| 0 | `Assets/Scenes/Bootstrap.unity` |
| 1 | `Assets/Scenes/UI/Lobby.unity` |
| 2 | `Assets/Scenes/LevelDesign/Game Main.unity` |

Bootstrap에는 기존 `Assets/Prefabs/Network/NetworkServices.prefab`의 인스턴스 하나를 둔다. 같은 루트에 기존 `BootstrapSceneLoader`를 씬의 추가 컴포넌트로 부착했다. 프리팹 원본에는 적용하지 않았다.

- `lobbySceneBuildIndex = 1`, `gameSceneBuildIndex = 2`
- `spawnPlayersInLobby = true`: S136 후속 통합에서 S295 낙하 수정과 실제 2인·5인 아바타 검증을 통과한 뒤 로비 플레이어 스폰을 활성화했다.
- `showForceTransitionButton = false`: 개발용 강제 전환 버튼은 표시하지 않는다.
- 서비스의 기존 Lobby Backend/Player 프리팹 참조를 유지한다.
- Network 런타임 코드/원본 프리팹, 기존 Lobby/Game Main 씬, 패키지 및 Photon 설정은 수정하지 않았다.
- Result 씬은 이번 범위에 포함하지 않았다. 기존의 잘못된 `GAME.unity` 빌드 항목은 실제 통합본의 `Game Main.unity`로 연결했다.

## Unity에서 확인하는 방법

1. 기존 UI 작업 폴더가 아닌 위 전용 프로젝트를 지정 버전으로 연다.
2. `Assets/Scenes/Bootstrap.unity`를 연다. 다른 씬에 미저장 변경이 있으면 먼저 저장한다.
3. `GetOut > UI > Bootstrap > Validate Entry Scene`으로 연결을 검사한다.
4. Play를 누른다. 활성 씬이 Lobby로 바뀌고 메인 메뉴가 나타나는지 확인한다.
5. DontDestroyOnLoad 영역의 NetworkServices가 하나인지, Lobby 바인더의 Controller 연결이 유지되는지 확인한다.
6. 초기 방 만들기 포커스와 Tab 이동을 확인한다. 세션 갱신이 다른 버튼/입력창/모달의 선택을 빼앗지 않아야 한다.
7. 온라인 테스트는 방 만들기 → 방 코드 확인 → 나가기 후 화면 복구 → 별도 클라이언트 참가 순서로 검증한다. 기본 자동 검사는 온라인 방을 생성하지 않고, 명시적인 Host 검사만 실제 방을 만든다.

씬 생성 메뉴 `GetOut > UI > Bootstrap > Create Entry Scene`은 Bootstrap 파일이 이미 있으면 덮어쓰지 않고 검증만 수행한다. 빌드 순서가 틀려도 기존 씬을 자동 재작성하지 않고 오류로 알린다.

## 자동 검증

Unity 실행 파일에 아래 인자를 지정한다. 로그 경로는 실행 환경에서 쓰기 가능한 절대 경로로 지정한다.

```text
-batchmode -nographics -quit -projectPath C:/w131-bootstrap/SSAFYE101 -executeMethod GetOut.UI.Editor.BootstrapSceneSetup.ValidateEntryScene -logFile <정적검증_로그경로>
```

실제 Play Mode 검사에는 `-quit`을 넣지 않는다. 검사기가 종료 코드 0/1로 직접 종료한다.

```text
-batchmode -nographics -projectPath C:/w131-bootstrap/SSAFYE101 -executeMethod GetOut.UI.Editor.BootstrapLobbySmokeCheck.RunBatch -logFile <PlayMode_로그경로>
```

검사기는 에디터 시작 지연 콜백과 Play Mode 진입이 겹치지 않도록 초기화 대기 시간을 두며, 컴파일/에셋 갱신 중에는 진입하지 않는다. Error/Exception/Assert는 무시하지 않는다. 검사 중 일시 지정한 Play Mode 시작 씬은 종료 시 복원한다.

실제 Photon Host 검사(명시적으로 요청했을 때만 실행): 위 Play Mode 명령의 메서드를 `GetOut.UI.Editor.BootstrapLobbySmokeCheck.RunHostBatch`로 바꾼다. 초기/포커스 검사 후 UI 버튼을 통해 임시 방을 만들고, 실제 데이터 반영과 정상 나가기·화면 복구를 검사한다. 게임 씬에는 들어가지 않는다. 검사 종료 전 생성한 로비에 이탈을 요청한다. 기본 검사는 90초, Host 검사는 150초 제한이며 Host 종료 화면 검사는 씬 정리를 위해 5초 기다린다.

독립 프로세스 검사 스크립트는 이탈 후 UI Controller 1개, Main Menu 활성, Local Preview 비활성, 생성·참가 버튼 활성, `LobbyExitReason`과 토스트 일치까지 성공 조건으로 강제한다. 이어서 기존 Client 한 명이 새 방을 만들고 다시 나오는 재진입 경로를 검사한다. 2인 Host 이탈 사유를 검사할 때는 빈 검사 집합을 피하도록 반드시 `-HostLeavesFirst`를 지정한다.

## 확인한 결과

- Unity 씬 생성: 종료 코드 0, 정적 연결 검증 PASS, C# 컴파일 오류 없음.
- 생성 메뉴 재실행: 종료 코드 0, Bootstrap 씬 및 빌드 설정 파일 해시 불변 확인.
- 실제 Play Mode: Bootstrap → Lobby 전환, 서비스 인스턴스 1개 유지, 세션 생성/참가 준비, 바인더 연결, Local Preview 해제, 활성 Canvas와 입력 모듈, 방 생성/참가 버튼 활성, Bootstrap 언로드 확인.
- 위 결과는 로그의 `[BootstrapSmoke] ENTRY PASS`로 구분한다. 화면 이미지 품질이나 온라인 접속 성공을 의미하지 않는다.
- 초기 포커스 실패를 `LobbyUiController`에서 보완했고, 오프라인 smoke는 **종료 코드 0**으로 통과했다.
- 포커스 회귀: 생성/참가 버튼 재활성화 시 복원, 아직 비활성인 버튼 미선택, 기존 설정 버튼 선택 유지, 대기 중 사용자의 선택 변경/선택 해제 보존, 종료 팝업/방 코드 입력창 보호, 메뉴 복귀, 생성 요청 상태 전환 확인.
- 실제 Host: UI 방 만들기 → 세션 성공 → Host 1인 및 실제 방 코드 UI 반영 → 1인 경기 시작 제한 확인. 두 차례 재현했다. 임시 방에는 나가기 요청을 수행했다.
- 온라인 Host 전체 smoke: **종료 코드 1**. 방 종료 후 5초 대기해도 UI가 없었다. 관측값은 `activeUi=0, totalUi=0, scenePaths=<runtime>, lobby=null, sessionReady=true`이다.
- 초기 검사 도구에서 발생한 빈 씬 복원 예외는 도구를 수정했다. 시작 직후 Play Mode에 바로 진입할 때 발생한 Unity SearchDatabase 내부 예외는 초기화 대기를 추가한 두 차례 실행에서 재발하지 않았다.
- 로컬 로그: `C:/CodexTemp/bootstrap-133-validation/`의 `create.log`, `repeat-create.log`, `focus-r2.log`, `focus-final.log`, `host-r1.log`, `host-r2.log`. 이전 `smoke-r5.log`는 수정 전 실패 기록이다.

## 포커스 수정과 씬 복구 후속

기존 `LobbyUiController.Awake`가 방 만들기 버튼을 선택한 다음, 바인더 Start의 `SetLocalPreviewEnabled(false)`가 생성/참가 버튼을 일시 비활성화하면서 uGUI가 선택을 해제했다. 이번 수정은 해당 UI 갱신이 제거한 선택만 기억해, 같은 메인 메뉴에서 해당 버튼이 다시 활성화되고 현재 선택이 비어 있을 때 복원한다. 화면 전환/모달 진입/다른 선택 시에는 기억을 비운다. 바인더의 안전한 초기 비활성화는 그대로 유지했다.

방 종료 후 화면 소실은 별도 문제로 확인됐다. Fusion Multiple Peer는 세션 시작 시 Lobby 내용을 러너 소유 씬으로 옮기고, `Runner.Shutdown()` 때 해당 씬을 제거한다. 기존 `BootstrapSceneLoader`는 Lobby 씬을 다시 열지 않아 비활성 UI까지 포함한 Controller 수가 0이 됐다.

Network Task 142/MR !95는 씬 정리가 끝났는지를 `Scene.isLoaded`로 판정한 뒤 로컬 Lobby를 다시 열도록 수정했다. UI는 기존 화면이 실제로 파괴될 때만 퇴장 사유를 보존하고, 재생성된 Binder가 이를 한 번 소비해 토스트를 다시 표시한다. 새 방이 이미 붙어 있으면 지난 사유를 폐기한다. MR !95·!96 병합 뒤 새 빌드로 SelfLeft/HostLeft, UI 중복, 방 재생성, 이전 사유 재표시를 자동 재검증했고 모두 통과했다. 실제 네트워크 오류 강제 재현은 별도 항목으로 남긴다.

## 다중 피어 검증 결과 (2026-08-31)

동일 PC에서 **서로 다른 실행 파일 프로세스**로 Host 1명과 Client 1명/4명을 실행했다. 기존 네트워크 코드/Photon 설정을 사용했으며, 가짜 백엔드나 한 서비스 인스턴스로 인원수를 흉내 낸 검사가 아니다. 화면 출력 없이 실제 UI 버튼 이벤트와 방 코드 입력창을 통해 생성/참가/역할/준비/나가기를 요청했다.

| 항목 | 2인 | 5인 |
| --- | --- | --- |
| 동일 방 접속, 별도 본인 식별 | 통과 | 두 차례 통과 |
| 모든 피어의 참가자 목록/순서/역할/준비 값 일치 | 통과 | 두 차례 통과 |
| 실제 방 코드·인원·참가자 표시 개수 UI 일치 | 통과 | 두 차례 통과 |
| Host 집주인 희망, Client 도둑 희망 | 통과 | 두 차례 통과 |
| 전원 준비 후 시작 권한 | 모두 시작 불가 | Host만 가능, Client 4명 불가 |
| 준비 후 역할 변경 버튼 잠금 | 통과 | 두 차례 통과 |
| Client 준비 취소 → 시작 차단 → 재준비 반영 | 통과 | 두 차례 통과 |
| Client 자발적 이탈, 남은 목록/인원 갱신 | 통과(2→1) | 통과(5→4) |
| Host 종료 후 남은 Client의 세션 정리 | 남은 Client 없음 | 통과 |
| Host 이탈 사유 계약 | 검사 대상 Client 없음 | **실패: HostLeft 대신 NetworkError** |
| 이탈 후 메뉴 씬 복구 | 기존 결함 유지 | 기존 결함 유지 |

5인 전원 준비 시 모든 피어가 `count=5, max=5, allReady=true, phase=Waiting`이었다. Host는 `CanStartGame=true/StartBlockedReason=None`, Client 4명은 `CanStartGame=false/NotHost`였고 실제 UI 시작 버튼 상태도 일치했다. 경기 시작 버튼은 누르지 않았다.

### 추가로 발견한 종료 사유 불일치

- 5인 중 Client 한 명이 먼저 나간 뒤 Host 종료: 남은 Client 3명이 모두 `NetworkError`를 받았다.
- 별도 새 방에서 5인 전원 준비 후 **Host가 먼저 정상 나가기**: Client 4명이 모두 `NetworkError`를 받았다.
- `NetworkEnums.cs`의 `LobbyExitReason` 계약은 Host 종료 시 `HostLeft`를 요구한다. 이 차이를 성공으로 처리하지 않았다.
- 관측은 `inLobby=false, sessionReady=true, exitReason=NetworkError`이며, 프로세스 예외나 접속 실패를 뜻하는 것은 아니다. 종료 원인이 UI에 잘못 전달되는 문제다.
- 코드상 조사 후보: `RunnerCallbackRelay.OnShutdown(non-Ok)`는 일반 연결 오류 경로를 호출하고 `OnDisconnectedFromServer`는 Host 이탈 경로를 호출한다. 실제 콜백 순서/종료 사유 계측은 하지 않았으므로 구체적인 경합 원인은 아직 확정하지 않는다.
- Network 담당자가 원인 판정/종료 계약을 보완해야 한다. 메뉴 씬 재로드 누락과는 별도 문제이며 이번 UI 작업에서는 네트워크 코드를 수정하지 않았다.

### Network 수정 병합 후 재검증 (2026-09-01)

- 정확한 조합: UI `fcf9b13d` + Network/dev `3196e1ee`, merge commit `01b48800`.
- Unity 정적 검사와 C# 컴파일 통과. 오류 0, 기존 `LobbyUiIntegrationSlot.integrationNote` 경고 1건.
- 오프라인 Play Mode smoke에서 ENTRY, FOCUS, 최종 PASS를 확인했다.
- 새 로비 전용 Windows x64 Development 빌드 성공. 오류 0, 경고 1.
- 2인 Host 선이탈: Host `SelfLeft`, Client `HostLeft`, 메뉴 복구, 토스트, 재입장 통과.
- 5인 Client 선이탈: 자발적 Client `SelfLeft`, 이후 남은 Client의 `HostLeft`, 메뉴 복구, 토스트, 재입장까지 10단계 통과.
- 5인 Host 선이탈: 남은 Client 4명 전원 `HostLeft`, 메뉴 복구, 토스트, 재입장 통과.
- 각 재입장에서는 이전 종료 토스트가 새 파티 화면에 재표시되지 않았고, 다시 나간 뒤 새 `SelfLeft` 안내가 표시됐다.

### 테스트 빌드와 재현

- 빌드: Unity 6000.3.22f1 Windows x64 Development, 오류 0/기존 경고 3. 빌드 로그 `C:/CodexTemp/bootstrap-133-validation/peer-build-v1.log`.
- 실행 파일: `C:/CodexTemp/bootstrap-133-validation/peer-build-v1/GetOutLobbyProbe.exe`.
- 최종 재검증 빌드: 오류 0/경고 1. 로그 `C:/CodexTemp/bootstrap-133-validation/peer-build-network-merged-v1.log`, 실행 파일 `C:/CodexTemp/bootstrap-133-validation/peer-build-network-merged-v1/GetOutLobbyProbe.exe`.
- **Bootstrap(0), Lobby(1)만 포함하는 테스트 빌드**다. Game/Result 미포함이며 팀 배포용 본게임 빌드가 아니다.
- 개발 도구 `BootstrapPeerProbe.cs`는 `GETOUT_BOOTSTRAP_PEER_SMOKE && DEVELOPMENT_BUILD`일 때만 컴파일된다. 별도 실행 인자까지 있어야 켜지므로 일반 빌드/일반 실행에는 자동 방 생성이 없다.
- 빌드 메서드: `GetOut.UI.Editor.BootstrapPeerBuild.BuildWindowsLobbyProbe`. 환경 변수 `GETOUT_PEER_BUILD_OUTPUT`에 새 비어 있는 출력 폴더를 지정한다. 별도 define은 `BuildPlayerOptions.extraScriptingDefines`에만 넣으며 프로젝트 설정을 변경하지 않는다.

```powershell
./docs/Run-BootstrapPeerProbe.ps1 -Executable C:/CodexTemp/bootstrap-133-validation/peer-build-v1/GetOutLobbyProbe.exe -RunDirectory C:/CodexTemp/bootstrap-133-validation/my-new-5peer-run -Peers 5
```

`-HostLeavesFirst`를 추가하면 자발적 Client 이탈 단계를 생략하고 Client 4명 모두가 남아 있는 상태에서 Host 종료를 검사한다. 반드시 새 실행 폴더를 사용한다.

결과 위치:

- `peers-2-r1/summary.json`: 선택한 접속/상태/자발적 이탈 검사 통과, 종료 코드 0. 메뉴 복구는 별도 미해결로 명시.
- `peers-5-r1/summary.json`: 6개 체크포인트 통과 후 HostLeft 조건 불충족으로 실패. `07-host-left-timeout.json`에서 실제 수신 사유 확인 가능.
- `peers-5-r2-host-first/summary.json`: 접속/준비/세션 정리 통과, Client 4명의 종료 사유 계약 불일치를 명시해 실패, 시험 실행 스크립트 종료 코드 1.
- `run-network-merged-2-host-first-v1/summary.json`: 병합 후 2인 Host 선이탈·메뉴 복구·재입장 통과.
- `run-network-merged-5-client-first-v1/summary.json`: 병합 후 5인 Client 선이탈 포함 10단계 통과.
- `run-network-merged-5-host-first-v1/summary.json`: 병합 후 5인 Host 선이탈·남은 Client 4명의 `HostLeft`·재입장 통과.
- 각 폴더의 `03-all-ready.json`, `04-client-unready.json` 등에 모든 피어 관측값을 보존했다. 방 코드와 실제 이름은 결과 JSON에 없으며 방 코드/참가자 일치 확인에는 해시를 사용한다.
- 모든 시험 프로세스는 종료 코드 0으로 정상 종료했고, 활성 시험 프로세스는 남기지 않았다. 임시 방 코드를 전달한 `session.secret`만 삭제하고 로그/결과/빌드는 보존했다.
- Unity 빌드가 자동 저장한 URP 캐시, 폰트 글리프/기능 테이블, PlayerSettings 배칭, UnityConnect 설정 변경은 원복했다. Network/기존 씬/프리팹/패키지/Photon 설정은 보존했다.

## 아직 검증하지 않은 항목

- GUI에서의 실제 화면 표시, 마우스·키보드 조작 및 해상도별 시각 검증: 이번 검사는 화면 출력 없는 배치 Play Mode였다.
- 실제 카운트다운 시작/역할 최종 배정/Game 전환/스폰·이동·경기: 검사하지 않았다. 5인 준비와 시작 권한 검사까지만 수행했다.
- 서로 다른 PC·외부 네트워크의 지연/패킷 손실/방화벽, 실제 Steam 사용자 인증/초대, 시각/성능 QA는 검사하지 않았다.
- 본게임을 포함한 Windows 배포 빌드: 로비 전용 빌드 성공과 구분해야 한다. 개별 Build Profile의 씬 목록 오버라이드가 있으면 위 순서를 별도로 확인해야 한다.
- 레벨디자인 기존 누락: `Basement.LevelDesign2.prefab`, `prop_tree_A_TerrainTree.prefab`, `prop_tree_E_TerrainTree.prefab`의 부모 프리팹 참조 누락은 Task 131 기록을 따른다. 소유 모듈의 확인이 필요하며 이번 작업에서 임의 복구하지 않았다.
- Play Mode 종료 시 TMP 동적 폰트의 기능 테이블이 저장될 수 있다. 검증으로 생긴 폰트 변경은 Bootstrap 변경에 포함하지 않는다.

Jira는 진행 중으로 유지한다. 실패 검증을 통과로 바꾸거나 생략한 채 MR을 병합하지 않는다.
