# Thief HUD / Escape Phase Carrying Style Frame v1 명세

## 1. 상태

- Jira: `S15P21E101-193`
- 사용자 승인: 2026-09-03
- 기준 해상도: `1920×1080`
- 기준 화면: `GetOut_ThiefHUD_EscapePhaseCarrying_StyleFrame_v1.png`

## 2. 목적

탈출 단계 Banner가 끝난 뒤 Money Bag을 운반 중인 자유로운 도둑이 계속 보게 되는 HUD다. 탈출 행동을 안내하고 운반 제약을 지속 표시하되 정확한 자동차·하수구 위치와 동료 위치는 제공하지 않는다.

## 3. 승인 상태

| 요소 | 승인 표시 |
| --- | --- |
| 단계 | `본게임` |
| 시안용 남은 시간 | `00:58` |
| Objective Label | `현재 목표` |
| Objective Text | `돈보따리를 들고 탈출 지점으로 이동하세요` |
| Money Bag Slot | Filled Silhouette + `돈보따리 보유` |
| 이동 제약 | 이동 아이콘 + `-10%` |
| 행동 제약 | 금지 아이콘 + `공격·장비 불가` |
| Taser | Disabled + `사용 불가` |
| 동료 상태 | 이름과 상태만 유지, 위치 정보 없음 |
| 전환 Banner | 숨김 |

`00:58`은 시각 검토용 예시다. 구현에서는 경기 시스템이 제공한 Snapshot의 남은 시간을 사용한다.

## 4. 표시 분기

- Money Bag을 획득하면 미보유 Objective와 빈 목표물 Slot을 이 승인 상태로 교체한다.
- 운반 중에는 Taser와 일반 장비를 Disabled 처리하고 `-10%`, `공격·장비 불가`를 아이콘과 Text로 함께 표시한다.
- 획득 순간의 `한탕 성공! / 돈보따리 운반 중`은 Transient Notice이므로 지속 HUD에는 남기지 않는다.
- Money Bag을 떨어뜨리면 운반 제약을 즉시 해제하고 별도 재확보 Objective와 미보유 Slot으로 전환한다.
- 탈출 경로와 동료의 정확한 위치·방향·거리는 HUD가 추론하거나 표시하지 않는다.
- 종료 Snapshot이 확정되면 남은 시간이 있어도 Gameplay HUD를 종료한다.

## 5. 문구

| 용도 | 한국어 승인 문구 | 영어 검토 문구 |
| --- | --- | --- |
| Objective | `돈보따리를 들고 탈출 지점으로 이동하세요` | `Carry the Money Bag to an escape route.` |
| 보유 상태 | `돈보따리 보유` | `Money Bag carried` |
| 이동 제약 | `-10%` | `-10%` |
| 행동 제약 | `공격·장비 불가` | `Attack and equipment unavailable` |

영문은 Localization Table 반영 전 실제 폰트와 한 줄 최대 너비를 다시 검증한다.

## 6. 이미지 편집 기록

- 방식: Codex 내장 이미지 편집
- 편집 대상: Thief HUD / Money Bag Carrying Style Frame v1
- 편집 요청: 타이머를 `00:58`로 교체하고 Objective를 `돈보따리를 들고 탈출 지점으로 이동하세요`로 갱신하며 중앙 Transient Notice를 제거하고 나머지 운반 HUD를 보존
- 최종 QA 보정: 상단 단계명에 남아 있던 `분게임`을 `본게임`으로 국소 교정하고 `1920×1080` 규격을 다시 확인했다.
