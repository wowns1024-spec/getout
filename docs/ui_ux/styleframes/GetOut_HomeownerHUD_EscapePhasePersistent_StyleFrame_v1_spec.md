# Homeowner HUD / Escape Phase Persistent Style Frame v1 명세

## 1. 상태

- Jira: `S15P21E101-193`
- 사용자 승인: 2026-09-03
- 기준 해상도: `1920×1080`
- 기준 화면: `GetOut_HomeownerHUD_EscapePhasePersistent_StyleFrame_v1.png`

## 2. 목적

탈출 단계 진입 Banner가 끝난 뒤 집주인이 계속 보게 되는 본게임 HUD다. 전환 공지를 지속해서 화면에 남기지 않고, 왼쪽 Objective가 집주인의 실제 승리 조건을 이어받는다.

## 3. 승인 상태

| 요소 | 승인 표시 |
| --- | --- |
| 단계 | `본게임` |
| 시안용 남은 시간 | `00:58` |
| Objective Label | `현재 목표` |
| Objective Text | `돈보따리 반출을 막으세요` |
| 전환 Banner | 숨김 |
| 역할 Utility | 기존 집주인 함정·케이블타이 Strip 유지 |

`00:58`은 시각 검토를 위한 예시다. 구현에서는 경기 시스템이 제공한 Snapshot의 남은 시간을 표시하며 UI가 로컬 경과 시간으로 재계산하지 않는다.

## 4. 정보 제한

- 자동차와 하수구가 활성화됐다는 사실만 이전 Banner에서 알리고 정확한 위치는 표시하지 않는다.
- 도둑의 위치, 방향, 거리, 방 이름과 벽 너머 Outline을 추가하지 않는다.
- 집주인의 목표는 돈보따리 반출 저지이며, 도둑 개인 탈출 자체를 승패 조건처럼 표현하지 않는다.
- 종료 Snapshot이 확정되면 남은 시간이 있어도 이 HUD를 즉시 종료한다.

## 5. 문구

| 용도 | 한국어 승인 문구 | 영어 검토 문구 |
| --- | --- | --- |
| Objective | `돈보따리 반출을 막으세요` | `Stop the Money Bag from escaping.` |

영문은 Localization Table 반영 전 Noto Sans KR 대체 글꼴, 한 줄 최대 너비와 의미 전달을 다시 검증한다.

## 6. 이미지 편집 기록

- 방식: Codex 내장 이미지 편집
- 편집 대상: Homeowner HUD Base Style Frame v1
- 편집 요청: 전환 Banner 제거, 타이머를 `00:58`로 교체, Objective를 `돈보따리 반출을 막으세요`로 갱신하고 나머지 HUD를 보존
- 최종 QA 보정: 상단 단계명에 남아 있던 `분게임`을 `본게임`으로 국소 교정하고 `1920×1080` 규격을 다시 확인했다.
