# Key Conflict Modal v1 정적 QA

- 날짜: 2026-09-09 / S15P21E101-269
- 대상: Figma 995:9061 및 KO·EN·QA 검토 인스턴스
- 결과: **정적 QA 통과 / 2026-09-09 사용자 디자인 승인 / 런타임 미검증**

## 확인 결과

| 항목 | 결과 |
| --- | --- |
| Layout 2 × Focus 3 | 6개 모두 존재, 중복·누락 없음 |
| Primary 교환 / Secondary 취소 | 기존 원본 인스턴스 연결 확인 |
| 초기 Focus | Horizontal·Vertical 기본값 모두 Cancel |
| 현재와 교환 후 | 상호작용 E→F, 장비 사용 F→E, 두 값 보존하는 교환 표현 |
| 한영 | 제목·설명·동작명·현재/교환 후·버튼 확인 |
| 긴 이름 | 512px Modal의 KO·EN 동작/마우스/Shift 이름 확인 |
| 텍스트 경계 | 검사한 텍스트의 부모 경계 넘침 0건 |
| 텍스트 스타일 | 스타일 누락 0건 |
| Focus 외곽선 | 6종 PNG에서 잘림 없음, Actions clipsContent=false |
| Close 조작 영역 | 6개 모두 48×48px |
| 색상 대비 | Ink Navy / Warm Ivory 약 13.89:1, 일반 텍스트 4.5:1 기준 충족 |
| 토큰 별칭 | 사용 변수 30개, 끊어진 별칭 0건 |
| 전역 자산 증가 | 변수 604→604 / Text Style 18→18, 새 전역 자산 없음 |
| 원본 보존 | Confirmation Dialog·Primary·Secondary·Key Binding 4개 지문 일치 |
| 외부 저장소 변경 | S269 산출물만 추가, Unity 변경 없음 |

경계 검사는 Text 노드의 위치·크기를 부모와 비교한 정적 검사이며 실제 게임 해상도별 배치 검증을 대신하지 않는다. Figma PNG 전체 5개를 확인했으며, 긴 한영 이름의 줄바꿈과 키캡 표시도 별도 확인했다.

## 원본 보존 지문

| 원본 | 전·후 동일 지문 |
| --- | --- |
| Dialog / Confirmation 292:1046 | 8be64da7 |
| Key Binding 990:8529 | 3cc2d691 |
| Button / Primary 235:116 | ba07c405 |
| Button / Secondary 254:369 | 5854b6d6 |

지문은 이름·노드 종류·크기·색상·테두리·변수 연결·Text·하위 트리를 JSON 직렬화한 FNV-1a 32비트 비교값이다. 보안 해시나 모든 Figma 속성의 동일성 증명은 아니다.

## 후속 런타임 검증

- [ ] 실제 충돌 후보와 표시 데이터 일치
- [ ] 취소·Esc·Close의 두 값 보존과 원래 Row Focus 복원
- [ ] Tab 순환·Enter 현재 Focus 버튼 실행·비교 키캡 탭 제외
- [ ] 두 값 원자적 저장, 실패 시 전체 복원·Modal 닫기·Row 오류
- [ ] 저장 후 화면 재진입에도 Binding 보존
- [ ] 실제 게임 해상도·UI 배율·Localization·Tooltip 확인
- [ ] 접근성 이름·읽기 순서·상태 안내 연결

위 항목은 이번 디자인 Task의 완료 결과로 주장하지 않는다.
