# Category Navigation v1 정적 QA

- 검사일: 2026-09-09
- 범위: Figma 구조·PNG 렌더, 문서 대조, 기존 원본 보존
- 결과: 아래 정적 검사 통과, 2026-09-09 사용자 최종 디자인 승인. 런타임 통과를 뜻하지 않음.

| 항목 | 근거/결과 |
| --- | --- |
| 상태 조합 | 2×3×2=12, Selected/Interaction/Focus 축 일치 |
| 크기 불변 | 12개 모두 240×56. Label (52,14), 172×28 유지 |
| 선택 독립 | Selected만 Marker 표시. Bold/Yellow 배경 유지 |
| Focus 독립 | Focus만 Ring 표시. 248×64, (-4,-4), Stroke 2 |
| 투명 기본 상태 | Default Overlay 숨김. 최초 렌더의 검은 Overlay 문제 보정 후 4개 최종 PNG 재검사 |
| 한영 사용 예시 | 각각 4항목, 오디오 Selected 1개·조작 Focus 1개. 한 줄 정상 표시 |
| 기존 입력 상태 | Slider는 Mid/Default, 예시 50%. 중복 Focus 없음 |
| 긴 한국어 | 원문 고급 그래픽 및 디스플레이 설정 보존, 한 줄 말줄임 확인 |
| 긴 영어 | 원문 Advanced graphics and display settings 보존, 한 줄 말줄임 확인 |
| Ring 잘림 | 4개 검토 보드 PNG에서 사방 테두리 온전함. 상위 프레임 clipsContent=false |
| 아이콘 | Lucide SVG 4개, 고정 24px, INSTANCE_SWAP 속성으로 교체 확인 |
| 토큰 | 의미 토큰 23개, 별칭 누락 0, 스코프/code syntax 누락 0 |
| 원본 보존 | Setting Row 지문 1db4fbd0, Setting Section 713360e4로 제작 전후 동일 |

## 대비

Ivory 위 Yellow 18% 및 Navy 4%/8% Overlay를 합성한 배경과 Navy 텍스트의 상대 휘도 대비를 계산했다. 6개 배경 조합의 최저 대비는 11.44:1이다. [계산 기록](GetOut_CategoryNavigation_v1_contrast.json)에 배경별 결과를 남겼다. Focus Ring은 Ivory와 접하고 텍스트와 같은 Navy를 사용한다. 옅은 Yellow Marker만으로 선택을 판별하게 하지 않고 Bold·배경을 함께 사용한다. 이 계산은 화면 전체의 접근성 인증이나 실제 디스플레이 측정이 아니다.

## 남은 검증

- 사용자 시각 검토 및 최종 승인: 2026-09-09 완료.
- 실제 위/아래·Enter/Space·Tab/Shift+Tab, 경계 비순환.
- 실제 140ms 전환·연속 선택 취소·Reduce Motion·Scroll/Focus 복원.
- Tooltip, 접근성 원문 이름, 화면 전체의 단일 Focus 및 스크롤 Viewport 테두리.
- 커밋/MR/모듈 main 승격 후 디자인 파일 일치 여부.

이번 제작에서 Unity 코드·Scene·Prefab은 수정하지 않았다.
