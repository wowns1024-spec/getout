# 본게임 HUD 설계 전달 및 최종 QA 기록

| 항목 | 내용 |
| --- | --- |
| 문서 상태 | Design Handoff v2.6 |
| 검토일 | 2026-09-04 |
| 관련 Jira | Story `S15P21E101-32`, Task `S15P21E101-44`, Task `S15P21E101-193` |
| Figma | [GetOut UI/UX](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z) |
| 기준 화면 | 1920×1080 |
| 지원 언어 | 한국어, 영어 |
| 기준 폰트 | Noto Sans KR |

## 1. 목적과 범위

이 문서는 2주 차 본게임 HUD Figma 산출물과 이후 사용자 승인 Style Frame을 Git에서 추적할 수 있도록 인덱스화하고, Unity 구현자가 필요한 화면 상태·데이터 의미·검증 결과를 한곳에 전달한다.

포함 범위는 다음과 같다.

- 역할 소개 카드
- 공통 인게임 HUD
- 집주인 HUD
- 도둑 HUD
- 문맥 상호작용 안내와 유지 진행도
- Figma 단계의 한국어·영어, 오버플로, 겹침, 폰트 QA 기록
- 사용자 승인·조건부·탐색·보류 Style Frame과 화면 연결 문서 인덱스

다음 항목은 이 문서의 완료 범위가 아니다.

- Unity uGUI Prefab과 런타임 로직 구현
- 실제 인게임 HUD 데이터 API 확정과 네트워크 연동 검증
- 3주 차 상태이상과 탈출 도둑 관전의 Unity 런타임 구현·복합 상태 QA
- 설정 화면과 공통 결과 화면의 최종 재설계·구현
- 실제 빌드에서의 화면비·해상도 QA

## 2. 기준 문서와 책임 경계

판단 우선순위는 게임 규칙, UI/UX 전략, 합의된 데이터 계약, Figma 시안 순서로 적용한다.

- 게임 규칙: [GAME_RULES.md](./GAME_RULES.md)
- UI/UX 원칙과 주차별 범위: [UI_UX_STRATEGY.md](./UI_UX_STRATEGY.md)
- 메뉴·로비 데이터 계약: [UI_NETWORK_DATA_CONTRACT_v1.md](./contracts/UI_NETWORK_DATA_CONTRACT_v1.md)
- 시각·레이아웃 기준: [GetOut UI/UX Figma](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z)
- 승인·조건부·탐색 산출물 구분: [Style Frame 산출물 인덱스](./ui_ux/styleframes/README.md)

`UI_NETWORK_DATA_CONTRACT_v1.md`의 현재 합의 범위는 메뉴·방 참가·로비이다. 본게임 역할별 HUD 데이터 계약은 제외되어 있으므로, 이 문서의 필드 이름은 **구현 API가 아니라 설계 입력의 의미 요구사항**이다.

UI는 Host가 확정한 상태를 표시하며 승패, 상호작용 성공, 상태이상 적용 여부를 자체 계산하지 않는다. Fusion 타입은 UI에 직접 노출하지 않고 역할별 상태를 UI 전용 모델로 변환한다.

## 3. Jira 산출물 범위

| Jira | 산출물 | 상태 |
| --- | --- | --- |
| `S15P21E101-36` | 역할 소개 카드 | 완료 |
| `S15P21E101-35` | 공통 인게임 HUD | 완료 |
| `S15P21E101-33` | 집주인 HUD | 완료 |
| `S15P21E101-34` | 도둑 HUD | 완료 |
| `S15P21E101-37` | 문맥 상호작용 안내와 유지 진행도 | 완료 |
| `S15P21E101-44` | 산출물 인덱스와 최종 QA 기록 | 진행 중 |

Task 33~37의 Figma 산출물과 이 문서가 `UX/UI/main`에 통합되고 최종 검토가 끝나면 Story 32 종료 여부를 판단한다.

## 4. Figma 화면 인덱스

### 4.1 공통 페이지

| 구분 | 링크 | 용도 |
| --- | --- | --- |
| Foundations | [페이지 열기](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=95-252) | 색상, 타이포그래피, 간격 등 공통 기준 |
| Role Intro | [페이지 열기](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=140-252) | 역할 확정 직후 역할 이해 화면 |
| HUD | [페이지 열기](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=104-252) | 공통·역할별 HUD와 상호작용 시안 |
| Common HUD / Base | [화면 열기](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=104-256) | 1920×1080 공통 배치 기준 |

### 4.2 집주인 HUD

| 상태 | 링크 |
| --- | --- |
| 설계 설명 | [열기](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=157-348) |
| 기본 | [열기](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=157-351) |
| 설치 가능 | [열기](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=157-431) |
| 설치 불가 | [열기](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=157-508) |
| 설치 진행 | [열기](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=157-600) |
| 설치 취소 | [열기](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=157-677) |
| 설치 완료 | [열기](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=157-769) |
| 긴 영어 문구 | [열기](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=157-861) |

### 4.3 도둑 HUD

| 상태 | 링크 |
| --- | --- |
| 설계 설명 | [열기](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=170-2020) |
| 기본 | [열기](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=169-750) |
| 돈보따리 운반 | [열기](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=170-894) |
| 수면·기절 | [열기](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=170-1555) |
| 속박·구조 필요 | [열기](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=170-1633) |
| 탈출·체포·이탈 | [열기](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=170-1711) |
| 돈보따리 떨어뜨림 | [열기](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=170-1789) |
| 긴 영어 문구 | [열기](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=170-1867) |

도둑팀 상태에는 이름, 상태 아이콘, 짧은 라벨만 표시한다. 동료의 위치·방향·거리·벽 너머 윤곽선은 제공하지 않으며, 테이저건 행동 불가는 팀 상태에 표시하지 않는다.

### 4.4 상호작용 안내

| 상태 | 링크 |
| --- | --- |
| 설계 설명 | [열기](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=174-1191) |
| 짧게 누르기 | [열기](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=175-1191) |
| 유지 준비 | [열기](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=177-1239) |
| 진행 중 | [열기](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=177-1870) |
| 취소 | [열기](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=177-1935) |
| 완료 | [열기](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=177-2007) |
| 실패 | [열기](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=177-2079) |
| 긴 영어 문구 | [열기](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=177-2151) |

취소와 실패는 서로 다른 의미로 표시한다. 키 해제, 거리 이탈, 피격, 상태이상으로 취소되면 진행도를 즉시 초기화한다.

## 5. 재사용 컴포넌트 인덱스

| 컴포넌트 | Figma 링크 | 역할 |
| --- | --- | --- |
| HUD/TimerPhase | [열기](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=105-694) | 남은 시간과 현재 단계 |
| HUD/CombatStatus | [열기](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=110-255) | 체력·무기·탄약 정보 |
| HUD/EquipmentSlot | [열기](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=113-721) | 장비 상태와 수량 |
| HUD/RoleEquipmentArea | [열기](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=114-741) | 역할별 장비 영역 |
| HUD/HoldProgress | [열기](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=119-334) | 유지 입력 진행도 |
| HUD/InteractionPrompt | [열기](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=121-350) | 대상·입력·행동 안내 |
| HUD/Crosshair | [열기](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=127-344) | 화면 중앙 조준점 |
| HUD/SystemNotice | [열기](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=129-383) | 단계 전환·긴급 공지 |
| HUD/Objective | [열기](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=132-351) | 현재 목표 요약 |
| HUD/PauseEntry | [열기](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=134-358) | 일시정지 진입 안내 |
| HUD/TeammateStatus | [열기](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=167-1347) | 도둑 동료 한 명의 상태 |
| HUD/ThiefTeamStatus | [열기](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=168-735) | 도둑팀 상태 묶음 |

컴포넌트를 Unity로 옮길 때 화면 단위 Prefab과 재사용 Widget Prefab을 분리한다. 최종 Prefab 이름은 구현 시 기존 코드 규칙과 담당자 합의를 따른다.

## 6. 화면별 필수 상태

### 6.1 공통 HUD

- 중앙 상단: 준비·본게임 남은 시간과 현재 단계
- 왼쪽 하단: 체력, 기본 무기, 탄약 또는 일반 장비
- 오른쪽 하단: 역할 장비, 선택 상태, 수량, 사용 가능 여부
- 중앙: 조준점, 필요한 순간의 상호작용 안내와 진행도
- 가장자리: 피해 등 짧은 즉시 피드백
- 시스템 공지: 단계 전환과 종료 임박을 색·숫자·짧은 움직임으로 함께 전달
- 6분 본게임의 탈출 단계 전환은 경기 시작 5분 후, 남은 시간 `01:00`에 표시한다.
- `탈출 경로 활성화` Banner는 확정된 국면 전환 이벤트당 한 번만 표시하고, 퇴장 뒤에는 같은 Snapshot의 역할별 목표를 Objective HUD가 이어받는다.
- 경찰 도착, 두 탈출 경로 소진 또는 남은 도둑 전원 속박으로 종료가 확정되면 남은 시간과 관계없이 Gameplay HUD를 종료한다.
- 구현 시 `GetOut_CommonHUD_EscapePhase_StyleFrame_v2.png`와 동봉 명세를 탈출 단계 시각 기준으로 사용한다.

게임 플레이 시야를 비우기 위해 중앙에는 조준점, 짧은 문맥 상호작용, 긴급 공지만 둔다.

### 6.2 집주인 HUD

- 기본
- 함정 설치 가능
- 함정 설치 불가: 빨강만 사용하지 않고 아이콘·형태를 함께 사용
- 설치 진행
- 설치 취소와 진행도 초기화
- 설치 완료와 수량 반영
- 긴 영어 문구
- 탈출 단계 Banner 종료 후 Objective `돈보따리 반출을 막으세요`

함정 미리보기와 실제 감지 범위는 집주인 개인 화면에서만 보여주며 발동 위치를 전역 HUD에 표시하지 않는다.

탈출 단계 지속 상태는 `GetOut_HomeownerHUD_EscapePhasePersistent_StyleFrame_v1.png`를 기준으로 한다. 시안의 `00:58`은 예시 Snapshot이며 Runtime에서는 Network/Game State가 제공한 남은 시간을 표시한다.

### 6.3 도둑 HUD

- 기본
- 돈보따리 운반과 행동 제한
- 동료 수면·기절
- 동료 속박과 구조 필요 강조
- 동료 탈출·체포·이탈
- 돈보따리 떨어뜨림 원인
- 긴 영어 문구
- 탈출 단계 Banner 종료 후 돈보따리 미보유 Objective `돈보따리를 확보하고 탈출하세요`
- 탈출 단계 Banner 종료 후 돈보따리 운반 Objective `돈보따리를 들고 탈출 지점으로 이동하세요`
- 탈출 단계 Money Bag Drop Notice 종료 후 재확보 Objective `돈보따리를 다시 확보하고 탈출하세요`

돈보따리는 일반 장비와 구분된 목표물 슬롯에 표시한다.

돈보따리 미보유 탈출 단계는 `GetOut_ThiefHUD_EscapePhaseNoBag_StyleFrame_v1.png`를 기준으로 한다. 다른 플레이어가 보유한 돈보따리와 탈출 경로의 위치·방향·거리는 추가하지 않는다.

돈보따리 운반 탈출 단계는 `GetOut_ThiefHUD_EscapePhaseCarrying_StyleFrame_v1.png`를 기준으로 한다. Filled Money Bag Slot과 `-10%`, `공격·장비 불가`를 지속 표시하고 Taser·일반 장비를 Disabled 처리한다. 획득 순간의 Transient Notice는 제거하며 탈출 경로의 위치·방향·거리는 추가하지 않는다.

돈보따리 Drop 이후 탈출 단계는 `GetOut_ThiefHUD_EscapePhaseDropped_StyleFrame_v1.png`를 기준으로 한다. 사건 Notice가 끝나면 빈 Money Bag Slot과 재확보 Objective를 지속 표시하고 운반 제약을 제거하며 Taser·일반 장비를 공급된 정상 상태로 복구한다. 화면에 실제 World Object가 보여도 UI Marker·방향·거리·Outline을 추가하지 않는다.

### 6.4 상호작용 안내

- 짧게 누르기
- 유지 입력 대기
- 진행 중
- 취소
- 완료
- 실패
- 긴 영어 문구

대상 이름, 현재 입력 바인딩, 행동, 필요한 유지 시간을 한 묶음으로 표시한다. 키 이름은 `E`처럼 하드코딩하지 않는다.

## 7. 구현 데이터 의존성

아래 이름은 담당자 간 전달을 위한 의미 단위이며, 실제 클래스·이벤트·열거형 이름은 구현 티켓에서 확정한다.

| 제공 책임 | 필요한 의미 데이터 | UI 처리 원칙 |
| --- | --- | --- |
| Network/Game State | 최종 역할, 무작위 배정 여부, 경기 단계·시계 유무·남은 시간의 일관된 Snapshot, 단계 전환 이벤트, 본게임 참가자 이름·역할 명부, Host 여부 | 확정 상태를 표시하며 국면 기준 시간 계산을 UI에서 재현하지 않음 |
| Player/Sound | 현재·최대 체력, 무기, 현재·최대 탄약, 개인 행동 제한 상태 | 숫자·아이콘·짧은 라벨로 표시 |
| Interaction | 대상 이름 키, 입력 방식, 유지 시간, 진행률, 성공·취소·실패, 취소·실패 원인, 재시도 가능 여부 | 취소 시 진행도를 즉시 초기화하고 실패와 구분 |
| Interaction | 함정 종류·수량·선택 상태, 배치 가능 여부, 설치 진행, 케이블타이·구조 상태, 개인 결과, 승패·종료 이유, 속박 적용 횟수와 종료 시 속박 여부 | Host 또는 소유 모듈의 판정을 그대로 반영하며 결과·보상을 재계산하지 않음 |
| Input System | 현재 바인딩 표시 문자열 | 키 재지정 후 즉시 갱신하고 문자열 하드코딩 금지 |
| UI | 현지화 키 매핑, 레이아웃, 표시 지속시간, 화면 전환과 모션 | 규칙 판정을 소유하지 않음 |

구현 경계는 다음과 같이 고정한다.

- 경기 국면·시계 유무·남은 시간은 하나의 일관된 Snapshot으로 읽고, 국면 전환은 이벤트를 사용한다. 카운트다운 표시는 계약이 정한 주기로 Snapshot을 다시 읽는 예외를 허용한다.
- 결과 공용 enum은 `GetOut.Core`로 이동하고 `GetOut.UI`가 Fusion 없는 Core 계약을 참조하는 방향으로 합의했다. 실제 enum 이동과 UI asmdef 참조 추가는 `S15P21E101-201`에서 반영하며, 완료 전까지 UI에서 Interaction enum 사본이나 복제된 `byte` 변환을 만들지 않는다.
- Interaction이 속박 통계를 계산·보존하고 내부 Network 계층으로 복제한다. GetOut.Network는 해당 통계를 다시 계산하거나 별도 중계하지 않는다.
- 탈출 도둑의 관전 데이터는 관전 대상에게 원래 공개되는 정보만 공급한다. 숨은 위치·목표·보상 정보는 UI까지 전달한 뒤 감추는 방식으로 처리하지 않는다.
- 경기 결과의 정확한 Snapshot 필드와 Schema는 결과 화면 재설계 및 별도 데이터 계약에서 확정한다.

상호작용 프롬프트가 구분해야 할 의미 필드는 다음과 같다.

| 의미 필드 | 설명 |
| --- | --- |
| `TargetName` | 현지화 가능한 대상 이름 |
| `InputBindingLabel` | Input System의 현재 바인딩 표시값 |
| `Mode` | 짧게 누르기 또는 유지 입력 |
| `RequiredHoldSeconds` | 필요한 유지 시간 |
| `Progress01` | 0~1 범위 진행도 |
| `Status` | 준비, 진행, 완료, 취소, 실패 |
| `CancelReason` | 키 해제, 거리 이탈, 피격, 상태이상 등 |
| `FailureReason` | 규칙상 실패 원인 |
| `CanRetry` | 즉시 재시도 가능 여부 |

역할 소개는 기존 로비 계약의 `FinalRoleAssigned(FinalRole, bool)` 의미를 재사용할 수 있다. 본게임 HUD의 나머지 필드는 별도 데이터 계약과 구현 티켓이 필요하다.

## 8. Unity 전달 원칙

- `Canvas Scaler`: `Scale With Screen Size`, Reference Resolution `1920×1080`
- 화면 가장자리 요소는 Anchor, 반복 목록은 Layout Group을 사용
- 늘어나는 배경은 9-slice와 최소 크기를 정의
- 텍스트는 TextMeshPro와 Unity Localization을 사용
- 사용자 노출 문자열과 입력 키를 Prefab·코드에 직접 하드코딩하지 않음
- HUD, Modal, Toast, Tooltip의 표시 계층을 구현 전에 확정
- UI 오브젝트 검색 대신 명시적 참조·이벤트·인터페이스 사용
- 마스터 Scene과 기존 Prefab 변경은 담당자와 사전 협의

이미지·아이콘 원본, 9-slice 상세 영역, 실제 Anchor 수치는 uGUI 구현 티켓에서 Figma와 프로젝트 에셋을 함께 확인해 확정한다.

## 9. Figma QA 결과

아래 결과는 Figma 설계 단계의 정적 QA이며 Unity 런타임 검증 결과가 아니다.

| Jira | 검증 범위 | 결과 |
| --- | --- | --- |
| `S15P21E101-36` | 역할 소개 한국어·긴 영어 4화면, 경계, 폰트 | 경계 문제 0, 누락 폰트 0 |
| `S15P21E101-35` | 공통 HUD 겹침, 프레임 오버플로, 색상 바인딩, 폰트, 긴 영어 | 요소 겹침 0, 프레임 오버플로 0, 미바인딩 단색 Paint 0, 누락 폰트 0, 잘림 없음 |
| `S15P21E101-33` | 집주인 7화면, 오버플로, 폰트, 이미지 Fill, 한국어·영어 | 프레임 오버플로 0, 누락 폰트 0, 이미지 Fill 0, 잘림·겹침 없음 |
| `S15P21E101-34` | 도둑 7화면, 폰트, 금지 위치 정보, 한국어·영어 | 누락 폰트 0, 위치·방향·거리 노출 0, 잘림·겹침 없음 |
| `S15P21E101-37` | 상호작용 7화면, 조준점 겹침, 빈 문자열, 폰트, 한국어·영어 | 프롬프트·조준점 겹침 0, 빈 텍스트 0, 폰트 통일, 잘림·겹침 없음 |

공통 확인 사항:

- 전체 화면 기준 1920×1080
- Noto Sans KR 사용
- 긴 한국어·영어 문구에서 핵심 정보의 잘림 없음
- 성공·실패·설치 가능 여부를 색상 하나에만 의존하지 않음
- 도둑팀 UI에 위치·방향·거리 정보 없음

## 10. 미완료 항목과 후속 작업

- 첫 사용자 테스트는 실제 플레이 가능한 UI가 준비된 뒤 수행한다.
- 본게임 HUD 데이터 계약의 책임 경계와 국면·타이머·명부·Interaction 읽기 방향은 합의됐다. 정확한 계약 버전 반영과 구현·통합 검증은 후속 작업이다.
- uGUI Prefab과 런타임 데이터 바인딩은 4주 차 구현 범위이다.
- 1920×1080 창 모드, 16:10, 21:9 중앙 안전 영역 검증은 실제 빌드에서 수행한다.
- 3주 차 상태이상 4종의 시각 방향은 사용자 승인을 마쳤다. Story `S15P21E101-45`와 Task `S15P21E101-47` → `S15P21E101-48` → `S15P21E101-49` → `S15P21E101-46`의 Jira 상태·한영 복합 QA는 아직 동기화되지 않았다.
- 탈출 도둑 관전의 정책과 Style Frame은 확정됐고 런타임 구현은 후속 범위이다. 설정은 사용자 요청으로 보류하며 공통 결과 화면은 경기 기록 계약 확정 뒤 완전히 재설계한다.
- Figma 노드를 재생성하면 링크의 node-id가 바뀔 수 있으므로 이 인덱스도 함께 갱신한다.

## 11. Story 32 최종 종료 체크리스트

| 확인 항목 | 상태 |
| --- | --- |
| Task 33~37 Figma 설계 완료 | 완료 |
| Task 44 설계 전달 문서 작성 | 완료 |
| Task 44 최초 브랜치 → `UX/UI/dev` MR 병합 | 완료 |
| Story 32 최초 범위 `UX/UI/dev` → `UX/UI/main` 통합 | 완료 |
| 승인 Style Frame·연결 문서 Git 추적 정리 | 진행 중 |
| `UX/UI/main` 기준 최종 링크·문구·QA 재확인 | 대기 |
| Jira에 최종 QA 근거 기록 후 Task 44·Story 32 완료 전환 | 대기 |

Story 32는 위 대기 항목이 끝나기 전까지 `진행 중`을 유지한다.

## 12. MR 전달 정보

- Task 커밋 메시지: `[S15P21E101-44] docs: [UI] HUD 설계 전달 문서 추가`
- Task MR 제목: `[S15P21E101-44][Docs][UI] HUD 설계 전달 문서 추가`
- Story 통합 MR 제목: `[S15P21E101-32][UI] 본게임 HUD와 역할 이해 설계 통합`
- Story 통합 MR 본문에는 `S15P21E101-33`, `34`, `35`, `36`, `37`, `44`와 본 문서 링크를 포함한다.

## 13. 변경 이력

| 날짜 | 버전 | 내용 |
| --- | --- | --- |
| 2026-09-04 | v2.6 | 로컬에만 남아 있던 Style Frame과 연결 문서를 인덱스화하고 승인·조건부·탐색·보류 상태, 최신 Core 결과 계약 방향과 Story 32 실제 병합 상태를 반영 |
| 2026-09-03 | v2.5 | 탈출 단계 승인 시안 5종의 상단 단계명 `분게임` 잔존 오타를 `본게임`으로 교정하고 1920×1080 규격 재검증 |
| 2026-09-03 | v2.4 | Money Bag Drop 이후 도둑 탈출 단계 지속 HUD와 장비 복구 분기 추가 |
| 2026-09-03 | v2.3 | 돈보따리 운반 도둑 탈출 단계 지속 HUD와 운반 제약 분기 추가 |
| 2026-09-03 | v2.2 | 돈보따리 미보유 도둑 탈출 단계 지속 HUD와 Objective 분기 추가 |
| 2026-09-03 | v2.1 | 집주인 탈출 단계 지속 HUD와 `돈보따리 반출을 막으세요` Objective 규칙 추가 |
| 2026-09-03 | v2 | Common HUD 탈출 단계 `본게임 / 01:00` 승인 시안과 국면·타이머·조기 종료 표시 규칙 추가 |
| 2026-08-24 | v1 | 2주 차 HUD 산출물 인덱스, 구현 의미 요구사항, Figma QA, Story 종료 기준 작성 |
