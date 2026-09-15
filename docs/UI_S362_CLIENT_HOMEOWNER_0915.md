# S362 비-Host 집주인 G 실입력 검증 (2026-09-15)

Task S15P21E101-362 / 통합 검증 S15P21E101-397. MR !382는 Draft다.

## 실행 조건

- main 0e1c4629를 공식 동기화한 기능 3f16a9a44의 검증 빌드를 재사용했다.
  현재 f0217f7ed까지 Unity 프로젝트 소스 차이가 없음을 확인했다. 제품 코드 변경·새 병합은 없다.
- Bootstrap → 방 생성·참가 → 역할·준비 → 시작을 기존 개발 하네스에서 제품 버튼으로 요청했다.
- 별도 프로세스 Host 1 + Client 4. Host는 도둑, peer 1 Client는 집주인(actor 5)이다.
  Host와 집주인 Client는 1280×720 렌더, 나머지 Client 3개는 headless다.
- 각 피어에 별도 GETOUT_UI_PREFERENCES_TEST_PATH를 지정했다. 사용자 설정 파일은 사용하지 않는다.
- 로그·전체 피어 관찰 원본: C:/w397-main-promotion-review/main-0e1c/client-homeowner.
  실행물은 C:/w397-main-0e1c-peer-build/GetOutTrapProbe.exe이며 명시적 관찰기가 포함된 개발 검증 빌드다.

## 결과 — 통과

사용자가 집주인 Client에서 물리 G·마우스로 6종을 순서대로 선택하고, G를 유지한 채 Esc로 취소했다.
공개 요청 통로를 하네스로 대신 호출하지 않았다. 재고 추가·역할 강제·Host 권한 우회는 하지 않았다.

| 종류 | Client 요청 | 5피어 확정 종류 일치 | 선택 후 총수량 | 커서 |
| --- | --- | --- | --- | --- |
| 레고 | 1회 | 통과 | 24 | Locked |
| 바나나 | 1회 | 통과 | 24 | Locked |
| 슬라임 | 1회 | 통과 | 24 | Locked |
| 주먹 기계 | 1회 | 통과 | 24 | Locked |
| 바닥 붕괴 | 1회 | 통과 | 24 | Locked |
| 밀가루 포대 | 1회 | 통과 | 24 | Locked |

- 총 요청 6회, 거절 0회. 각 종류에서 Host의 집주인 릴레이는 StateAuthority=True·local=False,
  입력 Client는 StateAuthority=False·local=True, 다른 3개 Client는 둘 다 False임을 대조했다.
- 매 선택 후 UI 확정 선택·수량 24·휠 닫힘·InputFocus=False·Cursor Locked와
  5개 릴레이의 동일 종류가 함께 관찰된 표본을 종류별 14개 이상 확보했다.
- RPC 전파 중 값이 일시적으로 다른 표본을 완료로 세지 않았다. 관찰은 비동기 폴링이므로 정밀 지연·틱 일치 검사가 아니다.
- 취소 표본: G=True·Esc=True, 휠=False·메뉴=False·InputFocus=False, 커서 Locked, 요청 6회 유지.
- 전체 시작 로그의 예외 및 관찰기 오류가 5개 프로세스 모두 0건이다. 검증 종료 후 정상 종료 요청을 보내고 기록기를 정리했다.
- 초기 분석 스크립트가 PowerShell 자동 변수 Matches와 이름이 충돌해 표본 수를 1로 보고했다.
  변수명을 분리해 동일 원본을 재분석했고 종류별 14~349개 일치 표본을 확인했다. 제품·입력 재실행 실패가 아니다.

[요청·Host 권한·5피어 일치·취소 결과](ui_ux/S362_client_homeowner_review/summary.json) ·
[오류 검사](ui_ux/S362_client_homeowner_review/error-summary.json) ·
[검증 빌드 해시](ui_ux/S362_client_homeowner_review/build-hashes.json)

![실제 Client 집주인 6종 휠](ui_ux/S362_client_homeowner_review/client-six-wheel.png)

## 완료 범위와 남은 작업

- [x] 비-Host 집주인 물리 G → Host 승인 → Client 확정 선택·수량
- [x] 나머지 피어에 선택 복제, G 유지 중 Esc 취소·커서 복귀
- [ ] 주먹·밀가루 전체 감지 형상 공개 계약과 UI 표시
- [ ] S401 설치·회수·완료·작동 준비 UI 소비
- [ ] 남은 시각 검증·팀원 리뷰 후 UI dev → UI main → 전체 main 승격

이번에는 실제 설치나 비-Host 집주인의 경기 종료·재경기를 시험하지 않았다.
이전 Host 집주인 5피어 재경기 검증은 별도 기록이다. 5개의 렌더 화면·모든 화면비/언어·전체 승인 시각 일치 완료로 확대하지 않는다.
