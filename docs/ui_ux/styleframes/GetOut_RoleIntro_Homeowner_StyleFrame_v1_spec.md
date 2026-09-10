# GetOut 역할 소개 / 집주인 Style Frame v1

- 상태: 사용자 승인
- 제작일: 2026-09-02
- 승인일: 2026-09-02
- Variant: `Role=Homeowner`, `Assignment=Preferred`

## 제작 방식

- 제작 방식: 승인된 Lobby 배경과 Role Badge·Key Hint Foundation을 조합한 결정형 UI 시안
- 검증 문맥: `FinalRoleAssigned` 직후, 경기 Scene 전환 전 5초 입력 잠금 구간
- 정적 검토본: `GetOut_RoleIntro_Homeowner_StyleFrame_v1.png`
- 대화형 검토본: `C:/Users/SSAFY/.codex/visualizations/2026/08/31/01a055be-be77-7a20-a476-ddc458eab113/getout-role-intro-homeowner-v1.html`

## 목적

집주인으로 확정된 플레이어가 3~5초 안에 역할, 승리 목표와 준비 단계에서 곧바로 해야 할 일을 파악하게 한다. 별도 안내 시간을 추가하지 않고 기존 5초 입력 잠금 구간을 함께 사용한다.

## 정보 구조와 문구

- 역할: `집주인`
- 선호 배정 안내: `희망한 역할로 배정되었습니다.`
- 핵심 목표: `돈보따리 반출을 막으세요`
- 준비 단계 제목: `먼저 방어를 준비하세요`
- 준비 시간: `준비 시간 60초`
- 준비 순서: `아이템 파밍 → 함정 설치 → 금고·하수구 확인`
- 탐색 규칙: `금고와 하수구 위치는 HUD에 표시되지 않습니다. 직접 확인하세요.`
- 기본 무기: `마취총 / 본게임부터 사용 · 총 6발`
- 즉시 필요한 조작: `WASD 이동`, `E 상호작용`, `G 함정 선택`
- 자동 진행 안내: `입력이 잠겨 있습니다 · 5초 뒤 자동으로 시작됩니다`

## 시각 구성

- 배경: 승인된 Lobby Waiting v2 Default를 유지하고 Ink Navy Dim으로 역할 카드 대비 확보
- Card: 화면 중앙, 최대 `1220px`, Warm Ivory Surface, Ink Navy `3px` Border, `20px` Radius
- Identity 영역: 좌측 `360px`, Homeowner Amber `#E89B3C`, 역할 Badge와 `Display/XL` 집주인 제목
- Content 영역: 목표 → 준비 행동 → 위치 비표시 주의 → 기본 무기와 핵심 조작 순서
- 함정 설치 아이콘: 승인된 공용 `Count Badge v1`의 원형 강철 덫 아이콘을 그대로 재사용하며 화면별 대체 아이콘을 만들지 않음
- 역할색은 Identity·역할 전용 아이콘에만 사용하고 Warning·Success 의미로 재사용하지 않음
- HUD 비표시 안내는 색상만으로 전달하지 않고 Warning 아이콘과 문장을 함께 표시
- 입력 Keycap은 Warm Ivory Fill, Ink Navy Border·Text의 공통 Key Hint 규칙 재사용

## 게임 규칙 정합성

- 집주인 1명 대 도둑 4명의 역할 구조를 전제로 한다.
- 준비 단계는 60초이며, 집주인은 내부·전용 앞마당에서 아이템을 파밍하고 함정을 설치한다.
- 무작위 금고와 하수구 위치는 직접 시야로 확인해야 하며 HUD Marker·방향·거리·자동 알림을 제공하지 않는다.
- 준비 단계에는 양측 공격과 피해가 비활성화되므로 발사 조작은 이 첫 안내에서 제외한다.
- 기본 무기는 마취총이고 기본 탄약은 6발이다. 추가 획득·재충전은 제공하지 않는다.
- 승리 목표는 자동차 또는 하수구를 통한 돈보따리 반출을 저지하는 것이다.

## 상태·상호작용 규칙

- `FinalRoleAssigned` 뒤 시작되는 기존 5초 입력 잠금 시간을 그대로 사용하며 안내를 이유로 추가 대기하지 않는다.
- 우측 상단 숫자는 기존 Countdown Component를 Compact Variant로 재사용하고 `5→1`로 갱신한다.
- Lobby Countdown은 입력 잠금·HUD 약화·배경 Dim을 담당하는 기반 상태로 사용한다. 과거 Countdown 시안의 큰 중앙 숫자·별도 역할 확인·잠금 안내는 이 Role Intro와 동시에 표시하지 않는다.
- 닫기·건너뛰기 Button과 `Esc` 닫기를 제공하지 않는다.
- 5초가 끝나면 준비 단계 Scene으로 자동 전환한다.
- 실제 Keycap 문자는 Style Frame의 검토 예시다. 구현에서는 Unity Input System의 Binding Display Metadata를 받아 표시하고 Hardcode하지 않는다.
- 무작위 배정 Variant는 동일 Layout을 유지하고 배정 안내만 `팀 구성을 위해 역할이 무작위로 배정되었습니다.`로 바꾼다.
- Reduce Motion에서는 Card의 이동 Scale을 제거하고 짧은 Fade 또는 즉시 표시를 사용한다.

## 검토 기준

- 3~5초 안에 `집주인 → 돈보따리 반출 저지 → 준비 3단계` 순서가 읽히는가
- 기존 5초 카운트다운을 별도 대기 없이 Compact 숫자로 합친 구성이 자연스러운가
- Card 크기와 Dim이 역할 정보를 읽게 하면서 Lobby 배경을 과도하게 지우지 않는가
- 금고·하수구를 직접 확인해야 한다는 제한이 탐색 목표 Marker로 오해되지 않는가
- 준비 단계에 사용할 수 없는 발사 조작을 미리 강조하지 않는가
- 집주인 Amber가 의미색이 아니라 역할 정체성으로만 읽히는가

## 승인 기록

- 사용자 승인 뒤 다음 화면인 `역할 소개 / 도둑` 제작으로 이동했다.
- 함정 설치 아이콘은 승인 과정에서 공용 `Count Badge v1`의 원형 강철 덫 아이콘으로 교정했다.
