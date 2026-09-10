# GetOut Setting Save Feedback v1 제작 계획

- Task: S15P21E101-279 / Story: S15P21E101-278
- 작성일: 2026-09-09
- 상태: 2026-09-09 완성 시안 사용자 승인·확정, 정적 QA 완료. 커밋·MR은 별도 진행.
- 작업공간: C:/w279
- 브랜치: design/S15P21E101-279-setting-save-feedback
- 기준: 61976a78f1de106b647f996dffc568cb407fd565

## 기준과 범위

UI_UX_TONE_AND_MANNER.md 8.15와 Jira S279를 기준으로 한다. 안전한 설정의 변경 즉시 적용·자동 저장을 위한 디자인이며 Unity 저장 구현은 포함하지 않는다.

1. 기본 상태에는 저장 피드백을 표시하지 않는다.
2. 실제 저장 성공 후 Control 오른쪽에 Success Check와 `저장됨` / `Saved`를 1.5초 표시한다. 100ms Fade In/Out, Reduce Motion에서도 같은 짧은 Fade를 사용한다.
3. Slider는 Drag 또는 Keyboard 연속 입력 종료 후 한 번만 성공 표시를 갱신한다. 성공 Toast는 만들지 않는다.
4. 실패 시 Row 아래에 지속적인 Inline Error와 `재시도` / `Retry`를 제공한다. 실제 실패 원인이나 적용·복구 결과를 임의로 가정하지 않는다.
5. 카테고리 전체의 `기본값으로 복원됨`과 개별 설정의 `저장됨`을 구분한다.

## 조사와 차이

- Figma: 9개 페이지, 43개 변수 모음, 604개 변수, 18개 글자 스타일.
- `02_Components` 페이지 219:23에서 기존 설정 계열과 함께 별도 구획으로 제작한다. 새 페이지·색상·글자 스타일은 만들지 않는다.
- Setting Row 949:7756, Slider ControlOnly 948:7866, Inline Message 404:2392, Secondary Button 254:369 재사용. 기존 원본을 변경하지 않는다.
- 공개 라이브러리 검색에서 동일한 Setting Save Feedback은 없었다. Inline Message 검색의 Notification은 GetOut의 기존 자산보다 적합하지 않아 도입하지 않는다.
- 기존 Row 명세는 저장·오류 조합을 제외했다. S279가 이 디자인 공백을 채운다.
- UI 소스에서 `SaveFeedback|Save Feedback|저장됨|저장 실패` 직접 검색 결과는 없었다. 이 검색만으로 다른 명칭의 저장 구현까지 부재라고 단정하지 않는다. 런타임 구현 검증은 본 Task 범위 밖이다.
- 기존 Inline Message 변수의 code syntax가 비어 있다. 원본 전역 보강은 이번 작업에 포함하지 않는다. 신규 치수 토큰은 scope와 전달용 code syntax를 지정한다.

## 승인받아 제작한 세부 배치

성공 표시가 나타나도 Control이 움직이지 않도록 오른쪽 공간을 항상 예약한다.

| 구성 | 제작값 |
| --- | --- |
| 800px Horizontal | Label 224 + 열 간격 32 + Control 및 피드백 544 |
| 544px Vertical | Label과 설명을 위에, Control 및 피드백을 아래에 배치 |
| Control 및 피드백 | Control 432 + 간격 16 + 성공 표시 96 |
| 실패 안내 | 해당 Row 아래, 문구 자동 줄바꿈 + 기존 Secondary 재시도 버튼 |

기존 Horizontal의 Label 336보다 112px 좁아져 긴 설명은 더 줄바꿈될 수 있다. 슬라이더 432px와 값 표시 영역은 축소하지 않는다. 원본 Row는 보존하고 저장 피드백 조합에서만 열 비율을 변경한다. Overlay 대안은 원래 열 비율을 보존할 수 있지만 슬라이더 숫자·Focus Ring과의 간섭 여지가 있어 공간 예약안을 우선 제안한다.

## 제작 대상과 토큰

- `Setting Save Feedback / Row v1`: Layout Horizontal/Vertical × Feedback None/Success/Error, 기본 6개 Variant.
- TEXT: Label, Description, Success Label, Error Message, Retry Label. BOOLEAN: Show Description. INSTANCE_SWAP: Control. 실제 API 연결 방식은 기존 중첩 인스턴스 구조를 확인하며 명세에 기록한다.
- 기존 Label/L·Caption/S, Row 색상·간격·패딩, Inline Message 성공·실패 아이콘, Button 상태 재사용.
- 신규 치수: 피드백 예약 너비 96px용 원시 변수와 의미 변수. 별도 `GetOut Setting Save Feedback v1` 모음에 의미 변수를 둔다. 다른 컴포넌트의 KO 전용 너비 변수에 결합하지 않는다.
- 16px 간격은 기존 GetOut 간격 토큰을 사용한다. 224/544px는 시안 폭과 예약 공간에서 계산되는 레이아웃 값이며 반응형 전환점을 의미하지 않는다.

## 검증과 인계

- 한국어·영어 800/544px, 긴 Label/Description/Error Message.
- Switch·Slider 조합, 성공 전후 Control 좌표와 치수 비교.
- 오류 아이콘·문구 대비, 재시도 Focus 표시와 클릭 영역.
- 잘림·겹침·누락 글꼴·바인딩·원본 해시 보존.
- 실제 저장·재시도, Fade 시간, 연속 입력, 접근성 알림, 포커스 이동은 Unity 후속 검증으로 명확히 분리한다.
- 사용자 시안 승인은 완료했으며 별도 지시에 따라 커밋·MR을 진행한다. 현재 커밋·MR 없음.

## 제작 결과

- 컴포넌트 세트 1018:10023, 기본 상태 6개. 가로 800px / 세로 544px.
- 가이드 1016:9856, 한국어 1019:9930, 영어 1020:9930, 긴 문구·입력 QA 1021:10242.
- 기존 Setting Row의 Label/Description 구조를 복제하고 기존 입력·Inline Message·Secondary Button은 중첩 인스턴스로 사용했다. 원본 Setting Row 인스턴스 자체를 감싼 구조는 아니다.
- Label, Description, Success Label, Show Description, Control은 최상위 편집 속성이다. Error Message와 Retry Label은 원본 중첩 인스턴스의 속성으로 편집한다.
- 신규 변수 모음 1개·변수 2개를 추가했다. 신규 색상·글자 스타일·페이지는 없다.
- 상세 규격과 검증 근거는 같은 폴더의 spec.md, QA.md, validation.json, state.json에 기록했다. 파일 접두사는 GetOut_SettingSaveFeedback_v1_이다.
