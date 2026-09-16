# 네 UI 연결 통합과 안내 겹침 보완 — 2026-09-16

> 공개 준비 후속: 사용자 승인으로 검증본을 `a3e2732dcaea957bc91f27160d310cef034c66c7`에 커밋했다. 열린 UI MR은 !382 하나이며 대상은 UX/UI/dev, 기존 소스는 codex/S15P21E101-362-trap-ui-promotion/1fec84003이다. 중복 MR 대신 이 MR을 갱신하기 위해 이전 소스 이력을 병합해 보존했다. 아래 ‘커밋/push 없음’은 검증 당시 기록이며 공개 준비 상태와 구분한다.

이력 결합 중 7개 add/add 충돌은 오전에 검증한 파일 원본으로 해결했다. 최종 UI123경로는 검증 명세의 Git blob 및 실제 파일 SHA256과 모두 일치한다. 병합으로 추가되는 것은 기존 MR의 과거 검증 문서/증거33경로이며 Core·Player·Network·Interaction·Scene·Prefab·패키지 변경은 없다. 따라서 제품 재검사 대신 검증 소스 동등성을 확인했다. S407 소비 변경은 후속으로 분리했다.

공개 증거에는 합성 캡처18장 전체, EditMode XML, 합성/G/S401 checks, 회귀 실행 기록과 소스·빌드 해시를 포함했다. G26장·S40148장 및 개별 회귀 캡처/원본 로그는 로컬에 보존하며 전부 저장소에 추가하지 않았다. 빌드 receipt의 committed=false는 빌드 생성 당시 사실로 유지한다. 스테이징 전체 공백 검사에는 Unity meta 빈 값의 끝 공백과 기존 Probe의 파일 끝 빈 줄이 남아 있어 ‘공백 경고 0’으로 보고하지 않는다. 검증본 보존을 위해 서식만 정리하지 않았다.

S397 진행 중 / 이재준. 사용자 승인으로 `C:/w397-ui-bindings`, `codex/S15P21E101-397-ui-bindings-integration`을 만들었다. 시작점은 원격 읽기로 일치 확인한 `origin/UX/UI/dev`의 `d21aea6df0a8b868e4b14d77c6841e23d65160c9`이다. 로컬 장기 UX/UI/dev는 더 오래된 70196a20d여서 사용하지 않았다. main은 d7078c848이며 UI 트리의 기준 차이는 없었다. fetch·T/main 역동기화·병합·커밋·push·MR 변경은 하지 않았다.

## 반영한 작업

이전 S397 읽기 리뷰에서 확정한 원천을 다시 해시 대조해 UI 관련 113경로만 결합했다. .meta와 Editor 검사 코드가 포함된 수치다.

| 묶음 | 원천 | 경로 수 | 연결 범위 |
| --- | --- | ---: | --- |
| S359 | C:/w359 | 18 | 일반 대상 중립 안내·실제 Interact 바인딩·한영·씬 수명 |
| S362/S401 소비 | C:/w397-main-promotion | 52 | 실제 G 휠/수량·미리보기·설치/회수 진행과 결과·작동 준비 표시 |
| S368 | C:/w368 | 21 | 도둑 일반 장비 보유·아이콘·잔탄. 돈보따리/동료/사용 가용성은 미제공 상태 유지 |
| S371 | C:/w371 | 22 | 국면·기본 역할 목표·집주인 탈출 목표·탈출 시작 공지 |

원천 해시: [source-manifest.json](ui_ux/S397_bindings_review/source-manifest.json). 다른 모듈 코드와 기존 Scene·Prefab·패키지를 결합하거나 수정하지 않았다. 기존 작업 사본·w-t-main·미추적 test를 건드리지 않았다.

## 두 안내 겹침 수정

- **중앙 안내:** 함정 취소·거절 등 Micro가 실제 표시되는 동안 같은 씬의 일반 Prompt만 가린다. 대상 정보는 계속 갱신되고 영역이 비면 최신 안내와 접근성 문구를 복원한다. 공급 Feed의 작업 상태나 입력 점유·권한은 바꾸지 않는다.
- **상단 공지:** 탈출 공지가 표시되는 동안 함정 완료 공지를 그 아래 12px 간격으로 배치한다. 두 문구·아이콘·패널·각자의 원래 표시 시간을 유지한다. 완료 결과를 대기열에서 재생하거나 탈출 전환을 재발행하지 않는다. 탈출 공지가 없으면 함정 공지는 기존 상단150 위치를 쓴다.
- 새 UI 내부 `HudFeedbackLayout`이 씬과 소유자별 표시 영역만 관리한다. 탈출→함정→일반 Prompt 순서로 같은 프레임에 배치하고, 비활성/파괴/씬 이동/씬 종료/실행 초기화 시 영역을 반납한다. 이 타입은 Player/Network/Interaction에 의존하지 않는다.
- 새로운 Figma 디자인이나 아이콘을 제작하지 않았다. 기존 승인 View/리소스를 재사용한 동시 배치 보완이며, 전체 승인 디자인과 모든 실제 경기 화면의 일치 완료를 의미하지 않는다.

## 검사 결과

| 검사 | 결과 | 범위 |
| --- | --- | --- |
| Unity 임포트·Editor 컴파일 | 성공 | Unity 6000.3.22f1. 최초 import의 Fusion 초기화 예외는 아래 별도 기록 |
| EditMode | **1,211/1,211**, 실패·스킵0 | 기존1,206 + 영역 소유/격리/배치/유효하지 않은 좌표 처리5 |
| 새로운 합성 검사 | **55/55·캡처18장**, 종료0 | 실제 Bootstrap Play→Lobby→기존 Game Main 오프라인 로드, 공개 Feed와 준비 조건 주입 |
| 기존 연결·표시 회귀 | **9종 모두 종료0** | 아래 세부 표. 기존 fixture를 현재 통합 사본에서 새로 실행 |
| G 휠 합성 입력 | **179/179·캡처26장**, 종료0 | 별도 RunInputBatch. G 유지·선택·중앙/ESC 취소·메뉴 포커스. 실제 장치·Host 승인 미검증 |
| Windows Development 빌드 | **Succeeded·errors=0·종료0** | 09-16 11:34 KST, C:/w397-ui-bindings-build-0916. 상태 주입용 GETOUT_UI 기호 없음 |

| 기존 검사 | 통과 항목 / 캡처 |
| --- | --- |
| S359 일반 안내 연결 | 54 / 18 |
| S362 함정 Loadout 연결 | 67 / 16 |
| S401 진행·결과 소비 | 42 / 48 |
| S368 도둑 일반 장비 연결 | 63 / 18 |
| S371 목표 연결 | 60 / 13 |
| S358 일반 안내 View | 534 / 60 |
| S361 함정 HUD View | 2,035 / 114 |
| S370 목표 View | 829 / 72 |
| S367 도둑 HUD View | 2,585 / 84 |

각 수치는 Editor fixture의 논리/표시 검사 항목이며 독립된 실제 경기 수가 아니다. S362 기본67 검사는 합성 입력을 끈 실행으로, 실제 G 입력 통과로 확대하지 않는다.

추가 합성 입력 결과는 [wheel-input/checks.txt](ui_ux/S397_bindings_review/wheel-input/checks.txt)에 있다. 새 공통 영역 코드와 검사까지 포함한 최종 UI 변경123경로의 blob/SHA256은 [verified-source.json](ui_ux/S397_bindings_review/verified-source.json)에 기록했다. 원천113경로보다 늘어난10경로는 일반 Prompt View 보완1, 영역 코드/meta2, 합성 검사/meta2, UI 전용 테스트 폴더meta/asmdef/meta/테스트/meta5다.

합성 검사는 집주인/도둑 표시, 공통 체력/잔탄/시계/목표/Prompt/메뉴를 함께 구성했다. 한영·1920×1080·1440×1080, 취소/거절→일반 대상, 완료와 탈출 공지, 만료·재활성·메뉴 점유·씬 종료 정리를 검사했다. 기존 개별 View 캡처와 달리 여러 HUD Canvas를 함께 렌더했다. **맵 카메라 합성이고 실제 Player 시점·방 생성·Host 승인·복제 검사는 아니다.**

대표 화면 직접 확인: 한국어 동시 공지1920, 영어 거절1440, 영어 도둑1440, 영어 메뉴1920. 두 공지와 중앙 안내가 가리지 않고 문구가 읽히는 것을 확인했다. 도둑의 Awaiting ownership/use status/objective information은 계약 미제공 표시이며 완성된 상세 상태로 세지 않는다.

- [합성 검사 결과](ui_ux/S397_bindings_review/composite/checks.txt)
- [EditMode XML](ui_ux/S397_bindings_review/editmode.xml)
- [기존 회귀 실행 기록](ui_ux/S397_bindings_review/regressions-r1.json)
- [재실행 스크립트](ui_ux/S397_bindings_review/run-regressions.ps1)
- [빌드 식별 정보·exe/UI DLL 등 SHA256](ui_ux/S397_bindings_review/build-receipt.json)
- [이 빌드 기준 팀 수동 검사표](UI_TEAM_BINDINGS_QA_0916.md)

빌드 폴더는 `C:/w397-ui-bindings-build-0916`이며 실행 파일은 그 안의 `GetOut.exe`이다. 전체 데이터 폴더와 함께 사용한다. 아직 미커밋 검증본으로, 기준 SHA만으로 식별하지 않고 소스123경로 명세와 DLL 해시를 함께 확인한다. exe SHA256은 `4E015F1B6628D598B2983A999F1004634C40DA3A9454DE9FA2F9542F0FA1318F`, UI DLL은 `17E9C28B90B9A16ECEC9461A84A8DA4DC0B46D826C6F5EA4ADE896820DC166A9`이다. 이 Windows 실행 파일의 실제 방 생성/경기 스모크는 이번에 실행하지 않았다.

![함정 완료와 탈출 시작 동시 표시](ui_ux/S397_bindings_review/composite/ko-notices-1920.png)

## 환경과 검증 제한

- 새 worktree의 최초 import에서 Fusion 자동 생성기가 이미 있는 PhotonAppSettings/NetworkProjectConfig를 생성하려는 예외2건이 발생했다. 이후 합성 실행에서는 재발하지 않았고 실행 오류 수집은0이었다. 환경 예외를 제품 검사 통과에 포함하거나 로그에서 삭제하지 않았다. 원본 `C:/w397-ui-bindings/import.log`에 보존했다.
- Editor 초기 검색은 새 worktree의 무시되는 UserSettings/Search.settings에서 비활성화했다. 테스트 설정 저장은 GETOUT_UI_PREFERENCES_TEST_PATH로 전용 파일에 격리했다.
- 검사·빌드 후 새 사본에서 Unity가 생성한 폰트 캐시4·렌더 설정2·프로젝트 설정6을 임시 폴더에 해시 검증 백업하고 시작 상태로 복원했다. 사용자 기존 변경의 되돌리기가 아니다. [12파일 전후 해시·백업 위치](ui_ux/S397_bindings_review/generated-restoration.json). 이후 UI123경로 SHA256은 검증 기록과123/123 일치했다. Addressables가 생성한 Windows.meta/link.xml/link.xml.meta는 별도 미추적 생성물로 남겨 제품 반영 후보에서 제외했다.
- 기존 맵의 큰 삼각형 및 Unity 종료/임시 할당 진단 로그는 별도 남는다. 이번에 다른 모듈·맵·패키지 수정으로 확대하지 않았다.
- 실제 Host/Client/5인, Client 시점 복귀, 회수 ClearHolder 예외, 실제 역할 교대/경기 종료/다음 경기 공급값 정리는 팀 수동 검증이다. 두 게임 창은 실행하지 않았다.
- MoneyBag·동료·범용 상호작용 상세·개인 상태/구조/관전·설정 지원 API, S407/S410/S415 통합 상태는 앞선 협업 체크리스트를 유지한다.

## S407 후속 계약 확인 — 기존 빌드 이후

Player 회신의 `0aefd7455f52a16335b23d4c298a2ea32e25c021`은 실제 원격 Player/Sound/dev `38c64f216cfd8c862499e4576c2ca3b41405f566`의 조상이다. 원격 객체만 `fetch --no-tags --no-write-fetch-head`로 조회했고 브랜치 참조·작업 트리·기존 검증 소스는 바꾸지 않았다. S397 진행 중/담당/통합 범위를 Jira에서 재확인했다.

InputFocus의 세 등급·새 Acquire·TryGetKind·요청자별 Release·강한 등급 우선·Changed(bool) 호환, Player InputFocusMask와 CollectInput 적용을 코드로 대조했다. **API 대기가 아니라 의존 코드 통합·UI 연결 대기**로 변경한다. 현재 HEAD/UI dev/main에는 해당 커밋이 없고 작업본 Core도 기존 두 인수 API다. 앞선 1,211/1,211·179/179와 11:34 빌드는 Overlay 검증 결과가 아니다.

적용할 UI 변경은 아래 한 곳이며 아직 제품 파일에 적용하지 않았다. 먼저 공급 의존 코드가 필요하다. 0aefd7455 자체는 선행 InputFocusKind/Player 변경 위의 후속 커밋이므로 단일 커밋만 가져오면 충분하다고 가정하지 않는다.

```diff
--- HomeownerTrapLoadoutRuntime.cs
+++ HomeownerTrapLoadoutRuntime.cs
@@
-            InputFocus.Acquire(_scene.Value, this);
+            InputFocus.Acquire(_scene.Value, this, InputFocusKind.Overlay);
```

G 로컬 Action·Esc 처리·권한·기존 메뉴 Modal은 유지한다. 금고 Panel 먼저 열림 시 휠 진입 거부, 중첩/해제와 Changed 전이 호환을 별도 검사한다. 공급자 75/75는 수신 보고이며 이 작업에서 재실행하지 않았다. 상세 계약/검사 조건은 [팀 검사표의 S407 후속](UI_TEAM_BINDINGS_QA_0916.md)에 기록했다. 문서만 변경해 기존 빌드 해시와 소스 명세는 유지한다.

## 남은 체크리스트

- [x] 새 UI 통합 사본 준비·네 묶음 결합
- [x] 중앙/상단 안내 겹침 보완·통합 EditMode·단일 실행 합성 캡처
- [x] 기존 연결/표시 회귀9종·G 합성 입력179·Windows 빌드와 소스/실행 파일 해시 기록
- [ ] 팀 실제 다중 참가자·Player 시점·종료/로비/다음 경기 검증
- [x] S407 확정 API·Player dev 포함 여부 코드 대조
- [ ] S407 선행 의존 통합·휠 Overlay 연결·관련 검사·빌드 갱신
- [ ] 미제공 계약·공급 수정 연결 및 승인된 공개/승격

코드와 오프라인 검증의 완료를 main 반영·실제 경기·전체 시각 일치 완료로 확대하지 않는다.
