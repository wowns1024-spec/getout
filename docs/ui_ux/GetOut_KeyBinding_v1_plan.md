# GetOut Key Binding v1 제작 계획

- Task: S15P21E101-267 / Story: S15P21E101-266
- 기준: UI_UX_TONE_AND_MANNER.md §8.17
- 범위 승인: 2026-09-09 사용자 제작 승인.
- 디자인 승인: 2026-09-09 시안 검토 후 사용자 `이어나가자` 요청으로 v1 확정.
- 브랜치: design/S15P21E101-267-key-binding, 기준 e3c1a66ef

## P0 — 확인 및 범위

- 기존 Key Hint는 HUD 안내용이므로 설정 입력 컨트롤과 분리한다.
- Setting Row, Inline Message, Category Lucide keyboard 원본을 변경하지 않고 인스턴스로 재사용한다.
- 기존 02_Components의 설정 컴포넌트 묶음을 확장한다. 파일·페이지 재구성은 하지 않는다.
- GetOut Primitives와 기존 텍스트 스타일을 재사용한다. 48px 최소 Hit Area 원시 토큰 1개와 Key Binding 의미 토큰을 추가한다.
- 신규 컴포넌트 1세트: State=Default/Focus/Rebinding. TEXT Key Label, Waiting Label과 대기 아이콘 슬롯을 노출한다.
- 개요·한글·영문·좁은 폭 검토 보드를 만든다. W / Left Shift / Mouse 1 등은 배치 예시이며 기본 조작값 확정이 아니다.

## P1–P4 — 제작과 검증

- P1.a–h: 변수 별칭·Scope·전달용 WEB 코드 구문을 확인한다. WEB 구문은 Figma 전달용 이름이며 Unity 구현을 의미하지 않는다.
- P2.a–c: 기존 Foundations와 Components 페이지를 유지하고 해당 컴포넌트 기준표를 보강한다.
- P3.a–h: 키캡 시각 높이·최소 너비 40px, Hit Area 최소 48×48px, 좌우 12px, 글자 16/22, Navy 2px, Radius 8px로 제작한다.
- P4.a–e: 한영·긴 키 이름·예약 키 오류·포커스 및 텍스트 잘림·원본 보존·토큰 연결을 정적 검증한다.

## 제외 및 후속

- 키 충돌 Modal 시안, Unity 실제 입력 캡처·저장·키 교환·포커스 제어·Tooltip 동작은 제외한다.
- Esc 취소, 기존 값 보존, 단일 Row 대기, 100ms Fade/Reduce Motion, 앱 Focus 복귀 정책은 구현 인계 명세로 기록한다.
- 디자인 승인과 Git 작업 승인을 구분한다. 명시적인 커밋·push·MR·병합 요청 전에는 해당 작업을 진행하지 않는다. Task·Story 완료 기준은 각 병합 및 QA 이후에 적용한다.
