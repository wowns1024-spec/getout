# S297 후속 교정 MR 초안

작성 기준: 2026-09-12. 사용자 검증 확인 및 일반 MR 생성·UX/UI/dev 병합 승인을 반영한 본문이다. 실제 커밋·MR·병합 결과는 GitLab과 Jira에 기록한다.

## 전달 정보

- Source: feat/S15P21E101-297-lobby-ui-runtime
- Target: UX/UI/dev
- Story: S15P21E101-81
- Task: S15P21E101-297
- 권장 제목: [S15P21E101-81][S15P21E101-297] 로비 승인 시안·동적 함정 휠 후속 교정
- 커밋 메시지: [S15P21E101-297] fix: [UI] 로비 승인 시안과 동적 함정 휠 교정

## MR 본문

### 배경

S297 기본 구현은 이미 UX/UI/dev에 포함돼 있다. 이번 MR은 승인된 로비 디자인과의 차이, 온라인 로드아웃 연결, 동적 목록과 포커스 회귀를 보완한다. S315 초기 로비 복원 변경은 별도 MR로 전달한다.

### 변경

- 승인 원본의 역할·준비·복사·나가기·선택 화살표 아이콘을 적용하고 출처와 라이선스를 함께 포함한다. 설정 공통 아이콘의 제작 근거와 승인 원본 대비 차이는 SOURCE.md / REVIEW.md에 기록했다.
- HUD·버튼 상태·휠 기하와 포인터 판정을 교정한다. 최신 사용자 지시에 따라 모든 함정 칸은 360°/N의 균등 비율이며 3종은 각각 120°다. 이전 시안의 72° 선택 칸 예외는 제거했다.
- LobbyAvailable에서 실제 로드아웃을 연결하고, 로비 해제 시 이전 데이터와 구독을 정리한다.
- 목록 길이만큼 슬롯을 생성·재사용한다. 0/1개 수신 시 휠을 정상 종료하며 모달/외부 입력 포커스를 보존한다.
- 목록 축소 시 사라진 호버와 중앙 표시를 정리한다. 실제 RemainingCount/MaxCount와 CurrentAmmo/MaxAmmo를 표시하며 수량·자릿수·종류 수를 고정하지 않는다.
- G 해제 이벤트 누락 시 실제 비눌림 상태로 휠을 정리한다.

### 검증

- 최신 균등 비율 교정: LobbyPlayerHooksCheck 164 assertions 및 LobbyUiReviewCheck 통과. 2/3/5/8/9/12개 목록의 모든 기준 칸에서 동일 각도·경계 판정을 검사했다. 최신 캡처는 equal-sectors/에 별도 보존했다.
- 사용자 직접 검증: G 홀드 후 다른 함정으로 이동·해제 선택, 중앙 해제 시 선택 유지, Esc 취소를 확인했다. 이어 w-t-main에 균등 비율 교정을 적용한 뒤 사용자가 화면 반영을 확인했다.
- S297 구현 공간: Unity 6000.3.22f1 컴파일, LobbyPlayerHooksCheck 143 assertions, LobbyUiDesignValidator 통과.
- 별도 기존 T/main 검증 공간에서 S315를 선별 결합: 복원 55개, hooks 143개, 실제 Host 1인 Bootstrap→온라인 로비→장비 HUD→임시 방 종료→메인 메뉴 회귀 통과.
- 위 과거 T/main 검증과 별도로 실제 UX/UI/dev와 동일한 Git tree 기준에 두 수정만 결합한 새 복사본에서 재검사를 완료했다. 복원 55개, hooks 143개, 디자인/시각 검사, Host 1인 온라인 회귀, Core/Network 428개가 통과했다. 상세와 초기 편집기 오류 처리 이력은 TARGET_QA.md를 참고한다.
- REVIEW.md와 checks.txt의 9/11 시각 표본·428개 테스트는 과거 증거이며 이번에 전부 재실행했다고 주장하지 않는다.
- 소스·문서의 staged diff --check 통과. 새 Unity 생성 meta의 빈 YAML 값 뒤 공백 경고는 원본을 보존한다. Scene/Prefab/패키지/다른 모듈 구현 변경 없음.

### 남은 검증·차이

- 실제 Host+Client 동시 입장·원격 역할/준비 변경·경기 복귀·5인 시작은 미검증이다.
- 위 직접 검증과 균등 비율 화면 반영은 사용자 확인 결과다. 임의 길이 목록의 실제 플레이 가독성과 Host+Client 검증까지 완료한 것으로 확대하지 않는다.
- Player 디버그 표시 겹침, 설정 버튼 기능 미연결, Figma 대비 포커스 외곽선 차이는 REVIEW.md에 명시했다.
- 결과 화면/복귀 버튼 구현 및 전체 경기 루프 완료를 이 MR이 대신하지 않는다.
- 사용자는 필요한 검증 후 일반 MR 생성을 선택했다. 검증 전 Draft MR을 먼저 만들지 않는다. 파일명의 DRAFT는 작성 중인 본문을 뜻하며 GitLab Draft 상태를 뜻하지 않는다. Jira는 모듈 병합·QA 전까지 진행 중으로 유지한다.

## 커밋 포함·제외

- 포함: 변경된 UI 소스 8개, 새 LobbyUiReviewCheck.cs 및 Unity 생성 meta, Icons/SOURCE.md, 새 PNG 11개와 meta, LobbyIconSilhouette.shader와 meta, MaterialIcons-LICENSE.txt와 meta.
- 포함: 이 디렉터리의 REVIEW.md, checks.txt, figma-ledger.json, 기존 검토용 PNG 20개, 최신 균등 비율 캡처 equal-sectors/, TARGET_QA.md, 이 MR 초안.
- 제외: 개인 지침/진행 문서, Unity Library/Logs/Temp, 원시 Unity 로그, 설정/폰트 자동 변경, 다른 작업공간 및 SSAFYE101/test.
- 폴더 전체를 무조건 추가하지 않는다. 실행 직전 목록을 다시 검토하고 지정 파일만 스테이징한다.

## 반영 순서

1. 사용자가 Task 커밋·push·일반 MR 생성·UX/UI/dev 병합을 승인했다. 위 범위만 반영한다.
2. UX/UI/dev 대상으로 이 초안의 MR을 생성한다. 기존 S297 기본 구현 MR에 이미 병합된 변경을 재설명하지 않고 후속 교정임을 표시한다.
3. S315와 두 MR의 실제 대상 결합 상태를 검증한 후 합의된 QA·병합 게이트를 판단한다.
4. 검증용 codex/S15P21E101-297-t-main-test는 UI 브랜치에 역병합하지 않는다.
