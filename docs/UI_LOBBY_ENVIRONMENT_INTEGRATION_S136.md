# S136 — Demo 환경의 UI 로비 통합

- Task: S15P21E101-136 / Story: S15P21E101-81
- 날짜: 2026-09-08
- 작업공간: `C:/w136`
- 브랜치: `feat/S15P21E101-136-lobby-environment`
- 기준: `e4d29c8015cfa821b61b6694a0819ffc3f4c218d`
- Unity: `6000.3.22f1`
- 상태: 환경·스폰 정적 조립 완료. 2026-09-10 의존성 결합 검증 브랜치에서 2인·5인 Network 로비 회귀 검증 통과. 자동 스폰·실제 아바타 입력은 보류하며 MR·Jira 완료가 아님.

## 확정된 전달 기준

사용자가 Leveldesign 회신을 전달하여 로비 씬 소유자는 UI이며, `Assets/Asset/BackgroundProp/Hayq Art/GrantStadium/Scenes/Demo.unity` **원본**을 사용한다고 확인했다. Demo는 Prefab이 아니라 씬이다. MR !205의 별도 로비 씬에서 추가 수정분을 가져오지 않는다.

정본은 `Assets/Scenes/UI/Lobby.unity`다. 기존 빌드 목록 `Bootstrap(0) → UI/Lobby(1) → LevelDesign/Game Main(2)`을 유지한다. 이름이 같은 씬을 새로 등록하거나 Demo를 실행용 로비로 대체하지 않는다.

## 반영 내용

1. Demo의 5개 루트(Main Camera, Directional Light, GrantStadium, Terrain, PP_Demo)를 UI 씬의 `LobbyEnvironment_Demo` 아래에 원래 월드 좌표·크기로 조립했다. Demo 파일·외부 원본 Prefab/Material/TerrainData는 저장하거나 수정하지 않는다.
2. UI 원본 Prefab과 기존 씬의 UI 인스턴스를 보존했다. 환경 카메라 참조만 UI 씬 인스턴스에 오버라이드한다.
3. `LobbyUiController.sceneEnvironmentCamera`가 지정된 경우에만 불투명한 2D 배경을 생략한다. UI Prefab 단독 사용과 기존 `LobbyUiViewFactory.Build(Transform)` 호출은 2D 배경을 유지한다.
4. Demo 카메라 하나를 `LobbyEnvironmentCamera`로 사용한다. 별도 카메라/AudioListener를 추가하지 않는다. 실제 아바타 스폰 후 카메라 전환 정책은 아직 연결하지 않았다.
5. 축구장 중앙에 단수형 `GetOut.Network.PlayerSpawnPoint` 5개를 배치했다. 모두 `Role=Any`, `Order=0..4`다. 본게임의 집주인/도둑 역할별 배치와 구분한다.

| Order | 월드 X | 월드 Y | 월드 Z |
| --- | --- | --- | --- |
| 0 | 1820.808 | 2.877 | 1822.007 |
| 1 | 1823.808 | 2.876 | 1822.007 |
| 2 | 1826.808 | 2.876 | 1822.007 |
| 3 | 1829.808 | 2.876 | 1822.007 |
| 4 | 1832.808 | 2.877 | 1822.007 |

위치는 안전한 초기 배치안이며 5인 플레이 배치 승인과 구분한다. 현재 공급된 `Assets/Scripts/Player/Capsule.prefab`의 CharacterController 크기(높이 2, 반지름 0.5, 중심 0)를 읽어 바닥에서 몸체 하단까지 0.15m 여유를 둔다. 실제 지지 표면은 `SM_Football_Field`, 바닥 높이는 약 1.726m다. TerrainCollider 존재만으로 스타디움 모든 동선의 안전을 주장하지 않는다.

## 실행한 검증

- 정식 Unity 버전에서 전체 초기 임포트 및 코드 컴파일 성공.
- Terrain 1개, Collider 551개(트리거 포함), Camera 1개, AudioListener 1개 확인.
- UI Controller/Binder/IntegrationSlot 참조 및 금지된 Network 런타임 오브젝트 없음 검사 통과.
- 스폰 5개 역할·고유 순서·바닥 Raycast·기울기·플레이어 크기 Capsule 겹침·지점 간 여유 검사 통과.
- 잘못된 Order 중복, 역할 불일치, 바닥 없는 좌표, 몸체 장애물의 거절 4건과 원래 상태 복귀 통과.
- 기존 UI 리소스 구성 및 한영 7개 화면/오버레이(14조합)의 글꼴·크기·줄바꿈·버튼 검사 통과.
- 로비 단독 Local Preview PlayMode에서 메인 한글/파티 한글/파티 영어 표본 생성, 카메라·리스너 각각 1개, 2D 배경 생략, 활성 UI 타이포그래피 검사 통과. 버튼 이벤트를 프로그램으로 호출한 검사이며 실제 클릭/키보드 검사가 아니다.
- `BootstrapLobbySmokeCheck.RunBatch` 통과: Bootstrap에서 로비 진입, 영구 서비스 1개, 세션 준비, 바인더 연결/Preview 해제, UI Canvas/입력 모듈, 메뉴 버튼 활성과 포커스 회귀 검사. 온라인 방 생성 메서드는 호출하지 않았다.
- [메인 한글](ui_ux/S136_MainMenu_KO.png), [파티 한글](ui_ux/S136_PartyLobby_KO.png), [파티 영어](ui_ux/S136_PartyLobby_EN.png). 캡처 중에만 Canvas를 ScreenSpaceCamera로 전환해 1920×1080 RenderTexture로 렌더한 뒤 원래 Overlay 모드로 복구했다. 배치 Game View는 640×480이므로 실제 1920×1080 창/Overlay 전체 QA 완료로 주장하지 않는다.
- 수치 기록: [정적 검사 JSON](ui_ux/S136_Lobby_Environment_Validation.json).

첫 Inspector 실행은 조사 후 빈 배치 씬 구성 복원에서 실패했다. 빈 구성을 별도로 복원하도록 수정했으며 이후 조립/회귀 검사 실행은 종료 코드 0이었다. 씬 검사 오류와 배치 도구 오류를 구분한다.

첫 PlayMode 검사는 배치 환경에서 일반 ScreenCapture 파일이 생성되지 않아 시간 제한으로 실패했다. RenderTexture 캡처로 보완한 재실행은 통과했다. 첫 렌더의 셰이더 준비 지연을 피하기 위해 저장하지 않는 예열 렌더와 컴파일 대기를 추가했다. 이 결과는 최종 아트/조명/카메라 구도 승인이나 전체 경기장 충돌 QA가 아니다.

로그는 작업공간 루트의 `unity-s136-import.log`, `unity-s136-integrate.log`, `unity-s136-regression.log`, `unity-s136-preview-final.log`, `unity-s136-bootstrap.log`에 남겼다(로컬 검증 로그, Git 제외). 검증 중 자동 생성된 TMP 동적 글리프 캐시와 무관한 Unity 설정 직렬화는 초기 기준으로 복구하여 변경에 포함하지 않았다. UI 씬의 Unity 생성 빈 값 뒤 공백만 정규화했다.

## 자동 스폰을 아직 켜지 않은 이유

`Assets/Scenes/Bootstrap.unity`의 `spawnPlayersInLobby=false`를 유지한다. 바닥 조건은 해결했지만 다음 조건이 남아 있다.

- 현재 PlayerInputAdapter는 입력 Action을 읽어 공급하며, 해당 클래스에서 `LobbyPermissions.CanMove/CanShoot/CanPlaceTrap` 소비를 확인하지 못했다. 대기 이동 허용·카운트다운 잠금·사격/함정 제한을 실제 권한 경로에서 검증해야 한다.
- PlayerLookController는 로컬 아바타 Spawned와 마우스 왼쪽 클릭 시 커서를 잠근다. 로비 버튼/모달과 시점 조작의 우선권을 Player 담당과 맞춰야 한다.
- 아바타 카메라로 넘길 때 로비 카메라·AudioListener 중복을 막고, 로비 이탈/복귀 시 안전하게 되돌리는 계약이 필요하다.
- 현재 UI 참가자 상태 표시는 고정 화면 좌표의 표본이다. 실제 아바타 머리 위 월드 앵커 연결을 완료한 것으로 간주하지 않는다.
- Host+Client 낙하/이동/입력 잠금, 최종 5인 스폰, 로비→게임→로비 복귀, 실제 렌더 성능·화면비 검증은 미실행이다.

Player/Network 런타임 또는 원본 아바타 Prefab 수정으로 범위를 넓히지 않았다. 해당 소유자의 입력·카메라 계약 확인 후 통합 검증을 이어간다. S136의 이동만 허용하는 단계적 검증 범위를 최종 로비 장비 정책으로 바꾸지 않는다.

## 2026-09-10 멀티플레이 회귀 검증

- 정식 S136 기능 브랜치에서 정적 환경 묶음을 `7465869f6`으로 커밋하고 최신 `UX/UI/dev`를 병합했다. 병합 후 `LobbyEnvironmentIntegrator.RunRegressionChecks`를 다시 실행해 정적 환경·스폰·UI·빌드 순서, 한영 7개 화면, Negative 4종 및 정상 상태 복귀가 모두 통과했다.
- 실제 Network 실행은 Player 의존성을 시험용으로 합친 `codex/S15P21E101-136-player-hooks-check`의 `45870391e`에서 수행했다. 이 커밋은 공식 `UX/UI/dev` 또는 전체 `main`에 병합된 상태가 아니다.
- `LobbyPlayerHooksCheck.RunBatch`: 입력 Focus·환경 카메라·AudioListener·모달·Radial·Countdown·비활성/파괴 수명주기 33개 Assertion 통과.
- Windows 로비 전용 Development 빌드: 성공, 오류 0, 경고 4.
- 2인 Host 선이탈: 접속, 역할, 준비·취소·재준비, Host `SelfLeft`, Client `HostLeft`, 메뉴 복구, 새 방 생성·재이탈 통과.
- 5인 Client 선이탈 후 Host 종료: 참가자 명부·희망 역할·준비 상태 동기화, Client `SelfLeft`, 남은 Client `HostLeft`, 메뉴 복구, 재입장까지 10개 Checkpoint 통과.
- 5인 Host 선이탈: 남은 Client 4명 전원의 `HostLeft`, 메뉴 복구, 재입장 통과.
- 실행 결과는 `C:/CodexTemp/s136-multiplayer-20260910-r1/`에 보존했다. 빌드와 로그는 로컬 검증 산출물이며 Git에 포함하지 않는다.

이번 자동 피어 검사는 `spawnPlayersInLobby=false`를 유지하므로 Network 아바타의 낙하·이동·시점 입력을 실행하지 않는다. 환경이 포함된 로비에서 생성·참가·준비·이탈·UI 복구가 회귀하지 않았다는 증거다. 실제 아바타 2인·5인 스폰, 키보드·마우스 입력, 카메라 소유권, 로비→게임→로비 복귀는 여전히 별도 검증이 필요하다.

## 재검증 방법

Unity Editor 메뉴:

- `GetOut/UI/Inspect Lobby Demo`: 원본 환경의 읽기 전용 조사.
- `GetOut/UI/Integrate Approved Lobby Demo`: 초기 1회 조립. 이미 환경이 있으면 덮어쓰지 않고 거절.
- `GetOut/UI/Validate Lobby Environment`: 현재 씬의 정적 검사.

배치 실행 메서드:

- `GetOut.UI.Editor.LobbyEnvironmentIntegrator.RunRegressionChecks`: 환경 및 기존 UI 회귀 검사. `-batchmode -nographics -quit` 사용.
- `GetOut.UI.Editor.LobbyEnvironmentPreviewCheck.RunBatch`: GPU 사용 로비 단독 PlayMode 검사. `-batchmode` 사용, `-nographics/-quit` 제외. 온라인 방이나 Network 아바타를 만들지 않는다.

기존 `Rebuild Lobby Scene` 메뉴는 정적 UI 생성용으로 씬과 Prefab을 재생성하므로 이 통합 씬에 사용하지 않는다. 본 작업에서는 호출하지 않았다.
