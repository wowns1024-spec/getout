# Settings Scrollbar v1 제작 계획

> 2026-09-09 제작·정적 QA 완료 및 사용자 커밋·병합 요청으로 디자인 승인. 실제 결과는 `GetOut_SettingsScrollbar_v1_spec.md`와 `GetOut_SettingsScrollbar_v1_QA.md`를 참조한다. Figma 인스턴스의 위치·길이는 Root paddingTop/paddingBottom으로 조정하며 내부 Thumb 직접 이동은 사용하지 않는다.

- Story S264 / Task S265, 2026-09-09 사용자 제작 승인
- 기준: UI_UX_TONE_AND_MANNER.md §8.13. 디자인 산출물만 포함한다.
- Figma: wVisIs5Xb5BGX0bP80dK7Z / 02_Components. 기존 설정 가족 옆 독립 보드.
- 기존 라이브러리 검색에서 Scrollbar 없음. 기존 원시 토큰·글꼴·Row/Section/Category 재사용.

## 범위

- State=Default/Hover/Drag 3개 Variant, Overflow Boolean으로 Track/Thumb 동시 숨김.
- 조작 영역/Gutter 20px, 기본 Thumb 8px, Hover/Drag 12px, 최소 길이 40px.
- Track은 기존 중립색 Disabled Surface를 의미 별칭으로 재사용(비활성 상태 의미 아님).
- Thumb Ink Navy, Yellow 미사용. 120ms 및 Reduce Motion 즉시 전환은 명세로 전달.
- 세로 위치·길이는 콘텐츠 비율에 따라 달라지는 기하값으로, 위치별 Variant를 만들지 않는다.
- Thumb 둥근 끝은 8px/12px 너비에 맞춘 반지름 4px/6px 시안.
- 한영 콘텐츠 예시, Overflow 없음, 상단/중간/하단, 최소 길이 QA.
- 기존 원본 변경 금지. 새 토큰은 기존 GetOut Primitives에 별칭 연결.

## 범위 제외

- Unity 구현·실제 입력·동작 검증, 전체 설정 화면 확정, 추가 기능/기본값 확정.
- Code Connect: 대응 구현이 없어 연결하지 않는다. WEB 토큰 이름은 전달용이며 구현 존재를 뜻하지 않는다.
- 커밋·MR·병합은 시각 승인 이후 별도 요청 단계.
