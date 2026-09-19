# GetOut Checkbox / Base v1 명세

- Task: S15P21E101-256 / Story: S15P21E101-250
- 작성일: 2026-09-08
- 상태: 시안 제작·정적 QA 및 사용자 최종 디자인 승인 완료, Git 통합 대기
- 승인일: 2026-09-08 (`승인할게`)
- 기준: [제작 계획](GetOut_Checkbox_v1_plan.md), [톤앤매너 8.10](../UI_UX_TONE_AND_MANNER.md)
- Figma: [Checkbox / Base v1](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=935-7567)
- 페이지: 02_Components / 219:23. 기존 Switch·Slider와 같은 설정 계열.
- Unity 구현, 설정 기능·기본값 확정, 저장, 클릭 프로토타입은 이번 범위가 아니다.

## 1. 구성과 속성

| 항목 | 명세 |
| --- | --- |
| Value | Unchecked / Checked |
| State | Default / Hover / Pressed / Focus / HoverFocus / PressedFocus / Disabled |
| 조합 | 2 × 7 = 14 |
| Label | 편집 가능한 TEXT 속성 Label#935:0, 기본 문구 목록에 포함 |
| Control | 28×28px, 반경 4px, 안쪽 테두리 2px |
| Check | 기존 __Icon / Select Check v1(551:3960) 20×20px 중첩 인스턴스. 원본 변경·분리 없음 |
| Row | 기본 폭 440px, 최소 높이 48px, 반경 8px |
| 간격 | Control–Label 12px, 좌우 패딩 12px, 상하 8px |
| Label 글꼴 | 기존 GetOut/Label/L, Noto Sans KR Medium 22/28 |
| 긴 문구 | Label 폭 376px에서 줄바꿈, Row 높이 자동 확장. Control은 수직 중심 정렬 |

부분 선택, 부모·자식 일괄 선택, DisabledFocus는 제외한다.
예시 문구는 복수 선택·목록 포함·명시적 확인 용도이며 실제 게임 설정 기능 확정이 아니다.

## 2. 시각 상태

- Checked: Yellow #F1D66A + Navy #1B2230 체크·테두리.
- Unchecked: Ivory #F4EFE3 + Navy 테두리.
- Hover: Navy 4%, Pressed: Navy 8% 배경 강조. 별도 Feedback Surface의 불투명도 변수에 연결한다.
- Focus: Row 밖 간격 2px + Navy 선 2px. 외곽 크기 Row + 8px, 위치 -4px/-4px. Checked 의미와 분리한다.
- Focus와 Hover/Pressed는 함께 표시한다. Row 이동·확대·Stamp·Bounce 없음.
- Disabled: Surface #D2CEC5, Border #85868A, Label·Check #454B55. 선택값과 체크 형태를 유지하고 Row 전체 불투명도는 낮추지 않는다.
- 비활성 사유는 필요 시 외부 안내에 둔다.

## 3. 입력·모션 구현 인계

- 후속 구현에서 라벨 포함 Row 전체를 클릭 영역으로 사용한다. 최소 높이 48px이며 외부 Setting Row 최소 72px와 구분한다.
- Tab으로 포커스를 이동하고 Space로 선택을 전환한다.
- Disabled는 입력·포커스·전환 모션을 허용하지 않는다.
- Check 전환 100ms Fade, 모션 감소 시 80ms Fade. 연속 변경 시 현재 상태에서 새 목표로 전환한다.
- 입력, 저장, 실제 모션 및 다양한 게임 해상도의 검증은 Unity 후속 작업이다.
- Figma는 정적 상태 표현이며 작동하는 클릭 전환 프로토타입을 제공한 것으로 해석하지 않는다.

## 4. 변수·재사용

GetOut Checkbox v1 컬렉션(VariableCollectionId:932:23), Default 1모드, 24개 변수.
전체 목록은 제작 계획 4절과 생성 기록을 참조한다. 새 텍스트·효과 스타일 없음.
모든 컴포넌트 Solid Fill/Stroke는 변수에 연결했다. 간격·패딩·반경·크기·선 굵기·배경 불투명도도 해당 변수를 사용한다.
Focus의 -4px 위치와 +8px 외곽 크기는 Gap/Focus + Stroke/Focus를 계산한 고정 기하값이며, Figma 수식 바인딩은 아니다. 토큰 변경 시 재계산해야 한다. 높이는 STRETCH 제약으로 문구 줄바꿈에 따라 확장한다.
WEB var(--getout-checkbox-...)는 인계용 표기다. 실제 CSS·Unity 코드나 Code Connect가 존재한다는 뜻이 아니다.

## 5. 산출물

| 산출물 | Figma ID | 로컬 파일 |
| --- | --- | --- |
| Guide | 933:7560 | [Guide PNG](GetOut_Checkbox_v1_guide.png) |
| States | 933:7563 | [States PNG](GetOut_Checkbox_v1_states.png) |
| KO EN QA | 933:7566 | [한영 PNG](GetOut_Checkbox_v1_ko_en.png) |
| Component Set | 935:7567 | [생성·검증 기록](GetOut_Checkbox_v1_created.json) |

[정적 QA](GetOut_Checkbox_v1_qa.md). 사용자 최종 승인과 톤앤매너 반영을 완료했다. 2026-09-08 사용자 요청에 따라 커밋·push·작업 MR 병합·UX/UI/main 승격을 진행한다. 실제 통합 결과는 GitLab MR과 Jira S256 댓글에서 추적한다.

## 6. 승인 경계

2026-09-08 사용자 최종 디자인 승인으로 Checkbox / Base v1을 확정했다. 14개 상태, 기존 체크 아이콘, 440px 기본 Row와 긴 Label의 높이 확장, Hover 4%·Pressed 8%, Control 반경 4px·Row 반경 8px를 포함한다.
승인된 Figma 형태와 PNG는 변경하지 않고 명세·계획·QA·생성 기록 및 톤앤매너 8.10의 확정 근거만 보강했다.
비활성 Border 대비 2.32:1 제한과 실제 화면·입력·저장·모션 검증 필요성은 승인 후에도 유지한다.
기능 브랜치 → UX/UI/dev → UX/UI/main 통합 및 디자인 QA 전까지 Jira S256은 진행 중으로 유지한다. 범위 밖 Unity 구현을 디자인 Task의 완료 조건으로 추가하지 않는다.
이번 S256 승격은 사용자가 별도 팀원 승인 없이 진행하도록 명시적으로 요청했다. GitLab이 강제하는 승인·보호 규칙은 우회하지 않으며 merge commit 방식과 검증 기준은 유지한다. 전체 main 통합은 이번 요청 범위에 포함하지 않는다.
