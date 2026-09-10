# 인게임 설정 / 그래픽 v1 — 기본 화면 검토 초안

- Task: S15P21E101-291 / Story: S15P21E101-290
- 날짜: 2026-09-10
- 상태: 한국어·영어 기본 시안 제작 및 검증 완료. 2026-09-10 사용자가 오디오 후속 상태와 그래픽 시안을 이미 승인했음을 명시적으로 확인했다. 전체 Task 및 Unity 구현 승인은 아니다.
- 기준: 승인된 인게임 설정 880px 패널, 일반 설정 S282 그래픽 카테고리, 공통 설정 컴포넌트.
- Figma 페이지: `08_InGame Settings · S291` / `1044:15075`

## 검토 화면

| 화면 | Figma | PNG |
| --- | --- | --- |
| 한국어 기본 | [1071:1174](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1071-1174) | [보기](GetOut_InGameSettingsScreen_Graphics_v1_ko.png) |
| 영어 기본 | [1071:1556](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1071-1556) | [보기](GetOut_InGameSettingsScreen_Graphics_v1_en.png) |

## 화면 구성

- 오디오 시안에서 승인된 1920×1080 캔버스와 오른쪽 880×1000 패널을 유지했다.
- 왼쪽 카테고리 내비게이션은 그래픽만 선택 상태로 전환했다.
- 콘텐츠 순서는 `디스플레이: 해상도·화면 모드` → `화면 품질: 그래픽 품질·모션 블러`다.
- 512px Viewport 안에서 Row 폭 496px, Select 320×56, Switch 최소 높이 48px를 유지했다.
- 전체 콘텐츠 높이는 768px로 Viewport 676px보다 92px 길다. Scrollbar를 Overflow=true로 전환했으며 첫 화면에서는 모션 블러 설명까지 보이고 조작부는 아래로 스크롤해 접근한다.
- 일반 설정 S282의 Setting Section, Save Feedback Row, Select Adapter, Switch, Category Navigation, Scrollbar 인스턴스를 재사용했다. 공통 컴포넌트 원본은 수정하지 않았다.

## 문구와 예시값

- 한국어: `디스플레이`, `해상도`, `화면 모드`, `화면 품질`, `그래픽 품질`, `모션 블러`.
- 영어: `Display`, `Resolution`, `Window mode`, `Visual quality`, `Graphics quality`, `Motion blur`.
- `1920 × 1080`, `전체 화면 / Fullscreen`, `높음 / High`, `끔 / Off`는 레이아웃 확인용 예시다. 실제 지원 목록·기본값·저장값을 확정하지 않는다.
- 해상도와 화면 모드는 변경 후 유지 여부를 확인하는 위험 표시 설정이다. [화면 설정 확인 흐름](GetOut_InGameSettingsScreen_DisplayFlow_v1_spec.md)의 15초·1초·유지·복구 한영 8개 정적 시안은 제작·검증 및 사용자 승인 완료다 (2026-09-10). 실제 만료·Esc 복구 동작은 런타임 범위다.

## 검증 결과

- 두 화면을 1920×1080 PNG로 내보내 직접 확인했다.
- 모든 텍스트는 Noto Sans KR이며 필수 한·영 문구 누락이 없다.
- 그래픽만 Selected=True이고 오디오·조작·게임플레이는 Selected=False다.
- Select 3개는 320×56, Switch는 한국어 105×48·영어 113×48이다.
- 화면에 렌더링되는 콘텐츠의 가로 잘림은 없다. Feedback=None 변형의 저장 성공 슬롯은 opacity 0 상태로 Row 우측에 남아 있지만 PNG에는 렌더링되지 않는다.
- 실제 경기 배경 대비, 키보드·게임패드 포커스, 드롭다운 열린 상태, 표시 설정 확인창, 저장 실패·재시도는 아직 실행 검증하지 않았다.

## 다음 검토 순서

1. [완료] 그래픽 기본 화면 한·영 사용자 검토·승인.
2. [완료·사용자 승인] 조작 카테고리 기본·하단 화면 한영 QA 및 키 재지정 흐름.
3. [완료·사용자 승인] 게임플레이 카테고리 기본·하단 화면 한영 QA.
4. [완료·사용자 승인] 표시 설정 확인창·유지·복구 후 Select Focus 한영 8개, 카테고리 초기화 한영 8개, [게임 메뉴 복귀](GetOut_InGameSettingsScreen_MenuReturn_v1_spec.md) 한영 4개. 기존 화면의 경고·스크롤바·Header Focus 경계·Dim 보정과 44개 화면 정적 검사는 [QA 기록](GetOut_InGameSettingsScreen_QA_v1_spec.md)에 정리했다. 그래픽 기본 Thumb도 y=0, 높이 약 595.02px로 보정했으며 보정본 승인은 별도다.
5. 실제 경기 배경 대비 및 전체 디자인 승인 후 핸드오프 정리.
