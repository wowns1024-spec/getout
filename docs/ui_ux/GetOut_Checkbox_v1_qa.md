# GetOut Checkbox v1 정적 QA

- Task: S15P21E101-256
- 날짜: 2026-09-08
- 결론: 정적 디자인 QA 통과 및 2026-09-08 사용자 최종 디자인 승인 완료. Git 통합 대기.
- 근거: Figma 구조 조회·변수 직접 조회·최종 PNG 시각 검사.
- 이 문서는 Unity 실행 QA 또는 실제 접근성 입력 검증 완료를 뜻하지 않는다.

## 1. 체크리스트

- [x] P4.a Code Connect·런타임은 제외하고 입력·모션·저장 검증을 후속으로 명시.
- [x] P4.b 기본 Row 440×48, Control 28×28, Check 20×20 확인.
- [x] P4.b Focus 6종과 선택값 구분. 외곽 Ring 잘림 없음.
- [x] P4.b 한영 8개 인스턴스: 짧은 문구 48px, 긴 문구 72px, 영문 Disabled 100px 높이. Control 크기 유지.
- [x] P4.b Disabled에서도 선택 여부 유지. 전경색을 별도로 사용.
- [x] P4.c Value 2 × State 7 = 14, 각 이름 유일. Label TEXT 속성 14개 연결.
- [x] P4.c Component Set 1개, Guide·States·KO EN QA 보드 각 1개 확인.
- [x] P4.d 변수 24개, 모든 Scope·WEB 표기 설정. 컴포넌트 Solid Fill/Stroke 미연결 0개.
- [x] P4.d 모든 Check의 원본은 551:3960. 원본 Vector 551:3959의 경로·크기·색상 연결 보존.
- [x] P4.e 최종 PNG 3장 육안 검사. 라벨·설명·체크·포커스 잘림과 겹침 없음.

## 2. 색상 대비 계산

sRGB 상대 휘도로 계산했다. 지정된 Ivory 표면 기준이며 배경 전체에 대한 범용 인증이 아니다.

| 전경 / 배경 | 대비 |
| --- | --- |
| Navy / Ivory | 13.89:1 |
| Navy / Yellow | 11.05:1 |
| Disabled Foreground / Ivory | 7.66:1 |
| Disabled Foreground / Disabled Surface | 5.59:1 |
| Disabled Border / Disabled Surface | 2.32:1 |

Disabled Border는 비활성 표현용 기존 토큰을 유지했다. 3:1 대비 충족으로 보고하지 않는다.
실제 입력 영역·키보드 이동·보조기술 지원·게임 배경 위 대비는 구현 시 별도 검증한다.

## 3. 제작 중 발견·해결

- 복제 상태의 색상 연결 시 잘못된 렌더링을 발견해 실제 색상값과 변수 연결을 함께 적용했다.
- Row Fill 불투명도가 새 인스턴스에서 100%로 복원되는 문제를 발견했다. Feedback Surface 자동 레이아웃 프레임을 중첩하고 노드 불투명도를 변수에 연결해 해결했다.
- 임시 배경 사각형 14개는 이번 작업에서 만든 정확한 ID만 제거하고 최종 배경 프레임으로 교체했다. 기존 사용자 컴포넌트 삭제 없음.
- 설명 텍스트 고정 높이와 상태표 불필요한 높이를 보정했다.
- Focus 외곽과 Feedback Surface가 긴 문구의 행 높이를 따라 확장함을 확인했다.

## 4. 검증 범위 밖

- 커밋·MR·병합.
- 실제 클릭·Space·Tab, 비활성 입력 차단, 저장·복원, 전환 모션.
- Unity Scene/Prefab 및 설정 전체 화면 구현.
- Jira 완료 처리: UX/UI/main 통합 및 디자인 QA까지 진행 중 유지.

## 4.1 승인 후 문서 검증

- [x] 2026-09-08 사용자 `승인할게`를 최종 디자인 승인으로 기록.
- [x] 톤앤매너 8.10과 변경 이력에 승인된 형태·배경 강조·긴 Label 규칙 및 산출물 링크 반영.
- [x] 승인 시안·PNG·기존 아이콘은 변경하지 않음.
- [x] 디자인 확정과 Git 통합·Unity 실행 검증의 완료 상태를 분리.

## 5. 기록 구분

- GetOut_Checkbox_v1_state.json: 제작 전 Phase 0 읽기 전용 조사 스냅샷.
- GetOut_Checkbox_v1_created.json: 생성/수정/삭제 ID와 검증 사건을 보존하는 현재 작업 기록.
- [명세](GetOut_Checkbox_v1_spec.md) / [계획](GetOut_Checkbox_v1_plan.md).
