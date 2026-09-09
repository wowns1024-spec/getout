# GetOut Settings Scrollbar v1

- Task: S15P21E101-265 / Story: S15P21E101-264
- 날짜: 2026-09-09
- 상태: 시안 제작·정적 QA 완료, 2026-09-09 사용자 커밋·병합 요청으로 디자인 승인
- [Figma 컴포넌트](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=982-8325)
- 기준: [톤앤매너 §8.13](../UI_UX_TONE_AND_MANNER.md), [제작 계획](GetOut_SettingsScrollbar_v1_plan.md)

## 구성

설정 콘텐츠가 Viewport보다 길 때만 표시하는 세로 스크롤바다. 항상 예약된 전용 Gutter 안에 배치해, 표시 여부나 상태 변화가 콘텐츠 폭을 바꾸지 않도록 한다.

| 항목 | 명세 |
| --- | --- |
| 컴포넌트 세트 | GetOut / Settings Scrollbar v1, 982:8325 |
| State | Default / Hover / Drag, 총 3개 |
| Overflow | BOOLEAN, Overflow#982:1. false이면 Track·Thumb 모두 숨김 |
| 조작 영역 / Gutter | 너비 20px, 보이지 않을 때도 공간 유지 |
| Track | 중립색 #D2CEC5, 너비 8px, 전체 Viewport 높이 |
| Thumb | Ink Navy #1B2230, 기본 8px / Hover·Drag 12px |
| Thumb 길이 | 콘텐츠 비율에 비례, 최소 40px, 트랙 길이 이하 |
| 중심 정렬 | 20px 영역 내 기본 x=6 / 활성 x=4. 트랙은 x=6 유지 |
| 끝 모양 | 기본 Radius 4 / 활성 Radius 6, 2026-09-09 승인된 v1 디자인 값 |
| 시안 기본 높이 | 320px. 실제 Viewport 높이로 조정하는 예시 값 |

Hover와 Drag는 같은 굵기를 사용하지만 입력 상태를 구분하기 위해 별도 Variant로 둔다. 위치와 길이는 상태 축이 아니다. Yellow를 스크롤 조작 상태에 추가하지 않는다. 아이콘이나 준비/선택 문구도 없다.

## Figma에서 편집하기

1. 원하는 State의 인스턴스를 배치하고 높이를 Viewport에 맞춘다. 너비는 20px를 유지한다.
2. 콘텐츠가 넘치지 않으면 Overflow=false로 바꾼다. 컴포넌트 자체를 숨기거나 제거하지 않아야 Gutter 공간이 유지된다.
3. Track은 전체 높이에 맞춰 늘어나는 절대 배치다. Thumb은 중앙 정렬 Auto Layout의 세로 Fill이며 최소 높이 40px를 가진다.
4. 인스턴스의 `paddingTop`은 손잡이 시작 위치, `paddingBottom`은 `트랙 높이 - 시작 위치 - 손잡이 길이`로 설정한다. 내부 도형의 y/height를 직접 바꾸지 않는다.
5. 위·아래 여백은 콘텐츠에 따른 동적 기하 값이므로 고정 토큰에 연결하지 않는다. 색상·너비·최소 길이·반경은 의미 토큰에 연결했다.

Track 높이를 V, 전체 콘텐츠 높이를 C, 콘텐츠 Scroll Offset을 s라고 할 때, C>V인 경우:

```text
ThumbLength = min(V, max(40, V × V / C))
ThumbY = clamp(s / (C - V), 0, 1) × (V - ThumbLength)
paddingTop = ThumbY
paddingBottom = V - ThumbY - ThumbLength
```

C<=V이면 나눗셈을 수행하지 않고 Overflow=false로 처리한다. 이 컴포넌트는 Viewport가 최소 40px 이상인 설정 패널을 대상으로 한다. 40px 미만의 Viewport는 지원 대상으로 검증하지 않았다.

## 한영 배치 예시

- 기존 Category Navigation / Setting Section / Setting Row / Slider를 연결된 인스턴스로 재사용했다. 원본 변경·분리 없음.
- Navigation 240 + 간격 32 + Content 영역 544. Content 영역 안에는 Viewport 508 + 간격 16 + Gutter 20을 배치했다.
- Viewport 높이 360, 콘텐츠 높이 710, 맨 위의 Thumb 길이 약 182.535px. 한영 모두 같은 비율이다.
- 왼쪽 카테고리는 고정되고 오른쪽 콘텐츠만 잘리는 예시다. 스크롤 Viewport 내부의 아래쪽 콘텐츠 잘림은 의도적이며, 스크롤바·보드 안내문 외곽 잘림과 구분한다.
- 오디오 선택 예시를 사용하되 중복 Focus는 표시하지 않는다. 전체 소리·음악·효과음, 값 50%는 배치 예시이며 기능 범위나 실제 기본값의 확정이 아니다.
- 이번 보드는 전체 설정 화면 재설계나 실제 스크롤 프로토타입이 아니다.

## 동작 계약 — 후속 구현

- 콘텐츠가 넘칠 때만 노출한다. 스크롤 중 자동 숨김 방식은 사용하지 않는다.
- Thumb Hover / Drag 시 8→12px를 120ms로 전환하며 색은 유지한다.
- Drag 종료 후 Pointer가 Hit Area 밖에 있으면 12→8px로 복귀한다.
- Reduce Motion에서는 즉시 전환한다.
- 카테고리별 Scroll / 마지막 Focus 복원, 설정을 닫고 다시 열었을 때 맨 위 초기화는 기존 §8.13을 따른다.
- 실제 휠·드래그 입력, 키보드로 콘텐츠 탐색, Focus 가림 방지 및 런타임 크기 계산은 Unity 후속 작업에서 검증한다. 콘텐츠의 Focus Ring 외곽이 Viewport에 잘리지 않도록 별도 여백을 확보해야 한다.

## 토큰과 전달 경계

- GetOut Settings Scrollbar v1 / Default: 의미 토큰 12개, 모두 기존 원시 토큰 별칭.
- 신규 색상·원시 토큰·글꼴·그림자 없음. 기존 GetOut Heading/M·Body/S 및 예시의 기존 텍스트 스타일을 재사용했다.
- Track/Color는 기존 DisabledSurface 색상을 재사용하지만 비활성 상태를 뜻하지 않는다.
- WEB code syntax는 전달용 이름이다. 실제 CSS/Unity 구현체가 아니며 대응 코드가 없어 Code Connect를 작성하지 않았다.
- Unity 코드·Scene·Prefab·패키지 변경, 설정 저장·복원 구현은 범위 밖이다. 커밋·Task MR 병합은 2026-09-09 사용자 별도 요청으로 진행하며 모듈 main 승격은 후속 단계다.

## 산출물

- [개요](GetOut_SettingsScrollbar_v1_overview.png)
- [한글 예시](GetOut_SettingsScrollbar_v1_ko.png) / [영문 예시](GetOut_SettingsScrollbar_v1_en.png)
- [시작·중간·끝·최소 길이](GetOut_SettingsScrollbar_v1_qa.png)
- [정적 QA](GetOut_SettingsScrollbar_v1_QA.md) / [검증 수치](GetOut_SettingsScrollbar_v1_validation.json)
- [Figma 변경 기록](GetOut_SettingsScrollbar_v1_state.json)

2026-09-09 사용자가 커밋·병합을 요청했다. 디자인 승인 산출물을 작업 브랜치에서 UX/UI/dev로 반영하며, Task는 모듈 main 승격·QA 후, Story는 전체 main 통합·최종 QA 후 완료한다. 실제 병합 상태는 Jira 및 GitLab MR 기록으로 확인한다.
