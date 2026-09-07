# Network 전달: Bootstrap·5인 로비 검증 보완 요청

작성일: 2026-08-31. 관련 UI Task: **S15P21E101-133**, Story: **S15P21E101-81**.

## 결론

실제 Host 1명 + Client 4명의 접속·로비 상태 동기화는 통과했습니다. 다만 아래 두 문제 때문에 전체 온라인 통합 검증은 아직 실패 상태입니다. Network 측에서 종료 처리와 씬 복구 경계를 검토하고, 수정 Task 및 담당 범위를 연결해주시기 바랍니다.

| 문제 | 실제 결과 | 필요한 보완 |
| --- | --- | --- |
| 1. 방 종료 후 메뉴 소실 | 세션은 정리되지만 Lobby UI를 가진 씬도 사라짐 | 종료·씬 정리 완료 후 로컬 메인 메뉴 복구 |
| 2. Host 이탈 사유 불일치 | 남은 Client가 `HostLeft` 대신 `NetworkError` 수신 | 종료 원인 분류 및 이벤트 전달 보완 |

두 문제는 서로 별개입니다. UI 문구만 바꾸거나 패널만 다시 켜는 것으로 두 문제를 해결할 수 없습니다.

## 검증 환경과 현재 공유 상태

- Unity `6000.3.22f1`, 기준 통합 커밋 `ee521472`.
- UI 작업 브랜치: `feat/S15P21E101-133-bootstrap-scene`.
- 이번 묶음은 사용자 승인에 따라 Bootstrap 씬·UI 포커스 수정·검사 도구·문서를 함께 제공하는 **Task 133 공유용 커밋**입니다. 위 작업 브랜치의 공유 커밋을 기준으로 재현하고, 푸시 완료 여부와 정확한 SHA는 Task 133의 공유 결과 안내를 확인해주세요. `main`을 받는 것만으로 이번 재현 환경이 제공되는 것은 아닙니다.
- 같은 Windows PC의 독립 프로세스 2개/5개로 실제 Photon 접속. 가짜 참가자 데이터가 아닙니다.
- 테스트 빌드는 Bootstrap(0), Lobby(1)만 포함합니다. 본게임 배포용 빌드가 아닙니다.
- Bootstrap은 기존 NetworkServices 프리팹 인스턴스에 기존 BootstrapSceneLoader를 씬 오버라이드로 부착했습니다. 로비 인덱스 1, 게임 인덱스 2, 로비 플레이어 스폰 및 강제 전환 버튼은 false입니다.
- Network 런타임·원본 프리팹·기존 Lobby/Game 씬·Photon 설정·패키지는 UI 측에서 수정하지 않았습니다.
- 화면 출력 없는 검사이므로 실제 시각 품질·다른 PC/외부망·Steam 인증·본게임 진입/스폰/이동 검증은 포함하지 않습니다.

## 문제 1 — 방 종료 후 메인 메뉴 씬 복구 누락

### 재현 및 관측

1. Bootstrap으로 실행하고 메인 메뉴에서 방을 생성합니다.
2. 파티 로비 진입과 방 코드/Host 표시를 확인합니다.
3. UI의 나가기를 누릅니다.
4. 종료 후 5초가 지나도 메뉴가 복구되지 않습니다. 실제 관측: `activeUi=0, totalUi=0, scenePaths=<runtime>, lobby=null, sessionReady=true`.

Host 단독 검사에서 두 차례 관측했고 다중 피어 종료에서도 UI Controller가 없어지는 상태를 확인했습니다. 단순 비활성 패널이 아니라 씬/Controller 자체가 사라집니다.

### 확인한 코드와 요청

- 현재 Multiple Peer 구성에서 `FusionLobbyBackend.LeaveSession`의 Runner 종료가 소유 씬 정리로 이어집니다.
- `Assets/Scripts/Network/Session/BootstrapSceneLoader.cs`의 `HandleLobbyExited`는 현재 `DetachLobby()`만 수행합니다.
- 세션 종료 요청과 실제 Runner/씬 정리 완료 시점을 구분하고, **정리 완료 후 로컬 Lobby 씬을 다시 준비할 책임과 완료 신호**를 정해주세요. 종료 이벤트 직후 고정 시간 대기만으로 우회하는 방식은 피해주세요.
- `SelfLeft`, `HostLeft`, 실제 `NetworkError` 각각에서 동일한 복구 경로를 사용할 수 있는지 확인해주세요. 중복 콜백/늦은 콜백 때문에 씬이 중복 로드되거나 새 세션이 정리되지 않아야 합니다.
- UI 씬이 재생성되므로 종료 안내가 필요하면 사유를 새 UI가 받을 때까지 보존·전달하는 방식도 맞춰야 합니다. Network는 enum을 전달하고 현지화 문구는 UI가 담당합니다.
- 이것은 **세션 종료 후 각 사용자의 메인 메뉴 복구**입니다. 방을 유지한 파티 로비 복귀 및 게임 중 Host 동기화 씬 전환과 구분해주세요. 기존 온라인 씬 전환을 UI의 개별 LoadScene 호출로 대체하자는 요청이 아닙니다.

### 완료 기준

- 나간 사용자는 메인 메뉴로 돌아와 방 생성/참가를 다시 할 수 있습니다.
- NetworkServices, Lobby UI, 입력/EventSystem이 중복 생성되지 않고 바인더가 새 서비스 상태를 받습니다.
- Client만 나가면 남은 방과 참가자들은 유지됩니다. Host가 나가면 남은 Client들도 안전하게 메뉴로 복구됩니다.
- 위 흐름을 반복해도 구독 누적·빈 화면·이전 종료 사유의 재표시가 없습니다.

## 문제 2 — Host 정상 이탈을 NetworkError로 전달

### 재현 및 관측

1. Host 1명 + Client 4명이 같은 방에 참가합니다.
2. 희망 역할과 준비 상태 동기화를 확인합니다. 경기 시작은 누르지 않습니다.
3. Host가 UI의 나가기를 누릅니다.
4. 남은 Client 4명 모두 `inLobby=false, sessionReady=true, exitReason=NetworkError`가 됩니다.

다른 실행에서는 Client 한 명을 먼저 내보낸 후 Host가 나갔고, 남은 Client 3명 모두 같은 사유를 받았습니다. `NetworkEnums.cs`의 `LobbyExitReason` 계약상 남은 사용자는 `HostLeft`를 받아야 합니다. 연결 자체가 실패했다거나 프로세스가 비정상 종료했다는 뜻은 아닙니다.

### 조사 후보와 요청

- `Assets/Scripts/Network/Session/RunnerCallbackRelay.cs`: `OnDisconnectedFromServer`는 `HostLost`, `OnShutdown(non-Ok)`는 일반 `Disconnected` 경로를 호출합니다.
- **실제 콜백 순서와 원래 ShutdownReason/NetDisconnectReason은 아직 계측하지 않았습니다. 경합 원인으로 확정하지 않습니다.** 각 경로의 원인 값과 세션 수명주기를 기록해 확인해주세요. 방 코드·인증정보는 로그에 넣지 마세요.
- Host 정상 나가기, Client 본인 나가기, 실제 연결 오류를 구분하고 종료 사유를 한 번만 확정·전달해주세요. 일반 오류가 이미 확정한 사유를 덮어쓰거나 이전 세션 이벤트가 새 세션에 영향을 주지 않아야 합니다.
- 모든 `NetworkError`를 `HostLeft`로 일괄 치환하거나 UI에서 추정하여 치환하지 마세요. 실제 오류 경로는 유지해야 합니다.

### 완료 기준

- Host 정상 이탈: 본인 `SelfLeft`, 남은 Client 전원 `HostLeft`.
- Client 자발적 이탈: 본인 `SelfLeft`, 남은 방 유지.
- 실제 통신 오류: 원인에 맞는 `NetworkError` 전달 및 안전한 정리. Host 프로세스 강제 종료 등의 경계 사례는 별도 재현 후 계약에 맞게 확인합니다.
- 두 5인 재현 순서 모두 통과하고 문제 1의 메뉴 복구까지 함께 확인합니다.

## 이미 통과한 항목과 재검증 범위

통과: 동일 방 참가, 피어별 본인 식별, 참가자 목록/순서/희망 역할/준비 상태 일치, 방 코드·인원·참가자 표시 수, 준비 후 역할 변경 잠금, 5인 전원 준비 시 Host만 시작 가능, 준비 취소 시 시작 차단, Client 이탈 후 인원 갱신.

수정 후에는 위 항목의 회귀 검사와 함께 메뉴 복구 → 재생성/재참가까지 검사해야 합니다. 현재 `Run-BootstrapPeerProbe.ps1`은 종료 사유를 검사하지만 메뉴 복구를 성공 조건으로 강제하지 않고 별도 결함으로 기록합니다. **스크립트 종료 코드 0만으로 두 문제 모두 해결됐다고 판단하지 마세요.** UI 측에서 메뉴 복구/재진입 검사를 추가하거나 재현 가능한 수동 검증을 보완할 예정이며, Host 단독 `RunHostBatch`의 메뉴 복구 검사도 다시 실행해야 합니다.

## 증거와 재현 자료

상세 환경·빌드/실행 방법: [BOOTSTRAP_SCENE_INTEGRATION.md](BOOTSTRAP_SCENE_INTEGRATION.md).

아래는 **UI 작업자 PC의 로컬 경로**입니다. 전달받은 문서만으로 담당자 PC에서 열리지 않습니다. 필요하면 민감정보를 검토한 결과 JSON을 별도 첨부합니다.

- `C:/CodexTemp/bootstrap-133-validation/host-r2.log`: 메뉴 복구 실패 관측.
- `C:/CodexTemp/bootstrap-133-validation/peers-5-r1/07-host-left-timeout.json`: Client 선이탈 후 나머지 3명의 종료 사유.
- `C:/CodexTemp/bootstrap-133-validation/peers-5-r2-host-first/07-host-disconnected.json`: Host 선이탈 후 Client 4명의 종료 사유.
- 각 실행 폴더의 `summary.json`, `03-all-ready.json`, `04-client-unready.json`: 실행 결과와 정상 동기화 증거.

테스트 프로세스는 모두 정상 종료했고 임시 `session.secret`은 제거했습니다. 로그·결과·로비 전용 빌드는 보존했습니다. **이전 실행 파일은 수정 전 코드이므로 수정 검증 시 반드시 새 코드로 재빌드**해야 합니다.

## 공유·수정·병합 순서 제안

1. UI가 Task 133의 필요한 씬/설정/코드/검사 도구/문서와 Unity `.meta`를 선별해 **기능 브랜치에 커밋·푸시**하고 SHA를 전달합니다. 자동 저장 캐시, 개인 지침, Library, 빌드 산출물, 비밀값은 제외합니다.
2. 기능 브랜치 → `UX/UI/dev` **Draft MR**에 두 미해결 문제와 Network 수정 의존성을 명시합니다. 이것은 공유·검토용이며 병합하지 않아도 코드를 받을 수 있습니다.
3. Network는 별도 수정 Task/브랜치에서 원인 분류 및 복구 책임을 보완합니다. UI 씬/프리팹을 Network 모듈 브랜치에 통째로 병합할 필요는 없습니다.
4. 공유된 UI 커밋과 Network 수정 커밋을 합친 별도 통합 검증 환경에서 새 빌드로 재검사합니다. 기존 작업 폴더와 안정화 브랜치는 보존합니다.
5. 실패 항목 해결 및 회귀 검증 후 모듈별 MR과 통합 절차를 진행합니다. 의존성이 상대 브랜치에만 있으면 단독 MR 검증을 통과했다고 쓰지 말고 정확한 조합을 명시합니다.

**진단을 시작하기 위해 main 선병합은 필요하지 않습니다. 작업물을 공유하는 커밋·푸시와 안정화 브랜치에 반영하는 병합은 별도 단계입니다.** 이번 사용자 승인 범위는 공유용 커밋·푸시이며, Draft MR 생성 및 병합은 별도 요청 사항입니다. 공유를 검증 통과나 수정 완료로 해석하지 않습니다.
