# S315 로비 초기 화면 복원 MR 초안

작성 기준: 2026-09-12. 사용자가 Task 커밋·push·일반 MR 생성·UX/UI/dev 병합을 승인했다. 실제 커밋·MR·병합 결과는 GitLab과 Jira에 기록한다. UX/UI/main 및 전체 main 승격은 이번 범위가 아니다.

## 전달 정보

- Source: fix/S15P21E101-315-lobby-return-state
- Target: UX/UI/dev
- Story: S15P21E101-81
- Task: S15P21E101-315
- 권장 제목: [S15P21E101-81][S15P21E101-315] 파티 로비 복귀 시 세션 현재값으로 화면 복원
- 커밋 메시지: [S15P21E101-315] fix: [UI] 로비 복귀 초기 화면을 세션 현재값으로 복원

## MR 본문

### 배경·수정

Network S259 복귀로 Lobby 씬의 UI가 새로 만들어질 때 LobbyEntered가 다시 발생하지 않아 메인 메뉴에 남을 수 있다.

LobbyNetworkBinder.BindSession에서 기존 세 현재값 반영 마지막에 IsInLobby를 확인하고 기존 HandleLobbyEntered를 호출한다. 런타임 변경은 주석·빈 줄을 포함한 세 줄이다.

- true이면 새 이벤트 없이 PartyLobby로 전환하며 과거 이탈 보류/안내 저장소를 정리한다.
- false이면 최초 메인 메뉴와 SelfLeft/HostLeft/NetworkError 안내 경로를 유지한다.
- Lobby 데이터가 아직 null인 것은 정상 순서로 취급한다. 화면 전환과 별개로 기존 LobbyAvailable/현재값 조회가 데이터를 채운다.
- 임의 대기 시간, 중복 이벤트, 새 Network 계약을 추가하지 않는다.

### 검증

- S315 단독: Unity 6000.3.22f1 컴파일, 교정된 오프라인 PlayMode 복원 55 assertions, 기존 Bootstrap PlayMode ENTRY/FOCUS/최종 검사 통과.
- 초기 true/false, 과거 안내 제거·실제 안내 보존·한 번 소비, 지연 데이터, 본인 관점/방 코드 라벨, 반복 가용 이벤트, 구독 해제·UI 재생성 및 정상 진입 이벤트를 검사한다.
- 최초 EditMode 로그의 55개 PASS 앞에 ShouldRunBehaviour() Assert가 있어 그 성공 판정은 철회했다. 런타임 코드를 우회하지 않고 검사 자체를 PlayMode로 교정해 재실행했다. 최종 로그는 ui315-return-playmode.log다.
- S297 선별 결합 테스트 공간: 복원 55개, hooks 143개, Host 1인 온라인 입장·HUD·나가기·메뉴 복귀 통과. 실제 UX/UI/dev 병합 결과나 Host+Client 경기 복귀 실측은 아니다.
- git diff --check 통과. 검사 전후 설정·폰트 48개 SHA-256 일치.
- 이후 실제 UX/UI/dev와 동일한 Git tree 기준에 두 수정만 결합한 새 복사본에서 복원 55개, hooks 143개, 디자인/시각 검사, Host 1인 온라인 회귀, Core/Network 428개를 재검사해 통과했다. 상세와 최초 편집기 검색 오류의 실패·재실행 이력은 UI_S297_S315_TARGET_QA.md를 참고한다.

### 범위·남은 검증

- Scene/Prefab/패키지/Network/Player/Interaction 코드 변경 없음.
- S297 후속 소스·에셋은 별도 MR이며 이 브랜치에 덮어쓰지 않았다.
- 실제 Host+Client의 경기 종료→같은 파티 로비 복귀는 미검증이다. 오프라인 검사에서 주입한 두 관점을 실제 2피어 실측으로 취급하지 않는다.
- 실제 복귀에서 방 코드/방장/참가자/희망 역할 유지, 준비 초기화, 커서·카메라와 종료 안내를 확인해야 한다.
- 결과 화면·Host 복귀 버튼 구현 및 첫 경기→전체 결과→복귀→다음 경기 검증은 별도다.
- 사용자는 필요한 검증 후 일반 MR 생성을 선택했다. 검증 전 Draft MR을 먼저 만들지 않는다. 파일명의 DRAFT는 작성 중인 본문을 뜻하며 GitLab Draft 상태를 뜻하지 않는다. Jira는 모듈 병합·QA 전까지 진행 중으로 유지한다.

## 커밋 포함 파일

1. SSAFYE101/Assets/Scripts/UI/LobbyNetworkBinder.cs
2. SSAFYE101/Assets/Scripts/UI/Editor/LobbyReturnStateCheck.cs
3. SSAFYE101/Assets/Scripts/UI/Editor/LobbyReturnStateCheck.cs.meta
4. docs/UI_LOBBY_RETURN_STATE_S315.md
5. docs/UI_LOBBY_RETURN_STATE_S315_MR_DRAFT.md
6. docs/UI_S297_S315_TARGET_QA.md

개인 지침/진행 문서, 원시 로그, Library/설정/폰트 자동 변경, S297 소스 및 검증 공간은 포함하지 않는다.
