# GetOut Slider / Base v1 명세

- Task: S15P21E101-253 / Story: S15P21E101-250
- 제작일: 2026-09-08
- 상태: 시안 제작·정적 검증 및 사용자 최종 디자인 승인 완료, Git 통합 대기
- 승인일: 2026-09-08 (`승인할게`)
- 근거: `docs/UI_UX_TONE_AND_MANNER.md` 8.11, 승인된 `GetOut_Slider_v1_plan.md`
- 작업공간: C:/w253 / design/S15P21E101-253-settings-slider / 기준 0087034d8

## 1. 산출물

기존 Figma `02_Components` 페이지에 Slider 검토 영역만 추가했다. 기존 Switch와 다른 컴포넌트는 변경하지 않았다.

| 산출물 | 링크 |
| --- | --- |
| 컴포넌트 세트 | [Slider / Base v1](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=924-7517) |
| 21개 상태 비교 | [States](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=921-7331) |
| 한영 예시 8개 | [KO EN QA](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=921-7334) |
| 사용 규칙 | [Guide](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=921-7328) |

PNG: `GetOut_Slider_v1_states.png`, `GetOut_Slider_v1_ko_en.png`, `GetOut_Slider_v1_guide.png`.
생성 원장: `GetOut_Slider_v1_created.json`. 제작 전 조사: `GetOut_Slider_v1_state.json`.

## 2. 속성과 상태

| 속성 | 값 |
| --- | --- |
| Position | Min, Mid, Max |
| State | Default, Hover, Drag, Focus, HoverFocus, DragFocus, Disabled |
| Label | 설정 이름. 기본 `전체 음량` |
| Value Label | 현재 값 문구. 편집용 기본 `—` |

Position은 연속값의 정적 표본으로, 실제 조절을 3단계로 제한하지 않는다. 값 문구 편집이 손잡이 위치를 자동 계산하지 않으므로 예시 인스턴스에서는 Position과 Value Label을 함께 지정했다. 최소·중간·최대 예시는 각각 0%·50%·100%다.

Figma 세트의 공통 TEXT 속성은 모든 Variant에서 기본값을 공유한다. 따라서 원본 세트에는 편집용 `—`를 사용하고, 상태 비교 보드에는 실제 숫자로 덮어쓴 연결 인스턴스를 사용한다. 실제 게임 UI에는 `—` 기본값을 그대로 노출하지 않고 해당 설정의 현재 숫자를 항상 제공해야 한다.

## 3. 형태와 배치

- 투명 배경의 기본 행 640×64px. 독립 카드 배경을 추가하지 않는다.
- Label 192px + 간격 16px + 입력 영역 348px + 간격 12px + 값 영역 72px.
- 입력 영역 348×40px 안 Track은 320×8px, 양끝 여유는 각 14px.
- Handle은 24×24px, Hover·Drag에서는 28×28px. 중심은 입력 영역 기준 x=14/174/334, y=20이다.
- Label은 줄바꿈하며 행 높이는 최소 64px에서 늘어난다. Track·Handle·값 영역 폭은 줄이지 않는다. 검증 예시는 한국어 84px, 영어 112px까지 확장했다.
- Focus는 행 외곽 간격 2px + Navy 선 2px. 기본 외곽 648×72px, 긴 라벨과 함께 높이가 확장된다.
- 구성 컨테이너는 포커스와 손잡이를 자르지 않는다. 후속 설정 화면에서도 외곽 4px와 인접 항목 여유를 보장해야 한다.
- 긴 라벨에 따른 높이 확장은 최종 디자인 승인을 받았으며, 전역 톤앤매너 8.11의 64px 문구를 기본·최소 높이로 보강했다.

## 4. 시각 규칙과 토큰

- Track: 기존 Navy 24% 토큰. Progress: Yellow #F1D66A. Handle·Label·숫자·Focus: Navy #1B2230.
- Disabled: Track #D2CEC5, Progress #85868A, Handle·Text #454B55. 위치와 현재 숫자를 유지한다.
- 역할색, Semantic Color, Gradient, Glow, 행 전체 일괄 투명도는 사용하지 않는다.
- 기존 GetOut/Label/L 22/28, Body/M 18/28, Caption/S 16/22, Heading/M 32/40 스타일을 재사용했다. 새 글꼴·효과 스타일 없음.
- GetOut Slider v1 컬렉션: Default 1모드, 변수 22개. 색상은 기존 별칭, 기존 치수는 재사용 별칭이다. 모든 변수에 Scope와 WEB 표기가 있다.
- WEB `var(--getout-slider-...)`는 인계용 제안 이름이며, 실제 CSS·Unity 구현을 뜻하지 않는다.

양끝 간격과 Focus 간격 변수는 기하 계산의 근거다. Figma x/y 좌표는 변수와 자동 연동되지 않는다. 입력 영역 폭 348, Handle 위치, 진행 길이, Focus 외곽, 원형·반원 모서리는 정적 계산 예외다. Track 치수나 간격 토큰 변경 후에는 이 값들을 함께 재계산·검증해야 한다.

노란 진행선은 Ivory 배경 대비 1.26:1로 낮다. 보조 강조이며, 현재 값 판독은 Navy 손잡이와 숫자가 함께 담당한다. 고대비 트랙까지 보장하는 시안으로 표현하지 않는다. 전체 접근성 적합성은 후속 실제 화면에서 별도 검증해야 한다.

## 5. 구현 인계 — 이번에 실행 검증하지 않음

- 방향키 기본 Step: 음량 5%, 감도 0.1. Shift+방향키: 10%, 0.5. Home/End: Min/Max.
- Min/Max Clamp, Key Repeat와 소수점 오차 방지. Step·큰 Step·단위·자릿수는 같은 설정 Metadata에서 관리한다.
- Hover·Drag 확대 24→28px는 120ms. 숫자는 실제 입력과 함께 갱신하며 Track·Row 폭을 변경하지 않는다.
- Disabled는 Focus·Hover·Drag·Keyboard·Motion을 차단한다. 이유가 불명확하면 외부 인접 안내를 제공한다.
- 감도 범위·기본값·자릿수 정책 및 Reduce Motion 세부 규칙은 임의 확정하지 않았다. 감도 1.0과 음성 채팅 문구는 표시 QA 예시다.
- Figma에는 정적 상태만 제작했다. 드래그·키보드·저장·적용 실패·모션·Unity 화면 해상도 검증 및 Code Connect는 후속 구현 범위다.

## 6. 승인 경계

2026-09-08 사용자 최종 승인을 받아 Slider / Base v1을 확정했다. 낮은 대비의 진행선을 보조 표시로 유지하고 진한 Handle과 숫자로 값을 함께 구분하는 표현도 포함한다. 대비 제한과 실제 화면 접근성 검증 필요성은 승인 이후에도 유지한다.

디자인 승인 단계에서는 승인 기록과 톤앤매너 8.11의 배치·긴 라벨 규칙만 보강했다. Figma 형태와 PNG는 변경하지 않았다. 전체 설정 화면·Checkbox·Unity 코드·Scene·Prefab·패키지는 범위 밖이다.

2026-09-08 사용자가 커밋·push·MR 생성 및 병합 진행을 요청했다. 기능 브랜치에서 UX/UI/dev로 병합하며, 실제 통합 상태는 GitLab MR과 Jira S253 댓글에서 추적한다. UX/UI/main 승격과 디자인 QA 완료 전까지 Jira 완료 처리는 보류한다. 디자인 확정·Git 통합·런타임 구현 완료는 별개다.
