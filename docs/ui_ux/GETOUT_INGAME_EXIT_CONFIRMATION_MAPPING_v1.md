# GetOut In-game Exit Confirmation Mapping v1

- 상태: 사용자 승인
- 작성일: 2026-09-03
- 승인일: 2026-09-03
- 기준 화면: 승인된 `In-game Menu / Danger Confirmation`
- 기준 규칙: `GAME_RULES.md`
- 구현 전제: 인게임 이탈 계약은 현재 `UI_NETWORK_DATA_CONTRACT_v1.md` 범위 밖이므로 별도 계약 보완 필요

## 1. 확인된 규칙

1. Host 여부와 집주인·도둑 역할은 서로 독립적이다.
2. Host가 이탈하거나 게임을 종료해 정상 결과를 확정하지 못하면 세션이 종료되고 모든 플레이어의 누적 재화·랭킹 보상을 지급하지 않는다.
3. Host가 최종 연결 해제로 확정한 플레이어는 같은 진행 중 경기에 다시 참가할 수 없다.
4. `이탈`한 도둑은 금고·운반 기여가 있어도 누적 재화를 받지 않는다.
5. `이탈`한 도둑은 집주인 저지 보상 인원에 포함하지 않는다.
6. Host가 아닌 집주인의 자발적 이탈이 확정되면 Host는 경기를 즉시 종료하고 집주인 역할을 승계하지 않는다.
7. 집주인 이탈로 종료된 경기는 `경기 중단`으로 기록하고 모든 플레이어에게 해당 경기의 누적 재화·랭킹 보상을 지급하지 않는다.
8. 남은 플레이어는 Host가 유지하는 기존 파티 로비로 복귀한다. 이탈한 집주인은 선택한 Action에 따라 Main Menu로 이동하거나 애플리케이션을 종료한다.
9. 개인 결과가 이미 확정되고 미정산 결과가 보존된 참가자의 보상 유지 여부는 Match Result 데이터 계약과 함께 다시 확정해야 한다.

## 2. 공통 표시 규칙

- Host·Participant 모두 승인된 중앙 `640px` Danger Confirmation Layout을 재사용한다.
- `취소`를 초기 Focus로 두고 최종 실행 Action만 Error Coral로 표시한다.
- `경기 나가기`와 `게임 종료`를 구분하되 손실 효과는 시스템이 전달한 Context를 사용한다.
- UI가 역할, 결과 확정 여부, 세션 종료와 보상 영향을 현재 화면만 보고 추론하지 않는다.
- Modal 진입 입력과 확인 입력을 분리하고 같은 요청을 중복 전송하지 않는다.

## 3. 확정 매핑

### 3.1 Host — 역할 무관

승인된 두 Style Frame의 문구를 그대로 사용한다.

| Action | 제목 | 본문 1 | 본문 2 | 안전 Action | Danger Action |
| --- | --- | --- | --- | --- | --- |
| 경기 나가기 | `경기에서 나갈까요?` | `방장이 나가면 현재 세션이 종료됩니다.` | `결과가 확정되지 않으면 모든 플레이어의 재화와 랭킹 보상이 지급되지 않을 수 있습니다.` | `취소` | `경기 나가기` |
| 게임 종료 | `게임을 종료할까요?` | `방장이 게임을 종료하면 현재 세션도 종료됩니다.` | `결과가 확정되지 않으면 모든 플레이어의 재화와 랭킹 보상이 지급되지 않을 수 있습니다.` | `취소` | `게임 종료` |

### 3.2 일반 참가자 도둑 — 개인 결과 미확정

| Action | 제목 | 본문 1 | 본문 2 | 안전 Action | Danger Action |
| --- | --- | --- | --- | --- | --- |
| 경기 나가기 | `경기에서 나갈까요?` | `나가면 현재 경기에 다시 참가할 수 없습니다.` | `도둑은 이탈로 처리되며 이번 경기의 재화를 받을 수 없습니다.` | `취소` | `경기 나가기` |
| 게임 종료 | `게임을 종료할까요?` | `종료하면 현재 경기에 다시 참가할 수 없습니다.` | `도둑은 이탈로 처리되며 이번 경기의 재화를 받을 수 없습니다.` | `취소` | `게임 종료` |

### 3.3 일반 참가자 집주인 — 자발적 이탈

| Action | 제목 | 본문 1 | 본문 2 | 안전 Action | Danger Action |
| --- | --- | --- | --- | --- | --- |
| 경기 나가기 | `경기에서 나갈까요?` | `집주인이 나가면 현재 경기가 즉시 종료됩니다.` | `집주인 역할은 다른 플레이어에게 넘어가지 않습니다.` | `취소` | `경기 나가기` |
| 게임 종료 | `게임을 종료할까요?` | `집주인이 게임을 종료하면 현재 경기도 즉시 종료됩니다.` | `집주인 역할은 다른 플레이어에게 넘어가지 않습니다.` | `취소` | `게임 종료` |

확인 Modal에는 즉시 경기 종료와 역할 미승계를 먼저 표시한다. `경기 중단`, 전원 보상 미지급과 남은 플레이어의 파티 로비 복귀는 확인 전 추가 안내 또는 종료 전환 안내에서 시스템 Context를 기반으로 제공하며, 한 Dialog에 장문을 과도하게 쌓지 않는다.

## 4. 영어 Localization 초안

| Key | English |
| --- | --- |
| `InGame.Exit.ParticipantThief.Leave.Title` | `Leave the match?` |
| `InGame.Exit.ParticipantThief.Leave.Rejoin` | `You cannot rejoin the current match after leaving.` |
| `InGame.Exit.ParticipantThief.Quit.Title` | `Quit the game?` |
| `InGame.Exit.ParticipantThief.Quit.Rejoin` | `You cannot rejoin the current match after quitting.` |
| `InGame.Exit.ParticipantThief.Forfeit` | `Your thief will be marked as having left and receive no currency from this match.` |
| `InGame.Exit.ParticipantHomeowner.Leave.EndMatch` | `The match will end immediately if the homeowner leaves.` |
| `InGame.Exit.ParticipantHomeowner.Quit.EndMatch` | `The match will end immediately if the homeowner quits the game.` |
| `InGame.Exit.ParticipantHomeowner.NoTransfer` | `The homeowner role will not transfer to another player.` |
| `Common.Cancel` | `Cancel` |
| `InGame.Exit.Leave.Action` | `Leave Match` |
| `InGame.Exit.Quit.Action` | `Quit Game` |

영어 장문은 글자 크기를 줄이지 않고 Dialog 본문 높이 안에서 최대 3줄까지 허용한다.

## 5. 구현에 필요한 Context 제안

현재 UI–Network 계약에는 인게임 이탈 확인용 Payload가 없다. 구현 전에 아래 의미를 제공하는 별도 Context를 합의해야 한다. 이름은 구현 계약 작성 시 확정하며 UI가 임의로 계산하지 않는다.

| 의미 | UI 사용처 |
| --- | --- |
| 요청 Action: LeaveMatch 또는 QuitGame | 제목과 최종 Action |
| 현재 플레이어의 Host 여부 | 세션 전체 종료 Warning 선택 |
| Host가 확정한 현재 역할 | 역할별 이탈 결과 문구 선택 |
| 개인 결과 확정 여부 | 미확정 결과 손실 문구 선택 |
| 같은 경기 재참가 가능 여부 | 재참가 경고 표시 |
| 세션 종료 여부 | 자신만 이탈하는지 전체가 종료되는지 표시 |
| 보상 영향: 없음·본인 미지급·전체 미지급 | 보상 Warning 선택 |
| 현재 실행 가능 여부와 차단 사유 | Danger Action 활성 상태와 Inline 이유 |

## 6. 아직 확정할 규칙

### 6.1 일반 참가자 집주인 이탈 뒤 결과 처리 — 확정

Host가 아닌 집주인의 자발적 이탈 시 즉시 경기 종료와 역할 미승계를 적용한다. 종료 사유는 `경기 중단`, 해당 경기의 재화·랭킹 보상은 전원 미지급으로 처리한다. 남은 플레이어는 기존 파티 로비로 복귀하고, 이탈한 집주인은 `경기 나가기`면 Main Menu로 이동하며 `게임 종료`면 애플리케이션을 종료한다.

### 6.2 개인 결과 확정 뒤 관전 중 이탈 — 보류

먼저 탈출해 동료를 관전 중인 도둑의 결과·보상 보존 시점은 Match Result 데이터 계약과 함께 확정한다. 확정 전에는 `보상이 유지됩니다` 또는 `보상을 잃습니다`를 UI가 추론해 표시하지 않는다.

## 7. QA 체크리스트

- [ ] Host 여부와 역할을 독립적으로 처리한다.
- [ ] 경기 나가기와 Application 종료 Action을 구분한다.
- [ ] 취소가 초기 Focus이며 Modal 진입 입력으로 Danger가 실행되지 않는다.
- [ ] 확인 중 같은 요청을 중복 전송하지 않는다.
- [ ] 요청 실패 시 Modal을 닫지 않고 실행 가능 상태와 사유를 갱신한다.
- [ ] 한국어·영어 장문과 16:9·21:9 Safe Area를 확인한다.
- [ ] 일반 참가자 집주인의 즉시 경기 종료·역할 미승계를 적용한다.
- [ ] 집주인 이탈 종료를 `경기 중단`으로 기록하고 전원 보상을 지급하지 않는다.
- [ ] 남은 플레이어는 기존 파티 로비, 이탈한 집주인은 Action별 Main Menu 또는 애플리케이션 종료로 전환한다.
- [ ] 관전 중 이탈의 결과·보상은 Match Result 데이터 계약 확정 전 추론하지 않는다.

## 8. 승인 기록

- 2026-09-03 사용자 승인
- Host, 일반 참가자 도둑과 비Host 집주인의 경기 나가기·게임 종료 확인 문구와 후속 처리를 확정한다.
- 탈출 후 관전 중 이탈은 Match Result 데이터 계약 범위로 분리해 보류한다.
