# Thief HUD / Escape Phase No Bag Style Frame v1 명세

## 1. 상태

- Jira: `S15P21E101-193`
- 사용자 승인: 2026-09-03
- 기준 해상도: `1920×1080`
- 기준 화면: `GetOut_ThiefHUD_EscapePhaseNoBag_StyleFrame_v1.png`

## 2. 목적

탈출 단계 Banner가 끝난 뒤 돈보따리를 소지하지 않은 자유로운 도둑이 계속 보게 되는 HUD다. 탈출 가능 사실은 유지하되 정확한 자동차·하수구 위치와 동료 위치는 제공하지 않는다.

## 3. 승인 상태

| 요소 | 승인 표시 |
| --- | --- |
| 단계 | `본게임` |
| 시안용 남은 시간 | `00:58` |
| Objective Label | `현재 목표` |
| Objective Text | `돈보따리를 확보하고 탈출하세요` |
| Money Bag Slot | `돈보따리 없음` |
| 일반 장비 Slot | `장비 없음` |
| 동료 상태 | 이름과 상태만 유지, 위치 정보 없음 |
| 전환 Banner | 숨김 |

`00:58`은 시각 검토용 예시다. 구현에서는 경기 시스템이 제공한 Snapshot의 남은 시간을 사용한다.

## 4. 표시 분기

- 돈보따리 미보유 상태에서는 빈 Money Bag Slot을 유지하고 보유처럼 채우거나 보상 예상값을 표시하지 않는다.
- 돈보따리를 획득하면 별도 보유 상태의 Objective와 Utility 표시로 교체한다.
- 돈보따리가 다른 플레이어에게 있어도 소유자·방향·거리·위치를 HUD가 추론해 표시하지 않는다.
- 탈출 경로의 정확한 위치는 World Object를 직접 발견한 플레이 경험에 맡기고 전역 Marker를 제공하지 않는다.
- 종료 Snapshot이 확정되면 남은 시간이 있어도 Gameplay HUD를 종료한다.

## 5. 문구

| 용도 | 한국어 승인 문구 | 영어 검토 문구 |
| --- | --- | --- |
| Objective | `돈보따리를 확보하고 탈출하세요` | `Secure the Money Bag and escape.` |

영문은 Localization Table 반영 전 실제 폰트와 한 줄 최대 너비를 다시 검증한다.

## 6. 이미지 편집 기록

- 방식: Codex 내장 이미지 편집
- 편집 대상: Thief HUD Base Style Frame v1
- 편집 요청: 타이머를 `00:58`로 교체하고 Objective를 `돈보따리를 확보하고 탈출하세요`로 갱신하며 미보유 Money Bag Slot과 나머지 HUD를 보존
- 최종 QA 보정: 상단 단계명에 남아 있던 `분게임`을 `본게임`으로 국소 교정하고 `1920×1080` 규격을 다시 확인했다.
