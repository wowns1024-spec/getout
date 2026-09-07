# GetOut UI–Network 데이터 계약 v1.1 변경 제안서

> 문서 상태: **Agreed**
> 작성일: 2026-08-25
> 합의일: 2026-08-25
> UI 합의자: E / UX·UI
> Network 합의자: J1 / Network
> 관련 Jira: [S15P21E101-53](https://ssafy.atlassian.net/browse/S15P21E101-53)
> 관련 UI Story: [S15P21E101-17](https://ssafy.atlassian.net/browse/S15P21E101-17)
> 관련 Network Story: [S15P21E101-41](https://ssafy.atlassian.net/browse/S15P21E101-41)
> 기존 합의 문서: [UI_NETWORK_DATA_CONTRACT_v1.md](./UI_NETWORK_DATA_CONTRACT_v1.md)
> 기준 Network 구현: `origin/Network/dev` 커밋 `fbbf18d3`의 `ISessionService`, `SessionCoordinator`, `FusionSessionBackend`
> Network 검토 회신: `Network_DataContract_v1_1_Review_Reply.md` — 제안 6개 항목 동의, 추가 요청 2건 수용

## 1. 목적

Photon 100 CCU 하드 캡에 도달하면 `ShutdownReason.MaxCcuReached`가 발생한다. 현재 Network 구현은 이 값을 일반 `NetworkError`로 변환하므로 UI는 다음 상황을 구분할 수 없다.

- 사용자의 네트워크 또는 일반 연결 문제
- Photon 애플리케이션 전체의 동시 접속 수용량 초과

수용량 초과는 방 하나가 가득 찬 `RoomFull`과도 의미가 다르다. 이 제안서는 기존 세션 API와 이벤트 흐름을 최대한 유지하면서 방 생성과 방 참가 양쪽에서 수용량 초과를 구분하는 최소 계약 변경을 정의한다.

이 문서는 UI와 Network가 2026-08-25에 합의한 v1.1 변경 근거다. 기준 계약은 `UI_NETWORK_DATA_CONTRACT_v1.md`의 v1.1 내용이며, Network 계약 코드는 별도 구현 Task와 기능 브랜치에서 반영한다.

## 2. 조사 결과와 현재 문제

### 2.1 Photon 동작

- 100 CCU 플랜은 하드 캡이며 추가 클라이언트는 연결·인증 단계에서 거부될 수 있다.
- Fusion은 해당 상황을 `ShutdownReason.MaxCcuReached`로 전달한다.
- 방 생성과 방 참가는 모두 Photon 연결을 시작하므로 양쪽에서 발생할 수 있다.
- 이 실패는 특정 방의 정원이 찬 `ShutdownReason.GameIsFull`과 다른 상황이다.

참고: [Photon Pricing — CCU 제한 동작](https://doc.photonengine.com/photon/current/pricing), [Fusion Subscription Error Cases](https://doc.photonengine.com/fusion/current/troubleshooting/subscription-error-cases)

### 2.2 현재 Network 변환 경로

```text
ShutdownReason.MaxCcuReached
  → FusionSessionBackend.ToOutcome()의 default
  → SessionStartOutcome.NetworkError
  → 생성: CreateRoomState.Error
  → 참가: JoinRoomFailure.NetworkError
```

현재 생성 경로는 `AsyncOperationState.Error`만 제공하므로 구체적인 실패 원인을 알 수 없다. 참가 경로는 실패 enum을 제공하지만 `MaxCcuReached`에 대응하는 값이 없다.

### 2.3 현재 UI에서 발생하는 문제

- 사용자는 서버 수용량 초과를 자신의 네트워크 문제로 오해한다.
- 같은 입력을 반복하거나 네트워크 설정을 점검하는 잘못된 다음 행동을 선택할 수 있다.
- 생성과 참가에서 서로 다른 문구가 노출될 수 있다.
- `RoomFull`을 재사용하면 방 하나의 정원과 서비스 전체 수용량이 같은 의미가 된다.

## 3. 제안 원칙

1. Photon과 Fusion 타입을 public UI 계약에 노출하지 않는다.
2. 사용자 문구는 UI가 Localization 키로 변환한다.
3. `RoomFull`의 기존 의미를 변경하지 않는다.
4. 생성과 참가 모두에서 동일한 사용자 의미인 `ServiceCapacityReached`를 사용한다.
5. 기존 상태·완료 이벤트를 재사용하고 중복 알림을 만드는 공통 오류 이벤트를 추가하지 않는다.
6. UI 또는 Network의 자동 재시도를 추가하지 않는다.
7. 기존 참가 실패 후 1초 쿨다운만 유지하고 Photon 전용 쿨다운을 추가하지 않는다.

## 4. 권장 계약 변경

### 4.1 `CreateRoomFailure` 추가

방 생성 실패 사유를 UI가 조회할 수 있도록 public enum을 추가한다.

```csharp
namespace GetOut.Network
{
    public enum CreateRoomFailure
    {
        None = 0,
        ServiceCapacityReached,
        NetworkError
    }
}
```

| 값 | 의미 | UI 기본 행동 |
| --- | --- | --- |
| `None` | 실패 없음 | 오류 메시지 없음 |
| `ServiceCapacityReached` | Photon 애플리케이션의 접속 수용량 초과 | 잠시 후 다시 시도하도록 안내 |
| `NetworkError` | 그 밖의 연결·인증·타임아웃 또는 일반 생성 실패 | 네트워크 확인 후 재시도 안내 |

방 코드 충돌이 내부 재시도 상한까지 이어지는 현재 예외적 경로와 예상하지 못한 예외는 기존 동작을 유지해 `NetworkError`로 처리한다. 이를 더 세분화하는 것은 이번 변경 범위에 포함하지 않는다.

### 4.2 `ISessionService.LastCreateRoomFailure` 추가

```csharp
public interface ISessionService
{
    // 기존 멤버 유지
    CreateRoomFailure LastCreateRoomFailure { get; }
}
```

별도의 `CreateRoomCompleted` 이벤트는 추가하지 않는다. UI는 기존 `CreateRoomStateChanged`를 받고 다음 규칙으로 속성을 읽는다.

| `CreateRoomState` | `LastCreateRoomFailure` 불변 조건 |
| --- | --- |
| `Idle` | `None` |
| `Loading` | `None` |
| `Success` | `None` |
| `Error` | `ServiceCapacityReached` 또는 `NetworkError` |

구현은 실패 사유를 먼저 저장한 뒤 `CreateRoomStateChanged(Error)`를 발생시켜야 한다. 그래야 구독자가 이벤트 처리 중 확정된 실패 사유를 읽을 수 있다. 새 생성 요청을 시작하거나 로비 퇴장으로 상태를 초기화할 때는 `None`으로 되돌린다.

### 4.3 `JoinRoomFailure.ServiceCapacityReached` 추가

기존 `JoinRoomResult`와 `JoinRoomCompleted` 이벤트는 유지하고 enum 값만 추가한다.

```csharp
public enum JoinRoomFailure
{
    None = 0,
    InvalidCode,
    NotFound,
    RoomFull,
    MatchInProgress,
    NetworkError,
    ServiceCapacityReached
}
```

새 값은 마지막에 추가해 기존 `NetworkError`의 숫자값을 보존한다. 현재 계약이 enum 숫자를 저장하거나 전송하도록 요구하지는 않지만, 기존 구현과 테스트의 불필요한 호환성 위험을 만들지 않는다.

`ServiceCapacityReached` 결과의 필드는 다음과 같이 제안한다.

```csharp
new JoinRoomResult(
    JoinRoomFailure.ServiceCapacityReached,
    preserveRoomCode: true,
    canRetry: true)
```

- 입력한 방 코드는 오류 원인이 아니므로 보존한다.
- 사용자는 수용량이 낮아진 뒤 같은 코드로 재시도할 수 있다.
- `CanRetry == true`는 자동 재시도를 뜻하지 않는다.
- 참가 버튼은 기존 1초 쿨다운 동안만 비활성화하고 이후 다시 활성화한다.

### 4.4 Network 내부 `SessionStartOutcome` 추가

```csharp
public enum SessionStartOutcome
{
    Success = 0,
    RoomNotFound,
    RoomFull,
    MatchInProgress,
    RoomCodeTaken,
    NetworkError,
    ServiceCapacityReached
}
```

Network 내부 enum도 같은 이유로 새 값을 마지막에 추가한다.

`FusionSessionBackend.ToOutcome()`에는 다음 변환을 추가한다.

```csharp
case ShutdownReason.MaxCcuReached:
    return SessionStartOutcome.ServiceCapacityReached;
```

Network 내부 타입명도 public 계약과 같은 `ServiceCapacityReached`를 사용해 의미 변환 누락을 줄인다.

## 5. 요청별 동작 계약

### 5.1 방 생성

```text
RequestCreateRoom()
  → LastCreateRoomFailure = None
  → CreateRoomState = Loading
  → MaxCcuReached 수신
  → LastCreateRoomFailure = ServiceCapacityReached
  → CreateRoomState = Error
  → CreateRoomStateChanged(Error)
```

UI 처리:

- 로딩 표시를 종료한다.
- 수용량 초과 안내를 표시한다.
- `CanCreateRoom == true`이고 상태가 `Loading`이 아니면 방 만들기 버튼을 다시 활성화한다.
- 자동 재시도와 추가 쿨다운은 적용하지 않는다.

### 5.2 방 참가

```text
RequestJoinRoom(roomCode)
  → JoinRoomState = Loading
  → MaxCcuReached 수신
  → 기존 1초 참가 쿨다운 시작
  → JoinRoomState = Error
  → JoinRoomCompleted(ServiceCapacityReached, preserveRoomCode: true, canRetry: true)
```

UI 처리:

- 로딩 표시를 종료한다.
- 입력한 방 코드를 유지한다.
- 수용량 초과 안내를 표시한다.
- 기존 `CanRequestJoin` 값에 따라 버튼을 갱신한다.
- 1초 뒤 `SessionAvailabilityChanged`를 받으면 버튼 상태를 다시 계산한다.

### 5.3 성공 이벤트 순서

이번 변경은 성공 이벤트 순서를 바꾸지 않는다.

- 생성 성공: `CreateRoomStateChanged(Success)` → `LobbyEntered`
- 참가 성공: `JoinRoomStateChanged(Success)` → `JoinRoomCompleted(Success)` → `LobbyEntered`

## 6. UI 문구와 Localization 제안

Network는 enum만 전달하고 아래 문구를 직접 보내지 않는다.

| 키 후보 | 한국어 | 영어 |
| --- | --- | --- |
| `ui.session.failure.service_capacity_reached` | 현재 서버 이용자가 많아 접속할 수 없습니다. 잠시 후 다시 시도해 주세요. | The server is currently at capacity. Please try again shortly. |
| `ui.session.failure.network_error` | 연결에 실패했습니다. 네트워크 상태를 확인한 뒤 다시 시도해 주세요. | Connection failed. Check your network and try again. |

`Photon`, `CCU`, `MaxCcuReached`와 요금제 정보는 사용자 문구에 노출하지 않는다.

## 7. UI 상태 비교

| 상황 | 안내 의미 | 방 코드 | 재시도 | 추가 쿨다운 |
| --- | --- | --- | --- | --- |
| `RoomFull` | 입력한 방의 5인 정원이 가득 참 | 유지 | 가능 | 없음 — 기존 참가 1초 쿨다운만 적용 |
| `ServiceCapacityReached` | 서비스 전체의 동시 접속 수용량 초과 | 유지 | 가능 | 없음 — 기존 참가 1초 쿨다운만 적용 |
| `NetworkError` | 일반 연결·인증·타임아웃 문제 | 유지 | 가능 | 없음 — 기존 참가 1초 쿨다운만 적용 |

세 상황은 다음 행동이 비슷하더라도 원인 안내가 다르므로 하나의 enum 값으로 합치지 않는다.

## 8. 선택하지 않은 대안

### 8.1 `JoinRoomFailure`에만 값 추가

방 생성에서도 같은 오류가 발생하므로 요구사항의 절반만 해결한다.

### 8.2 `RoomFull` 재사용

특정 방의 5인 정원과 Photon 애플리케이션 전체의 CCU 한도를 구분할 수 없다.

### 8.3 공통 `SessionFailureOccurred` 이벤트 추가

참가 경로에서 기존 `JoinRoomCompleted`와 함께 발생하면 같은 실패에 대해 팝업이나 토스트가 두 번 표시될 수 있다. 어느 요청의 실패인지 연결하기 위한 요청 종류 필드도 추가해야 하므로 최소 변경이 아니다.

### 8.4 기존 `NetworkError` 유지

사용자에게 잘못된 원인과 다음 행동을 안내하는 현재 문제가 해결되지 않는다.

## 9. 구현 영향 범위

### 9.1 Network 변경 대상

- `Contracts/NetworkEnums.cs`
  - `CreateRoomFailure` 추가
  - `JoinRoomFailure.ServiceCapacityReached` 추가
- `Contracts/ISessionService.cs`
  - `LastCreateRoomFailure` 속성 추가
- `Session/SessionStartOutcome.cs`
  - `ServiceCapacityReached` 추가
- `Session/FusionSessionBackend.cs`
  - `ShutdownReason.MaxCcuReached` 변환 추가
  - 매핑되지 않은 `ShutdownReason`을 `[Session]` 경고 로그로 기록한 뒤 `NetworkError`로 변환
- `Session/SessionCoordinator.cs`
  - 생성 실패 사유 저장·초기화
  - 참가 결과 변환 추가
- `Session/SessionServiceDebugGUI.cs`
  - `LastCreateRoomFailure`를 표시해 개발 빌드에서 생성 실패 사유를 수동 검증
- `Tests/SessionCoordinatorTests.cs`
  - 생성·참가 수용량 초과 매핑과 이벤트 시점 테스트 추가

매핑되지 않은 종료 사유의 기본 처리는 다음 형식을 사용한다.

```csharp
default:
    Debug.LogWarning($"[Session] 매핑되지 않은 종료 사유: {reason}");
    return SessionStartOutcome.NetworkError;
```

`SessionServiceDebugGUI`는 기존 `#if UNITY_EDITOR || DEVELOPMENT_BUILD` 조건을 유지하며 Release Build에 포함하지 않는다.

### 9.2 UI 변경 대상

- 방 생성 화면
  - `CreateRoomStateChanged(Error)`에서 `LastCreateRoomFailure` 조회
  - 실패 사유별 Localization 매핑
- 방 참가 화면
  - `JoinRoomFailure.ServiceCapacityReached` 매핑
  - 방 코드 유지와 기존 쿨다운 후 재시도 처리
- 공통 오류 표시
  - 같은 Localization 키를 사용해 생성·참가 문구의 의미 통일

## 10. 필수 검증 시나리오

| 번호 | 시나리오 | 기대 결과 |
| --- | --- | --- |
| 1 | Host 생성에서 `ServiceCapacityReached` 반환 | `Error`, 생성 실패 사유 구분, 로비 미진입 |
| 2 | Client 참가에서 `ServiceCapacityReached` 반환 | 참가 결과 구분, 코드 유지, `CanRetry == true` |
| 3 | 참가 수용량 초과 직후 | 기존 1초 동안 `CanRequestJoin == false` |
| 4 | 참가 쿨다운 종료 | `SessionAvailabilityChanged` 후 재시도 가능 |
| 5 | 일반 `NetworkError` | 기존 일반 네트워크 오류 문구 유지 |
| 6 | 특정 방 `RoomFull` | 서비스 수용량 초과 문구를 사용하지 않음 |
| 7 | 생성 성공 | 실패 사유 `None`, 기존 성공 이벤트 순서 유지 |
| 8 | 생성 실패 후 재요청 | 이전 실패 사유를 `None`으로 초기화한 뒤 로딩 시작 |

Photon 100 CCU를 실제로 채우는 통합 테스트는 필수 단위 테스트 범위에서 제외한다. `ISessionBackend` 가짜 구현으로 `ServiceCapacityReached`를 반환해 계약 변환과 UI 반응을 검증한다.

`ShutdownReason.MaxCcuReached`가 실제 100 CCU 환경에서 관측된 적은 없다는 제한을 남긴다. Photon이 다른 종료 사유를 전달할 가능성을 발견할 수 있도록 매핑되지 않은 `ShutdownReason`을 경고 로그로 기록하고, 개발 빌드의 `SessionServiceDebugGUI`에서 마지막 생성 실패 사유를 표시한다. 실제 응답을 관측하면 이 계약과 매핑을 다시 검토한다.

## 11. 합의 결과

| 항목 | 결과 |
| --- | --- |
| `CreateRoomFailure`, `LastCreateRoomFailure`, `ServiceCapacityReached` 명칭 | 동의 |
| 새 완료 이벤트 없이 기존 상태 이벤트와 실패 사유 속성 조합 | 동의 |
| 생성 실패 사유를 상태 이벤트보다 먼저 확정 | 동의 |
| 참가 결과의 `PreserveRoomCode == true`, `CanRetry == true` | 동의 |
| Photon 전용 추가 쿨다운과 자동 재시도 없음 | 동의 |
| 제시된 Network 변경 파일과 단위 테스트 범위 | 동의 |
| `SessionServiceDebugGUI`에 생성 실패 사유 표시 | Network 추가 요청, UI 수용 |
| 매핑되지 않은 `ShutdownReason` 경고 로그 | Network 추가 요청, UI 수용 |

## 12. 합의 후 처리 현황

| 순서 | 처리 | 상태 |
| --- | --- | --- |
| 1 | 이 제안서에 Network 검토자, 합의일과 최종 결정 기록 | 완료 |
| 2 | 기존 `UI_NETWORK_DATA_CONTRACT_v1.md`를 v1.1 내용으로 갱신하고 변경 이력 추가 | 완료 |
| 3 | Network 모듈에서 별도 구현 Task와 기능 브랜치로 계약 코드·테스트 변경 | 대기 |
| 4 | Network MR 링크와 커밋을 계약 문서의 통합 기록에 추가 | 대기 |
| 5 | UI 바인딩 구현 후 Host·Client 실패 경로 검증 | 대기 |
| 6 | 구현과 통합 검증이 끝난 뒤 계약 상태를 `Implemented`, `Verified` 순서로 갱신 | 대기 |

## 13. 변경 기록

| 날짜 | 상태 | 내용 |
| --- | --- | --- |
| 2026-08-25 | Proposed | `MaxCcuReached`를 생성·참가에서 구분하기 위한 최소 계약 변경안 작성 |
| 2026-08-25 | Agreed | Network 검토 6개 항목 동의 및 디버그 표시·미매핑 종료 사유 경고 로그 추가 요청 수용 |
