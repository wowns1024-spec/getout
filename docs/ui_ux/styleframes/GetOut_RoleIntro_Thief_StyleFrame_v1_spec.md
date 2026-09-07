# GetOut 역할 소개 / 도둑 Style Frame v1

- 상태: 사용자 승인
- 제작일: 2026-09-02
- 승인일: 2026-09-02
- Variant: `Role=Thief`, `Assignment=Preferred`

## 제작 방식

- 제작 방식: 승인된 집주인 역할 소개 Layout에 공용 Role Badge·Item Slot Icon·Key Hint를 조합한 결정형 UI 시안
- 검증 문맥: `FinalRoleAssigned` 직후, 경기 Scene 전환 전 5초 입력 잠금 구간
- 정적 검토본: `GetOut_RoleIntro_Thief_StyleFrame_v1.png`
- 대화형 검토본: `C:/Users/SSAFY/.codex/visualizations/2026/08/31/01a055be-be77-7a20-a476-ddc458eab113/getout-role-intro-thief-v1.html`

## 목적

도둑으로 확정된 플레이어가 3~5초 안에 역할, 승리 목표와 준비 단계에서 해야 할 협동 행동을 파악하게 한다. 집주인 Variant와 정보 위치를 동일하게 유지해 역할이 바뀌어도 읽는 순서를 다시 학습하지 않게 한다.

## 정보 구조와 문구

- 역할: `도둑`
- 선호 배정 안내: `희망한 역할로 배정되었습니다.`
- 핵심 목표: `돈보따리를 가지고 탈출하세요`
- 준비 단계 제목: `먼저 침입을 계획하세요`
- 준비 시간: `준비 시간 60초`
- 준비 순서: `침입 경로 선택 → 역할 분담 → 준비 구역 대기`
- 탈출 제한: `자동차와 하수구는 본게임 5분부터 사용할 수 있습니다.`
- 기본 무기: `테이저건 / 본게임부터 사용 · 총 3발`
- 즉시 필요한 조작: `WASD 이동`, `E 상호작용`, `Mouse 시점`
- 자동 진행 안내: `입력이 잠겨 있습니다 · 5초 뒤 자동으로 시작됩니다`

## 공용 컴포넌트 재사용

- 역할 Emblem: 승인된 `Role Badge / Emblem v1`, `Role=Thief`, `Size=Standard`의 복면+Money Bag Vector를 그대로 사용한다.
- 기본 무기 Icon: 승인된 `Item Slot v1`의 `Icon=Taser` Asset을 그대로 사용한다.
- Keycap: 승인된 Key Hint의 Warm Ivory Fill·Ink Navy Border·Text 규칙을 재사용한다.
- Countdown: 집주인 화면과 같은 Compact Countdown Component를 사용한다.
- 화면 전용으로 역할 Badge·테이저건 Icon을 다시 그리거나 다른 실루엣으로 교체하지 않는다.

## 시각 구성

- 배경: 승인된 Lobby Waiting v2 Default와 Ink Navy Dim을 집주인 Variant와 동일하게 유지
- Card: 화면 중앙 최대 `1220px`, Warm Ivory Surface, Ink Navy `3px` Border, `20px` Radius
- Identity 영역: 좌측 `360px`, Thief Teal `#36B7B0`, 공용 Role Badge와 `Display/XL` 도둑 제목
- Content 영역: 목표 → 준비 행동 → 5분 탈출 제한 → 기본 무기와 핵심 조작 순서
- Thief Teal은 역할 Identity·역할 전용 Icon에만 사용하고 성공·경고 의미로 재사용하지 않음
- 5분 제한은 Clock Icon과 문장을 함께 표시해 색상에만 의존하지 않음

## 게임 규칙 정합성

- 도둑은 60초 동안 집 밖 준비 구역에 머물며 집 안으로 진입할 수 없다.
- 준비 구역에서 앞문·뒷문·지하문·2층 사다리 중 침입 경로를 선택하고 역할을 분담한다.
- 준비 단계에는 양측 공격과 피해가 비활성화되므로 발사 조작은 첫 안내에서 제외한다.
- 도둑의 기본 무기는 테이저건이고 기본 탄약은 정확히 3발이다. 추가 획득·재충전은 제공하지 않는다.
- 자동차와 하수구는 본게임 5분 전에는 어떤 방법으로도 사용할 수 없다.
- 도둑에게 금고와 하수구 위치를 자동으로 알려주는 Marker·방향·거리·자동 알림을 제공하지 않는다.
- 돈보따리를 자동차 또는 하수구로 반출해야 승리 조건을 충족한다. 돈보따리 없이 탈출하면 승리가 아니다.

## 상태·상호작용 규칙

- 집주인 Variant와 같은 기존 5초 입력 잠금 시간을 사용하고 추가 대기 시간을 만들지 않는다.
- Lobby Countdown은 입력 잠금·HUD 약화·배경 Dim을 담당하는 기반 상태로 사용한다. 과거 Countdown 시안의 큰 중앙 숫자·별도 역할 확인·잠금 안내는 이 Role Intro와 동시에 표시하지 않는다.
- 닫기·건너뛰기 Button과 `Esc` 닫기를 제공하지 않는다.
- 5초가 끝나면 60초 준비 단계로 자동 전환한다.
- 실제 Keycap 문자는 Unity Input System의 Binding Display Metadata를 사용하고 Style Frame의 문자를 Hardcode하지 않는다.
- 무작위 배정 Variant는 Layout을 유지하고 배정 안내만 `팀 구성을 위해 역할이 무작위로 배정되었습니다.`로 바꾼다.
- Reduce Motion에서는 Card 이동 Scale을 제거하고 짧은 Fade 또는 즉시 표시를 사용한다.

## 검토 기준

- 3~5초 안에 `도둑 → 돈보따리 탈출 → 침입 준비 → 5분 탈출 제한` 순서가 읽히는가
- 승인된 집주인 Variant와 Layout은 같고 역할색·공용 Emblem·문구만 역할에 맞게 바뀌었는가
- 복면+Money Bag Role Badge와 Item Slot Taser Icon이 기존 공용 컴포넌트와 동일하게 보이는가
- 60초 준비 단계와 본게임 5분 탈출 활성화가 서로 다른 시점으로 이해되는가
- 돈보따리 없이 탈출해도 승리한다고 오해할 표현이 없는가

## 승인 기록

- 사용자 승인으로 집주인·도둑 역할 소개 한 쌍의 공통 Layout과 역할별 정보 구조를 확정했다.
- 다음 기존 화면 재설계 대상으로 별도 입력 Form 없는 `방 만들기 / 생성 중` 상태를 검토한다.
