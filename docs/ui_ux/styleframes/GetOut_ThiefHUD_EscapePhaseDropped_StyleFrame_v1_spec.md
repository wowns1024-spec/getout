# Thief HUD / Escape Phase Dropped Style Frame v1 명세

## 1. 상태

- Jira: `S15P21E101-193`
- 사용자 승인: 2026-09-03
- 기준 해상도: `1920×1080`
- 기준 화면: `GetOut_ThiefHUD_EscapePhaseDropped_StyleFrame_v1.png`

## 2. 목적

탈출 단계에서 운반하던 Money Bag을 떨어뜨리고 사건 알림까지 끝난 뒤 자유로운 도둑이 계속 보게 되는 HUD다. 재확보 행동을 안내하고 운반 제약이 해제됐음을 기본 장비 상태로 전달하되 Money Bag의 위치 정보는 제공하지 않는다.

## 3. 승인 상태

| 요소 | 승인 표시 |
| --- | --- |
| 단계 | `본게임` |
| 시안용 남은 시간 | `00:58` |
| Objective Label | `현재 목표` |
| Objective Text | `돈보따리를 다시 확보하고 탈출하세요` |
| Money Bag Slot | Outline + `돈보따리 없음` |
| 일반 장비 Slot | `장비 없음` |
| Taser | 사용 가능 + `테이저건` + `3 / 3` |
| 운반 제약 | 숨김 |
| 동료 상태 | 이름과 상태만 유지, 위치 정보 없음 |
| 사건 Notice | 숨김 |

`00:58`과 `3 / 3`은 시각 검토용 예시다. 구현에서는 경기·무기 시스템이 제공한 Snapshot 값을 사용한다.

## 4. 표시 분기

- Drop 사건 직후에는 별도 Slim Critical Notice가 사건과 제공된 원인을 잠시 표시할 수 있다.
- Notice가 끝나면 이 승인 상태로 전환하고 Objective와 빈 Money Bag Slot만으로 재확보 필요를 지속 전달한다.
- Drop과 동시에 `-10%`, `공격·장비 불가`를 제거하고 Taser와 일반 장비를 공급된 정상 상태로 복구한다.
- 화면 안의 Money Bag은 실제 World Object로 보이는 경우에만 유지한다. UI Outline, Beacon, Marker, 방향, 거리, Minimap과 벽 너머 표시는 추가하지 않는다.
- 다른 플레이어가 Money Bag을 획득하면 소유권 Snapshot에 맞춰 미보유 상태로 갱신하되 소유자의 위치를 표시하지 않는다.
- 종료 Snapshot이 확정되면 남은 시간이 있어도 Gameplay HUD를 종료한다.

## 5. 문구

| 용도 | 한국어 승인 문구 | 영어 검토 문구 |
| --- | --- | --- |
| Objective | `돈보따리를 다시 확보하고 탈출하세요` | `Recover the Money Bag and escape.` |
| 미보유 상태 | `돈보따리 없음` | `No Money Bag` |

영문은 Localization Table 반영 전 실제 폰트와 한 줄 최대 너비를 다시 검증한다.

## 6. 이미지 편집 기록

- 방식: Codex 내장 이미지 편집
- 편집 대상: Thief HUD / Money Bag Dropped Style Frame v1
- 편집 요청: 타이머를 `00:58`로 교체하고 Objective를 `돈보따리를 다시 확보하고 탈출하세요`로 갱신하며 중앙 사건 Notice와 운반 제약을 제거하고 복구된 Taser·빈 Money Bag Slot·표식 없는 World Object를 보존
- 최종 QA 보정: 상단 단계명에 남아 있던 `분게임`을 `본게임`으로 국소 교정하고 `1920×1080` 규격을 다시 확인했다.
