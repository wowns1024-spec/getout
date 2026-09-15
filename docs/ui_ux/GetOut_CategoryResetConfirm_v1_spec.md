# 카테고리 기본값 복원 확인 Modal v1 명세

- 작성: 2026-09-09 / Story S15P21E101-272 / Task S15P21E101-273
- 기준: bbb94c35f, UI_UX_TONE_AND_MANNER.md 8.15
- 상태: 2026-09-09 완성 시안 사용자 승인, 정적 QA 완료. 커밋·MR 병합 진행.
- 범위: Figma 공통 컴포넌트와 인계 문서. Unity 구현은 후속 작업이며 모듈 승격·전체 main 통합은 별도 단계다.
- [Figma 개요](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1007-9616)
- [Figma 컴포넌트](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1005-9736)

## 1. 용도와 동작

현재 선택된 카테고리만 기본값으로 복원한다. 전체 설정 초기화나 개별 행 복원 버튼을 새로 추가하는 작업이 아니다.

1. Category Header의 Secondary 버튼으로 진입하며, 대상 카테고리 이름을 확인창 제목에 명시한다.
2. 초기 포커스는 취소다. 취소·Esc·닫기 요청은 값을 바꾸지 않고 확인창만 닫는다. 본체는 기존 Dialog의 두 버튼 구조를 유지하며 별도 X 버튼을 추가하지 않았다.
3. Enter는 현재 포커스 버튼을 실행한다. 확인창 안에 포커스를 유지하고 배경 조작을 막는다. 닫힌 뒤 호출한 Header 컨트롤로 포커스를 돌린다.
4. 확인 시 해당 카테고리의 기본값을 적용·저장한다. 일반 항목에 별도 적용/미리보기 단계를 추가하지 않는다.
5. 해상도·화면 모드·출력 Display가 포함되면 기존 S271의 15초 화면 설정 확인 흐름을 사용한다. 되돌리기·만료·적용 실패를 전체 복원 성공으로 표시하지 않는다. 실제 최종 적용/저장 결과로 Header 상태를 갱신한다.
6. 전체 복원 성공 시 Header 근처에 잠깐 `기본값으로 복원됨`을 표시하고 복원 버튼을 Disabled로 갱신한다. 일반 설정 저장 성공 Toast는 추가하지 않는다.
7. 이미 기본값이면 버튼을 Disabled 처리하고 `이미 기본값입니다`라는 이유를 제공한다. 시안에서는 검토 편의를 위해 이유를 항상 보이게 배치했다.
8. 일부 실패 시 성공 항목과 실패 항목을 분리한다. 실패 행의 Inline Error와 해당 항목 재시도를 유지하며 전체 카테고리 성공으로 표시하지 않는다.

Header 성공 표시 시간의 구체적인 수치는 이 시안에서 새로 확정하지 않았다. 기존 Setting Row의 저장됨 1.5초 정책과 Header의 짧은 표시를 임의로 동일시하지 않는다.

## 2. 구조와 재사용

02_Components(219:23)에 Category Reset Confirm v1(1005:9736)을 추가했다. Dialog / Confirmation 구조를 파생하고 Primary·Secondary 버튼, Inline Message, Setting Row와 S271은 중첩 인스턴스로 재사용한다. Setting Section 원본을 Category Header로 바꾸지 않았으며 Header 조각은 사용 맥락을 보여주는 정적 검토용 프레임이다.

| 항목 | 구성 |
| --- | --- |
| Variant | Layout=Horizontal/Vertical × Focus=Cancel/None/Restore, 6개 |
| 기본 크기 | 가로 640×264 / 세로 640×336 |
| 좁은 폭 | 512px, 세로 버튼, 긴 한영 카테고리 |
| 버튼 | 높이 56, 가로 최소 160, 내용에 따라 확장 |
| 영어 복원 버튼 | 218px, 좌우 여백 24px |
| 좁은 폭 세로 버튼 | 448px, 내용 영역 채움 |
| 제목 / 본문 | 기존 Heading/M 32/40 Bold / Body/M 18/28 Regular |
| 버튼 글꼴 | 기존 Label/L 22/28 Medium |
| 색상 | Ink Navy·Warm Ivory·Yellow 기존 변수 |
| 편집 속성 | Title#1005:0, Description#1005:7 및 중첩 버튼 Label |

카테고리나 언어, 완료 여부를 Variant 축으로 늘리지 않는다. 완료·일부 실패는 확인창 내부 상태가 아니라 적용 이후 Header·행에서 보여준다. 592px 실패 행 샘플은 기존 Setting Row의 Vertical Variant를 사용한다.

## 3. 한영 문구

| 용도 | 한국어 | 영어 |
| --- | --- | --- |
| 진입·확인 | 기본값 복원 | Restore defaults |
| 취소 | 취소 | Cancel |
| 소리 제목 | 소리 설정을 기본값으로 복원할까요? | Restore audio defaults? |
| 설명 | 이 카테고리의 변경 사항이 기본값으로 바뀌고 저장됩니다. 다른 카테고리는 유지됩니다. | Changes in this category will be replaced with defaults and saved. Other categories stay unchanged. |
| Disabled 이유 | 이미 기본값입니다 | Already at defaults |
| 완료 | 기본값으로 복원됨 | Defaults restored |
| 실패 예 | 화면 흔들림을 저장하지 못했습니다. 이 항목을 재시도하세요. | Camera shake could not be saved. Retry this item. |
| 재시도 | 이 항목 재시도 | Retry this item |

화면 흔들림·자막은 실패/성공 분리를 설명하는 정적 예시이며 기본값의 실제 On/Off나 수치를 확정하는 자료가 아니다.

## 4. 산출물과 후속 작업

- overview.png: 한국어·영어 확인창 개요
- ko.png / en.png: 복원 가능·이미 기본값·완료·일부 실패
- qa.png: 긴 이름·512px 및 S271 연결
- variants.png: 6개 상태와 배치 안내
- plan.md / state.json / QA.md / validation.json: 범위·노드·정적 검증 근거

위 파일명에는 공통 접두사 `GetOut_CategoryResetConfirm_v1_`가 붙는다. Figma는 정적 디자인이며 실제 저장·재시도·15초 전환·입력은 동작 검증하지 않았다. 전체 설정 화면 조립, Unity 구현, Code Connect 매핑은 후속 범위다.
