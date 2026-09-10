# GetOut Category Navigation / Item v1

- Task: S15P21E101-263 / Story: S15P21E101-262
- 날짜: 2026-09-09
- 상태: 시안 제작·정적 QA 완료, 2026-09-09 사용자 최종 디자인 승인
- 원본: https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=977-8306
- 기준: [톤앤매너 8.13](../UI_UX_TONE_AND_MANNER.md), [제작 계획](GetOut_CategoryNavigation_v1_plan.md)

## 목적과 구성

왼쪽 세로 목록에서 카테고리를 고른다. 현재 내용을 나타내는 Selected와 다음 키보드 입력 대상을 나타내는 Focus를 분리한다. 기본형은 배경 없는 미선택 항목이며 검토 보드의 Ivory는 사용 배경 예시다.

| 항목 | 명세 |
| --- | --- |
| 컴포넌트 | Category Navigation / Item v1 (977:8306) |
| Variant | Selected=False/True × Interaction=Default/Hover/Pressed × Focus=False/True, 총 12개 |
| Label | TEXT, Label#977:0. 원문 전체 보존 |
| Icon | INSTANCE_SWAP, Icon#977:13. 24px Lucide 내부 컴포넌트 |
| 크기 | 240×56, 모든 상태 동일 |
| 세로 목록 | Auto Layout, 간격 8. 항목 수는 실제 목록에 맞춰 인스턴스 추가 |
| Label | Noto Sans KR 18/28, 기본 Regular / 선택 Bold, Ink Navy |
| 아이콘–Label | 12, 24px 아이콘 + 172px Label 영역 |
| Selected | 왼쪽 Yellow 4px Marker, Yellow 18% 배경, Bold Label |
| Focus | Navy 2px Ring + Gap 2px. 크기 248×64, 항목 기준 (-4,-4). 레이아웃/Hit Area 불변 |
| Hover/Pressed | Navy 4% / 8% Overlay. 선택 배경을 유지한 채 위에 적용 |

좌우 Padding 16, Radius 8, Marker 높이 32·중앙 정렬, Hover/Pressed 4%/8%는 2026-09-09 사용자 승인으로 확정한 v1 디자인 값이다. 게임 기능·수치의 확정을 뜻하지 않는다. Selected 배경은 기존 Yellow 18% 원시 토큰을 재사용했다.

## 사용과 잘림 방지

1. 세로 Auto Layout에 항목 인스턴스를 놓고 간격 8을 적용한다. 목록은 예시의 4개로 고정하지 않는다.
2. Selected는 실제 선택 항목 하나, Focus는 현재 키보드 대상 하나에만 켠다. 다른 항목일 수 있다.
3. 각 상태에서 Label 위치 (52,14), 폭 172, 높이 28이 유지된다. 긴 이름은 한 줄 끝에서 생략한다.
4. 구현에서는 생략 전 원문을 접근성 이름으로 전달하고 Tooltip으로도 확인할 수 있게 한다. 이번 보드는 원문 보존과 생략 렌더만 검증했으며 실제 Tooltip 동작을 구현하지 않았다.
5. 부모/상위 Viewport는 Ring 외곽 4px를 잘라내지 않도록 영역과 여백을 확보한다. 본 시안은 clipsContent=false. 스크롤 Viewport 적용 시 재검증한다.
6. Label이나 아이콘 변경 시 너비를 늘리지 않는다. 아이콘은 24px 범위에 맞는 실제 Utility 심볼을 교체한다.
7. 아이콘은 Selected를 단독 전달하지 않으며 Marker·배경·Bold를 함께 사용한다. Focus 색은 Yellow로 바꾸지 않는다.

## 키보드와 전환 계약 — 구현 대기

| 입력/상황 | 동작 |
| --- | --- |
| 위/아래 | Focus만 이동. Content 유지. 첫/끝에서 순환하지 않음 |
| Enter/Space | Focus된 Category 선택, Focus 유지 |
| Tab | 선택된 Content의 첫 활성 설정 항목으로 이동 |
| Shift+Tab | Category 목록으로 복귀 |
| Category 선택 | Content만 총 140ms Fade Out/In. Navigation 고정 |
| 연속 선택 | 이전 전환 취소, 마지막 선택만 반영 |
| Reduce Motion | 즉시 교체, Slide/Scale/Bounce 없음 |
| 열려 있는 동안 재방문 | Category별 Scroll/마지막 Focus 복원. 비활성/삭제 항목은 가까운 활성 항목으로 대체 |
| 닫고 다시 열기 | Scroll 맨 위, 첫 활성 설정 항목으로 초기화 |

Unity 입력·전환·포커스 복원·스크린 리더/Tooltip 동작은 이번 정적 Figma 제작 완료에 포함되지 않는다.

## 기존 컴포넌트 재사용

- 한영 예시에서 Section 965:7891과 Vertical Row 949:7719를 인스턴스로 사용한다. 원본 분리/수정 없음.
- Slider는 ControlOnly의 Mid/Default 948:7677, Value Label=50% 예시다. 실제 기본값이나 저장 기능을 확정하지 않는다.
- Navigation 240 + Content Gap 32 + Content 544를 사용한다. 전체 설정 화면 레이아웃 확정 또는 반응형 구현은 아니다.
- 오디오 Selected, 조작 Focus, 오디오 Content 유지 예시. 입력 Slider에는 Focus를 켜지 않아 두 포커스를 혼동하지 않게 한다.
- 그래픽/오디오/조작/게임플레이는 탐색 조합 예시이며 카테고리별 기능·알파 범위 확정이 아니다.

## 토큰·아이콘 출처

- 신규 의미 토큰 23개: GetOut Category Navigation v1 / Default. 모든 토큰은 기존 또는 이번 추가 원시 토큰을 별칭 참조한다.
- 추가 원시 토큰: Navy 4%, Navy 8%, Dimension/2. 기존 원시 값은 변경하지 않았다.
- 기존 Body/M 스타일 재사용, 선택용 GetOut/Category Navigation/Selected 18/28 Bold 스타일 추가.
- WEB code syntax는 디자인 전달용 이름이며 실제 CSS/Unity 상수가 아니다. 대응 Unity 컴포넌트가 없어 Code Connect를 만들지 않았다.
- Lucide monitor / volume-2 / keyboard / gamepad-2 공식 SVG를 사용했다. 원본 출처는 https://github.com/lucide-icons/lucide/tree/main/icons 이며 2026-09-09 내려받은 스냅샷을 저장했다. 색상만 GetOut Navy에 연결하고 형태는 보존했다.
- [아이콘 원본과 라이선스](icons/category-navigation/LICENSE.txt): Lucide ISC, monitor의 Feather 유래 MIT 고지 포함.

## 검토 자료

- [12개 상태](GetOut_CategoryNavigation_v1_overview.png)
- [한국어 사용 예시](GetOut_CategoryNavigation_v1_ko.png) / [영어 사용 예시](GetOut_CategoryNavigation_v1_en.png)
- [긴 이름·Ring QA](GetOut_CategoryNavigation_v1_qa.png)
- [검증 기록](GetOut_CategoryNavigation_v1_QA.md) / [구조 검사](GetOut_CategoryNavigation_v1_validation.json)
- [생성 노드·토큰 기록](GetOut_CategoryNavigation_v1_state.json)

2026-09-09 사용자가 디자인을 승인하고 커밋·작업 브랜치 병합을 요청했다. 이 문서는 통합 전 승인 산출물이며 실제 병합 이력은 Jira S263과 GitLab MR에서 확인한다. 모듈 승격은 별도 단계다. 전체 설정 화면, Scrollbar, Key Binding, 설정 저장/복원, Scene/Prefab/런타임 변경은 제외한다.
