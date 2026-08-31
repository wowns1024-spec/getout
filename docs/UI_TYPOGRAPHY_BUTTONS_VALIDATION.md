# 로비 타이포그래피·버튼 적용 검증 — Task 103

- 관련 Task: `S15P21E101-103`, Story: `S15P21E101-81`
- 작업일: 2026-08-31
- 작업 브랜치: `fix/S15P21E101-103-ui-type-buttons`
- 작업 공간: `C:/w103`, Unity 프로젝트: `C:/w103/SSAFYE101`
- 기준: `UX/UI/dev`에서 분기한 뒤 미병합 Task 102의 `cd037258`까지 fast-forward하여 폰트 기반을 포함했다. 기존 102번 작업 공간과 원격 브랜치는 수정하지 않았다.
- 상태: 구현·격리 UI 검증 완료. 구현 커밋 `d78f3ef5`를 원격 작업 브랜치에 푸시하고 [Draft MR !72](https://lab.ssafy.com/s15-metaverse-game-sub1/S15P21E101/-/merge_requests/72)를 `UX/UI/dev` 대상으로 생성했다. Task 102와 !70에 의존하므로 현재 MR에는 해당 선행 커밋도 포함된다. 모듈 dev/main 병합·네트워크 통합 QA는 미완료이며 Jira는 진행 중을 유지한다.

## 1. 반영 사항

### 화면별 글꼴과 글자 크기

| 적용 대상 | 토큰 |
| --- | --- |
| 메인 로고 | Display/XL — Black Han Sans 400, 64/72 |
| 주요 메인 메뉴 항목·참가 화면 제목 | Display/L — Black Han Sans 400, 44/52 |
| 패널·종료 Modal·카운트다운 제목 | Heading/M — Noto Sans KR 700, 32/40 |
| 일반 버튼·입력 Label·현재 희망 역할 | Label/L — Noto Sans KR 500, 22/28 |
| 설명·오류 원인·Toast | Body/M — Noto Sans KR 400, 18/28 |
| 참가자 상태·보조 안내 | Caption/S — Noto Sans KR 400, 16/22 |
| 함정 휠 중심 키 표시 | HUD Number/L — Noto Sans KR 700, 44/52 |

- 기존 카운트다운 숫자 160px는 `Countdown/Number 160/192`의 화면 전용 예외로 유지했다. 일반 7토큰과 구분하며 128px까지 자동 축소하던 동작은 제거했다.
- 일반 본문의 13/14px, 임의 20/24/28/36px과 자동 축소를 제거했다. 실제 400/500/700 폰트 파일을 연결하며 합성 Bold/Italic을 사용하지 않는다.
- TMP `lineSpacing`은 픽셀 행 높이가 아니라 em 백분율 보정값이다. 원본 폰트의 행 높이·point size·scale을 이용해 디자인 토큰에서 변환한다. 한 줄 영역은 폰트 ascender/descender까지 수용한다.
- 긴 영문은 컨테이너 확장 및 본문 줄바꿈으로 처리한다. 버튼은 한 줄을 유지한다.
- 방 이름·방장 이름·닉네임처럼 길이를 예측할 수 없는 외부 텍스트만 한 줄 말줄임을 허용한다. 사용자 이름의 Rich Text 해석은 차단한다. 역할·준비·무작위 배정 상태는 생략하지 않는다.
- 참가자 상태를 역할 / 방장·준비 / 무작위 배정의 최대 3행으로 분리했다. 실제 3D 머리 위 추적 연결은 기존 후속 범위이며 이 작업에서 변경하지 않는다.

### 버튼 계층과 입력 상태

- 일반 버튼: 높이 56, 최소 너비 160, 좌우 Padding 24, Label/L 고정. 같은 가로 행동 그룹은 동일 너비이며 한영 중 긴 문구도 들어가는 공통 너비를 확보했다.
- 큰 메인 Menu Item은 일반 버튼과 별도 취급한다. 주요 메뉴 3개는 투명 배경·큰 텍스트, 종료 진입은 중립 Secondary다.
- 계층은 Primary / Secondary / Text로 제한했다. 로비 설정은 Text, 복사·준비는 Secondary다. 기존 Accent의 상시 Yellow Fill을 제거했다.
- Danger는 최종 종료 확인에만 붙는 의미 변형이다. Error Fill·Ink Navy Label 및 Navy Focus Ring을 사용하고 장난 화살표는 표시하지 않는다.
- Hover: Yellow 화살표와 시각 Layer 위로 2px. Keyboard Focus: 독립 외곽 Ring. 두 상태가 동시에 존재할 수 있다.
- Pressed: 시각 Layer 아래로 2px, 화살표 숨김. 마우스 우클릭은 눌림으로 취급하지 않는다. 키보드 Submit도 눌림 피드백을 제공한다.
- Hover/Focus 120ms, Pressed 80ms, 기본 복귀 140ms. 현재 위치·투명도에서 새 상태로 전환하며 실제 버튼 입력 영역은 움직이지 않는다.
- Disabled: Surface / Border / Label을 각각 확정 중립색으로 바꾸며 장식·이동을 제거한다. `Button.interactable`뿐 아니라 부모 `CanvasGroup` 잠금도 반영한다.
- 종료 창은 마우스·Esc 진입 모두 취소에 Focus를 둔다. 배경 조작을 차단하고 탐색을 Modal 안으로 제한한다. 닫으면 종료 진입 버튼으로 Focus를 복원한다.
- 안내에 맞춰 Tab / Shift+Tab 탐색과 비활성 항목 건너뛰기를 연결했다. Enter의 참가 단축 동작은 코드 입력에 Focus가 있을 때만 처리하여 다른 버튼 Submit과 중복되지 않게 했다.
- 배경의 작전 메모와 선택한 함정 이름도 언어 변경을 따라간다.

## 2. 검증 환경과 결과

정식 프로젝트 버전은 `6000.3.22f1`이고 현재 설치된 검증 Editor는 `6000.3.20f1`이다. 원본 프로젝트 버전이나 패키지를 바꾸지 않고 아래 격리 환경에서 검사했다.

- 격리 프로젝트: `C:/CodexTemp/getout-ui-resource-check-20260831`
- 실제 Network/dev 계약 DLL을 참조한 `GetOut.UI` 및 `GetOut.UI.Editor` 분리 컴파일: 오류 0. 기존 `integrationNote` 미사용 경고 1건 유지.
- EditMode: 메뉴·참가·파티·종료 Modal·함정 휠·카운트다운·전환 대기, 7종 × 한영 14조합 통과.
- 고정 크기, 실제 글꼴/굵기, 합성 스타일 금지, 문구의 가로·세로 넘침, 버튼 한 줄·높이·최소 너비·Padding 검사 통과.
- PlayMode: 135건 통과. 실제 프레임에서 Hover/Focus 분리·공존, Pressed 이동, Disabled/CanvasGroup, 안전 Modal Focus, Tab 순서 및 비활성 건너뛰기를 검증했다.
- 같은 PlayMode에서 모든 참가 실패·방 생성 실패·요청 거절 조합, 시작 불가 사유, 긴 외부 이름, 무작위 역할, 코드 유지, 카운트다운 취소·전환 대기를 한국어/영어로 확인했다. 이는 계약 데이터를 UI에 주입한 검사이며 네트워크 접속 검사가 아니다.
- 최종 한영 화면 14장과 Hover/Focus 비교 2장, 총 16장 렌더링 완료. 상태 비교 캡처는 EditMode에서 표시 상태를 주입한 이미지이며 실제 입력 검증은 위 PlayMode 결과를 따른다.
- Task 102 리소스 검증도 재실행했다. 한영 글리프, TMP Settings/폰트 누락 차단, 스프라이트 누락 폴백 및 재생성 안전성 통과.

로그는 격리 프로젝트의 `103-first.log`, `103-layout.log`, `103-play.log`, `103-final.log`에 있다. PNG는 `103-menu-ko.png` 등의 이름으로 같은 폴더에 생성한다. 검증 중 생기는 TMP 동적 캐시 변경은 원본 저장소에 복사하지 않는다.

## 3. 재검증 방법

1. 의존 계약을 포함한 검증 환경에서 UI 변경과 폰트 리소스를 가져온다. 가능하면 정식 `6000.3.22f1`을 사용한다.
2. Play Mode를 종료하고 `GetOut > UI > Validate Typography and Buttons`를 실행한다. `LobbyUiTypographyValidator`는 임시 객체를 생성·제거하며 Scene을 저장하지 않는다.
3. 자동 PlayMode 검사 소스는 `tools/ui-qa/TypeButtonsPlayCheck.cs`에 보관했다. 격리 프로젝트의 `Assets/Editor`에 복사한다. UI·UI Editor·Network 계약 및 TMP/UGUI 어셈블리를 참조할 수 있어야 한다.
4. Unity를 `-batchmode -projectPath <격리 프로젝트> -executeMethod TypeButtonsPlayCheck.Begin -logFile <로그>`로 실행한다. **`-quit`은 넣지 않는다.** 검사가 Play Mode 진입/종료와 종료 코드를 직접 제어한다.
5. `[UI-103-PLAY] PASS`와 종료 코드 0을 확인한다. 테스트는 실제 접속을 시작하거나 원본 Scene·Prefab을 저장하지 않는다.
6. 수동 확인: 한영 전환 → 메뉴 → 방 코드 입력·붙여넣기·실패 → 파티 → 역할·준비 → 카운트다운·취소. 마우스로 다른 버튼을 Hover하면서 키보드 Focus Ring이 유지되는지 확인한다.

## 4. 보류 항목·변경하지 않은 범위

- `Lobby.unity`, 기존 Prefab, Network 계약·RPC·Scene 전환 코드, 패키지 및 ProjectSettings는 변경하지 않았다.
- OS 폰트 폴백을 되살리거나 폰트·스프라이트 원본을 재생성하지 않았다.
- Unity Localization 테이블로의 전체 이관, Figma 104 작업, 인게임 HUD/Result 화면은 이번 범위가 아니다. 기존 한영 바인딩 방식을 유지했다.
- Bootstrap 및 Network/main 의존성 반영 후 Host/Client 실제 접속·씬 전환·5인 통합 검증이 남는다. 정식 Editor/Windows 빌드 및 실제 해상도별 가독성 검증도 별도다.
- !70·!71·!72는 계속 병합 보류다. 103번 MR !72에는 102번 의존성이 명시되어 있으며 !70 반영 후 차이를 다시 확인한다. 이 문서는 병합 완료나 네트워크 통합 완료의 증거가 아니다.

## 5. Network main 승격 후 재검증 — 2026-08-31

### 원격 기준과 MR 상태

- `Network/main`: `8aff1c18`, 전체 `main`: `e1b4b4f0`. fetch 후 네트워크 브랜치가 전체 main의 조상임을 확인했다. 두 ref의 `Assets/Scripts/Network` 소스도 동일하다.
- `UX/UI/main`: `4c2bb85f`, `UX/UI/dev`: `23e1a053`. 최신 전체 main은 아직 UI 장기 브랜치에 동기화되지 않았다.
- UI 구현 검증 기준: `fix/S15P21E101-103-ui-type-buttons`의 `7ae944d2`.
- 전체 main과 UI 구현의 `git merge-tree --write-tree` 검사에서 충돌이 없었다. 트리: `114538cacf88f19f198e8a48219b65966434f7ad`. 실제 장기 브랜치를 병합한 것은 아니다.
- GitLab 화면에서 !70(102 → UI dev), !72(103 → UI dev), !71(UI dev → UI main)이 모두 Open / Draft이고 파이프라인은 0건임을 확인했다. !71의 다른 팀원 승인은 확인되지 않았다. GitLab의 `Approval is optional` 표시는 프로젝트 문서의 외부 리뷰 의무를 면제하지 않는다.

### 승격 소스 기반 제한 컴파일

- 전체 main에서 Network 소스와 Fusion Assemblies를 새로 추출했다. 이전 Network/dev DLL을 새 검증의 근거로 재사용하지 않았다.
- Network 런타임 소스 29개, UI 소스 7개, UI Editor 소스 6개를 순서대로 컴파일했다. 세 어셈블리 모두 오류 0건, 기존 `integrationNote` 경고 1건이다.
- 컴파일러는 설치된 Unity `6000.3.20f1`이며 Unity 엔진·패키지와 `Fusion.Unity` 참조는 기존 검증 캐시를 사용했다. Network 테스트 어셈블리는 이 검사에 포함하지 않았다. 전체 프로젝트 Import/Weaving·정식 Editor·Windows 빌드 통과를 의미하지 않는다.
- 검증 스크립트와 어셈블리별 로그: `C:/CodexTemp/ui-network-promotion-20260831/verify-compile.ps1`, `GetOut.Network.log`, `GetOut.UI.log`, `GetOut.UI.Editor.log`.
- C# 변경분의 공백 검사에는 문제가 없었다. 전체 diff의 공백 검사에는 Unity 직렬화 파일·원본 라이선스·Markdown 줄바꿈의 기존 공백 경고가 있어 이들을 임의 정리하지 않았다.

### 승격 계약 기반 UI 회귀 검사

- 기존 격리 프로젝트의 검증 의존성을 백업하고 새로 컴파일한 Network DLL 및 승격된 Fusion Assemblies로 교체한 뒤 `TypeButtonsPlayCheck.Begin`을 재실행했다.
- UI 런타임 소스 7개와 `LobbyUiTypographyValidator`가 원본 작업 브랜치와 동일함을 확인했다. 격리 환경의 기존 보조 Editor 도구에는 경로·참조 차이가 있어, 전체 원본 Editor 환경과 동일하다고 간주하지 않는다.
- 로그에서 `[UI-103-PLAY] PASS: 135건`을 확인했다. Hover/Focus/Pressed/Disabled, Modal·Tab, 한영 계약 오류·역할·카운트다운 검사가 통과했다. 로그: `C:/CodexTemp/ui-network-promotion-20260831/play.log`.
- UI에 계약 데이터를 주입한 회귀 검사이며 실제 Runner 접속·NetworkBehaviour Weaving·Host/Client 동기화 검사는 아니다. TMP 동적 캐시 등 격리 프로젝트 변경을 저장소로 복사하지 않았다.

### 아직 충족하지 못한 병합 조건

1. `전체 main → UX/UI/main → UX/UI/dev` 의존성 동기화가 필요하다. 장기 브랜치에 직접 push하거나 Network/dev를 임의 병합하지 않는다.
2. 프로젝트 지정 버전은 `6000.3.22f1`이며 이 PC에는 해당 버전이 없다. 지정 버전의 전체 통합 컴파일·필요한 Windows 빌드는 미실행이다.
3. 최신 전체 main에 Bootstrap 씬이 없다. `BootstrapSceneLoader.cs`도 아직 어느 씬에도 붙어 있지 않다고 명시한다. `EditorBuildSettings.asset`에는 `GAME.unity` 한 개만 있어 Bootstrap(0) → Lobby(1) → GAME(2) 연결을 검증할 수 없다. UI 작업에서 팀장 소유 Bootstrap·기존 Scene/Prefab·빌드 목록을 임의로 수정하지 않았다.
4. 실제 Host 방 생성·Client 참가·역할/준비·카운트다운·씬 전환·접속 종료 경로를 검증해야 한다. 다른 네트워크 브랜치의 예행연습 결과는 현재 UI 통합본의 테스트 결과로 대체하지 않는다.
5. !70 → !72 반영 후 !71의 변경 범위를 다시 확인하고 작성자 외 팀원의 리뷰·승인을 받아야 한다. 조건을 충족하기 전 Draft 해제·자동 병합·병합·Jira 완료 처리를 하지 않는다.

판정: **Network 미승격 조건은 해소되었으나, UI 장기 브랜치 의존성 반영 및 최종 통합 검증은 미완료다.**
