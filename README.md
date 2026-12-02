# GetOut!

집주인 한 명과 도둑 네 명이 한 저택의 금고를 두고 겨루는 **5인 온라인 1인칭 파티 게임**입니다. 집주인은 도둑이 어느 문으로 들어올지 예상해 함정을 놓습니다. 도둑들은 서로 다른 길로 침입해 금고를 열고, 경찰이 도착하기 전에 돈보따리를 들고 탈출해야 합니다.

[![GetOut! 게임 플레이 영상 표지](https://wowns1024-spec.github.io/assets/video/getout-play.jpg)](https://wowns1024-spec.github.io/assets/video/getout-play.mp4)

[게임 플레이 영상](https://wowns1024-spec.github.io/assets/video/getout-play.mp4) · [게임 규칙](docs/GAME_RULES.md)

## 한 판의 흐름

| 단계 | 집주인 1명 | 도둑 4명 |
| --- | --- | --- |
| 준비 · 60초 | 금고 위치를 살피고 침입이 예상되는 길에 함정을 설치합니다. | 앞문, 뒷문, 지하문, 2층 사다리 중 어디로 들어갈지 정합니다. |
| 침입과 추격 | 금고를 지키고 돈보따리를 가져간 도둑을 추격합니다. | 저택을 수색해 금고를 열고, 동료가 붙잡히면 구조할 수 있습니다. |
| 탈출 | 도둑이 돈보따리를 들고 탈출 지점에 도달하는 것을 막습니다. | 본게임 5분부터 자동차나 하수구로 탈출할 수 있습니다. 6분이 되면 경찰이 도착합니다. |

## 이재준의 역할 · 기획 및 UI/UX

Figma에서 화면을 설계하고 Unity에 로비 UI를 적용했습니다. 팀 테스트에서 플레이어들이 첫 행동을 헷갈려 하자, 준비 단계 안내를 집주인에게는 ‘함정을 설치하세요’, 도둑에게는 ‘침입을 준비하세요’로 나눴습니다. 집주인의 함정 선택 메뉴는 세 칸을 120도씩 나누는 수정안을 제안하고, 함정 6종의 선택과 취소 동작을 테스트했습니다. [함정 메뉴 수정 전후와 역할별 안내 화면](https://wowns1024-spec.github.io/getout.html)

## Unity에서 열기

1. Git LFS를 설치한 뒤 저장소를 복제하고, 저장소 루트에서 `git lfs pull`로 게임 에셋을 받습니다.
2. Unity Hub에서 [SSAFYE101](SSAFYE101/) 폴더를 추가하고 **Unity 6000.3.22f1**로 엽니다.
3. [Bootstrap 씬](SSAFYE101/Assets/Scenes/Bootstrap.unity)을 열고 Play를 누르면 로비로 진입합니다. 온라인 플레이는 한 명이 방을 만들고 다른 플레이어가 방 코드를 입력하는 방식입니다.

[로비 실행·멀티플레이 점검 가이드](docs/BOOTSTRAP_SCENE_INTEGRATION.md) · [UI/UX 설계 기준](docs/UI_UX_STRATEGY.md)
