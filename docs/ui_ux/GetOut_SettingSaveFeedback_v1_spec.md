# 설정 저장 피드백 v1 명세

- 작성: 2026-09-09 / Task S15P21E101-279 / Story S15P21E101-278
- 기준: 61976a78f1de106b647f996dffc568cb407fd565, UI_UX_TONE_AND_MANNER.md 8.15
- 상태: 2026-09-09 완성 시안 사용자 승인·확정, 정적 QA 완료. 커밋·MR은 미진행.
- 범위: Figma 공통 컴포넌트와 디자인 인계. Unity 저장·입력 구현, 전체 설정 화면 조립, Code Connect 연결은 제외한다.
- [Figma 컴포넌트](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1018-10023)
- [한국어 시안](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1019-9930)

## 1. 용도와 상태

안전한 설정의 즉시 적용·자동 저장 결과를 해당 Setting Row 안에서 보여준다. 일반 설정에 별도 적용 버튼이나 성공 Toast를 추가하지 않는다.

| 상태 | 표시 | 종료 조건 |
| --- | --- | --- |
| None | 저장 피드백 없음. 성공 표시 공간은 예약 | 실제 저장 결과 수신 |
| Success | Success Check + 저장됨 / Saved | 1.5초 표시 후 숨김 |
| Error | Row 아래 Inline Error + 재시도 / Retry | 저장 실패가 해결될 때까지 유지 |

성공은 실제 저장 성공 후에만 표시한다. 100ms Fade In/Out을 사용하며 Reduce Motion에서도 같은 짧은 Fade만 유지한다. Slider는 Drag 또는 Keyboard 연속 입력 종료 후 한 번만 성공 표시를 갱신한다. 본 Figma는 정적 상태 시안으로, 시간 전환·입력·저장 콜백은 구현하지 않았다.

해상도·화면 모드·출력 Display는 S271의 15초 확인 흐름을 따른다. S273의 카테고리 전체 복원 완료 안내와 개별 Row의 저장됨 표시는 구분한다. 오류 시 값이 적용되었는지 또는 복구되었는지는 저장 계층의 실제 결과 없이 단정하지 않는다. 시안의 50%, 화면 흔들림 Off는 예시이며 실제 기본값·저장값의 확정이 아니다.

## 2. 배치와 크기

성공 표시 공간 96px을 항상 예약해 입력과 값 표시의 위치를 유지한다. None/Error에서는 이 공간의 시각 요소만 숨기며 폭은 없애지 않는다. 성공·실패 표시는 동시에 노출하지 않는다.

| 구성 | 규격 |
| --- | --- |
| Horizontal | 800px = Label 224 + 열 간격 32 + 입력/피드백 544 |
| Vertical | 544px, Label/Description 아래에 입력/피드백 배치 |
| 입력/피드백 | Control 432 + 간격 16 + Success slot 96 |
| Control slot | 432×64, 작은 Switch는 높이 중앙 정렬 |
| 성공 표시 | 아이콘 16 + 간격 8 + 문구 72 |
| 실패 안내 영역 | 544px = Inline Error 368 + 간격 16 + Retry 160 |
| 실패 영역 위치 | 해당 입력 아래, 간격 12px. 가로형 x=256, 세로형 x=0 |
| 재시도 버튼 | 기존 Secondary, 160×56, Focus 상태 재사용 |
| Row 위·아래 패딩 | 12px |
| 기본 높이 | 가로 None/Success 88, Error 156; 세로 None/Success 154, Error 222 |

높이는 기본 한국어 문구 기준이다. 긴 제목·설명·오류는 줄바꿈에 따라 높이가 늘어난다. 800/544px는 시안 폭이며 런타임 반응형 전환점을 새로 확정한 값이 아니다. 기존 Row보다 Label 폭을 줄이는 것은 이 조합에만 적용하며 원본은 보존한다. 입력·버튼의 외부 Focus Ring이 잘리지 않도록 상위 컨테이너의 clipping을 끈다.

## 3. 컴포넌트 구조와 편집 속성

02_Components(219:23)에 Setting Save Feedback / Row v1(1018:10023)을 추가했다. Layout=Horizontal/Vertical × Feedback=None/Success/Error, 총 6개 Variant다.

| 속성 | 종류 | 기본값 / 편집 위치 |
| --- | --- | --- |
| Label#1018:5 | TEXT | 전체 음량 |
| Description#1018:6 | TEXT | 전체 소리 크기를 조절합니다. |
| Success Label#1018:7 | TEXT | 저장됨 |
| Show Description#1018:8 | BOOLEAN | true |
| Control#1018:9 | INSTANCE_SWAP | Slider ControlOnly 948:7677 |
| 오류 문구 | 중첩 Inline Message의 Message#404:1 | 설정을 저장하지 못했습니다. |
| 재시도 문구 | 중첩 Secondary Button의 Label#235:1 | 재시도 |

Setting Row의 Label/Description 구조를 복제했으며, 원본 Setting Row 전체와 연결된 인스턴스는 아니다. 입력·Inline Message·버튼은 원본에 연결된 중첩 인스턴스다. 성공 Check는 기존 Inline Message의 Status Icon(404:2330)을 복제해 재사용했다. 언어나 입력 종류별 Variant를 별도로 늘리지 않는다.

원본 보존 대상: Setting Row 949:7756, Slider ControlOnly 948:7866, Inline Message 404:2392, Secondary Button 254:369. 제작 전후 해시 일치를 확인했다.

## 4. 토큰과 시각 규칙

기존 Ink Navy, Warm Ivory, Success Dark, Error Dark와 Label/L 22/28·Caption/S 16/22를 사용한다. 모든 검사 대상 Solid Fill/Stroke의 색상 변수 연결을 확인했다. 새 색상·폰트·텍스트 스타일·페이지는 없다.

- GetOut Primitives에 Dimension/96(VariableID:1015:9856) 추가: 값 96, scope 없음.
- GetOut Setting Save Feedback v1(VariableCollectionId:1015:9857), Default 모드 1개.
- Size/Success Slot(VariableID:1015:9858): Dimension/96 별칭, WIDTH_HEIGHT scope.
- 전달용 WEB 표기: var(--getout-dimension-96), var(--getout-setting-save-feedback-success-slot).
- 위 표기는 디자인 토큰 인계용이다. 저장소에 실제 CSS 변수나 Unity 런타임 연결을 생성했다는 뜻이 아니다.
- 224/544px 열 배분과 문구 폭, 아이콘 픽셀 크기는 조합의 고정 기하값이다. 기존 간격·패딩·색상 변수와 입력 컴포넌트 연결은 유지한다.

## 5. 한영 문구

| 용도 | 한국어 | 영어 |
| --- | --- | --- |
| 예시 설정 | 전체 음량 | Master volume |
| 예시 설명 | 전체 소리 크기를 조절합니다. | Adjust the overall volume. |
| 성공 | 저장됨 | Saved |
| 실패 | 설정을 저장하지 못했습니다. | Could not save this setting. |
| 재시도 | 재시도 | Retry |

실패 원인이 실제로 제공될 경우 해당 설정에 맞게 중첩 오류 문구를 바꾼다. 실패 원인을 추정해 문구를 생성하지 않는다.

## 6. 산출물과 후속 검증

공통 접두사 GetOut_SettingSaveFeedback_v1_:

- guide.png: 용도·토큰·폭 안내, Figma 1016:9856
- variants.png: 6개 기본 상태, Figma 1018:10023
- ko.png / en.png: 한영 가로·세로 상태 비교, Figma 1019:9930 / 1020:9930
- qa.png: Switch 교체, 설명 생략, 긴 문구, Retry Focus, Slider 연속 입력 예시, Figma 1021:10242
- plan.md / QA.md / validation.json / state.json: 계획·정적 검증·노드 기록

Unity 후속 검증은 실제 성공/실패/재시도, 연속 입력 종료, 1.5초·Fade 타이밍, 키보드 조작, 접근성 알림, 저장 중 닫기 요청을 포함한다. 추가로 오래된 저장 응답이 새 변경의 상태를 덮지 않는지, 중복 재시도가 없는지, 재시도 버튼 소멸 후 포커스가 유실되지 않는지를 확인한다. 이 항목들은 본 정적 QA의 통과 판정에 포함하지 않는다.
