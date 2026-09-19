# 인게임 설정 / 오디오 v1 — 기본 화면 검토 초안

- Task: S15P21E101-291 / Story: S15P21E101-290
- 날짜: 2026-09-10
- 상태: 2026-09-10 한국어·영어 기본 시안과 저장 성공·실패·Slider Focus 한영 시안 사용자 승인. 승인 범위는 오디오 카테고리의 패널 배치·정보 밀도·피드백·포커스 표현이며, 전체 Task 완료·Unity 구현 승인을 뜻하지 않는다.
- 기준: `docs/UI_UX_TONE_AND_MANNER.md` 8.30, 기존 일반 설정 S282 및 공통 설정 컴포넌트.
- Figma 페이지: `08_InGame Settings · S291` / `1044:15075`

## 검토 화면

| 화면 | Figma | PNG |
| --- | --- | --- |
| 한국어 기본 | [1044:15076](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1044-15076) | [보기](GetOut_InGameSettingsScreen_Audio_v1_ko.png) |
| 영어 기본 | [1045:188](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1045-188) | [보기](GetOut_InGameSettingsScreen_Audio_v1_en.png) |
| 한국어 저장 성공 | [1063:390](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1063-390) | [보기](GetOut_InGameSettingsScreen_Audio_v1_saved_ko.png) |
| 영어 저장 성공 | [1064:520](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1064-520) | [보기](GetOut_InGameSettingsScreen_Audio_v1_saved_en.png) |
| 한국어 저장 실패 | [1064:711](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1064-711) | [보기](GetOut_InGameSettingsScreen_Audio_v1_error_ko.png) |
| 영어 저장 실패 | [1064:898](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1064-898) | [보기](GetOut_InGameSettingsScreen_Audio_v1_error_en.png) |
| 한국어 Slider Focus | [1064:1085](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1064-1085) | [보기](GetOut_InGameSettingsScreen_Audio_v1_focus_ko.png) |
| 영어 Slider Focus | [1064:1254](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1064-1254) | [보기](GetOut_InGameSettingsScreen_Audio_v1_focus_en.png) |

## 496px Row 어댑터

- Figma 로컬 컴포넌트: `__InGame Setting Save Feedback Row Adapter v1` / `1056:455`.
- 상태: `Default`, `ControlFocus`, `Saved`, `Error`, `RetryFocus` 5개.
- 공통 `Setting Save Feedback / Row v1` 원본은 수정하지 않았다. 라벨·설명 영역만 496px 전용 구조로 구성하고 기존 432px Slider, Inline Message, Secondary Button 인스턴스를 조립했다.
- 저장 성공은 Row 아래 22px Inline Message로, 실패는 316px Error Message + 8px Gap + 160px 재시도 Button으로 배치했다.
- Slider와 재시도 Button의 Focus Ring까지 496px 경계 안에 들어오도록 Focus Clearance를 포함했다.

## 화면 구성

- 1920×1080 기준, 오른쪽 패널 시작점 (1008,40), 크기 880×1000. 오른쪽 여백 32px.
- 좌우 패딩 32px. 내부 816px = Category Navigation 240px + 열 간격 32px + Content 544px.
- 상단 Back + 설정 제목, 고정 경기 진행 Warning. 별도 X 버튼과 하단 적용·취소 버튼은 없다.
- 경고 문구: `메뉴를 열어도 경기는 계속됩니다.` / `The match continues while this menu is open.`
- 경고는 기존 Warning Banner 인스턴스이며 높이 76px(상단 강조선 4px 포함), 아이콘 24px, 본문 16px다.
- 콘텐츠에는 오디오 제목, 기본값 복원, 전체·음악·효과음 음량을 배치했다. 내비게이션은 오디오 선택 상태다.
- Panel의 색·테두리·둥글기·그림자와 간격 토큰을 재사용했다. 기존 Secondary Button, Category Navigation, Setting Section, Save Feedback Row, Slider, Scrollbar 인스턴스를 조립했으며 공통 원본은 변경하지 않았다.
- Slider ControlOnly는 432×64, Track 320px를 유지했다. 축소형 Slider를 새로 만들지 않았다.
- 콘텐츠 스크롤 영역은 Viewport 512px + 간격 12px + Scrollbar Gutter 20px다. Viewport 좌우 여유 8px를 제외한 Row 폭은 496px다.
- 오디오 기본 목록은 높이 안에 들어가므로 Scrollbar는 Overflow=false다. Gutter는 유지한다.

## 시안과 실제 동작의 구분

- 왼쪽 Navy와 안내 문구는 패널 배치 검토용 중립 배경이다. 실제 경기 배경이나 HUD 합성 시안이 아니다. Navy 20% Dim 레이어를 두었지만 경기 배경 위 가독성은 후속 검토 대상이다.
- 50%는 시안 예시이며 실제 기본값 또는 저장값을 확정하지 않는다. 기본값 복원 버튼의 활성 상태도 예시다.
- Back 화살표는 현재 텍스트 글리프로 표시했다. 접근성 이름 `게임 메뉴로 돌아가기`는 구현 요구사항이며 이 정적 PNG의 기능이 아니다.
- Back/Esc는 Gameplay로 즉시 복귀하지 않고 440px 게임 메뉴로 돌아가 설정 버튼 Focus를 복원해야 한다.
- 같은 게임 메뉴 세션에서는 Category·Scroll·Focus를 유지하고, 게임 메뉴를 완전히 닫은 후 재진입 시 초기화한다. 이번 오디오 시안은 실제 기본 Category를 새로 정하지 않는다.
- 일반 설정은 즉시 적용·자동 저장한다. 위험 표시 설정만 기존 15초 확인창을 사용한다. 타이머는 표시 완료부터 시작하고 Esc/만료 시 복구한다.
- 입력, 스크롤, 자동 저장, Focus 복원, 440↔880 전환 Motion, 실제 경기 진행은 구현하거나 실행 검증하지 않았다.

## 시안 확인과 남은 제약

- 기본 2개와 후속 상태 6개 PNG를 모두 1920×1080으로 내보내 시각 확인했다. 제목·항목·설명·50% 값·한영 피드백 문구의 잘림은 관찰되지 않았다.
- 어댑터 5개 변형은 Noto Sans KR 사용, 자유 레이어의 하드코딩 Fill 없음, Focus Ring을 포함한 496px 경계 검사를 통과했다.
- 기존 Row의 `432 + 16 + 96 = 544px` 가로 구조는 변경하지 않았다. 496px 인게임 문맥에서는 별도 private 어댑터를 사용한다.
- 저장 성공·실패는 Master Volume 항목 예시다. 실제 저장 시점·표시 유지 시간·재시도 동작은 런타임 구현 범위다.
- 경고 아이콘과 한 줄 본문의 세로 정렬은 2026-09-10 후속 QA에서 보정했다. 이번 기본 시안은 최종 핸드오프가 아니다.

## 다음 검토 순서

1. [완료] 기본 패널 폭·배치·정보 밀도에 대한 사용자 검토·승인 (2026-09-10).
2. [완료·사용자 승인] 저장 성공·실패와 키보드 Focus를 포함한 496px Row 적합성 해결·검증 (2026-09-10).
3. [완료·사용자 승인] 그래픽 카테고리 기본 화면 한영 시안 (2026-09-10 재확인).
4. [완료·사용자 승인] 조작·게임플레이 카테고리 조립 및 한영 QA. 각 카테고리 기본·스크롤 하단 한영 4개 시안 승인 완료 (2026-09-10).
5. 키 재지정 한영 6개, 화면 설정 확인 한영 8개, 카테고리 초기화 한영 8개, [게임 메뉴 복귀](GetOut_InGameSettingsScreen_MenuReturn_v1_spec.md) 한영 4개는 사용자 승인 완료다 (2026-09-10). 기존 화면의 경고·스크롤바·Header Focus 경계·Dim 보정 및 44개 화면 정적 검사는 [QA 기록](GetOut_InGameSettingsScreen_QA_v1_spec.md)에 완료로 정리했다. 보정본 승인과 실제 경기 배경 대비 검토는 남아 있다.
6. 전체 사용자 승인 후 디자인 핸드오프 정리. Unity 구현과 실제 입력 검증은 별도로 구분한다.

### 적용한 상태 제작 원칙

- 승인된 880px 패널과 432×64 Slider 크기는 유지한다.
- 저장 피드백은 해당 항목 바로 아래에 배치했다. 성공 표시 유무로 Slider가 좌우로 움직이지 않는다.
- 실패 문구와 재시도는 해당 항목에 연결하고, 다른 항목 조작과 게임 메뉴 복귀를 막지 않는다.
- 기존 공통 Row의 가로형 슬롯을 무리하게 좁히지 않았다. private 어댑터만 추가했으며 이번 기본 화면 승인을 공통 원본 변경 승인으로 간주하지 않는다.
