# 일반 설정 / 그래픽·조작·게임플레이 v1

- Task: S15P21E101-282 / Story: S15P21E101-281
- 날짜: 2026-09-09
- 상태: 세 카테고리 한영 6개와 스크롤 하단 한영 2개 제작·정적 QA 완료. 2026-09-10 전체 S282 시안 검토 종료·사용자 다음 단계 진행 확인. 작업 브랜치 커밋·푸시·UX/UI/dev 대상 MR 생성 및 병합 승인. 모듈 승격은 별도 진행한다.
- [전체 계획](GetOut_GeneralSettingsScreen_v1_plan.md) / [노드 기록](GetOut_GeneralSettingsScreen_v1_state.json) / [정적 검증](GetOut_GeneralSettingsScreen_Categories_v1_validation.json)
- Figma: 07_Settings · S282, 1026:10398.
- Unity·입력·저장·Scene 변경, 커밋·MR 진행 없음.

## 1. 검토 화면

| 화면 | Figma | PNG |
| --- | --- | --- |
| 그래픽 KO | [1029:587](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1029-587) | [보기](GetOut_GeneralSettingsScreen_Graphics_v1_ko.png) |
| 그래픽 EN | [1030:879](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1030-879) | [보기](GetOut_GeneralSettingsScreen_Graphics_v1_en.png) |
| 조작 KO / 위 | [1030:1112](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1030-1112) | [보기](GetOut_GeneralSettingsScreen_Controls_v1_ko.png) |
| 게임플레이 KO | [1030:1652](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1030-1652) | [보기](GetOut_GeneralSettingsScreen_Gameplay_v1_ko.png) |
| 게임플레이 EN | [1030:2083](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1030-2083) | [보기](GetOut_GeneralSettingsScreen_Gameplay_v1_en.png) |
| 조작 EN / 위 | [1030:2363](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1030-2363) | [보기](GetOut_GeneralSettingsScreen_Controls_v1_en.png) |
| 조작 KO / 아래·Focus | [1030:2727](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1030-2727) | [보기](GetOut_GeneralSettingsScreen_Controls_v1_bottom_ko.png) |
| 조작 EN / 아래·Focus | [1030:2949](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1030-2949) | [보기](GetOut_GeneralSettingsScreen_Controls_v1_bottom_en.png) |

## 2. 구성

승인된 오디오 화면의 1920×1080 프레임, 1168×864 패널, 240px 탐색, 800px Row와 20px 스크롤바 예약 영역을 재사용했다. 제목·닫기·Category·기본값 복원은 고정하고 오른쪽 목록만 스크롤한다. 하단 적용/취소 버튼은 만들지 않는다.

- 그래픽: 디스플레이(해상도·화면 모드), 화면 품질(그래픽 품질·모션 블러).
- 조작: 마우스 감도, 이동 W/S/A/D·달리기 Left Shift·점프 Space·상호작용 E의 키 설정 배치 예시.
- 게임플레이: 인터페이스(언어·조준점 표시·자막), 카메라(FOV·흔들림 강도).
- 즉시 적용 독립 Boolean은 [톤앤매너 8.10](../UI_UX_TONE_AND_MANNER.md)에 따라 Switch로 통일했다. Checkbox를 단순 켜기/끄기에 섞지 않았다.
- 선택창은 기존 Setting Row Adapter와 중첩 Select의 Value 속성을 재사용했다. 열기·항목 선택 동작은 아직 연결하지 않았다.
- 스크롤바는 기존 S265 인스턴스의 위·아래 패딩으로 위치와 손잡이 비율을 조정했다. 원본 변경·새 스크롤바 컴포넌트 제작·최종 인스턴스 분리 없음.
- 화면 조립에 기존 Section·Save Feedback Row·Select·Switch·Slider·Key Binding·Navigation·Secondary·Close 인스턴스를 사용했다. 새 범용 컴포넌트나 토큰을 추가하지 않았다.

## 3. 표시값과 입력 근거 — 실제 설정 계약과 구분

| 표시 예시 | 확인한 근거와 미확정 범위 |
| --- | --- |
| 감도 0.1 | PlayerLookSettings.cs의 초기 필드값 0.1, Inspector Range 0.01~1을 확인. 현재 유저 설정이나 제품 기본값 계약으로 확정하지 않음 |
| W/S/A/D, Left Shift, Space, E | Assets/Prefab/InputSystem_Actions.inputactions에 해당 Move/Sprint/Jump/Interact 바인딩 존재. PlayerInputAdapter의 Jump/Interact/Sprint 사용 확인 |
| 해상도 1920×1080, 전체 화면, 품질 높음 | 화면 구성 검토용 예시. 실행 환경별 해상도·지원 모드·품질 목록과 실제 기본값은 미확정 |
| FOV 90°, 흔들림 50%, On/Off | 시각 예시이며 런타임 값·범위·기본값 또는 알파 제공 확정이 아님 |
| 한국어 / English | 언어별 화면 시안 예시. 실제 전환·저장 구현 없음 |

키 목록은 전체 재지정 가능 Action의 확정 목록이 아니다. 현재 입력 에셋의 보조 바인딩·장치별 입력·Fire/AltFire/Drop 등을 모두 펼치는 완성 입력 카탈로그가 아니라, 조립 밀도·긴 키 Label·스크롤을 검증할 대표 사례다. 게임패드·보조 슬롯·금지 키·고정 Action·실제 재지정 허용 여부는 입력 담당 계약과 추가 대조해야 한다.

감도 Inspector 범위와 톤앤매너 8.11의 Keyboard Step(0.1, Shift 0.5)은 서로 다른 층위의 정보다. 이번 시안으로 UI와 내부 감도의 배율·정밀도·실제 기본값을 확정하지 않았다. 감도/FOV Slider의 Mid 위치 역시 수치 매핑 구현을 뜻하지 않는다.

## 4. 정적 QA

| 항목 | 결과 |
| --- | --- |
| 해상도 | 8개 모두 1920×1080 PNG |
| 글꼴 | 표시 Text 전체 Noto Sans KR |
| Text의 직접 부모 경계 넘침 | 8개 화면 모두 0 |
| 카테고리 Selected | 각 화면에서 해당 카테고리 정확히 1개 |
| 그래픽 목록 높이 KO / EN | 498 / 534px, 656px 영역 내 수용 |
| 게임플레이 목록 높이 KO / EN | 587 / 635px, 656px 영역 내 수용 |
| 조작 전체 목록 KO / EN | 854 / 866px, 656px Viewport 사용 |
| 스크롤 손잡이 KO / EN | 약 504 / 497px. 위쪽 y=0, 아래쪽 y=152 / 159 |
| 스크롤 맨 아래 | 목록 offset -198 / -210, 마지막 E 키의 4px Focus 여백 포함 수용 |
| 공통 원본·승인 오디오 | 기준 13개 노드 트리 해시 일치. Save Feedback는 원본 페이지로 전환해 재조회 후 일치 확인 |
| 작업 중 표시 | 잔여 placeholder 없음 |

게임플레이 EN은 처음 663px로 영역을 초과해 Camera shake intensity를 Camera shake로 줄이고 설명에 강도 의미를 유지했다. 최종 635px로 맞췄으며 글자 크기를 줄이지 않았다.

스크롤 경계에서 목록 일부가 Viewport 밖으로 나가는 것은 의도된 목록 가림이다. Text 자체가 Row 안에서 잘리는 문제와 구분했다. 조작 하단 시안은 정적 위치 비교이며 휠·드래그·Tab·포커스 자동 스크롤을 구현한 것이 아니다. 마지막 키 위치는 Viewport 기준 y=588~636이며 4px 외곽 Focus Ring까지 656px 안에 들어온다.

## 5. 남은 S282 작업

- [x] 오디오 첫 시안 사용자 승인
- [x] 세 카테고리 KO/EN 6개 추가 제작
- [x] 조작 맨 위·아래 한영 스크롤 및 마지막 키 Focus 정적 비교
- [x] 추가 카테고리 시안 검토 후 사용자 후속 제작 진행 요청
- [x] 현재 Category 기본값 복원 확인창의 화면 내 맥락
- [x] 해상도·화면 모드 변경 유지 확인, 키 충돌 확인창의 화면 내 맥락
- [x] 544px 세로형·긴 문구·오류 조합 종합 정적 QA — Flows v1 명세 참조
- [x] 전체 시안 검토 종료·사용자 다음 단계 진행 확인 (2026-09-10)
- [ ] 커밋·작업 MR·UI 모듈 승격

Unity 저장·키보드 이동·실제 재지정·15초 타이밍·언어 전환·동작 가능한 스크롤은 구현 후 별도 검증 대상이다. 이번 디자인 검증을 기능 구현 완료나 Task 전체 완료로 처리하지 않는다.
