# 로비 UI 리소스 수정 및 검증

* 날짜: 2026-08-31
* Story: S15P21E101-81 / Task: S15P21E101-82 (진행 중 유지)
* 작업 브랜치: `fix/S15P21E101-82-lobby-network-binder`
* 작업 폴더: `C:\w82`
* 시작 시점 파일 내용은 원격 `UX/UI/dev`의 `23e1a053`과 동일.

## 변경

1. OS 설치 폰트 생성 대신 프로젝트에 포함한 Noto Sans KR Dynamic SDF 사용.
2. TMP Essential Resources와 해당 원본 `.meta` 포함. 패키지 버전은 변경하지 않음.
3. Unity 에디터 내부 `UISprite.psd` 경로 대신 프로젝트 소유 32×32, 테두리 8의 RoundedPanel 에셋 사용.
4. TMP Settings 누락을 전역 TMP 프로퍼티 접근/컴포넌트 생성 전에 검사. 필수 폰트 누락 시 UI 루트 비활성화, 이미지 누락 시 단색 패널 대체.
5. 큰 CJK 행 높이로 사라졌던 메인 로고·파티 게임명·카운트다운 숫자에 제한적 자동 크기 조절 적용.
6. 지원되지 않는 언어 메뉴 기호 `U+25BE`를 지원되는 `U+25BC`로 교체. 작은 상단 버튼의 텍스트 좌우 여백을 16으로 조정하고 13~16 크기의 한 줄 자동 맞춤 적용.
7. 신규 `.meta`와 TMP 폰트·패널 직렬화는 Unity에서 생성. 수동 GUID 생성 없음.
8. 원본 폰트의 라이선스·다운로드 커밋·SHA-256 기록과 배포용 라이선스 포함. OTF도 기존 TTF와 동일한 Git LFS 규칙 적용.

## 검증 환경

원본 프로젝트는 Unity `6000.3.22f1`을 기록하고 있으나 로컬 설치 버전은 `6000.3.20f1`이다. 원본을 다른 버전으로 열거나 원본 `ProjectSettings`/`Packages`를 변경하지 않았다.

별도 UI 검증 프로젝트 `C:\CodexTemp\getout-ui-resource-check-20260831`에서 **동일한 uGUI 패키지 `com.unity.ugui@e20f1880fa04`**와 설치된 Unity를 사용했다. 필요한 UI 소스와 실제 Network 계약 의존성을 넣었으며, 테스트용 가짜 Network 계약은 만들지 않았다. 임시 프로젝트에서 생성된 다른 설정/패키지 파일은 원본에 전달하지 않는다.

## 실행 결과

| 검증 | 결과 |
| --- | --- |
| UI 전체 C# 및 UI Editor C# 컴파일 | 성공. 기존 `integrationNote` 미사용 경고 1개만 유지 |
| 컴파일 시 Network 의존성 | 원격 `Network/dev`의 `8bd0206f` 소스를 별도로 컴파일해 참조. 원본 브랜치에 병합하지 않음 |
| TMP Settings·원본 폰트 포함·9-slice·라이선스 검사 | 통과 |
| UI 소스 문자 검사 | 441개 문자 통과. OS/대체 폰트 미사용 |
| 화면 텍스트 생성 | 72개 TMP 텍스트의 한국어·영어 생성 통과 |
| 1920×1080 렌더링 | 메뉴·참가·파티·카운트다운 한·영 확인 |
| 의도적인 TMP Settings/폰트/스프라이트 누락 | 각 경로의 오류 또는 경고 확인. NullReferenceException 없음. 검증 사본에서 이동 후 복원 |
| 리소스 준비 재실행 | 기존 에셋 유지 |
| 실제 Play Mode | Awake/Update, 메뉴, 코드 입력, 로컬 파티, 역할·준비, 언어, 카운트다운/취소, 전환 대기 통과 |

검증 스크린샷과 로그는 검증 프로젝트 폴더에 남긴다. 화면은 현재 정적 로비 구현 검증이며, 최종 3D 로비 디자인 시안이 아니다.

## 남은 제약

* 원본 UI 브랜치만으로는 기존 바인더가 요구하는 최신 Network API가 부족하다. `NetworkServices.Instance`, `Lobby`, `LobbyAvailable`을 포함한 팀의 통합 기준에서 다시 컴파일해야 한다.
* Unity 6000.3.22f1의 최종 통합 실행, Windows 배포 빌드, Bootstrap→Lobby→GAME, Host+Client 5인 접속은 이번 검증 범위 밖이다.
* 긴 영문 참가자 상태는 기존 한 줄 너비에서 말줄임될 수 있다. 기본 폰트 글리프 누락과는 별개이며 추후 상태 정보 배치 검증이 필요하다.
* 배경 메모·선택 함정 등 일부 기존 문구는 언어 전환과 연결되지 않았다. 이번 리소스 수정에서 전체 로컬라이징 구조를 변경하지 않았다.
* Noto Sans KR은 모든 언어/이모지를 지원하는 폰트가 아니다. 임의의 Steam 표시 이름 전체를 보장하는 검증은 아니다.
* 변경은 아직 커밋·push·MR 병합하지 않았다. Task는 완료 처리하지 않는다.

## 팀에서 재검증할 순서

1. 최신 Network API가 반영된 통합 기준과 이번 UI 변경(에셋·`.meta` 포함)을 함께 준비한다.
2. 프로젝트 기준 Unity로 열고 `GetOut > UI > Validate Lobby Resources`를 실행한다.
3. `Validate Lobby Text Coverage`, `Validate Lobby View Construction`을 실행한다.
4. Lobby 단독 Play에서 한국어/영어, 메뉴·참가·파티·카운트다운을 확인한다.
5. 통합 담당자가 Bootstrap부터 실행해 실제 방 생성·참가 및 씬 전환을 확인한다.
