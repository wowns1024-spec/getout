# 카테고리 기본값 복원 확인 Modal v1 제작 계획

- Task: S15P21E101-273 / Story: S15P21E101-272
- 기준: bbb94c35f, UI_UX_TONE_AND_MANNER.md 8.15
- 2026-09-09 사용자 제작 승인. 완성 시안 승인은 별도다.
- 범위: Figma 공통 컴포넌트, 한영 시안, 정적 QA, 인계 문서. Unity 구현·커밋·MR은 이번 제작 승인에 포함하지 않는다.

## 발견·재사용

기존 02_Components 페이지에서 Dialog / Confirmation, Primary/Secondary Button, Inline Message, Setting Row를 재사용한다. 공개 라이브러리 검색에서 대응 컴포넌트는 발견하지 못했지만 파일 내부 원본이 확인되므로 외부 라이브러리를 들이지 않는다. 색상·글꼴·페이지·변수를 새로 만들지 않는다. UI 코드에 카테고리 복원 구현은 확인되지 않았다.

## 제작 및 검증

1. 가로·세로 Actions × Cancel/None/Restore Focus 6개 Variant.
2. 초기 포커스 취소. 선택 카테고리 이름을 제목에 명시한다.
3. 취소/Esc/닫기는 값 변경 없이 종료. 확인은 해당 카테고리만 기본값 적용·저장.
4. Category Header의 복원 진입, 이미 기본값 Disabled, 전체 완료, 일부 실패·재시도 사례.
5. 화면 위험 설정은 기존 S271의 15초 확인 흐름을 재사용한다.
6. KO/EN, 긴 이름, 512px 세로 버튼 및 원본 무변경 검증.

실제 저장/복구·입력·초기 포커스·화면 전환은 후속 Unity 구현에서 검증한다. 정적 Figma 샘플을 기능 구현으로 표시하지 않는다.
