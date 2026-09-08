# S258 Setting Section 정적 QA

2026-09-08. Figma 구조 조회와 원본 PNG 렌더를 대조했다. Unity 실행 QA가 아니다.

| 검사 | 결과 |
| --- | --- |
| 생산용 기본형 | 1개, Title TEXT + Content INSTANCE_SWAP. 불필요한 상태 Variant 없음 |
| 내부 조합 예시 | Wide/Narrow 2개, 각각 기존 Row 인스턴스 3개·중간 구분선 2개 |
| 기존 Row 원본 | 4/4 지문 및 속성 정의 일치. 변경 0 |
| 한영 조합 | 한글 800, 영어 544 폭, 각각 연속 Section 2개 |
| 긴 제목 | 한글·영어 2줄 56px, 자동 높이. Marker 4×24와 첫 줄 y=0 정렬 |
| 제목 스타일 | 22/28 Bold 700, 기존 Heading/S. Row의 Label/L Medium과 구분 |
| Section 여백 | 6개 표본 모두 위 32·아래 0·제목–내용 12. 부모 gap 0 |
| 연속 구획 | 이전 Section 끝에서 다음 Header까지 3개 보드 모두 32 |
| Content 교체 | 단일 Row 및 240/428px 묶음으로 교체 시 Hug 높이 정상 |
| Section 장식 | 배경·테두리·그림자 없음. Marker와 제목만 사용 |
| 입력 상태 | 기존 On Switch, Focus Slider/Checkbox, Disabled Switch/Slider, Default/Open Select 재사용 |
| 텍스트 잘림 | 검토 보드의 가시 텍스트 상자 세로 넘침 0, 최종 원본 렌더 대조 |
| 포커스·목록 | Section과 검토 영역 clipsContent=false. 포커스 및 펼침 목록 전체 표시 확인 |
| 토큰 | 10개 별칭·scope·code syntax 정상. 신규 원시 토큰/글꼴/효과 없음 |
| 원본 영역 보존 | 기존 오른쪽 경계 155144 밖의 새 영역에만 제작 |
| Code Connect | 대응 Unity 구현이 없어 제외 |

## 원본 지문 대조

기준 GetOut_SettingSection_v1_baseline.json과 최종 검사 JSON을 대조했다.

| Row | 전/후 동일 지문 | 직렬화 길이 |
| --- | --- | --- |
| Horizontal / Default | 91ea318b | 6539 |
| Horizontal / Disabled | 4f6d4eb5 | 6535 |
| Vertical / Default | c07ffa31 | 6536 |
| Vertical / Disabled | f711998e | 6532 |

색상·폰트·문구·치수·구조·바인딩을 포함한 지문이다. 기존 입력 전체 49종을 이번 작업에서 다시 전수 검사한 것으로 확대 해석하지 않는다. 이번 원본 보존 대조의 직접 대상은 Row 4종이며, 재사용 입력은 예시 조합에서 확인했다.

## 보정과 주의점

- 기본 제목을 일반 설정으로 정리해 기본 Row 예시와 의미를 맞췄다.
- 긴 한글 QA 제목에서 마지막 한 글자만 다음 줄에 남는 문구를 다듬고 렌더를 재확인했다.
- QA 보드의 불필요한 아래 여백을 줄였으며 열린 목록의 끝은 보드 안에 남는다.
- 544px 예시는 Preview Width 연결 해제 + Narrow Content 교체를 명시적으로 수행했다. 자동 레이아웃 분기 기능을 만들었다고 표기하지 않는다.
- Focus는 입력 자체의 상태이며 Section 전체에 추가 Focus를 만들지 않았다.
- 드롭다운이 다른 콘텐츠와 겹칠 때의 실제 화면 z-order·화면 경계 대응은 화면 구현에서 다시 검증한다.

## 미검증·승인·통합

- 실제 마우스·키보드·게임패드, 설정 저장/복구/적용, 스크린 리더, Unity 실행은 미검증.
- 사용자의 “제작하자”로 제작 범위 승인. 2026-09-09 “확정하자”로 최종 디자인 승인.
- 이 문서는 통합 전 디자인 검증 기록이다. 2026-09-09 사용자가 커밋·병합·UI/main 승격을 승인했다. 실제 통합 결과는 Jira S15P21E101-258 및 GitLab MR에서 추적한다.
