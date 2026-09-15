# S362 최신 main 통합 · 6종 실입력 검증 (2026-09-15)

관련 Task: S15P21E101-362, S15P21E101-397. 기능 MR !382는 Draft다.

## 통합 기준

- 전체 main `0e1c462983d37be7f12129f5b176f90069132ac9` → 동기화 MR !386 → UX/UI/main·dev `d21aea6df` → 기능 브랜치 `3f16a9a44`.
- 기능 브랜치: `codex/S15P21E101-362-trap-ui-promotion`, 작업 사본 `C:/w397-main-promotion`.
- 공식 동기화 후 소스 tree `ece23db5d5039a0ae940201cc4d536b7b06fec00`가 사전에 검사한 병합 후보와 일치한다.
- T/main을 UI에 역병합하지 않았다. main 자체에 이번 S362 기능을 승격한 것은 아니다.
- 최신 main 후보의 EditMode 1,206/1,206, 오프라인 입력 179건/26장, 미리보기 185건/38장 통과.
- Windows 전용 검증 빌드 `C:/w397-main-0e1c-peer-build/GetOutTrapProbe.exe`: Succeeded, errors=0.
  이 실행물에는 명시적인 개발 검증 기호와 관찰기가 포함된다. 배포용 빌드로 전달하지 않는다.

## 실제 실행과 입력

Bootstrap → 실제 방 생성·참가 → 역할·준비 버튼 → 시작 버튼을 기존 개발 하네스로 호출했다.
Fusion Host 1 + Client 4는 각각 별도 프로세스다. Host와 Client 1은 1280×720 렌더,
Client 2~4는 headless이므로 5개 화면을 시각 검증했다고 해석하지 않는다.
실행 기록: `C:/w397-main-promotion-review/main-0e1c/live-clean`.

- 사용자가 물리 G와 마우스로 레고·바나나·슬라임·주먹 기계·바닥 붕괴·밀가루 포대를 각각 선택했다.
- 종류별 요청 1회, 총 6회. Host StateAuthority의 HeldTrapKind와 UI 확정 선택이 6종 모두 일치했다.
- 각 선택 후 총 재고 24개 유지, 휠 닫힘, 자기 InputFocus 반환, Player 커서 Locked를 확인했다. 설치 검사는 아니다.
- 추가 취소에서 G=True·Esc=True 상태로 휠이 닫히고 메뉴=False, 요청 6회 유지, 커서 Locked를 기록했다.
  사용자도 취소 시 메뉴가 열리지 않았다고 확인했다. 최초 취소 시도는 G를 먼저 놓은 뒤 메뉴를 연 순서라 별도로 제외했다.
- 최종 밀가루 선택은 Host 및 4개 Client의 집주인 릴레이에서 확인했다.
- 도둑 Client의 공개 UI 통로 함정 선택 요청은 `Input:3 (NoTrapCarried)`로 거절되고 선택 None·수량 0을 유지했다.
  이는 하네스가 요청 통로를 호출한 거절 검사이며, 도둑 UI 버튼이나 물리 G 입력 검사가 아니다.
- Host의 G 성공을 비-Host 집주인의 RPC 성공 검증으로 확대하지 않는다.

[입력·확정 선택·취소 기록](ui_ux/S362_main_0e1c_live/input-summary.json)

![실제 Host 6종 휠](ui_ux/S362_main_0e1c_live/host-six-wheel.png)

![실제 Client 체력·장비 HUD](ui_ux/S362_main_0e1c_live/client-hud.png)

## 검증 환경 오류 및 수명 기록

첫 `live-visible` 실행은 GETOUT_UI_PREFERENCES_TEST_PATH 누락으로 프로세스별 시작 예외가 있었다.
관찰기 등록 전 예외여서 관찰기의 errorCount=0만으로는 발견되지 않았다. 첫 실행의 오류·캡처를 보존했다.
각 피어에 별도 preferences 파일 경로를 지정한 `live-clean`으로 재실행했다. 사용자 실제 설정 파일은 사용하지 않는다.

첫 실행에서도 종료 → Host 공개 ReturnPartyToLobby → 로비 → 시작 버튼 → 두 번째 경기의 5피어 준비,
HUD 파괴·재생성, 구독 1→0→1과 함정 원반 억제 반환을 관찰했다. 정상 설정 실행의 결과는 아래에 별도 확정한다.
Fusion 씬 핸들은 로비와 경기 사이 재사용되므로 핸들 변경만으로 새 수명 여부를 판단하지 않는다.
로비에서도 새 Player가 체력 100을 게시할 수 있어 피드가 존재한다는 사실만으로 이전 값 누수라고 판단하지 않는다.

정상 설정 `live-clean`의 실제 수명 검증도 **5/5 통과**했다.

- 자연 시간 종료 후 Client의 ReturnPartyToLobby 요청은 거절, Host 요청은 수락됐다.
  공개 API 호출 검증이며 결과 화면 버튼 검증은 아니다.
- 5피어 모두 기존 체력 Runtime 파괴, Changed·Cleared 소비자 구독 0, 이전 게시자 Cleared 이벤트를 확인했다.
- 집주인 함정 Runtime 파괴와 원반 억제 반환을 확인했다.
- 두 번째 경기에서 5피어 모두 IsMatchPhaseReady=True, 새 체력 Runtime 1개와 Changed·Cleared 구독 각 1개,
  체력 100을 확인했다. 집주인 함정 Runtime 1개·수량 24, 도둑 함정 Runtime 0개다.
- 첫 경기와 두 번째 경기의 Runtime 인스턴스 ID는 각 프로세스 안에서 달랐다.
- 정상 설정 실행의 시작 로그 예외 및 관찰기 오류는 5개 프로세스 모두 0건이다.
- 검증용 프로세스에 정상 종료 요청을 보내고 기록기를 종료했다.

[수명 검사 5피어](ui_ux/S362_main_0e1c_live/lifecycle-summary.json) ·
[오류 기록](ui_ux/S362_main_0e1c_live/error-summary.json)

![두 번째 경기 Client HUD](ui_ux/S362_main_0e1c_live/client-second-match.png)

## 남은 체크리스트

- [x] 최신 main 공식 동기화 및 기존 검사 통과
- [x] Host 집주인 6종 물리 G·확정 선택·Esc 취소·커서 복귀
- [x] 정상 설정 실행의 종료·로비·두 번째 경기 수명 기록 확정
- [x] 비-Host 집주인의 물리 G→Host 승인 성공 검증 — [후속 실제 검증](UI_S362_CLIENT_HOMEOWNER_0915.md)
- [ ] 주먹·밀가루 전체 감지 형상 계약 및 표시
- [ ] S401 설치·회수·완료·작동 준비 UI 소비
- [ ] 남은 조건 검증 및 팀원 리뷰 후 !382·UI 안정화·main 승격

이 문서는 승인 시안 전체 일치, 모든 화면비·언어의 실제 피어 검증, 신규 함정 설치 검증 완료를 의미하지 않는다.
Player 디버그 표시 겹침·밝은 배경 대비 등 기존 시각 차이도 별도 남아 있다.
