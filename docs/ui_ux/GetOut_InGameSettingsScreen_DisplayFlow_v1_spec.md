# 인게임 설정 / 화면 설정 확인 흐름 v1

- Task: S15P21E101-291 / Story: S15P21E101-290
- 날짜: 2026-09-10
- 상태: 한영 8개 정적 시안 제작·검증 및 사용자 승인 완료 (2026-09-10). 전체 Task 승인이 아니다.
- 기준: UI_UX_TONE_AND_MANNER §8.15·§8.30, GetOut_DisplaySettingsConfirm_v1_spec.md, 승인된 S291 그래픽 기본 패널.
- Figma 페이지: 1044:15075 / 08_InGame Settings · S291

## 검토 화면

| 상태·언어 | Figma | PNG |
| --- | --- | --- |
| 15s_ko | [1085:17240](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1085-17240) | [보기](GetOut_InGameSettingsScreen_DisplayFlow_v1_15s_ko.png) |
| 15s_en | [1085:17417](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1085-17417) | [보기](GetOut_InGameSettingsScreen_DisplayFlow_v1_15s_en.png) |
| 1s_ko | [1085:17650](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1085-17650) | [보기](GetOut_InGameSettingsScreen_DisplayFlow_v1_1s_ko.png) |
| 1s_en | [1085:17854](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1085-17854) | [보기](GetOut_InGameSettingsScreen_DisplayFlow_v1_1s_en.png) |
| kept_ko | [1085:18058](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1085-18058) | [보기](GetOut_InGameSettingsScreen_DisplayFlow_v1_kept_ko.png) |
| kept_en | [1085:18245](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1085-18245) | [보기](GetOut_InGameSettingsScreen_DisplayFlow_v1_kept_en.png) |
| reverted_ko | [1085:18432](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1085-18432) | [보기](GetOut_InGameSettingsScreen_DisplayFlow_v1_reverted_ko.png) |
| reverted_en | [1085:18619](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1085-18619) | [보기](GetOut_InGameSettingsScreen_DisplayFlow_v1_reverted_en.png) |

## 화면 구성과 재사용

- 1920×1080 캔버스, 오른쪽 (1008,40)의 880×1000 패널을 유지했다.
- 기존 Display Settings Confirm v1의 Horizontal / Focus=Revert 인스턴스를 재사용했다. 크기는 640×338이며 설정 본문 영역 중앙에 배치했다.
- 설정 본문에만 Navy 60% Dim을 적용한다. 상단 제목과 경기 진행 경고는 확인창에 가리지 않는다. 게임 영역의 기존 Dim과 무블러 원칙을 유지한다.
- 상단 게임 메뉴 버튼은 시각적으로 남지만, 확인창이 열려 있는 동안 다른 설정과 함께 입력을 차단해야 한다. 밝게 보인다는 이유로 조작 가능 상태로 구현하지 않는다.
- 15초 시안은 기존 Full Progress, 1초 시안은 기존 정확한 1/15 Progress Core를 사용했다. 공통 원본과 기존 승인 화면은 수정하지 않았다.
- 이번 복제 화면의 경고 본문 세로 정렬을 보정했다. 스크롤바는 승인된 상단 상태 인스턴스를 재사용하고, Track 676px · Content 768px에 맞춰 Thumb 약 595.02px, y=0으로 조정했다.
- 원래 그래픽 기본 2개와 오디오 화면의 경고 정렬, 그래픽 기본 스크롤바 정합성은 후속 [QA](GetOut_InGameSettingsScreen_QA_v1_spec.md)에서 반영 완료했다.

## 시안이 표현하는 흐름

1. 새 화면 설정이 보인 뒤 확인창을 표시한다. 최초 포커스는 안전한 선택인 되돌리기 / Revert다.
2. 15초 → 1초로 숫자와 막대가 함께 감소한다. 1초 막대는 576px 중 약 38.4px다.
3. 변경 유지 / Keep changes: 새 값을 유지하고 확인창을 닫으며, 실행한 해상도 Select로 포커스를 복원한다.
4. 되돌리기 / Revert · Esc · 시간 만료: 이전 값으로 복구하고 확인창을 닫으며, 같은 Select로 포커스를 복원한다.
5. 복구 완료에는 기존 Info Toast를 우측 상단에 표시한다. 알림은 400×60, 위·오른쪽 32px 여백이며 제목·경기 진행 경고·해상도 조작부와 겹치지 않는다. 포커스는 가져오지 않는다.
6. 복구 문구는 ‘이전 화면 설정으로 복구했습니다.’ / ‘Previous display settings restored.’다. 일반 저장 성공 토스트를 새로 추가하지 않는다.

## 구현 요구사항과 범위 구분

- 15초는 확인 UI 표시·해상도 재동기화 완료 후부터 시작해야 한다. 애플리케이션 포커스를 잃으면 확인 카운트다운 숫자·막대만 일시 정지하고 복귀 후 이어간다. 경기 자체는 멈추지 않는다.
- Revert/Esc/만료는 같은 복구 경로를 사용한다. 위험 표시 설정 확인 중 Back, 카테고리 이동, 기본값 복원 및 배경 설정 조작을 차단한다.
- 2560 × 1440은 임시 변경·유지 예시, 1920 × 1080은 이전 값 복구 예시다. 지원 해상도, 기본값, 저장 정책을 새로 확정하지 않는다. 캔버스 자체는 모든 상태에서 1920×1080이다.
- 15초와 1초는 정적 시안이다. 실제 타이머, 포커스 이동, 해상도 적용·복구, 자동 저장, 입력 차단 및 알림 수명은 구현·실행 검증하지 않았다.
- 배경은 패널 배치 확인용 중립 배경이다. 실제 경기 배경 대비는 후속 검토 대상이다.

## 검증

- 최종 한영 PNG 8개를 직접 확인했다. 보이는 문구의 가로 잘림 0건, 전체 글꼴 Noto Sans KR.
- 확인창 4개 모두 패널 내부이며 경기 진행 경고를 가리지 않는다. 15초 막대 비율 1, 1초 비율 약 0.066667.
- 유지·복구 화면 4개 모두 해상도 Select Focus 상태이며 포커스 테두리는 Viewport 안에 들어간다.
- 복구 Toast 2개는 캔버스 내부이며 제목·경고와 겹치지 않는다.
- 스크롤바 8개는 목록 상단 위치와 표시/전체 콘텐츠 비율을 반영했다.
- 사용자 승인은 완료됐으며 Unity 런타임 검증은 아직 하지 않았다.

## 다음 단계

이번 화면 설정 확인·카테고리 초기화·게임 메뉴 복귀 흐름은 사용자 승인을 받았다. 기존 화면 보정 및 44개 화면 정적 QA도 완료했다. 이후 보정본 승인, 실제 경기 배경 대비 및 전체 디자인 승인으로 이어간다.
