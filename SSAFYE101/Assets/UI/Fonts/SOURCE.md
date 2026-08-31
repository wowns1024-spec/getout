# GetOut 2-Font 원본 기록

* 용도: GetOut 로비의 한국어·영어 표시. 기존 Noto Sans KR 디자인 기준 유지.
* 원본: https://github.com/notofonts/noto-cjk
* 고정 커밋: `f8d157532fbfaeda587e826d4cd5b21a49186f7c`
* 파일: `Sans/SubsetOTF/KR/NotoSansKR-Regular.otf` (원본 그대로, 수정 없음)
* 다운로드: https://raw.githubusercontent.com/notofonts/noto-cjk/f8d157532fbfaeda587e826d4cd5b21a49186f7c/Sans/SubsetOTF/KR/NotoSansKR-Regular.otf
* SHA-256: `69975a0ac8472717870aefeab0a4d52739308d90856b9955313b2ad5e0148d68`
* 라이선스: SIL Open Font License 1.1. 동봉한 `OFL.txt`와 원본 폰트의 저작권 메타데이터를 유지한다.
* 독립적인 폰트 판매는 하지 않는다. 게임 배포본에는 `StreamingAssets/ThirdPartyNotices/NotoSansKR-OFL.txt`를 함께 포함한다.
* TMP 에셋은 이 원본을 참조하는 Dynamic SDF이다. 한글 글리프를 PC 설치 폰트에서 찾지 않는다.
* Task 102에서 같은 고정 커밋의 Medium 500과 Bold 700을 추가했다. Regular/Medium/Bold TMP Weight Table의 400/500/700은 실제 원본으로 연결한다. 기존 `FontStyles.Bold` 호출도 실제 Bold 원본을 사용하며 화면별 Type Token 적용은 Task 103에서 진행한다.

## 추가 Noto 굵기

| 파일 | 굵기 | SHA-256 |
| --- | --- | --- |
| `NotoSansKR-Medium.otf` | 500 | `b46988ef13e8bac08f3933af686eaf770972994f9b6d335be0184d60169b5431` |
| `NotoSansKR-Bold.otf` | 700 | `5a6ceb287ed2fc6cfc6213144ebea68cbd94b20fc9eb873d8486493bf02d9bda` |

위 두 파일은 Regular와 같은 `notofonts/noto-cjk` 커밋의 `Sans/SubsetOTF/KR/`에서 받았으며 같은 `OFL.txt`를 동봉한다.

## Black Han Sans

* 용도: 확정된 제목용 폰트, Regular 400만 사용. 임의 Bold를 적용하지 않는다.
* 배포 원본: https://github.com/google/fonts/tree/c200187d394c634da4dbeba74d59522ce0875401/ofl/blackhansans
* 제작자 원본 프로젝트: https://github.com/zesstype/Black-Han-Sans
* 파일: `BlackHanSans-Regular.ttf`, 원본 그대로 사용.
* SHA-256: `31960809284026681774a8e52dc19ebcad26cf69b0ad9d560f288296fbb52739`
* 저작권: Copyright 2015 The Black Han Sans Project Authors.
* 원본 `OFL.txt`를 `BlackHanSans-OFL.txt`로 동봉하고, 배포용 같은 사본을 `StreamingAssets/ThirdPartyNotices/BlackHanSans-OFL.txt`에 포함한다. 내용은 변경하지 않았다.
* 미채택 Do Hyeon / Gasoek One은 배포하지 않는다.

## 파일·반영 상태

* 준비 위치: Task 102 로컬 작업본. 파일 존재와 Git 커밋·MR 병합 완료는 다르다.
* Noto OFL SHA-256: `6a73f9541c2de74158c0e7cf6b0a58ef774f5a780bf191f2d7ec9cc53efe2bf2`.
* Black Han OFL SHA-256: `c324192c8b3a988bae45a9a7e4ac1258b684739003bda114e0523423440457c9`.
* `.meta`와 TMP 에셋은 Unity에서 생성한다. 상세 검증·반영 상태는 `docs/UI_FONT_FOUNDATIONS_VALIDATION.md`를 따른다.
