# 로비 HUD 아이콘

Task `S15P21E101-297`에서 승인된 S200 디자인 산출물을 Unity 런타임용으로 등록했다.

* `trap-lego-blocks-v6.png`: S200 사용자 승인 레고 블록 아이콘
* `trap-banana-v3.png`: S200 바나나 함정 아이콘
* `trap-slime-v3.png`: S200 슬라임 함정 아이콘
* `weapon-tranquilizer-v4.png`: S200 마취총 아이콘

원본 디자인 경로는 `docs/ui_ux/icons/dimensional`이며, 게임 UI 안에서는
`LobbyUiResources`의 ID 매핑을 통해서만 조회한다.

## 2026-09-11 S297 연결 보완

Figma 파일 `wVisIs5Xb5BGX0bP80dK7Z`에서 원본 노드를 직접 조회·내보냈다.
승인 비교 기준은 로비 v6 `872:7117`, Foundations `881:23`, 공통 컴포넌트 `219:23`이다.

| 파일 | 원본 노드 |
| --- | --- |
| action-copy.png | 395:2050 |
| action-leave.png | 395:2057 |
| role-homeowner-standard.png | 333:1394 |
| role-thief-standard.png | 333:3534 |
| role-homeowner-compact.png | 333:1391 |
| role-thief-compact.png | 333:3531 |
| ready-off.png | 389:2223 |
| ready-on.png | 390:2202 |
| radial-selection-arrow.png | 873:7133 |
| button-hover-arrow.png | 235:72 |
| action-settings.png | 1104:10398 |

설정만 독립 원본이 없어 사용자의 명시적 요청에 따라 공통 `Icon/Settings`를 추가했다.
승인 래스터의 톱니 형태를 참고하고 Material 3 Design Kit의 settings 컴포넌트
`d2f8e6ce9f3995df265f0245b255358f577f4d6a`를 재사용했다. 원래 래스터의 픽셀 복제는 아니다.
24×24, 기존 Neutral/Icon 토큰에 연결했으며 다섯 버튼 상태 QA 보드는 `1105:10399`이다.
승인된 로비 화면이나 기존 공통 컴포넌트는 수정하지 않았다.

Google Material Design icons는 Apache-2.0으로 제공된다.
출처: https://github.com/google/material-design-icons
라이선스 사본: `MaterialIcons-LICENSE.txt`.

`LobbyIconSilhouette.shader`는 단색 복사·설정·나가기 아이콘의 원본 알파를 그대로 사용한다.
기본 Ink Navy / 비활성 Disabled Label 상태 색상만 바꾸며 역할·준비·함정 이미지는 변경하지 않는다.
