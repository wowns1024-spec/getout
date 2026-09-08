# Common HUD / Escape Phase Style Frame v2 명세

## 1. 상태

- Jira: `S15P21E101-193`
- 사용자 승인: 2026-09-03
- 기준 해상도: `1920×1080`
- 기준 화면: `GetOut_CommonHUD_EscapePhase_StyleFrame_v2.png`

## 2. 목적

본게임 6분 중 5분이 지나 탈출 경로가 활성화되는 순간을 표시한다. 이전 Common HUD Base 탐색 시안의 `05:42`와 `탈출 경로 활성화` 조합은 게임 규칙과 맞지 않으므로 구현 기준으로 사용하지 않는다.

## 3. 표시 상태

| 의미 상태 | HUD 표시 |
| --- | --- |
| 본게임 시작~탈출 개방 전 | 남은 시간 `06:00`~`01:01`, 탈출 단계 Banner 숨김 |
| 탈출 단계 진입 확정 | 남은 시간 `01:00`, `탈출 경로 활성화` Banner를 한 번 표시 |
| Banner 종료 후 | 같은 확정 Snapshot의 역할별 탈출 목표를 Objective HUD에 표시 |
| 경찰 도착 또는 조기 종료 확정 | Gameplay HUD를 종료하고 공통 결과 화면 전환을 시작 |

UI는 경과 시간을 계산해 탈출 단계를 자체 판정하지 않는다. 경기 시스템이 제공한 국면·시계 유무·남은 시간 Snapshot과 국면 전환 이벤트를 그대로 사용한다.

## 4. 문구

| 용도 | 한국어 승인 문구 | 영어 검토 문구 |
| --- | --- | --- |
| 타이머 단계 | `본게임` | `MATCH` |
| Banner 분류 | `안내` | `NOTICE` |
| Banner 제목 | `탈출 경로 활성화` | `ESCAPE ROUTES ACTIVE` |
| Banner 보조 | `위치는 직접 찾아야 합니다.` | `Find the routes yourself.` |

영문은 Localization Table 반영 전에 실제 폰트와 최대 너비에서 잘림을 다시 확인한다.

## 5. 시각 규칙

- 기존 Common HUD의 Safe Area, Objective, Timer, Banner, Combat Status, Crosshair와 Menu Entry 위치를 유지한다.
- 단계 전환은 Highlight Yellow를 사용하며 역할색으로 바꾸지 않는다.
- Banner는 `180ms` Slide+Fade In, `2.5초` 유지, `140ms` Fade Out을 사용한다.
- Banner 퇴장과 Objective 갱신은 `160ms` Cross-fade로 연결한다.
- Reduce Motion에서는 Slide 없이 `100ms` Fade만 사용한다.
- 조기 종료 시 남은 시간이 `00:00`이 아니어도 종료 Snapshot을 우선한다.

## 6. 이미지 편집 기록

- 방식: Codex 내장 이미지 편집
- 편집 대상: 승인된 Common HUD Base Style Frame v1
- 최종 편집 요청: 상단 단계명 `본게임`을 유지하고 타이머 `05:42`만 `01:00`으로 교체하며 다른 요소는 보존
- 첫 생성본의 `분게임` 오타와 재시도 과정의 중복 글자 결과는 폐기했다.
- 최종 QA 보정: 상단 단계명에 남아 있던 `분게임`을 `본게임`으로 국소 교정하고 `1920×1080` 규격을 다시 확인했다.
