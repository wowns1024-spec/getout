# S297·S315 실제 UI 대상 기준 QA — 2026-09-12

## 후속 확인·병합 승인

- 아래 결합 검사 이후, 사용자가 G 홀드 선택·중앙 해제 시 선택 유지·Esc 취소를 직접 확인했다.
- 추가 요청한 균등 휠 교정(360°/N, 3종 각 120°)은 w297에서 hooks 164개 및 시각 검사를 통과했다. w-t-main에도 적용했고 사용자가 화면 반영을 확인했다.
- 사용자가 두 Task의 일반 MR 생성과 UX/UI/dev 병합을 승인했다. 아래 '일반 MR 전 남은 직접 확인'은 후속 확인 이전의 이력이다.
- 실제 Host+Client 경기 종료·복귀·다음 경기 시작과 임의 길이 목록의 플레이 가독성은 여전히 별도 검증이다. 모듈 main/전체 main 승격 및 알파 완료를 뜻하지 않는다.

## 기준과 구성

- fetch 후 UX/UI/dev: cc6449ea1218b8d2c13d2443f3be54e505d2f36c.
- S297 HEAD a4df6ab38621db44d2adba9d83e7927098479906와 대상 UX/UI/dev의 Git tree가 모두 4dee4abce4ada3d90963983cee9381097de6290b로 동일함을 확인했다.
- 새 독립 검증 복사본 C:/ui297-315-verify/SSAFYE101을 준비했다. 이 동일한 기준의 S297 소스·에셋·설정에 해당 Task의 미커밋 교정과 S315 바인더 세 줄/Editor 검사를 결합했다.
- T/main 검증 공간, 다른 모듈의 최신 dev, 다른 테스트 폴더는 가져오지 않았다. Library는 가져오기 속도용 캐시이며 코드 원천이 아니다.
- 복사 후 추적 소스·패키지 672개를 SHA-256 대조했다. S297 원천과 다른 파일은 의도한 S315 결합 바인더뿐이다.
- Git merge commit을 만든 것은 아니지만, 실제 대상 기준에 두 Task의 소스 변경을 적용한 결합 구성이다. 두 Task 원천 작업 공간의 런타임 코드는 변경하지 않았다.

## 새로 실행한 검사

Unity 6000.3.22f1, 위 새 복사본에서 실행했다.

| 검사 | 결과 |
| --- | --- |
| LobbyReturnStateCheck | 오프라인 PlayMode 55 assertions PASS |
| LobbyPlayerHooksCheck | 143 assertions PASS |
| LobbyUiDesignValidator | PASS |
| LobbyUiReviewCheck | 한영 Typography·휠 기하·아이콘·화면비 검사 및 캡처 PASS |
| BootstrapLobbySmokeCheck.RunHostBatch | ENTRY / FOCUS / HOST DATA / S297 / HOST LEAVE / 최종 PASS |
| Core/Network EditMode | 428/428 PASS, 실패·건너뜀 0 |

- 첫 실행 return.log는 UnityEditor.Search.SearchDatabase.IndexationOnStartup 경로의 ArgumentOutOfRangeException을 포착해 실패 처리했다. 초기화 뒤 새 프로세스로 재실행한 return-final.log는 정상 통과했다. 오류를 무시하는 예외 필터나 런타임 우회 코드를 넣지 않았다.
- 최종 검사 묶음의 프로세스 종료 코드는 모두 0이었다. 최종 로그의 FAIL / Assertion failed / C# 오류 / Exception 표시는 발견되지 않았다.
- 새 offline-wheel-ko.png와 offline-4x3-en.png를 직접 확인했다. 역할/수량/휠/영문 줄바꿈 표시를 확인했으며 승인 Figma의 픽셀 완전 일치를 선언하지 않는다.
- 실제 온라인 검사는 Host 1인이다. 임시 방은 HOST LEAVE PASS로 종료 확인했다.

## 증거 위치

C:/ui297-315-verify 아래:

- return.log: 첫 편집기 초기화 실패 보존.
- return-final.log / hooks.log / design.log / visual.log / host.log: 최종 검사.
- editmode.xml / editmode.log: 428개 테스트.
- docs/ui_ux/S297_review: 새 화면비·한영 시각 표본.
- manual.log: 이후 직접 조작 확인용 편집기 로그. 자동 검사 성공 근거와 혼합하지 않는다.

## 일반 MR 전 남은 직접 확인

사용자는 검증 뒤 일반 MR 생성을 선택했으며 Draft MR 선생성을 하지 않는다.

S297 G 홀드 동작은 짧은 키 입력이나 메서드 주입으로 대체하지 않는다. 현재 computer-use API에는 키 누름 유지와 해제를 분리하는 기능이 없어 사용자 직접 조작으로 다음을 확인해야 한다.

1. Bootstrap Play → 방 만들기 → 필요하면 Esc로 UI 조작 모드. G를 2~3초 누르고 있어도 휠이 계속 열려 있는지 확인.
2. 누른 채 바나나/슬라임 조각으로 이동한 뒤 G를 놓으면 휠이 닫히고 우측 선택 HUD가 해당 함정과 실제 수량으로 바뀌는지 확인.
3. 다른 함정이 선택된 상태에서 다시 열어 중앙으로 이동 후 놓으면 선택이 유지되는지, G를 누른 중 Esc를 누르면 취소되는지 확인.
4. 역할 전환·준비/해제·나가기 버튼의 동작과 메뉴 복귀를 확인한 뒤 Play 종료.

실제 Host+Client 경기 복귀/5인 시작은 별도 통합 검증으로 남긴다. S315 완료 기준은 해당 실측 여부를 별도로 기록하도록 명시하며 결과 화면/Host 복귀 버튼은 이 Task 범위가 아니다. 결과 화면 작업 완료 전 전체 경기 루프를 성공으로 보고하지 않는다.

직접 조작 결과를 받기 전 커밋·push·일반 MR 생성·병합·Jira 완료 전환은 하지 않았다.
