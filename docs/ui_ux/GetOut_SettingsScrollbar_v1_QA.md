# Settings Scrollbar v1 정적 QA

- 검사일: 2026-09-09
- 범위: Figma 구조·토큰·PNG 렌더·기준 문서 대조
- 결과: 아래 정적 검사 통과. 2026-09-09 사용자 디자인 승인·커밋·병합 요청. 런타임 통과를 뜻하지 않음.

| 항목 | 확인 결과 |
| --- | --- |
| 상태 | Default / Hover / Drag 3개. 8 / 12 / 12px, 색상 동일 |
| Gutter | 10개 검토 인스턴스 모두 너비 20px |
| 숨김 | Overflow=false에서 Track·Thumb visible=false, Root 폭 20 유지 |
| 중앙 정렬 | 기본 x=6, 활성 x=4. Track x=6 불변 |
| 위치 | QA y=0 / 120 / 240, 일반 Thumb 80px |
| 최소 길이 | QA y=280, h=40, 끝점 320으로 트랙 끝과 일치 |
| 동적 길이 | KO·EN 모두 V=360 / C=710 → Thumb 약 182.535px |
| 원본 연결 | Category / Section / Row / Slider 인스턴스 연결 유지 |
| 토큰 | 12개 해석 성공. scope / WEB syntax 누락 없음 |
| 이름 | 신규 보드 4개에 Frame 123 등 기본 생성 이름 없음 |
| 렌더 | 개요·한글·영문·QA 4개 화면 확인. 안내문 겹침 보정 후 재검사 |
| 잘림 | Thumb / Track은 20px 영역 안에 있음. 시작·끝의 둥근 외곽 온전함 |

## 원본 보존

제작 전후 같은 탐색 조건(skipInvisibleInstanceChildren=true)과 같은 지문 함수로 대조했다. 이름·크기·색상·자식 구조 지문이 아래와 같이 일치한다. 텍스트·입력 동작 전체를 자동 검증했다는 뜻은 아니다.

| 기존 원본 | Node | 전후 동일 지문 |
| --- | --- | --- |
| Setting Row | 949:7756 | af214ef6 |
| Setting Section | 965:7891 | 7ae280c1 |
| Category Navigation | 977:8306 | b22b72c9 |
| Category 한국어 예시 | 977:10660 | 64fd537f |
| Category 영어 예시 | 977:10665 | 29ae4a80 |

## 대비와 입력 영역

- Thumb/Track 색상 대비 약 10.15:1, Navy/Ivory 약 13.89:1.
- 중립 Track/Ivory는 약 1.37:1로 낮다. 필수 조작 대상은 진한 Thumb으로 구분한다. Track 자체의 경계를 주요 정보로 요구하는 화면에는 추가 접근성 검토가 필요하다.
- 너비 20px는 기존 문서의 PC 마우스 조작 규격이다. 터치 최소 타깃이나 전체 접근성 인증을 통과했다고 주장하지 않는다.
- 값은 sRGB 상대 휘도로 계산한 정적 색상 대조이며 실제 디스플레이 실측이 아니다. 계산 기록은 validation.json에 있다.

## 제작 중 보정

- 인스턴스 내부 도형의 직접 위치 변경이 제한돼, Thumb을 세로 Fill로 전환하고 Root 위·아래 여백으로 길이와 위치를 조정하도록 수정했다. 컴포넌트를 분리하지 않았다.
- 가로 Auto Layout 부모의 높이 고정으로 발생한 겹침을 콘텐츠 높이 맞춤으로 수정했다. 최종 4개 보드를 다시 렌더링했다.
- 스크롤 Viewport 내부 콘텐츠는 의도적으로 잘린다. 보드 안내문이나 스크롤바 외곽이 잘린 결함과 구분한다.

## 남은 확인

- 사용자 시각 검토와 최종 디자인 승인: 2026-09-09 커밋·병합 요청으로 확인.
- 실제 휠·Drag·Pointer 이탈, 120ms / Reduce Motion, 콘텐츠 길이 변경 시 계산.
- 카테고리별 Scroll / Focus 복원, Viewport 내부 Focus Ring 여백, 키보드 탐색.
- Unity 코드 연결과 실제 입력 검증은 후속 구현. Task MR 병합과 모듈 main 승격 후 승인 파일 일치 확인은 별도 단계.

이번 제작에서 Unity 코드·Scene·Prefab은 수정하지 않았다.
