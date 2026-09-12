# S315 파티 로비 초기 화면 복원 — 2026-09-12

## 범위와 기준

- Jira: S15P21E101-315, UI Story S81 / Network 공급 S259 연관. 상태는 진행 중이다.
- 사용자 준비 작업공간: `C:/w315`, `fix/S15P21E101-315-lobby-return-state`.
- 시작 HEAD: `cc6449ea1218b8d2c13d2443f3be54e505d2f36c` (확인된 UX/UI/dev).
- S297의 `C:/w297` 미커밋 교정은 가져오거나 수정하지 않았다. Unity 가져오기 캐시만 복사해 준비 시간을 줄였고 코드·에셋 원천은 S315 작업공간을 사용했다.

## 수정

`LobbyNetworkBinder.BindSession()`의 기존 세 현재값 반영 뒤에 다음 처리를 추가했다.

```csharp
if (_session.IsInLobby) { HandleLobbyEntered(); }
```

- 로비 씬 재로드로 늦게 생성된 UI가 `LobbyEntered` 재발행 없이 PartyLobby를 복원한다.
- 기존 `HandleLobbyEntered`를 사용하므로 바인더 내부 이탈 보류와 서비스별 과거 이탈 안내를 함께 정리한다.
- `IsInLobby=false`에서는 이 처리를 하지 않아 최초 메인 메뉴와 실제 이탈 사유 안내를 유지한다.
- 화면 전환과 로비 데이터 수신은 별개다. `Lobby`가 null이어도 화면은 복원하며, 기존 `LobbyAvailable` 구독과 구독 직후 조회가 데이터를 채운다. 새 구독·임의 대기 시간·서비스 우회는 추가하지 않았다.
- S297의 로드아웃 재연결 교정, 결과 UI/복귀 버튼 구현, 지속 소비자의 별도 재연결 정책은 이 변경에 포함하지 않았다.

## 실행한 검증

Unity 6000.3.22f1, `C:/w315/SSAFYE101`에서 실행했다.

| 검사 | 결과 | 범위 |
| --- | --- | --- |
| 컴파일 | 성공 | 새 Editor 검사와 런타임 바인더 포함 |
| `LobbyReturnStateCheck.RunBatch` 최초 EditMode 실행 | 통과 판정 철회 | 55개 조건의 PASS 앞에 Unity `ShouldRunBehaviour()` Assert가 남아 있어 성공 근거로 사용하지 않음 |
| 같은 검사 PlayMode 교정 후 재실행 | 55 assertions 통과 | 기존 로비 씬에서 오프라인 백엔드 사용. Error/Exception/Assert 검출을 유지하고 실행 모드만 교정 |
| `BootstrapLobbySmokeCheck.RunBatch` | ENTRY / FOCUS / 최종 PASS | 실제 Play Mode에서 Bootstrap→Lobby의 메인 메뉴, 서비스 유지·바인더·포커스 회귀 |
| `git diff --check` | 통과 | 변경 공백 검사 |
| 설정·폰트 보존 | 48/48 SHA-256 일치 | Unity 자동 feature cache·줄바꿈을 실행 전 상태로 복원 |

55개 배선 검사는 아래를 포함한다.

- 최초 false 상태의 메인 메뉴와 불필요한 종료 안내 미표시.
- SelfLeft / HostLeft / NetworkError별 안내 보존 및 한 번 소비, 다음 UI에서 중복 표시 방지.
- UI 생성 전에 완료된 로비 진입, true/null 순서의 화면 복원, 과거 이탈 보류·저장소 제거.
- 생성 성공 현재값 반영보다 로비 진입 처리를 뒤에 수행하여 UI 요청 상태 초기화.
- 실제 SessionCoordinator·LobbyCoordinator와 오프라인 백엔드로 두 가지 로컬 관점(방장/참가자)을 각각 주입. 데이터 지연·현재 방 코드 라벨·본인 항목·공급된 준비 대기 상태 확인.
- 반복 LobbyAvailable 구독 중복 방지, 명시적 해제 후 구독 0개, 재생성 후 이벤트 재발행 없는 화면·데이터 복원.
- 초기 false 이후 정상 LobbyEntered 이벤트 경로 유지.

최초 검사는 EditMode에서 Start/OnDestroy를 명시적으로 호출했다. 통합 재검사에서 알림 코루틴의 `ShouldRunBehaviour()` Assert를 발견해 기존 로그도 대조했고, 기존 PASS 표시만으로 내렸던 통과 판정을 철회했다. 런타임의 알림 코드를 우회하거나 Assert를 무시하지 않고 검사 진입점을 기존 로비 씬의 오프라인 PlayMode로 교정했다. 새 검사도 같은 프레임 안에서 배선의 생성·해제를 검사하므로 실제 복귀 씬 언로드나 네트워크 복제를 재현한 것은 아니다. 주입한 두 로컬 관점은 Host+Client 동시 실측과 다르다. 새 `.cs.meta`는 Unity가 생성했다.

로그:

- `C:/w315/ui315-return-state.log`
- `C:/w315/ui315-return-playmode.log` — 교정 후 최종 55개 PASS, 이전 EditMode 로그를 대체하는 성공 근거.
- `C:/w315/ui315-bootstrap-smoke.log`

재실행(각 검사가 편집기를 종료한 후 다음 명령 실행, `-quit`은 추가하지 않음):

```powershell
& 'C:/Program Files/Unity/Hub/Editor/6000.3.22f1/Editor/Unity.exe' -batchmode -projectPath C:/w315/SSAFYE101 -executeMethod GetOut.UI.Editor.LobbyReturnStateCheck.RunBatch -logFile C:/w315/ui315-return-state-rerun.log
& 'C:/Program Files/Unity/Hub/Editor/6000.3.22f1/Editor/Unity.exe' -batchmode -projectPath C:/w315/SSAFYE101 -executeMethod GetOut.UI.Editor.BootstrapLobbySmokeCheck.RunBatch -logFile C:/w315/ui315-bootstrap-smoke-rerun.log
```

## 남은 검증과 통합

- 실제 Host+Client의 경기 종료→같은 파티 로비 씬 재로드는 미실행이다. 결과 화면·Host 복귀 버튼 연결이 이 Task 밖이므로 오프라인 배선 검사로 전체 흐름 완료를 선언하지 않는다.
- 실제 복귀 시 양쪽 PartyLobby 표시, 방 코드·방장·참가자·희망 역할 유지, 준비 대기·카운트다운 초기화, 과거 이탈 알림 미표시를 확인해야 한다. 준비 초기화의 Network 구현을 이번 UI 테스트가 증명하는 것은 아니다.
- 실제 이탈/Host 종료 후에는 메인 메뉴와 올바른 종료 안내를 확인한다. 커서·카메라 복원도 최종 통합 구성에서 검증한다.
- S297 추가 교정과 함께 검증할 때는 각 Task 변경을 선별 통합한다. 이 브랜치에 기존 S297 미커밋 파일 전체를 덮어쓰지 않는다.
- Scene·Prefab·패키지·Network/Player/Interaction 소유 코드 변경 없음. 커밋·push·MR·병합·완료 전환은 하지 않았다.

## 9월 12일 통합 재검사 보완

- 기존 승인 검증 공간 `C:/w-t-main`, `codex/S15P21E101-297-t-main-test`, HEAD `796898bb899075905d13469b9214ef0f8e42d74a`에 S297 최신 미커밋 소스와 S315 바인더 세 줄을 선별 적용했다. 이 공간은 과거 T/main 통합 검증 기반이며 실제 UX/UI/dev 병합 결과가 아니다.
- 결합 구성의 오프라인 PlayMode 복원 55개와 휠·포커스·카메라 회귀 143개가 통과했다. S315 구현 공간의 PlayMode 복원 55개도 별도로 재실행해 통과했다.
- S315 설정·폰트는 이번 재실행 전 백업과도 48/48 SHA-256 일치하도록 복원했다. S315 런타임 변경은 바인더 세 줄뿐이며, S297 구현 소스를 이 브랜치에 복사하지 않았다.
- 실제 Host+Client 경기 복귀 미검증은 그대로다. 통합 상세는 `C:/w-t-main/docs/ui_ux/S297_review/INTEGRATION_S297_S315.md`에 기록한다.
