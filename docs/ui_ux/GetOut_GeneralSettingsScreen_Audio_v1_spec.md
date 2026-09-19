# 일반 설정 / 오디오 v1 — 첫 화면 검토

- Task: S15P21E101-282 / Story: S15P21E101-281
- 날짜: 2026-09-09
- 상태: 2026-09-09 오디오 1차 시안 사용자 승인. 2026-09-10 전체 S282 시안 검토 종료·사용자 다음 단계 진행 확인. 작업 브랜치 커밋·푸시·UX/UI/dev 대상 MR 생성 및 병합 승인. 모듈 승격은 별도 진행한다.
- [전체 제작 계획](GetOut_GeneralSettingsScreen_v1_plan.md)
- Figma 페이지: 07_Settings · S282 / 1026:10398

## 검토 화면

| 화면 | Figma | PNG |
| --- | --- | --- |
| 한국어 기본 | [1026:10399](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1026-10399) | [보기](GetOut_GeneralSettingsScreen_Audio_v1_ko.png) |
| 영어 기본 | [1026:10637](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1026-10637) | [보기](GetOut_GeneralSettingsScreen_Audio_v1_en.png) |
| 저장 성공·탐색 Focus | [1026:10780](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1026-10780) | [보기](GetOut_GeneralSettingsScreen_Audio_v1_saved.png) |
| 저장 실패·재시도 Focus | [1026:10923](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1026-10923) | [보기](GetOut_GeneralSettingsScreen_Audio_v1_error.png) |

## 배치와 재사용

- 1920×1080 기준 프레임, 중앙 1168×864 설정 영역. 화면 내 시작점 (376,108).
- 바깥 Navy는 화면 배치 검토용 중립 배경이다. 기존 게임 배경을 새 이미지로 교체하거나 최종 배경 연출을 확정하지 않았다.
- Panel / Base v1의 Fill·Stroke·Radius·Shadow와 패딩 토큰을 화면 전용 Auto Layout에 재사용했다. 불필요한 Action Slot은 가져오지 않았다.
- 상단 제목·기존 48×48 Close. 본문은 Navigation 240 + 간격 32 + 오른쪽 832.
- 오른쪽 Category Header에 기존 Secondary Button을 폭 232로 배치해 한영 기본값 복원 문구를 수용한다. 공통 원본은 수정하지 않았다.
- Setting Section 원본의 Content 속성을 첫 Save Feedback Row로 교체하고, 이어지는 Row들을 화면 목록에 배치했다. 새 독립 Section 또는 Row 컴포넌트를 만들지 않았다.
- 전체·음악·효과음 음량은 각각 800px Save Feedback Row와 432×64 Slider ControlOnly 인스턴스다. 성공 표시 96px 공간 예약을 유지한다.
- 인접한 Row 사이에만 1px Divider를 놓았다. 작은 항목별 Card·Footer·별도 적용 버튼은 없다.
- 오디오는 목록 높이가 Viewport 안에 들어오므로 Scrollbar의 Overflow=false를 사용한다. 20px Gutter는 남긴다. 스크롤 초과 동작은 아직 구현·검증하지 않았다.

전체 설정 영역 높이는 Category 전환 시 배치가 움직이지 않는 방향으로 고정했다. 오디오의 항목이 적어 하단 여백이 넓다. 이 여백과 정보 밀도는 이번 첫 화면 사용자 검토 대상이다.

## 문구와 상태

| 한국어 | 영어 |
| --- | --- |
| 설정 / 오디오 / 음량 | Settings / Audio / Volume |
| 기본값 복원 | Reset to defaults |
| 전체 음량 | Master volume |
| 전체 소리 크기를 조절합니다. | Adjust all game audio. |
| 음악 음량 | Music volume |
| 배경 음악의 크기를 조절합니다. | Adjust background music. |
| 효과음 음량 | Sound effects volume |
| 효과음 크기를 조절합니다. | Adjust gameplay sounds. |

표시값 50%는 중간 위치를 보여주는 시안 예시다. 실제 기본값·현재 저장값을 뜻하지 않는다. 기본값 복원 버튼이 활성인 것도 복원 가능한 변경이 있다는 예시 상태이며, 실제 기본값과 같은지는 저장 계층의 데이터로 판단해야 한다.

- 성공 예시: 전체 음량에 기존 Check + 저장됨. Audio는 Selected, Controls에는 키보드 Focus를 두어 서로 다른 상태임을 보여준다.
- 실패 예시: 음악 음량 아래 지속 오류와 재시도. 재시도 버튼에 기존 Focus Variant를 사용한다. 나머지 항목의 저장 성공을 암시하지 않는다.
- 영어 Sound effects volume은 두 줄로 늘어나며 Row 높이를 106px로 확장한다. 한국어 기본 Row는 각각 88px, 오류 Row는 156px다.
- 일반 설정의 X/Esc·저장 종료 대기·위험 확인창 우선 규칙은 제작 계획을 따른다. 이 정적 화면에 실제 입력이나 자동 저장 기능을 연결하지 않았다.

## 1차 정적 QA

[검증 JSON](GetOut_GeneralSettingsScreen_Audio_v1_validation.json)에 프레임별 측정값과 원본 비교를 기록했다.

| 검사 | 결과 |
| --- | --- |
| 기준 프레임 / 설정 영역 | 4개 모두 1920×1080 / 1168×864 |
| Navigation / Close | 4개 모두 240px / 48px |
| 표시 Text의 부모 경계 초과 | 4개 모두 0건 |
| 표시 Text의 Font Family | 4개 모두 Noto Sans KR |
| Slider 크기 | 432×64 유지 |
| 입력 시작 x | 프레임 기준 936px, 한영·성공·실패 동일 |
| 성공 등장 전후 위치 | 전체 음량 Slider x=936, y=368로 동일 |
| 오류 확장 | 실패 Row 아래 항목만 아래로 밀림, 겹침 없음 |
| 스크린샷 육안 검토 | 한영 기본·성공·실패의 잘림·겹침·Focus 확인 |
| 원본 보존 | Panel, Navigation, Section, Save Feedback, Slider, Icon Button, Secondary, Scrollbar의 제작 전후 구조 해시 일치 |

현재 검사 범위는 1차 오디오 화면이다. 실제 키보드/마우스, 저장·재시도, 스크린 리더·Tooltip, 1.5초 성공 표시 타이밍, Viewport 초과·좁은 폭 조합은 완료로 처리하지 않는다. 정적 부모 경계 검사는 실제 글자 렌더 전체를 증명하지 않으므로 스크린샷 검토를 병행했다.

## 남은 작업

- [ ] 오디오 첫 시안의 여백·정보 밀도 사용자 검토
- [ ] 그래픽·조작·게임플레이 Category 화면
- [ ] Category 복원·화면 설정 확인·키 충돌 확인 맥락
- [ ] 좁은 폭·스크롤 초과·긴 한영 문구 종합 QA
- [ ] 전체 시안 최종 승인, 커밋·MR·UI 모듈 승격

첫 오디오 시안만으로 S282를 완료 처리하거나 전체 설정 화면 제작 완료로 보고하지 않는다.
