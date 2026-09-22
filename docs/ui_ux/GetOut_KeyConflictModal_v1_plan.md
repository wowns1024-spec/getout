# Key Conflict Modal v1 제작 계획

- Task: S15P21E101-269 / Story: S15P21E101-268
- 기준 브랜치: design/S15P21E101-269-key-conflict-modal, 4aa77511f
- 근거: UI_UX_TONE_AND_MANNER.md §8.17
- 2026-09-09 사용자 제작 범위 승인. 최종 시안 승인 및 Git 전달 승인은 별도.

## 제작 범위

- 기존 Dialog / Confirmation의 토큰·구조를 파생하여 비교 영역을 추가한다. 기존 원본은 변경하지 않는다.
- 기존 Primary·Secondary Button, Key Binding 인스턴스를 재사용한다.
- 새 키, 변경 대상 동작, 기존 사용 동작, 두 동작의 교환 전·후 키를 표시한다.
- Layout Horizontal/Vertical × Focus Cancel/None/Confirm의 6종.
- 취소 초기 Focus, 키 교환 Primary. 경고·오류 색으로 표현하지 않는다.
- KO·EN, 긴 동작/키 이름, 좁은 폭 및 Focus 잘림 정적 QA.
- 기존 02_Components 페이지에 명세·검토 보드와 컴포넌트를 추가한다. 새 전역 변수·스타일은 만들지 않는다.

## 인계와 제외

- 취소·Esc·Close는 두 값을 유지하고 원래 Row의 Keycap·Focus로 복귀한다.
- 교환은 두 값을 원자적으로 저장한다. 실패하면 모두 복원하고 Modal을 닫은 뒤 원래 Row Inline Error·재시도를 제공한다.
- 예시 키는 레이아웃 검토용이며 게임 기본 조작값 확정이 아니다.
- Unity 입력·저장·Focus Trap 및 런타임 검증, 예약 키 오류 컴포넌트 제작은 범위 밖이다.
- 커밋·Push·MR 생성·병합은 이번 제작 요청에 포함하지 않는다.

## 후속 승인

- 2026-09-09: 사용자 디자인 승인. 이어진 명시적 요청으로 커밋·Task MR 병합·UX/UI/main 승격을 별도 리뷰어 없이 진행한다. 기존 제작 범위와 런타임 제외 조건은 유지한다. 전체 main 통합은 제외한다.
