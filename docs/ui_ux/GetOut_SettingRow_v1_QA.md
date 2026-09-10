# S257 Setting Row 정적 QA

2026-09-08. Figma 구조 검사와 원본 렌더링을 사용했다. Unity 실행 QA가 아니다.

| 검사 | 결과 |
| --- | --- |
| 기존 Switch 14·Slider 21·Checkbox 14 | 49/49 보존. 속성 정의 및 치수·색상·폰트·내부 구조 지문 대조 차이 0 |
| Row 원본 | 4종. 일반 입력 Default, 비활성 입력 Disabled 구분 확인 |
| ControlOnly | Switch 14, Slider 21, Checkbox 14. 상태별 렌더 확인 |
| Select 어댑터 | 6종, 기존 원본 인스턴스 재사용. 펼침 위/아래 렌더 확인 |
| 예시 | 한영·긴 문구·Disabled·Focus·Dropdown 조합 9개 |
| 가로 정렬 | 800px Row의 입력 열 시작 x=368 통일 |
| 입력 치수 | Slider 432×64, Checkbox 52×48, Select 320×56. Switch 한국어 105×48, 영어 113×48 |
| 자동 높이 | 예시 72–160px. 텍스트가 설명 영역 높이를 넘는 사례 0 |
| Focus | Slider 440×72, Checkbox 60×56. 일반/비활성 상태와 구별, 잘림 없음 |
| 구분선 | 1px Navy 24%, 첫 위·마지막 아래 생략 |
| 색상·글꼴 | 기존 Navy/Ivory/Disabled·Label/L·Caption/S 재사용. 새로운 의미색·글꼴 없음 |
| 토큰 | Row 14개 별칭 연결·용도·code syntax 검사 통과. 공통 치수 4개와 조합형 폭 2개 추가 |
| 명명·바인딩 | Row 및 조합형 4세트 Variant 이름 중복 0, 원본에서 상속한 것을 포함한 가시 Solid Paint의 미연결 항목 0 |

## 수정 후 재검증

- 텍스트 노드 이름 누락으로 속성 연결 스크립트가 실패했다. 원인을 읽기 전용으로 확인하고 이름을 지정한 뒤 재실행했다.
- 입력 교체 시 이전 스위치 폭이 남는 현상을 Slider/Checkbox 조합형 폭 바인딩 및 Select 크기 어댑터로 수정했다.
- Horizontal에서 Vertical로 바꿀 때 Label 영역의 Fill 높이가 남아 설명이 잘렸다. 해당 영역을 Hug 높이로 수정했다.
- 하나의 Control 교체 속성이 원본 일반/비활성 입력의 기본 상태에 간섭했다. Control/Disabled Control 속성을 분리하고 4개 원본 상태를 재검증했다.

초기 진단 기록은 validation.json에 보존한다. 최종 판정은 final_check.json과 최신 PNG를 기준으로 한다.

## 미검증 및 승인

- 실제 키보드·마우스·게임패드, 스크린 리더, 저장·복구, 게임 설정 값 적용은 미검증이다.
- 2026-09-08 사용자 최종 승인: “확정할게. 커밋과 병합도 너가 해도 좋아”.
- 이 기록은 통합 전 디자인 검증 증거다. 이후 커밋·MR·병합·승격 결과는 GitLab과 Jira S15P21E101-257에서 추적한다.

## 근거 파일

- GetOut_SettingRow_v1_baseline.json: 기존 원본 기준
- GetOut_SettingRow_v1_created.json: 생성·수정 ID 기록
- GetOut_SettingRow_v1_validation.json: 초기 검사 및 중간 보정 기록
- GetOut_SettingRow_v1_final_check.json: 최종 입력 크기·문구·원본 상태 검사
