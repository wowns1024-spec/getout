# 화면 설정 변경 확인 Modal v1 명세

- 작성: 2026-09-09 / Story S15P21E101-270 / Task S15P21E101-271
- 기준: a47db1567, UI_UX_TONE_AND_MANNER.md 8.15
- 상태: 2026-09-09 완성 시안 사용자 승인, 정적 QA 완료. 커밋·병합 대기.
- 범위: Figma 공통 컴포넌트 디자인. Unity 구현·커밋·MR·전체 main 통합은 미실행.
- [Figma 검토 보드](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1000-9232)
- [Figma 컴포넌트](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=999-9323)

## 1. 용도와 동작 정책

해상도·화면 모드·디스플레이처럼 가시성에 영향을 주는 설정을 임시 적용한 뒤 유지 여부를 확인한다. 전체 설정 화면이나 기본값 복원 확인창을 대신하지 않는다.

1. 화면 전환 후 확인 UI가 실제 표시된 시점부터 15초를 센다.
2. Application Focus를 잃으면 숫자와 진행 바가 함께 멈추고, 복귀하면 남은 시간부터 이어 간다.
3. 변경 유지는 Primary, 되돌리기는 Secondary다. 초기 키보드 포커스는 되돌리기다.
4. Enter는 현재 포커스 버튼만 실행한다. Esc·시간 만료·되돌리기는 동일한 이전 설정 복구 경로를 사용한다.
5. Modal 표시 중 배경 설정 조작을 막고 포커스를 내부에 유지한다. 닫힌 뒤 호출한 설정 행으로 포커스를 돌린다.
6. 복구 완료 후 기존 Toast를 재사용한다. 복구 중·실패 처리를 실제 구현에서 검증하며, 이 시안만으로 복구 성공을 보장하지 않는다.

숫자가 남은 시간의 주 정보이고 바는 보조 정보다. 바의 비율은 remaining / 15이며, 만료 직전에도 점멸·흔들림·맥동을 추가하지 않는다. Figma의 정적 샘플은 실제 타이머나 입력 동작이 아니다.

## 2. 구조와 재사용

기존 02_Components 페이지(219:23)에 Display Settings Confirm v1(999:9323)을 추가했다. Dialog / Confirmation 구조에서 파생하고, Primary·Secondary Button 및 Progress Bar / Linear를 중첩 인스턴스로 사용한다. 기존 페이지·변수·텍스트 스타일을 유지한다.

| 항목 | 구성 |
| --- | --- |
| Variant | Layout=Horizontal/Vertical × Focus=Revert/None/Keep, 총 6개 |
| 기본 크기 | 가로 버튼 640×338, 세로 버튼 640×410 |
| 좁은 폭 검토 | 512px, 한국어 높이 410 / 영어 높이 438 |
| 버튼 | 높이 56, 가로 배치 최소 폭 160 및 내용에 맞춰 확장 |
| 영어 긴 버튼 | Keep changes 폭 193, 좌우 여백 각각 24 유지 |
| 세로 버튼 | 가용 너비 채움, 좁은 폭 검토에서는 448 |
| 제목/본문 | 기존 Heading/M 32/40 Bold, Body/M 18/28 Regular |
| 시간/버튼 | 기존 Caption/S 16/22, Label/L 22/28 Medium |
| 색상 | 기존 Ink Navy·Warm Ivory·Yellow 계열 변수 재사용 |

시간은 Variant 축이 아니다. 제목·설명과 중첩 Progress의 Label/Value를 인스턴스에서 조정한다. 15초·8초·1초·일시정지 8초를 한영으로 검토하며, 개요와 좁은 폭 사례를 포함해 총 12개 인스턴스를 둔다.

8/15와 1/15를 정확히 보여 주는 비공개 정적 검토 Core(1001:9604, 1001:9606)를 기존 Core에서 파생해 Progress의 기존 Instance Swap 속성에 연결했다. 50% 등 근사치를 쓰지 않는다. 이 두 Core는 검토용이며, 구현에서 매초 자산을 교체하라는 뜻이 아니다.

## 3. 한영 문구

| 용도 | 한국어 | 영어 |
| --- | --- | --- |
| 제목 | 화면 설정을 유지할까요? | Keep these display settings? |
| 설명 1 | 화면이 정상적으로 보이면 변경을 유지하세요. | Keep the changes if the screen looks right. |
| 설명 2 | 선택하지 않으면 이전 설정으로 자동 복구됩니다. | Otherwise, your previous settings will be restored automatically. |
| 남은 시간 라벨 | 자동 복구까지 | Reverting in |
| 숫자 예 | 15초 / 8초 / 1초 | 15 s / 8 s / 1 s |
| 일시정지 | 일시정지 · 게임으로 돌아오면 계속 | Paused · resume when the game is focused |
| Secondary | 되돌리기 | Revert |
| Primary | 변경 유지 | Keep changes |

## 4. 산출물과 후속 검증

- GetOut_DisplaySettingsConfirm_v1_overview.png: 한영 개요
- GetOut_DisplaySettingsConfirm_v1_ko.png / _en.png: 각 언어의 4개 상태
- GetOut_DisplaySettingsConfirm_v1_qa.png: 512px·세로 버튼·영어 줄바꿈
- GetOut_DisplaySettingsConfirm_v1_variants.png: 6개 Variant
- GetOut_DisplaySettingsConfirm_v1_QA.md / _validation.json: 정적 QA와 구조 검사 결과
- GetOut_DisplaySettingsConfirm_v1_state.json: 생성 노드와 승인 상태

Unity 해상도 임시 적용·저장·복구, 타이머 시작 시점·포커스 상실, 키보드 이동·Esc·Enter, 시간 만료와 클릭의 동시 처리, Toast와 호출 행 복귀는 후속 구현 Task에서 검증한다. 웹 코드 매핑이나 Code Connect는 이번 디자인 Task에 포함하지 않는다.
