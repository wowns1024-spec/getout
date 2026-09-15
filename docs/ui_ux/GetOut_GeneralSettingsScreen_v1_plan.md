# 일반 설정 화면 v1 제작 계획

- Task: S15P21E101-282 / Story: S15P21E101-281 / 담당: 이재준
- 작성: 2026-09-09
- 상태: 총 21개 화면 제작·정적 검증 완료. 2026-09-10 사용자 ‘다음 단계로 넘어가자’ 요청으로 전체 디자인 검토를 마치고 Git 인계 준비 단계로 이동. 이후 커밋·푸시·UX/UI/dev 대상 MR 생성 및 병합 명시 승인. UX/UI/main 승격과 전체 main 통합은 별도 진행한다.
- 작업공간: C:/w282
- 브랜치: design/S15P21E101-282-general-settings-screen
- 기준 커밋: 00e20e325b55e1b159ab418a7f3bcea4a372a30e
- Figma: wVisIs5Xb5BGX0bP80dK7Z

## 1. 확인한 범위

[UI_UX_STRATEGY 8.9](../UI_UX_STRATEGY.md)의 설정 범위와 [톤앤매너 8.13~8.15](../UI_UX_TONE_AND_MANNER.md)를 기준으로 일반 설정 화면을 조립한다. 키 재지정과 자막은 프로젝트 입력·로컬 설정 지침 및 기존 공통 컴포넌트 정책을 함께 따른다.

- 1920×1080, 왼쪽 Category 240px, 항목 높이 56px·간격 8px.
- 오른쪽 Header·Section·Row·Scrollbar 구조. Section은 모두 펼침.
- 안전한 설정은 즉시 적용·자동 저장. 성공은 Row 오른쪽, 실패는 Row 아래 오류·재시도.
- 위험 화면 설정은 기존 15초 유지 확인을 거침.
- 현재 Category만 기본값 복원. 우측 상단 Close와 Esc로 이전 화면 복귀.
- 저장 중 닫기 요청은 저장 결과 처리 후 종료. 위험 확인창 해결이 화면 닫기보다 우선.
- 하단 Back 또는 Apply/Cancel Footer를 만들지 않음.
- Unity·Scene·Prefab·저장·실제 입력 구현과 인게임 880px 패널은 이번 범위 밖.

이번 화면 설계는 기능의 구현 완료 또는 모든 항목의 알파 제공 확정을 뜻하지 않는다. 기존 컴포넌트 예시의 50%, Off 등은 실제 기본값이 아니다.

## 2. 카테고리 구성 — 제작 방향 승인

기존 Navigation의 네 아이콘을 재사용하는 네 카테고리와 항목 소속은 2026-09-09 사용자의 제작 승인으로 채택했다. 이는 화면 조립 방향 승인으로, 기능 구현이나 실제 기본값·알파 제공 범위 확정과는 구분한다.

| 카테고리 | 포함할 항목 | 영어 이름 |
| --- | --- | --- |
| 그래픽 | 그래픽 품질, 해상도, 화면 모드, 모션 블러 | Graphics |
| 오디오 | 전체·음악·효과음 음량 | Audio |
| 조작 | 마우스 감도, 키 재지정 | Controls |
| 게임플레이 | 한국어·영어, FOV, 카메라 흔들림 강도, 조준점 표시, 자막 | Gameplay |

- 출력 Display는 위험 확인 정책의 예시로 존재하지만 실제 선택 기능의 제공 여부가 확인되지 않아 기본 목록에 추가하지 않는다.
- 음소거, 수직 동기화, 프레임 제한, 신규 접근성 옵션 등 근거 없는 옵션을 추가하지 않는다.
- 감도·FOV·흔들림 범위, 그래픽 프리셋 목록, 키별 기본값과 재지정 가능 여부는 구현/설정 데이터와 별도 대조한다. 미확인 값은 시안용 예시임을 명시한다.
- 첫 시각 검토 화면은 오디오를 선택한 상태로 제안한다. 이는 앱의 최초 진입 기본 Category를 오디오로 확정하는 뜻이 아니다.

## 3. 화면 크기·조립 — 제작 방향 승인

| 영역 | 제안 |
| --- | --- |
| 기준 프레임 | 1920×1080 |
| 중앙 설정 영역 | 1168×864, 기준 프레임 중앙 |
| 내부 여백 | 사방 32px |
| 상단 | 설정 제목 + 기존 Close 48×48, Header 높이 64px |
| Header 아래 간격 | 24px |
| 본문 | 왼쪽 240px + 간격 32px + 오른쪽 832px |
| 오른쪽 832px | 설정 Row 800px + 간격 12px + Scrollbar Gutter 20px |
| 오른쪽 Header | Category 제목 + 기본값 복원 Secondary |

너비 계산: 32 + 240 + 32 + 800 + 12 + 20 + 32 = 1168px.

기존 S279의 800px 가로 Row와 Control 432px·성공 표시 예약 공간 96px을 유지한다. 작은 설정마다 Card를 만들지 않는다. 오른쪽 목록만 스크롤하고 왼쪽 탐색·상단 닫기·Category Header는 고정한다. Focus Ring이 잘리지 않도록 Viewport 경계에 안전 여백을 둔다.

좁은 폭 QA에서는 기존 544px 세로 Row 조합을 사용하되, 런타임 자동 전환 임계값은 이번 정적 비교만으로 확정하지 않는다. 높이 초과·긴 한영 문구는 Row 높이를 늘리고 스크롤로 수용한다.

Panel / Base v1(221:23)은 코드 참가용 Content/Action placeholder 구조다. 그대로 늘려 불필요한 Action Footer를 남기지 않는다. 기존 패널의 시각 토큰과 Header 규칙을 따르는 화면 전용 Auto Layout에 공통 인스턴스를 배치하며, Panel 원본은 변경하지 않는다. 독립 Header 컴포넌트 추가는 필요성을 먼저 별도 검토한다.

## 4. Figma 사전 조사

Code Connect 파일(*.figma.ts/js/tsx) 검색 결과 없음. 해당 Unity UI 경로에서 이름에 setting/option이 포함된 스크립트도 발견하지 못했으므로 대응 런타임 구현을 임의 추정하지 않는다.

Menu Wireframes(32:252)와 MVP Prototype(89:273) 상위 화면 목록에는 일반 설정 화면이 없었다. 이를 파일 전체에 설정 관련 노드가 전혀 없다는 의미로 확대하지 않는다. 02_Components(219:23)의 기존 조립 예시를 확인했다.

- Category Navigation KO: 977:10660
- Settings Scrollbar KO: 982:8346
- Key Binding KO: 989:8511
- Setting Save Feedback KO: 1019:9930

실제 인스턴스의 원본·속성에서 아래 자산을 확인했다. 이후 원본 조회로 나머지 조립 후보를 확인했다. 외부 라이브러리 검색·새 토큰 생성·새 페이지 생성·화면 제작은 수행하지 않았다.

| 재사용 자산 | 원본 ID |
| --- | --- |
| Category Navigation / Item | 977:8306 |
| Setting Section / Base | 965:7891 |
| Setting Row / Base | 949:7756 |
| Setting Save Feedback / Row | 1018:10023 |
| Slider / ControlOnly | 948:7866 |
| Switch / ControlOnly | 948:7676 |
| Checkbox / ControlOnly | 948:7952 |
| Select / Dropdown | 555:4081 |
| Settings Scrollbar | 982:8325 |
| Key Binding | 990:8529 |
| Secondary Button | 254:369 |
| Icon Button / Neutral + Icon/Close | 396:2116 + 395:2053 |
| Inline Message | 404:2392 |
| Key Conflict Modal | 995:9061 |
| Display Settings Confirm | 999:9323 |
| Category Reset Confirm | 1005:9736 |

기존 사용 예시의 글자는 Noto Sans KR Regular/Medium/Bold였다. GetOut의 Caption/S·Body/M·Label/L·Heading/M·Heading/S·Category Selected 스타일을 재사용한다. Ink Navy(VariableID:218:25), Warm Ivory(VariableID:218:26), 간격 12(VariableID:464:26), 간격 32(VariableID:644:4767) 등 로컬 토큰을 확인했다. 컴포넌트가 가진 바인딩을 보존하고 필요한 토큰은 이름·값을 확인한 뒤 사용한다.

## 5. 승인 후 제작·검증 순서

1. 오디오 선택 기본 화면: 전체 구조와 밀도 검토.
2. 나머지 세 Category와 한영 화면: 같은 원본 인스턴스로 조립.
3. 저장 성공·실패·재시도와 Category 기본값 복원 사례.
4. 그래픽 변경 유지 확인과 키 충돌 확인 사례.
5. 긴 한영 문구·544px 세로형·스크롤 경계·Selected/Focus 분리 QA.
6. PNG·명세·QA·노드 기록 인계 후 사용자 완성 시안 승인.

실제 저장, 15초 타이밍, Focus 이동, 키 재지정, Tooltip·보조기술 동작은 정적 Figma QA와 구분해 구현 검증 대기로 기록한다. 완성 승인과 MR 병합 전에는 Task를 완료 처리하지 않는다.

## 6. 현재 체크리스트

- [x] C:/w282 브랜치·기준 커밋·변경 없음 확인
- [x] Jira S282 담당·Epic 5·Story 281 연결·5점 확인 및 진행 중 전환
- [x] 설정 정책·기존 원본·토큰·폰트 사전 조사
- [x] 카테고리·1168px 설정 영역·첫 오디오 화면 구성 제작 승인
- [x] 오디오 기본 한영·저장 성공·실패 4개 화면 제작 및 1차 정적 QA
- [x] 오디오 첫 화면 완성 검토·사용자 승인
- [x] 나머지 Category 한영 6개·스크롤 상하 한영 정적 QA
- [x] 추가 카테고리 시안 검토 후 사용자 후속 제작 진행 요청
- [x] 확인창 맥락·좁은 폭·긴 문구 종합 정적 QA
- [x] 완성 시안 검토 종료·다음 단계 진행 확인 (2026-09-10)
- [ ] 커밋·푸시·작업 MR·UI 모듈 승격

전체 main 통합은 별도 승인 단계다.

첫 검토 산출물: [오디오 화면 명세·QA](GetOut_GeneralSettingsScreen_Audio_v1_spec.md), [작업 상태](GetOut_GeneralSettingsScreen_v1_state.json).

후속 산출물: [그래픽·조작·게임플레이 명세·QA](GetOut_GeneralSettingsScreen_Categories_v1_spec.md).

마지막 검토 산출물: [확인창 맥락·좁은 폭 명세·QA](GetOut_GeneralSettingsScreen_Flows_v1_spec.md). 544px 세로 행을 담는 QA 패널은 928px이며 런타임 Breakpoint나 별도 인게임 880px 패널 확정은 아니다.
