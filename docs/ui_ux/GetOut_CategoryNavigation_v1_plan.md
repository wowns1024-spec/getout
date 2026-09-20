# Category Navigation v1 제작 계획

- Task: S15P21E101-263 / Story: S15P21E101-262
- 날짜: 2026-09-09 / 작업 기준: 0c301b69a
- 사용자 제작 승인: 2026-09-09. 아래는 제작 당시 계획이며, 이후 같은 날 최종 디자인 승인 및 커밋·작업 브랜치 병합 요청을 받았다.
- 범위: Figma 공통 탐색 항목, 세로 목록 배치 예시, 한영·긴 이름·포커스 QA. Unity/전체 설정 화면/저장/Scrollbar 제외.

## 발견 및 재사용

- UI_UX_TONE_AND_MANNER.md 8.13과 Jira S263 범위 대조 완료.
- Figma 02_Components(219:23)에 Category Navigation 없음. 기존 Setting Row(949:7756), Section(965:7891) 원본 보존, 인스턴스 재사용.
- 기존 지역·연결 라이브러리 검색에서 필요한 Lucide 아이콘 없음. 공식 Lucide SVG monitor/volume-2/keyboard/gamepad-2를 24px 내부 컴포넌트로 추가.
- 기존 Primitives 색상·치수 재사용. 누락된 Navy 4%/8%, 2px 원시 토큰만 추가. 기존 토큰 값/스코프 변경하지 않음.
- 새 의미 토큰은 별칭, 용도별 스코프 및 디자인 전달용 WEB code syntax 적용. 실제 CSS/Unity 구현 이름으로 주장하지 않음.
- 기존 Body/M 18/28 재사용, 선택용 Bold 18/28 텍스트 스타일만 추가.

## 제작 행렬

- Selected=False/True × Interaction=Default/Hover/Pressed × Focus=False/True: 12개 Variant.
- Label: TEXT. Icon: INSTANCE_SWAP. 아이콘별 Variant를 만들지 않음.
- 폭 240, 높이 56, 목록 간격 8, 아이콘 24, 아이콘–Label 간격 12.
- 선택: Yellow 4px Marker + 기존 Yellow 18% 배경 + Navy Bold. 포커스: 외부 Navy 2px Ring + Gap 2px.
- 시안 제안값: 내부 좌우 16, Radius 8, Marker 높이 32(중앙), Hover Navy 4%/Pressed 8% Overlay. 확정 규칙이 아니라 이번 승인 대상.
- 모든 상태의 박스·글자 위치 동일. 포커스 Ring은 레이아웃 크기에 포함하지 않고 부모에서 외곽 4px 이상 확보.
- Label 한 줄 생략, 원문 TEXT 유지. 전체 이름 Tooltip/접근성 이름은 구현 명세에 포함.

## 검증 순서

1. P1: 토큰 별칭·스코프·모드 검증.
2. P2: 기존 페이지/토큰 문서 체계 재사용, 새 검토 보드만 추가.
3. P3: 아이콘 → 탐색 항목 → 12개 상태 → 한영 배치 예시 순서.
4. P4: 구조·시각·테두리 잘림·원본 보존 대조, PNG·명세·QA 기록.
5. 사용자 최종 승인 대기. 커밋/MR/병합은 이번 제작 범위에 없음.

## 구현 전달

- 위/아래는 Focus만 이동, Enter/Space 선택·Focus 유지, Tab Content 진입, Shift+Tab 복귀, 경계 순환 없음.
- Content 총 140ms Fade, Reduce Motion 즉시 교체. 최신 선택 우선.
- 열려 있는 동안 카테고리별 Scroll/마지막 Focus 보존, 사라진 항목은 가까운 활성 항목으로 대체, 닫았다 열면 초기화.
- 실제 입력·화면 전환·복원·접근성 동작은 런타임 미검증으로 남김.
