# GetOut UI/UX 톤앤매너

> 상태: 1차 방향 합의 완료, 세부 디자인 시스템 수립 중  
> 최종 업데이트: 2026-09-08<br>
> 적용 범위: 메인 메뉴, 파티 로비, 인게임 HUD, 알림, 결과 화면과 공통 UI 컴포넌트  
> 기준 문서: `UI_UX_STRATEGY.md`

## 1. 문서 목적

이 문서는 GetOut의 UI가 화면마다 다른 분위기로 흩어지지 않도록 시각적·언어적 방향을 정리한 기준 문서다. 현재 대화를 통해 합의한 내용과 아직 결정하지 않은 내용을 구분하며, 이후 Figma 시안과 Unity uGUI 구현의 판단 기준으로 사용한다.

게임 규칙은 `GAME_RULES.md`, 전체 UI/UX 우선순위와 제작 절차는 `UI_UX_STRATEGY.md`를 따른다. 이 문서에서는 게임 규칙을 새로 확정하지 않는다.

## 2. 프로젝트가 전달해야 할 경험

### 2.1 누구를 위한 게임인가

- 주요 대상: 승부욕이 있고 역할 분담과 작전을 즐기는 파티게임 그룹
- 보조 대상: 비대칭 게임의 심리전과 숙련을 깊게 즐기는 코어 플레이어
- 주요 대상이 아닌 사용자: 어둡고 무서운 공포 경험을 기대하는 플레이어

### 2.2 플레이 후 남겨야 할 감정

가장 중요한 감정은 **친구들과 크게 웃은 기억**이다. 웃긴 사건이 중심이지만 승패는 충분히 진지해야 하며, UI가 승부의 판단을 흐리게 만들어서는 안 된다.

- 집주인: 침입에 대한 약한 긴장 → 함정으로 도둑을 골탕 먹이는 흐뭇함 → 금고를 빼앗겼을 때의 분함
- 도둑: 빈집을 털 기대감 → 예상 밖의 함정에 빠지는 당황과 분노 → 금고를 털고 탈출할 때의 스릴
- 공통: 결과와 관계없이 함께 웃으며 이야기할 만한 사건이 남아야 함

### 2.3 UI 표현 원칙

- 전투 HUD와 승패 판단 정보는 진지하고 명확하게 표현한다.
- 메뉴, 준비 상태, 알림과 결과 화면에는 장난스러운 캐릭터성을 더한다.
- 세계관 표현과 가독성이 충돌하면 핵심 플레이 정보의 가독성을 우선한다.
- 공포, 잔혹함, 음침함보다 영리한 장난과 코믹한 긴장감을 강조한다.

## 3. 콘셉트 키워드

### 3.1 중심 콘셉트

**계획된 소동**

정돈된 계획과 예측할 수 없는 코믹한 사건이 한 화면 안에 공존하는 상태를 뜻한다. UI의 기본 구조는 반듯하고 일관되게 유지하며, 선택·경고·성공·실패처럼 사건이 발생하는 순간에만 장난스러운 변형을 허용한다.

### 3.2 보조 콘셉트

- **영리한 골탕 먹이기**: 함정과 작전을 준비하는 즐거움
- **장난스러운 경쟁**: 승패는 명확하지만 상대를 미워하기보다 웃게 만드는 경쟁

### 3.3 시각적 균형

- 기본 화면: 약 80%의 정돈된 정보 구조
- 상호작용 순간: 약 20%의 장난스러운 강조
- 위 비율은 픽셀 단위 할당이 아니라 화면 인상을 판단하는 가이드다.

## 4. 그래픽과 재질 방향

- 기본 표현: Flat Vector
- 보조 표현: 확대했을 때만 느껴질 정도의 약한 종이·테이프 질감
- 게임 그래픽과의 관계: 과장된 형태를 사용하되 재질과 조명은 지나치게 인공적으로 만들지 않는다.
- 장식은 정보를 감싸는 보조 요소이며, 텍스트와 아이콘보다 먼저 보이면 안 된다.

피해야 할 표현:

- 사실적인 공포·범죄물 분위기
- SF 작전실이나 군사 장비처럼 보이는 설계도 UI
- 모든 패널을 종이 또는 콜라주 형태로 만드는 과잉 장식
- 무지개색을 무분별하게 사용하는 유아적 Toy UI
- 높은 채도의 역할색을 화면 전체에 넓게 사용하는 구성

## 5. 색상 계획 — 노을진 작전

해 질 무렵의 평화로운 주택과 그 안에서 준비되는 장난스러운 함정을 함께 표현한다. 일반 UI는 차분한 중립색으로 정리하고, 역할과 상호작용에만 제한적으로 색을 사용한다.

| 토큰 | HEX | 주요 용도 |
| --- | --- | --- |
| Ink Navy | `#1B2230` | 기본 배경, 패널, 주요 텍스트와 구조선 |
| Warm Ivory | `#F4EFE3` | 밝은 표면, 어두운 배경 위 텍스트, 종이 계열 중립색 |
| Homeowner Amber | `#E89B3C` | 집주인 역할 배지, 역할 아이콘과 역할 전용 정보 |
| Thief Teal | `#36B7B0` | 도둑 역할 배지, 역할 아이콘과 역할 전용 정보 |
| Playful Yellow | `#F1D66A` | 선택, 체크, 테이프, 장난스러운 순간 강조 |

### 5.1 색상 사용 규칙

- 일반 UI는 Ink Navy와 Warm Ivory를 기본으로 사용한다.
- Homeowner Amber와 Thief Teal은 역할을 전달하는 정보에만 사용한다.
- 역할별 UI의 구조는 동일하게 유지하고 색상과 아이콘으로 차이를 표현한다.
- Playful Yellow는 선택·준비 완료·테이프 라벨처럼 짧고 긍정적인 강조에 사용한다.
- 상태를 색상만으로 전달하지 않고 아이콘, 형태와 텍스트를 함께 사용한다.
- 성공·경고·오류 등 의미색은 아래 Semantic Color Token을 사용하며 브랜드·역할 팔레트에서 임의로 파생하지 않는다.

### 5.2 역할색과 의미색 분리

- Homeowner Amber와 Thief Teal은 역할 정체성에만 사용하고 성공, 경고, 오류 또는 치명적 상태를 뜻하는 색으로 재사용하지 않는다.
- 성공, 경고, 오류와 치명적 상태는 역할색과 별도의 Semantic Color Token으로 정의한다.
- Semantic Color는 아이콘, 상태명 또는 행동 문구와 형태 변화 중 최소 하나를 항상 함께 사용한다. 색상만 바뀌는 상태 표현은 허용하지 않는다.
- 동일한 Semantic Color는 집주인과 도둑에게 같은 의미로 작동해야 하며 역할에 따라 의미를 바꾸지 않는다.
- 일반 선택과 장난스러운 강조에 쓰는 Playful Yellow도 Warning Token으로 재사용하지 않는다.

Semantic Color Token:

| 토큰 | HEX | 의미 | 기본 전경색 |
| --- | --- | --- | --- |
| Success | `#59BE70` | 행동 성공, 연결 완료, 유효한 완료 상태 | Ink Navy `#1B2230` |
| Warning | `#F4B942` | 주의, 시간 임박, 확인이 필요한 비치명적 상태 | Ink Navy `#1B2230` |
| Error | `#E66050` | 실패, 잘못된 입력, 복구 가능한 오류 | Ink Navy `#1B2230` |
| Critical | `#BF3655` | 행동 불가, 치명적 위기, 즉시 대응이 필요한 상태 | Warm Ivory `#F4EFE3` |

접근성 적용 규칙:

- Semantic Color를 Badge·Alert의 배경 Fill로 사용할 때 Success, Warning과 Error에는 Ink Navy 전경을 사용하고 Critical에는 Warm Ivory 전경을 사용한다.
- 위 조합의 대비는 각각 약 `6.85:1`, `9.00:1`, `4.67:1`, `4.72:1`이며 일반 크기 텍스트의 WCAG AA `4.5:1` 기준을 만족한다.
- Warm Ivory 배경 위에서 Success, Warning과 Error를 작은 텍스트색으로 직접 사용하지 않는다. 상태 아이콘과 Label은 Ink Navy로 두고 Semantic Color는 Badge, 측면 표시선 또는 아이콘 배경으로 사용한다.
- Critical은 Ink Navy 위의 작은 텍스트색으로 사용하지 않고 Critical Fill+Warm Ivory 전경 또는 Warm Ivory 배경+Critical 전경 조합을 사용한다.
- 실제 Unity 화면에서는 후처리, 투명도와 3D 배경의 영향을 포함해 대비를 다시 검증한다.

## 6. 모티브

UI가 가장 먼저 연상시켜야 할 인물상은 **함정을 계획하는 장난꾸러기**다.

### 6.1 주 모티브

- 테이프 라벨
- 손으로 그린 듯한 화살표와 체크 표시
- 함정 번호표와 간단한 메모 흔적

### 6.2 보조 모티브

- 열쇠, 금고, 돈보따리
- 케이블타이와 함정 도구
- 집 안에서 볼 수 있는 생활용품

보조 모티브는 기능 아이콘과 역할 정보에 제한적으로 사용한다. 장식용으로 반복해 화면을 채우지 않는다.

### 6.3 순간 연출 모티브

- 짧은 충격선
- 삐뚤어진 스탬프
- 살짝 어긋난 레이어
- 짧은 의성어 또는 사건 표식

순간 연출은 선택, 함정 작동, 경고, 준비 완료와 결과처럼 상태가 변하는 순간에만 사용한다.

## 7. 형태 규칙

방향은 **정돈된 기본 도형 + 삐뚤어진 포인트**다.

- 기본 패널과 버튼: 반듯한 정렬과 일정한 크기 유지
- 기본 모서리: `8~12px` 범위의 절제된 Radius
- 테이프·스탬프·사건 라벨: `2~5°` 범위에서만 기울임
- 선택 상태: 색상 변화와 함께 위치 이동, 화살표, 체크 등 비색상 단서 제공
- 역할 컴포넌트: 동일한 골격을 재사용하고 역할색과 아이콘만 변경
- 장식 레이어는 입력 영역과 텍스트의 경계를 침범하지 않음

## 8. 공통 UI 예시에서 합의한 표현

### 8.1 아이콘 스타일

아이콘은 기능별로 표현 방식을 분리한다.

| 구분 | 스타일 | 적용 대상 |
| --- | --- | --- |
| 기능·탐색 아이콘 | 단색 Outline | 설정, 복사, 뒤로 가기, 입력, 정보와 일반 탐색 |
| 핵심 게임 아이콘 | Filled Silhouette | 집주인·도둑 역할, 함정, 금고, Money Bag과 주요 장비 |
| 장식 아이콘 | 손그림 Doodle | 테이프 위 체크, 화살표, 충격선과 사건 장식 |

아이콘 사용 규칙:

- 동일한 의미의 아이콘은 화면마다 Outline과 Filled를 바꾸지 않는다.
- 역할색은 아이콘의 의미를 보조하며 색상만으로 역할을 구분하지 않는다.
- 손그림 Doodle은 클릭 가능한 기능 아이콘으로 사용하지 않는다.
- 핵심 게임 아이콘은 작은 크기에서도 외곽 Silhouette만으로 구분되어야 한다.
- 텍스트를 대체하기 어려운 첫 노출과 오류 상황에는 아이콘과 Label을 함께 표시한다.

아이콘 제작·수급 방식:

- 설정, 복사, 뒤로 가기, 정보, 경고와 입력 등 범용 기능 아이콘은 `Lucide`에서 가져온다.
- Homeowner, Thief, Trap, Safe, Money Bag과 Cable Tie 등 GetOut 고유 핵심 아이콘은 Filled Silhouette로 직접 제작한다.
- 체크, 화살표, 충격선, 스탬프와 테이프 조각은 장식용 Sprite로 별도 제작한다.
- 외부 아이콘은 프로젝트에 포함할 때 Source URL, License, Version 또는 다운로드 날짜, 수정 여부를 기록한다.
- 서로 다른 오픈소스 라이브러리를 한 화면에서 혼합하지 않는다.
- 오픈소스 아이콘을 수정하더라도 원본 출처와 License 기록을 유지한다.

Lucide 적용 규칙:

- 원본 규격인 `24×24` Grid, `2px` Stroke, Round Cap과 Round Join을 유지한다.
- 아이콘을 비율과 다르게 늘이거나 기울이지 않는다.
- Lucide는 기능·탐색용 Outline에만 사용하고 핵심 게임 오브젝트를 Lucide 아이콘으로 대체하지 않는다.
- 프로젝트 배포 기록에 Lucide ISC License를 포함한다.
- Lucide가 명시한 Feather 유래 아이콘을 사용할 경우 해당 MIT License 고지도 함께 보관한다.
- 다운로드 날짜 또는 Version과 실제 사용한 아이콘 이름을 라이선스 기록에 남긴다.

MVP 커스텀 Filled Silhouette 1차 제작 범위:

1. `Homeowner`
2. `Thief`
3. `Safe`
4. `Money Bag`
5. `Trap`
6. `Cable Tie`

마취총, 테이저건, 가위, 빠루, 락픽, 자동차 탈출과 하수구 탈출 아이콘은 Foundation 6종의 시각 규칙을 검증한 뒤 후속 Gameplay 묶음으로 확장한다. 전체 게임 오브젝트 아이콘을 MVP에서 한 번에 제작하지 않는다.

역할 아이콘 상징 구성:

- 역할 아이콘은 얼굴 표정에 의존하지 않는 `복합 문장형 Emblem`으로 제작한다. 경기 상황에 따라 감정이 달라져도 역할 표식이 일관되게 유지되어야 하기 때문이다.
- `Homeowner`는 집 지붕 Silhouette를 주 형태로 사용하고 열쇠구멍 또는 함정 단서를 결합한다. 집의 소유자이자 함정을 계획하는 역할을 함께 전달한다.
- `Thief`는 복면 Silhouette를 주 형태로 사용하고 `Money Bag` 단서를 결합한다. 침입자라는 정체성과 금고를 털어 탈출하는 목적을 함께 전달한다.
- 두 아이콘은 동일한 외곽 Badge와 시각 무게를 사용하며 Homeowner Amber와 Thief Teal로 역할을 보조한다.
- 외곽 Badge는 기본 Radius 규칙을 따르는 둥근 사각형으로 통일한다. HUD, 로비와 역할 소개 화면에서 같은 Component를 재사용하고 3D 배경 위 대비를 안정적으로 확보하기 위한 선택이다.
- 작은 크기에서는 보조 단서가 사라져도 집 지붕과 복면의 주 Silhouette만으로 역할을 구분할 수 있어야 한다.
- 역할 Badge의 최소 표시 크기는 1920×1080 기준 `40×40px`로 한다. 이 크기에서는 집 지붕과 복면의 주 Silhouette만 표시한다.
- `48×48px` 이상에서는 열쇠구멍·함정 또는 Money Bag 같은 보조 단서를 함께 표시한다. 원본을 단순 축소하지 않고 `Compact 40`과 `Standard 48+` 두 단계의 아이콘 Variant로 관리한다.
- 역할 Badge는 역할색을 배경 Fill로 사용하고 아이콘은 Ink Navy로 표시한다. `Homeowner`는 Homeowner Amber, `Thief`는 Thief Teal을 적용한다.
- 역할색과 Ink Navy의 조합은 밝고 장난스러운 역할 구분을 만들되, 텍스트나 아이콘을 역할색만으로 구분하지 않는 기존 접근성 원칙을 유지한다.
- 표정과 감정 연출은 고정 역할 아이콘에 넣지 않고 역할 소개, 사건 알림과 결과 화면의 문구·애니메이션으로 표현한다.

### 8.2 메뉴 선택

- 기본 메뉴는 단순한 텍스트 중심으로 유지한다.
- 선택된 항목에만 Playful Yellow 테이프와 손그림 화살표를 표시한다.
- 전체 메뉴를 기울이지 않고 선택된 순간에만 장난스러운 변형을 적용한다.

### 8.3 역할 배지

- 집주인과 도둑은 동일한 레이아웃을 사용한다.
- 집주인은 Homeowner Amber와 집·함정 계열 아이콘을 사용한다.
- 도둑은 Thief Teal과 돈가방·열쇠·침입 계열 아이콘을 사용한다.
- 역할 감정의 차이는 과도한 패널 변형보다 짧은 문구, 아이콘과 상황 연출로 보완한다.

### 8.4 준비 상태

- 준비 완료는 Playful Yellow 테이프 또는 손그림 체크를 함께 표시한다.
- 준비 중과 준비 완료를 색상 하나로만 구분하지 않는다.

### 8.5 알림과 사건

- 평상시 안내는 짧고 차분하게 표시한다.
- 함정 작동과 같은 사건은 충격선, 짧은 의성어와 어긋난 표식으로 순간적인 재미를 준다.
- 반복 노출되는 알림에 장난 연출을 계속 사용하지 않는다.

### 8.6 버튼 상태

- Button 계층은 `Primary`, `Secondary`, `Text`의 3단계로 제한한다.
- `Primary`는 현재 화면이나 Modal에서 완료해야 할 대표 행동에 사용하며 하나의 행동 그룹에 하나만 배치한다.
- `Secondary`는 대안, 취소, 뒤로 가기와 중요도가 낮은 행동에 사용한다.
- `Text`는 도움말, 세부 설정 진입처럼 낮은 강조가 필요한 보조 행동에 사용한다.
- `Danger`는 네 번째 계층이 아니라 삭제, 나가기와 종료처럼 손실 가능성이 있는 행동에 붙는 Semantic Variant로 관리한다. 필요하면 확인 Modal과 함께 사용한다.
- `로비 나가기`, `게임 종료`처럼 확인 단계로 진입하는 최초 Button은 중립적인 Secondary로 표시한다.
- 저장되지 않은 변경이나 세션 이탈을 실제로 실행하는 확인 Modal의 최종 Button만 Error `#E66050` Fill과 Ink Navy Label을 사용한다.
- 확인 Modal이 열리면 최초 Keyboard Focus는 Danger 실행 Button이 아니라 `취소`처럼 안전한 선택에 둔다.
- Enter 또는 Space를 연속 입력해 Modal이 열린 즉시 Danger가 실행되지 않도록 Modal 진입 입력과 확인 입력을 분리한다.
- 최종 Danger Button은 Hover의 Playful Yellow 손그림 화살표를 사용하지 않는다. Hover `-2px`, Pressed `+2px` 이동과 기존 전환 시간은 유지한다.
- Danger Focus는 장난 장식 대신 Modal의 Warm Ivory Surface 위에서 구분되는 Ink Navy Focus Ring을 사용한다.
- Danger 상태에 흔들림, 반복 Pulse와 자동 점멸을 사용하지 않는다.
- 같은 계층을 크기나 채도만 임의로 바꾸어 새로운 중요도처럼 사용하지 않는다.
- 1920×1080 기준 일반 Button의 기본 높이는 `56px`로 통일한다. `Label/L`의 `22/28px` 텍스트를 안정적으로 수용하고 마우스로 빠르게 선택할 수 있는 입력 영역을 확보한다.
- 일반 Button 너비는 콘텐츠 기반으로 계산하며 최소 너비는 `160px`, 좌우 Padding은 각각 `24px`로 한다.
- 같은 행동 그룹에 나란히 놓인 Button은 가장 긴 Label을 기준으로 동일 너비를 사용한다. 한국어와 영어에서는 각 언어 그룹 안에서 다시 계산한다.
- 번역이 길어질 때 글자 크기를 줄이지 않고 먼저 Button 너비를 늘린다. 가용 영역을 넘으면 승인된 짧은 문구를 사용하고 임의의 두 줄 Button은 만들지 않는다.
- 메인 메뉴의 `Display/L`을 사용하는 큰 텍스트 선택 항목은 일반 Button을 확대하지 않고 별도의 `Menu Item` Component로 관리한다.
- `Primary`는 Ink Navy Fill과 Warm Ivory Label을 사용한다.
- `Secondary`는 Warm Ivory Fill, Ink Navy `2px` Border와 Ink Navy Label을 사용한다.
- `Text`는 투명 배경과 Ink Navy Label을 사용하며 기본 상태에서는 별도 외곽선을 표시하지 않는다.
- Playful Yellow는 Button의 상시 Fill이 아니라 선택, Hover와 Focus의 짧은 강조에 사용한다.
- Homeowner Amber와 Thief Teal은 역할 정보에만 사용하고 역할에 따라 일반 Button의 계층 색상을 바꾸지 않는다.
- Default, Hover, Focus, Pressed, Disabled 상태를 모두 구분한다.
- `Hover`는 Button 시각 요소를 기본 위치에서 `2px` 위로 이동하고 Playful Yellow 손그림 화살표를 표시한다.
- `Focus`는 Button 바깥쪽에 Playful Yellow Focus Ring을 표시한다. 키보드로 이동한 위치가 Hover와 겹쳐도 구분되어야 한다.
- `Pressed`는 Button 시각 요소를 기본 위치에서 `2px` 아래로 이동해 눌린 깊이를 표현한다. Hover 화살표는 숨겨 행동 완료에 시선을 집중시킨다.
- Hover·Focus 장식은 입력 영역과 Layout 크기에 포함하지 않으며 주변 Component를 밀어내지 않는다.
- 위치 변화는 실제 RectTransform의 Layout 기준점을 변경하지 않고 시각 Layer 또는 Animation으로 처리한다.
- Hover와 Focus 진입 전환은 `120ms`, Pressed 진입은 `80ms`, Default 복귀는 `140ms`를 사용한다.
- 상태가 연속으로 바뀌면 현재 보간 위치에서 새 상태로 전환하며 이전 Animation이 끝날 때까지 입력을 기다리지 않는다.
- `Disabled`는 Button을 숨기거나 Component 전체 투명도를 일괄 낮추지 않고 Fill·Border를 저채도 중립색으로 전환한다.
- Disabled Color Token은 Surface `#D2CEC5`, Border `#85868A`, Label `#454B55`를 사용한다.
- Disabled Surface와 Label의 대비는 약 `5.59:1`로 일반 크기 텍스트의 WCAG AA 기준을 만족한다.
- Disabled Label은 상태를 읽을 수 있는 대비를 유지하며 Hover 화살표, Focus Ring, 위치 이동과 Pressed Animation을 표시하지 않는다.
- 비활성 상태에서도 기능의 존재는 유지하고, 활성 조건을 플레이어가 추론하기 어려우면 짧은 이유 문구를 제공한다.
- 핵심 진행을 막는 `Primary`가 Disabled라면 Button 인접 영역에 Helper Text를 항상 표시한다. 예: `모든 플레이어가 준비해야 합니다.`
- `Secondary`와 부가 설정처럼 진행을 막지 않는 기능은 Tooltip 또는 해당 패널의 인접 안내 영역에서 이유를 제공한다.
- Disabled 자체는 Keyboard Focus를 받지 않을 수 있으므로 Tooltip만이 유일한 설명 수단이 되어서는 안 된다. 키보드 사용자에게 필요한 이유는 별도 안내 영역에서도 확인 가능해야 한다.
- Unity에서는 `Selectable.interactable=false` 상태와 시각 Variant를 함께 전환해 보이는 상태와 실제 입력 가능 상태가 어긋나지 않게 한다.

### 8.7 Modal 기본 구조

- Modal은 Warm Ivory Surface, Ink Navy `2px` Border와 절제된 그림자를 사용하는 밝은 카드형을 기본으로 한다.
- 제목, 본문과 행동 영역을 반듯한 정렬로 구성하며 종이 조각을 여러 겹 쌓는 Collage 구조는 사용하지 않는다.
- 테이프, 손그림 체크와 상태 표식은 제목 또는 핵심 상태 한 곳에만 제한적으로 사용한다.
- 오류·경고·Danger Modal도 전체 Surface를 의미색으로 바꾸지 않고 상태 아이콘, 제목 표식 또는 측면 Accent에 Semantic Color를 사용한다.
- Modal은 배경과 분리되어야 하지만 과도한 Glow, 두꺼운 다중 테두리와 장식 그림자를 사용하지 않는다.
- Modal Backdrop은 화면 전체에 Ink Navy `60%` Dim을 적용한다. 3D 장면의 맥락은 남기면서 입력 Focus를 Modal로 제한한다.
- MVP에서는 Background Blur를 사용하지 않는다. uGUI 구현과 성능 비용을 줄이고 Dim만으로 배경 분리를 해결한다.
- 1920×1080 기준 일반 확인·오류 Modal의 너비는 `640px`로 한다. 높이는 내용에 따라 결정하되 단순 확인 문구를 위해 불필요하게 화면을 크게 덮지 않는다.
- 화면 폭이 좁아지면 좌우 Safe Margin을 우선 확보하고 `640px` 이하로 축소할 수 있지만 화면 폭의 `90%`를 넘지 않는다.
- 설정, 긴 목록과 스크롤이 필요한 화면은 일반 Modal을 확장하지 않고 별도의 `Large Modal` 또는 `Panel` Variant로 분리한다.
- 일반 Modal의 외곽 Padding은 `32px`로 한다.
- 제목과 본문 사이는 `16px`, 본문과 Button 행동 영역 사이는 `32px`를 사용한다.
- 상태 아이콘이나 짧은 Helper Text가 추가되더라도 외곽 Padding을 줄이지 않고 콘텐츠 높이를 늘린다.
- Button 행동 영역은 Modal 우측에 가로 정렬한다. `Secondary`·`취소`는 왼쪽, `Primary`·최종 `Danger`는 오른쪽에 둔다.
- 번역된 Button 묶음이 내부 가용 폭을 넘을 때만 세로 Button Variant로 전환하며 글자 크기를 줄이지 않는다.
- 위험 확인 Modal도 시각적 순서는 `취소` 왼쪽, 최종 Danger 오른쪽을 유지하되 최초 Keyboard Focus는 안전한 `취소`에 둔다.
- Modal은 `Esc`와 화면 안의 명시적 닫기·취소 행동으로 닫을 수 있다.
- Backdrop 클릭은 Modal을 닫지 않으며 입력을 소비해 뒤쪽 화면의 행동도 실행되지 않게 한다.
- Danger Modal에서 `Esc`, 닫기 아이콘과 `취소`는 모두 동일한 안전한 취소 결과로 처리한다.
- 필수 선택이나 서버 응답 대기처럼 닫을 수 없는 Modal은 닫기 아이콘을 숨기고 `Esc`가 동작하지 않는 이유를 화면 문구로 알려야 한다.
- Modal 등장은 Opacity `0→100%`와 Scale `96→100%`를 `160ms` 동안 함께 적용한다.
- Modal 퇴장은 Opacity `100→0%`와 Scale `100→98%`를 `120ms` 동안 적용한다.
- `Reduce Motion`에서는 Scale 전환을 제거하고 등장·퇴장 모두 `100ms` Fade만 사용한다.
- Modal Motion 중에도 반복 입력으로 같은 Modal이 중복 생성되지 않도록 열림·닫힘 상태를 관리한다.

### 8.8 알림 체계

알림은 플레이어가 해야 할 행동과 지속 시간에 따라 세 단계로 분리한다.

| Component | 사용 상황 | 입력 차단 | 기본 지속 |
| --- | --- | --- | --- |
| `Inline Message` | 방 코드 입력 오류처럼 현재 위치에서 바로 수정해야 하는 정보 | 없음 | 원인이 해결될 때까지 |
| `Toast` | 복사 완료, 설정 저장처럼 잠시 확인하면 되는 비차단 피드백 | 없음 | 자동 퇴장 |
| `Banner` | 연결 끊김, 호스트 이전처럼 여러 화면에 걸쳐 지속되는 전역 상태 | 없음 | 상태 해제 또는 명시적 닫기까지 |

- 플레이어의 명시적 결정이 반드시 필요한 상황에만 Modal을 사용한다. 단순 성공·실패 확인을 위해 Modal을 남용하지 않는다.
- 같은 사건을 Toast와 Banner 또는 Modal로 중복 표시하지 않고 가장 적절한 한 계층을 선택한다.
- 세 Component 모두 Semantic Color만으로 의미를 전달하지 않고 상태 아이콘과 짧은 Label을 함께 사용한다.
- 장난스러운 사건 Headline은 Toast·Banner의 명확한 본문과 분리하며 연결·저장·오류 같은 시스템 메시지는 직설적인 문체를 유지한다.
- Toast는 화면 우측 상단의 전용 `Notification Rail`에 배치한다.
- Notification Rail은 우측과 상단에서 각각 `32px` Safe Margin을 확보하고 새 Toast를 아래 방향으로 쌓는다.
- 메뉴, 로비와 인게임 HUD에서 동일한 Anchor를 유지하며 해당 영역에 지속 HUD 정보를 겹쳐 배치하지 않는다.
- Toast의 장식과 Motion이 화면 중앙 조준점, 상단 중앙 타이머와 하단 상호작용 안내 영역을 침범하지 않게 한다.
- 화면에 동시에 표시하는 Toast는 최대 `3개`로 제한하며 새 Toast를 Rail의 가장 위에 배치한다.
- Success와 일반 정보 Toast는 `3초`, Warning과 Error Toast는 `5초` 동안 표시한다.
- 같은 의미와 문구의 Toast가 반복되면 새 항목을 추가하지 않고 기존 Toast에 `×2`, `×3`처럼 횟수를 합치며 표시 시간을 다시 시작한다.
- Critical처럼 자동 퇴장으로 놓치면 안 되는 상태는 Toast로 처리하지 않고 Banner 또는 Modal 계층을 사용한다.
- Toast는 Ink Navy Surface와 Warm Ivory Label을 사용하는 어두운 카드형을 기본으로 한다.
- 상태 Semantic Color는 전체 Toast Fill이 아니라 상태 아이콘과 왼쪽 측면 Accent에만 사용한다.
- 역할색은 Toast의 일반 Surface에 사용하지 않으며 역할 관련 사건이라도 역할 아이콘·Label과 Semantic 상태를 분리한다.
- 3D 배경에서 카드 외곽이 사라지지 않도록 절제된 그림자를 사용할 수 있지만 Glow와 반투명 유리 효과는 사용하지 않는다.
- Toast 너비는 콘텐츠에 따라 `320~400px` 범위에서 확장한다.
- 내부 Padding은 상하 `16px`, 좌우 `20px`를 사용하고 상태 아이콘은 `24×24px`로 표시한다.
- 본문은 최대 `2줄`까지만 허용하며 번역이 길다는 이유로 글자 크기를 줄이지 않는다.
- 2줄을 넘어 설명이 필요하면 문구를 단축하거나 Banner·Inline Message로 계층을 변경한다.
- Toast 등장은 오른쪽 `24px` 지점에서 제자리로 이동하는 Slide와 Fade를 `160ms` 동안 적용한다.
- Toast 퇴장은 오른쪽 방향 Slide와 Fade를 `120ms` 동안 적용한다.
- Toast 적층 위치가 바뀔 때 기존 항목은 순간 이동하지 않고 짧게 보간하되 새 알림의 등장을 방해하지 않는다.
- `Reduce Motion`에서는 Slide와 적층 이동 Animation을 제거하고 등장·퇴장 모두 `100ms` Fade만 사용한다.
- Toast에는 회전, Stamp 충격과 반복 Bounce를 사용하지 않는다.
- Banner는 화면 상단 중앙의 전용 `Banner Rail`에 배치한다.
- 메뉴와 로비에서는 상단 Safe Margin `32px`을 기준으로 배치하고, 인게임에서는 상단 중앙 타이머 아래의 예약 영역에 둔다.
- Banner Rail은 우측 상단 Notification Rail과 겹치지 않으며 중앙 조준점까지 내려오지 않는다.
- 지속 상태가 해제될 때까지 위치를 유지하고 다른 HUD가 Banner의 등장에 따라 좌우로 밀리거나 재배치되지 않게 한다.
- Banner는 Ink Navy Surface와 Warm Ivory 텍스트를 사용하는 Toast 확장형 카드로 제작한다.
- Semantic Color는 상태 아이콘과 카드 상단 Accent에만 사용하고 전체 Surface Fill로 사용하지 않는다.
- Toast의 왼쪽 Accent와 Banner의 상단 Accent를 구분해 짧은 알림과 지속 상태를 형태로도 식별하게 한다.
- 장시간 노출되는 Component이므로 반복 점멸, Glow와 지속 Pulse를 사용하지 않는다.
- Banner 너비는 콘텐츠에 따라 `560~800px` 범위에서 확장한다.
- 내부 Padding은 상하 `16px`, 좌우 `24px`를 사용하고 상태 아이콘은 `24×24px`로 표시한다.
- Banner 본문은 최대 `2줄`까지만 허용하며 더 긴 복구 설명은 상세 Modal 또는 별도 안내 화면으로 연결한다.
- 번역이 길어져도 글자 크기를 줄이지 않고 먼저 너비 확장, 문구 단축과 상세 안내 분리를 적용한다.
- Banner Rail에는 한 번에 `1개`의 Banner만 표시한다.
- 동시에 여러 상태가 발생하면 `Critical > Error > Warning > Info` 순서로 가장 높은 우선순위를 표시하고 나머지는 대기시킨다.
- 대기 상태가 있으면 현재 Banner에 `외 1건`처럼 건수만 보조 표시하며 내용을 자동 순환하지 않는다.
- 현재 상태가 해제되면 대기 중인 다음 상태가 아직 유효한지 다시 확인한 뒤 표시한다. 이미 해제된 상태를 뒤늦게 노출하지 않는다.
- Critical과 Error Banner는 상태가 해결되기 전까지 사용자가 닫을 수 없으며 닫기 아이콘을 표시하지 않는다.
- Warning과 Info Banner는 명시적 닫기 아이콘으로 숨길 수 있고 해당 아이콘은 Keyboard Focus와 접근 가능한 Label을 제공한다.
- Banner를 닫는 동작은 실제 상태 해결로 처리하지 않는다. 같은 상태는 상태값이 바뀌기 전까지 반복해서 다시 띄우지 않는다.
- 사용자가 숨긴 상태라도 중요도가 Error 또는 Critical로 상승하면 새 우선순위 상태로 다시 표시한다.
- Banner 등장은 위쪽 `16px` 지점에서 제자리로 내려오는 Vertical Slide와 Fade를 `180ms` 동안 적용한다.
- Banner 퇴장은 위쪽 방향 Slide와 Fade를 `140ms` 동안 적용한다.
- Banner가 표시된 뒤에는 흔들림, Bounce와 반복 Pulse 없이 정지 상태를 유지한다.
- `Reduce Motion`에서는 Slide를 제거하고 등장·퇴장 모두 `100ms` Fade만 사용한다.
- Inline Message는 원인이 있는 입력 요소나 Button 바로 아래에 배치한다.
- 별도 카드 Fill 없이 Semantic 상태 아이콘, 짧은 문구와 `2px` 세로 Accent Line으로 구성한다.
- Accent Line과 아이콘에는 Semantic Color를 사용하고 문구는 가독성이 확보된 Ink Navy를 기본으로 한다.
- 한 입력 오류를 화면 상단 Toast로 다시 알리지 않고 원인과 가장 가까운 Inline Message 한 곳에서 해결 방법을 제공한다.
- 여러 입력에 오류가 있으면 각 입력에 지역적으로 표시하고, 제출 시 최초 오류 입력으로 Keyboard Focus를 이동한다.
- 일반 도움말과 보조 조건은 `Caption/S 16/22px`와 `16×16px` 아이콘을 사용한다.
- 플레이어가 행동을 수정해야 하는 오류와 필수 조건은 `Body/M 18/28px`와 `20×20px` 아이콘을 사용한다.
- 같은 위치에서 도움말이 오류로 전환되면 두 문구를 동시에 쌓지 않고 오류가 도움말을 대체한다.
- 강조를 위해 임의 Bold나 더 큰 Display Font를 사용하지 않고 Semantic 아이콘, Accent와 명확한 문구로 우선순위를 전달한다.
- 방 코드 입력처럼 검증 메시지가 자주 발생하는 Form은 입력 요소 아래에 최소 `28px` Inline Message 영역을 미리 예약한다.
- 드물게 발생하는 보조 안내는 빈 영역을 상시 만들지 않고 필요할 때 콘텐츠 높이를 확장한다.
- 같은 화면 안에서 검증 Form마다 예약 방식과 동적 확장 방식을 임의로 섞지 않고 화면 단위로 일관되게 적용한다.
- 예약 영역에는 메시지가 없을 때 장식 Placeholder나 의미 없는 문구를 표시하지 않는다.
- Inline Message 등장과 도움말·오류 교체는 위치 이동 없이 `120ms` Fade로 처리한다.
- 문구가 교체될 때 기존 문구와 새 문구를 동시에 읽을 수 있는 상태로 오래 겹치지 않게 짧은 Crossfade 또는 순차 Fade를 사용한다.
- `Reduce Motion`에서도 공간 이동이 없는 `120ms` Fade는 유지하며 점멸과 반복 Animation은 사용하지 않는다.

### 8.9 Input Field 기본 구조

- Input Field는 Warm Ivory Fill, Ink Navy `2px` Border와 Ink Navy 입력 텍스트를 사용하는 밝은 Field를 기본으로 한다.
- 입력 가능한 영역은 항상 닫힌 외곽선으로 표시하며 Underline만 사용하는 형태는 사용하지 않는다.
- Field Label은 입력값과 분리해 위쪽에 상시 표시하고 Placeholder가 Label 역할을 대신하지 않게 한다.
- 역할에 따라 Field의 기본 Fill·Border를 Amber 또는 Teal로 바꾸지 않는다.
- Focus, Error, Disabled 상태는 Border 외에 Focus Ring, 상태 아이콘과 Inline Message를 함께 사용해 구분한다.
- 비밀번호나 방 코드 가림, 복사와 지우기 같은 보조 기능이 필요한 경우 Field 내부 오른쪽에 기능 아이콘 영역을 별도로 둔다.
- 1920×1080 기준 단일 행 Input Field 높이는 `56px`, 좌우 Padding은 각각 `16px`로 한다.
- 일반 Button과 같은 높이를 사용해 나란히 배치할 때 수평 기준선을 맞추고 독립적인 Compact·Large 높이를 임의로 추가하지 않는다.
- 오른쪽 보조 아이콘이 있으면 텍스트 영역이 아이콘 입력 영역과 겹치지 않도록 별도의 내부 여백을 확보한다.
- Field Label은 `Label/L`, Noto Sans KR Medium 500, `22/28px`를 사용한다.
- 입력값과 Placeholder는 `Body/M`, Noto Sans KR Regular 400, `18/28px`를 사용한다.
- Label과 Input Field 사이는 `8px` 간격을 둔다.
- Placeholder의 색과 문구만으로 필수 여부나 오류 상태를 전달하지 않는다.
- Input Field 너비 Variant는 `Short 320px`와 `Standard 400px` 두 단계로 제한한다.
- 방 코드와 짧은 고정 형식 값에는 Short를, 사용자 이름과 일반 텍스트에는 Standard를 사용한다.
- 가용 폭이 Variant보다 좁으면 부모 컨테이너 폭까지 축소할 수 있지만 정해진 두 Variant 사이의 임의 너비는 새 Token으로 추가하지 않는다.
- Field Label의 번역 길이는 Field 자체 너비를 임의로 바꾸는 이유가 되지 않으며 Label 줄바꿈 또는 Form Layout으로 해결한다.
- Input Field가 Focus를 받으면 기존 Ink Navy Border를 유지하고 바깥쪽에 Playful Yellow `2px` Focus Ring을 표시한다.
- Focus Ring은 Layout 크기와 입력 영역에 포함하지 않으며 주변 Form 요소를 밀어내지 않는다.
- Caret는 Ink Navy로 명확히 표시하고 Field의 위치 이동, Scale 확대와 지속 Pulse는 사용하지 않는다.
- Focus와 Error가 동시에 존재하면 Error Border·상태 아이콘·Inline Message를 유지한 채 외부 Yellow Focus Ring을 함께 표시한다.
- Error 상태에서는 기본 Border를 Error `#E66050` `2px`로 바꾸고 Field 오른쪽에 `20×20px` Error 아이콘을 표시한다.
- Error Inline Message는 Field 아래 예약 영역에서 원인과 수정 방법을 직접 설명한다.
- Error 상태에서도 Warm Ivory Fill과 입력 텍스트색을 유지해 사용자가 잘못된 값을 계속 읽고 수정할 수 있게 한다.
- Field 흔들림, Error 전체 Fill, 반복 점멸과 자동 Focus 탈취는 사용하지 않는다.
- Disabled Input은 Disabled Surface `#D2CEC5`, Border `#85868A`, Text `#454B55`를 사용하고 Focus, Caret와 입력을 허용하지 않는다.
- Read-only Input은 Warm Ivory Fill과 Ink Navy Border·Text를 유지하며 오른쪽에 Lucide `lock` 아이콘과 필요한 경우 `copy` 기능을 표시한다.
- Read-only 값은 Keyboard Focus, 텍스트 선택과 복사가 가능해야 하며 입력 Caret와 편집은 허용하지 않는다.
- Label 또는 접근 가능한 설명에 `읽기 전용` 상태를 포함해 Lock 아이콘만으로 의미를 전달하지 않는다.
- 방 코드처럼 공유해야 하는 값은 Disabled가 아니라 Read-only를 사용한다.
- 허용되지 않는 문자와 최대 길이 초과는 입력 단계에서 즉시 차단하되 입력 중 Error Message를 반복 노출하지 않는다.
- 필수값, 최소 길이와 형식 오류는 Field에서 Focus가 이탈하거나 Form을 제출할 때 검증한다.
- 오류가 한 번 표시된 뒤 사용자가 값을 수정하면 해당 로컬 규칙은 실시간으로 다시 검증해 해결 즉시 Error 상태를 제거한다.
- 방 존재 여부, 인증과 네트워크 같은 서버 검증은 제출 후에만 실행하며 응답을 기다리는 동안 중복 제출을 막는다.
- 서버 오류가 발생해도 입력값을 유지하고 Field의 Inline Message에서 복구 방법을 제공하며 같은 내용을 Toast로 중복 표시하지 않는다.

### 8.10 Switch와 Checkbox 사용 구분

- 자막, 모션 감소와 음소거처럼 변경 즉시 적용되는 독립 Boolean 설정은 `Switch`를 사용한다.
- 여러 항목 중 복수 선택, 목록 포함 여부와 명시적 동의 확인은 `Checkbox`를 사용한다.
- 같은 종류의 설정 목록 안에서 Switch와 Checkbox를 임의로 섞지 않고 데이터의 동작 의미에 따라 일관되게 선택한다.
- Switch는 위치와 색상 외에 `켬/끔` 또는 `On/Off` 상태 Label을 함께 제공한다.
- Checkbox는 선택 시 Check 아이콘을 표시하고 색상만으로 선택 여부를 전달하지 않는다.
- 두 Component 모두 Label 전체를 클릭 가능한 입력 영역에 포함하고 Keyboard Focus와 Space 입력을 지원한다.
- Switch의 On Track과 Checkbox의 Checked Fill은 Playful Yellow `#F1D66A`를 사용한다.
- On Switch의 Knob과 Checked Checkbox의 Check 아이콘은 Ink Navy를 사용한다.
- Off와 Unchecked는 Warm Ivory Fill과 Ink Navy Border로 표시해 선택 상태와 색상·형태를 함께 구분한다.
- Homeowner Amber·Thief Teal과 Success Green은 Switch·Checkbox의 일반 선택 상태로 사용하지 않는다.
- Switch Track은 `52×28px`, Knob은 `20×20px`를 사용한다.
- Switch의 Hover는 Row 배경에 Ink Navy `4%`, Pressed는 `8%` Overlay를 표시한다. Track·Knob·Text의 불투명도를 함께 낮추거나 Row 크기·위치를 변경하지 않는다.
- Switch의 Focus 조합은 위 Overlay와 기존 Navy Focus Ring을 함께 표시하며, 상호작용 상태와 저장된 On·Off 값은 분리한다. 이 Overlay 수치는 Checkbox 등 다른 Component에 자동 적용하지 않는다.
- 확정 산출물은 [Switch / Base v1 명세](ui_ux/GetOut_Switch_v1_spec.md)와 [한영 QA 기록](ui_ux/GetOut_Switch_v1_qa.md)을 따른다 (S251, 2026-09-08 사용자 디자인 승인). 디자인 승인과 Git 통합·Unity 구현 완료는 별개다.
- Checkbox 시각 영역은 `28×28px`, Component와 Label 사이는 `12px`를 사용한다.
- Checkbox / Base v1은 Checked·Unchecked와 Default·Hover·Pressed·Focus·HoverFocus·PressedFocus·Disabled를 분리한 총 14개 상태로 구성한다. 기존 `__Icon / Select Check v1` 20×20px 인스턴스를 재사용한다.
- Checkbox v1의 기본 Row 폭은 `440px`, 좌우 Padding `12px`, 상하 Padding `8px`, Control 반경 `4px`·안쪽 테두리 `2px`, Row 반경 `8px`를 사용한다. 긴 Label은 줄바꿈하고 Row 높이를 최소 48px에서 늘리며 Control 크기와 수직 중심 정렬을 유지한다.
- Checkbox의 Hover는 Row 배경에 Ink Navy `4%`, Pressed는 `8%` 강조를 표시한다. Focus 조합은 같은 강조와 외곽 Ring을 함께 표시한다. S256에서 별도로 검토·승인한 값이며 Switch 값을 자동 적용한 것이 아니다.
- 확정 산출물은 [Checkbox / Base v1 명세](ui_ux/GetOut_Checkbox_v1_spec.md)와 [한영 QA 기록](ui_ux/GetOut_Checkbox_v1_qa.md)을 따른다 (S256, 2026-09-08 사용자 디자인 승인). 디자인 승인과 Git 통합·Unity 실제 입력 검증은 별개다.
- Switch·Checkbox 설정 Row의 최소 높이는 `48px`로 하고 Label을 포함한 Row 전체를 클릭 가능한 입력 영역으로 유지한다.
- 설정 목록 안에서는 Control과 Label의 수직 중심을 맞추고 Row 사이 높이를 임의로 줄이지 않는다.
- Switch Knob의 On·Off 위치 이동은 `120ms`, Checkbox Check의 등장·퇴장은 `100ms` Fade로 처리한다.
- Knob Bounce, Checkbox Stamp, 회전과 반복 Pulse를 사용하지 않는다.
- 상태가 빠르게 연속 변경되면 현재 보간 위치에서 새 목표 상태로 전환하고 이전 Animation 완료를 기다리지 않는다.
- `Reduce Motion`에서는 Knob 위치를 즉시 변경하고 Track 색과 Check만 `80ms` Fade로 전환한다.
- Switch·Checkbox가 Keyboard Focus를 받으면 Label을 포함한 설정 Row 전체 바깥에 Ink Navy `2px` Focus Ring을 표시한다.
- Focus Ring과 Row 사이에는 `2px` 간격을 두고 Layout 크기나 클릭 영역에는 포함하지 않는다.
- On·Checked 여부와 관계없이 같은 Navy Focus Ring을 사용하며 선택 상태의 Playful Yellow와 Focus 의미를 분리한다.
- Focus 상태에서 Row 위치 이동, 확대와 손그림 화살표를 사용하지 않는다.
- Disabled Switch·Checkbox는 숨기거나 Row 전체 투명도를 일괄 낮추지 않고 Disabled Surface `#D2CEC5`, Border `#85868A`, Label `#454B55`를 사용한다.
- Disabled에서도 Switch Knob 위치와 Checkbox Check 형태를 유지해 현재 설정값을 확인할 수 있게 한다.
- Disabled Row는 Keyboard Focus, Hover, Space 입력과 전환 Motion을 허용하지 않는다.
- 비활성 이유를 추론하기 어려우면 Label 아래의 Inline Message 또는 설정 패널의 인접 안내 영역에서 이유를 제공한다.

### 8.11 Slider 기본 구조

- 확정 산출물은 [Slider / Base v1 명세](ui_ux/GetOut_Slider_v1_spec.md)와 [한영 QA 기록](ui_ux/GetOut_Slider_v1_qa.md)을 따른다 (S253, 2026-09-08 사용자 디자인 승인). 디자인 승인과 Git 통합·Unity 구현 완료는 별개다.
- Slider는 저채도 중립색 Track, Playful Yellow `#F1D66A` 진행 구간과 Ink Navy Handle을 사용한다.
- Slider v1의 중립 Track은 Navy 24%를 사용한다. Yellow 진행선은 Ivory 배경에서 대비가 낮은 보조 표시이며, Navy Handle과 현재 숫자를 함께 유지한다. 이 디자인 승인을 고대비 Track 또는 제품 전체 접근성 검증 완료로 해석하지 않는다.
- 역할색과 Semantic Color를 일반 Slider 진행 구간에 사용하지 않는다.
- 현재 값은 Handle 위치와 함께 숫자 Label로 항상 표시하며 색상이나 위치만으로 값을 전달하지 않는다.
- 음량은 `%`, 감도는 프로젝트에서 정의한 소수점 자릿수처럼 단위와 정밀도를 일관되게 표시한다.
- 장식용 Gradient, Glow와 역할별 Track 변형을 사용하지 않는다.
- Slider Label 전체와 현재 수치가 하나의 설정 Row로 읽히도록 정렬한다.
- Slider의 시각 Track은 `320×8px`, Handle은 `24×24px`, 설정 Row의 기본·최소 높이는 `64px`를 사용한다.
- 긴 한국어·영어 Label은 줄바꿈하고 Row 높이만 필요한 만큼 확장한다. Track·Handle·값 표시 영역의 폭은 줄이지 않으며 Focus Ring도 확장된 Row에 맞춘다.
- Slider v1 기본 Row 폭은 `640px`로, Label `192px` + 간격 `16px` + 입력 영역 `348px` + 간격 `12px` + 값 표시 영역 `72px`로 구성한다. 입력 영역의 양끝 `14px` 여유로 최대 `28px` Handle의 잘림을 방지한다.
- 마우스 클릭·드래그 영역은 시각 Track보다 넓은 최소 `40px` 높이로 확보하고 Handle 중심과 Track 중심을 맞춘다.
- 값 Label과 Slider Track이 겹치지 않게 고정된 값 표시 영역을 두고 값 변경에 따라 Layout이 흔들리지 않게 한다.
- 설정 목록 안에서 임의의 Compact·Wide Slider 크기를 추가하지 않는다.
- Keyboard 방향키의 기본 Step은 음량 `5%`, 감도 `0.1`로 한다.
- `Shift+방향키`는 음량 `10%`, 감도 `0.5`의 큰 Step을 사용하고 `Home`·`End`는 각각 최솟값·최댓값으로 이동한다.
- 값은 정의된 Min·Max 범위에서 Clamp하며 Key Repeat 중에도 범위를 넘거나 소수점 오차가 누적되지 않게 한다.
- 각 Slider의 Step, 큰 Step, 표시 단위와 소수점 자릿수는 같은 설정 Metadata에서 관리해 표시값과 실제 저장값이 어긋나지 않게 한다.
- Slider가 Keyboard Focus를 받으면 Label과 값 영역을 포함한 설정 Row 전체 바깥에 Ink Navy `2px` Focus Ring을 표시한다.
- Focus Ring과 Row 사이는 `2px` 간격을 두며 Layout과 입력 영역에는 포함하지 않는다.
- 마우스 Hover와 Drag 중에는 Handle을 `24→28px`로 확대하고 상태 해제 시 `24px`로 복귀한다.
- Handle 확대는 `120ms`로 처리하고 Track·Row Layout을 변경하지 않는다. Drag 중 현재 숫자는 입력과 동시에 갱신한다.
- Focus에 Playful Yellow Ring을 추가하지 않아 Yellow 진행 구간과 Focus 의미가 충돌하지 않게 한다.
- Disabled Slider는 중립색 Token으로 전환하되 Handle 위치와 현재 숫자 값을 그대로 유지해 저장된 설정을 읽을 수 있게 한다.
- Disabled 상태에서는 Focus·Hover·Drag와 Keyboard 입력을 모두 차단하며 Handle 확대나 전환 Motion을 재생하지 않는다.
- Slider를 숨기거나 Row 전체에 일괄 투명도를 적용하지 않는다. 현재 값의 가독성과 다른 Disabled Component와의 일관성을 유지한다.

### 8.12 Dropdown

- Dropdown Trigger는 Input Field와 동일한 Box형 구조를 사용해 설정 화면의 시각 문법과 구현 자산을 공유한다.
- 기본 상태는 Warm Ivory Fill, Ink Navy `2px` Border와 Text를 사용하고 오른쪽 끝에 Lucide Chevron Down 아이콘을 배치한다.
- 높이와 좌우 Padding, Label 간격, Focus Ring은 Input Field 규칙을 그대로 따른다.
- 선택된 값은 왼쪽 정렬하고 Chevron 영역을 오른쪽에 고정해 한국어·영어 길이가 달라도 아이콘 위치가 흔들리지 않게 한다.
- 밑줄형이나 좌우 순환 버튼형은 기본 Dropdown으로 사용하지 않는다. 선택지가 여러 개인 설정에서 탐색 가능성과 현재 값 인지가 떨어질 수 있기 때문이다.
- 목록은 Trigger 아래에 떠 있는 Popover로 열고 Trigger와 같은 너비 및 정렬 축을 사용한다.
- 화면 아래 공간이 부족할 때만 Trigger 위쪽으로 열며, 다른 설정 Row를 밀어내지 않는다.
- 한 번에 최대 `6개` 항목을 노출하고 그 이상은 Popover 내부 Scroll로 탐색한다.
- Popover 밖 클릭과 `Esc`는 선택을 변경하지 않고 목록만 닫는다.
- 중앙 Modal이나 Inline 확장은 기본 Dropdown 패턴으로 사용하지 않는다.
- 현재 선택된 항목은 Playful Yellow Fill과 Ink Navy Text를 사용하고 오른쪽에 Navy Check 아이콘을 함께 표시한다.
- Hover 항목은 옅은 중립색 배경으로 구분하며, 선택된 항목의 Yellow Fill보다 시각적 우선순위가 낮아야 한다.
- 선택 여부를 색상만으로 전달하지 않고 Check 아이콘을 병기한다. 항목 Text와 Check가 겹치지 않도록 오른쪽 아이콘 영역을 고정한다.
- Navy Fill이나 Check 단독 표현은 기본 선택 상태로 사용하지 않는다. 기존 Switch·Checkbox의 선택 색상 문법을 재사용한다.
- Keyboard Focus 상태에서 `Enter` 또는 `Space`로 목록을 열고 `위/아래 방향키`로 항목을 탐색한다.
- 탐색 중인 항목은 실제 선택값과 분리하며 `Enter`로 확정할 때만 Trigger 값과 연결된 설정을 변경한다.
- `Esc`는 변경을 적용하지 않고 목록을 닫으며 Focus는 Dropdown Trigger로 되돌린다.
- 목록 처음과 끝에서 방향키 입력은 순환하지 않고 경계에 머문다. 항목이 Scroll 영역 밖에 있으면 Focus 이동과 함께 해당 항목이 보이도록 Scroll한다.
- 목록이 닫힌 상태의 방향키 입력만으로 값을 즉시 변경하지 않는다.
- Dropdown이 열릴 때 Popover는 Trigger 방향에서 `4px` 이동하며 Fade In하고 Chevron은 `180°` 회전한다. 지속 시간은 `140ms`로 한다.
- 닫힐 때는 반대 방향의 `4px` 이동과 Fade Out, Chevron 원위치 회전을 `100ms`로 처리한다.
- 위쪽으로 열리는 경우 Slide 방향도 위쪽으로 반전해 Popover의 출처가 Trigger임을 유지한다.
- Scale·Bounce·Overshoot는 사용하지 않으며 Motion 중에도 Trigger와 Popover의 정렬 축은 고정한다.
- Reduce Motion에서는 Slide와 Chevron 회전을 제거하고 `80ms` Fade만 사용한다.
- Disabled Dropdown은 Fill·Border·Text·Chevron을 Disabled 중립색 Token으로 전환하되 현재 선택값과 Chevron 형태를 유지한다.
- Disabled 상태에서는 Mouse·Keyboard Focus, 목록 열기, Hover와 Motion을 모두 차단한다.
- 전체 불투명도를 일괄 낮추거나 Chevron을 제거하지 않는다. 값의 가독성과 Dropdown이라는 Component 인지를 유지한다.

### 8.13 설정 Category Navigation

- 설정 화면은 왼쪽 세로 Category 목록과 오른쪽 설정 Content의 2열 구조를 기본으로 사용한다.
- 현재 Category에는 Playful Yellow Marker를 사용하고 Text와 형태 변화도 함께 제공해 색상만으로 선택 상태를 전달하지 않는다.
- Category가 늘어나도 가로 공간과 번역 길이에 영향을 덜 받도록 상단 가로 Tab이나 Segmented Button을 기본 구조로 사용하지 않는다.
- Category를 변경해도 왼쪽 Navigation 위치와 너비는 유지하며 오른쪽 Content만 교체한다.
- Keyboard Focus 순서는 왼쪽 Category 목록을 먼저 탐색한 뒤 선택된 Category의 오른쪽 설정 항목으로 이동하도록 구성한다.
- 기준 해상도 `1920×1080`에서 Category Navigation 너비는 `240px`, 각 항목 높이는 `56px`, 항목 사이 간격은 `8px`로 한다.
- Category Text는 한 줄을 기본으로 하고 말줄임이 필요한 번역은 Tooltip이나 접근성 Label로 전체 이름을 제공한다.
- Navigation과 오른쪽 Content 사이의 간격은 별도 Layout Token으로 관리하며 Navigation 너비를 임의로 늘려 긴 Text에 대응하지 않는다.
- 각 Category 항목은 `24px` Lucide 아이콘과 Text Label을 함께 사용하고 두 요소 사이 간격은 `12px`로 한다.
- 아이콘은 그래픽·오디오·조작·게임플레이처럼 Category의 기능을 직접 설명하는 단순한 Utility Symbol을 선택한다.
- Category 아이콘을 Custom Doodle로 제작하지 않는다. 장식보다 빠른 탐색과 기존 Utility Icon 체계의 재사용을 우선한다.
- 선택 여부를 아이콘만으로 표현하지 않고 Yellow Marker와 Text 상태를 함께 사용한다.
- 현재 선택된 Category는 왼쪽 `4px` Playful Yellow Marker, 옅은 Yellow 배경, Ink Navy Bold Text와 아이콘으로 표시한다.
- 선택 배경은 Dropdown·Switch의 강한 Yellow Fill보다 낮은 강도로 사용해 Navigation과 실제 설정값의 선택 상태를 구분한다.
- Marker는 항목 높이 안에 포함하고 Layout 너비를 바꾸지 않으며 Category 변경 시 Text나 아이콘 위치가 흔들리지 않게 한다.
- 항목 전체를 원색 Yellow로 채우거나 배경 변화 없이 Marker만 표시하는 방식은 기본 선택 상태로 사용하지 않는다.
- Category 목록에 Focus가 있을 때 `위/아래 방향키`는 Focus만 이동하고 Content를 즉시 변경하지 않는다.
- `Enter` 또는 `Space`로 Focus된 Category를 선택하며, 선택 후에도 Focus는 해당 Category 항목에 유지한다.
- `Tab`은 선택된 Category의 오른쪽 Content에 있는 첫 번째 활성 설정 항목으로 이동하고 `Shift+Tab`은 Category 목록으로 돌아간다.
- Category 목록의 처음과 끝에서 방향키 탐색은 순환하지 않고 경계에 머문다.
- Focus된 Category와 현재 선택된 Category가 다를 수 있으므로 두 상태를 별개의 시각 상태로 구현한다.
- Keyboard Focus가 있는 Category 항목 전체 바깥에 Ink Navy `2px` Focus Ring을 표시하고 항목과 Ring 사이에는 `2px` 간격을 둔다.
- Focus Ring은 Layout과 Hit Area 크기를 바꾸지 않으며 현재 선택된 Category의 Yellow Marker·옅은 Yellow 배경 위에도 함께 표시할 수 있어야 한다.
- Yellow Focus Ring이나 중립 배경 변화만으로 Focus를 표시하지 않는다. Yellow는 Selected, Navy Ring은 Focus라는 의미를 유지한다.
- Category를 선택하면 기존 Content를 Fade Out한 뒤 새 Content를 Fade In하는 총 `140ms` 전환을 사용한다.
- 전환 중에는 왼쪽 Navigation을 고정하고 오른쪽 Content의 위치와 크기를 변경하지 않는다.
- Slide·Scale·Bounce는 사용하지 않으며 빠르게 Category를 연속 선택하면 이전 전환을 취소하고 마지막 선택만 반영한다.
- Reduce Motion에서는 Fade를 제거하고 Content를 즉시 교체한다.
- 설정 화면이 열려 있는 동안에는 Category별 Content Scroll 위치를 각각 유지한다.
- 다른 Category를 확인한 뒤 돌아오면 이전 Scroll 위치와 마지막 Focus 항목을 복원하되, 해당 항목이 비활성화되었거나 사라졌다면 가장 가까운 활성 항목으로 Focus를 이동한다.
- 설정 화면을 닫았다가 다시 열면 각 Category Scroll 위치를 맨 위로 초기화하고 첫 번째 활성 항목에서 시작한다.
- 모든 Category가 하나의 Scroll 위치를 공유하거나 Category 전환마다 즉시 맨 위로 초기화하지 않는다.
- 설정 Content의 Scrollbar는 Content가 Viewport를 넘을 때만 표시한다.
- Scrollbar의 시각 너비는 `8px`, Mouse Hit Area 너비는 `20px`로 하고 Content와 겹치지 않는 전용 Gutter에 배치한다.
- Track은 중립색, Thumb은 Ink Navy를 사용하며 Thumb의 최소 시각 길이는 `40px`로 유지한다.
- Scrollbar가 나타나거나 사라질 때 Content 너비가 변하지 않도록 Gutter 공간은 Layout에 항상 예약한다.
- 항상 노출하거나 Scroll 중 자동으로 숨기는 방식은 기본 설정 Content에 사용하지 않는다.
- Scrollbar Thumb에 Mouse Hover하거나 Drag할 때 시각 너비를 `8→12px`로 확대하고 Ink Navy 색상은 유지한다.
- 확대는 `120ms`로 처리하며 `20px` Gutter 중앙을 기준으로 커져 Content나 Track 위치를 움직이지 않는다.
- Drag가 끝나고 Pointer가 Hit Area 밖으로 나가면 Thumb은 `12→8px`로 복귀한다.
- Hover·Drag 피드백에 Playful Yellow를 사용하지 않는다. Yellow의 선택 의미와 Scroll 조작 상태를 분리한다.
- Reduce Motion에서는 크기를 즉시 전환한다.

### 8.14 Setting Row

- 오른쪽 설정 Content의 기본 Row는 왼쪽 Label·설명 영역과 오른쪽 Control·현재 값 영역으로 나누는 2열 구조를 사용한다.
- Label·설명은 왼쪽 정렬하고 Control·현재 값은 오른쪽 열의 고정된 시작 축에 맞춰 설정 종류가 달라도 비교하기 쉽게 한다.
- Slider의 숫자 값, Dropdown, Switch와 Checkbox 등은 오른쪽 Control 영역 안에서 일관된 정렬 규칙을 사용한다.
- 설명이 길거나 Key Binding처럼 조작 요소가 복수인 항목은 Label 아래에 Control을 배치하는 세로형 Row Variant를 허용한다. 또한 Content 폭이 좁아 Label·열 간격·Control의 정상 치수를 함께 유지할 수 없는 항목에도 세로형을 허용한다. 예를 들어 544px Content에서는 Slider의 조작부·값 432px를 축소하지 않고 세로형으로 배치할 수 있다. 전체 화면의 자동 전환 임계값은 화면 조립 단계에서 별도로 정한다. (2026-09-08 S257 제작 범위 승인)
- 기본 설정마다 독립 Card를 사용하지 않는다. 반복되는 장식과 시각적 분절을 줄여 빠른 탐색을 우선한다.
- 기본 Setting Row의 최소 높이는 `72px`, 상하 Padding은 `12px`, 왼쪽·오른쪽 열 사이 간격은 `32px`로 한다.
- Label·설명이나 Control 높이 때문에 내용이 늘어나면 고정 높이로 자르지 않고 Row 높이를 확장한다.
- 인접한 Row 사이에는 낮은 대비의 중립색 `1px` Divider를 사용하되 첫 Row 위와 마지막 Row 아래에는 중복 Divider를 만들지 않는다.
- Divider는 Content 열 전체 폭을 기준으로 정렬하고 각 Row의 Focus Ring이나 Hit Area와 겹치지 않게 한다.
- 한 Category 안의 설정은 의미가 가까운 항목끼리 Section 제목으로 그룹화하고 각 Section 내부는 연속된 Setting Row로 구성한다.
- Section은 기본적으로 모두 펼쳐두며 제목 자체를 접기·펼치기 Control로 사용하지 않는다.
- Section 사이에는 Row 내부 간격보다 큰 여백을 사용해 별도 Card나 강한 배경 없이도 정보 계층을 구분한다.
- 항목 수가 적더라도 하나의 긴 무제목 목록으로 합치지 않고 사용자가 예상할 수 있는 기능 단위로 이름을 제공한다.
- Accordion은 항목 수가 매우 많아 별도 UX 검토가 필요한 화면에서만 예외적으로 사용한다.
- Section 제목은 Ink Navy `22px/700` Text와 왼쪽 `4×24px` Playful Yellow Marker로 구성한다.
- Marker와 제목 Text 사이 간격은 `12px`, 이전 Section 또는 Content 시작점과의 위 간격은 `32px`, 제목과 첫 Setting Row 사이 간격은 `12px`로 한다.
- Category의 첫 Section에서도 제목 위 `32px` 공간을 유지해 Content Header와 설정 목록을 분리한다.
- Section 제목에 Display Font나 굵은 밑줄을 사용하지 않는다. 설정 정보 계층 안에서는 Noto Sans KR의 명료성을 우선한다.

### 8.15 설정 적용과 저장

- 음량·마우스 감도·자막·일반 접근성처럼 안전하게 되돌릴 수 있는 설정은 변경 즉시 적용하고 자동 저장한다.
- 해상도·화면 모드·출력 Display처럼 화면을 보거나 조작하기 어렵게 만들 수 있는 설정은 변경 후 별도의 확인·복구 절차를 사용한다.
- 위험 설정은 사용자가 명시적으로 유지하기 전까지 이전 값을 보존하고, 확인하지 못하면 자동으로 이전 값으로 되돌린다.
- 즉시 저장 항목과 확인이 필요한 항목은 같은 Setting Row 구조를 사용하되, 확인 필요 여부와 처리 방식은 설정 Metadata로 관리한다.
- 모든 설정에 공통 `적용` 버튼을 강제하지 않는다. 변경되지 않은 값까지 한꺼번에 저장하거나 화면을 이탈할 때 저장 여부를 다시 판단하게 하지 않는다.
- 적용·저장 실패 시 값을 성공한 것처럼 표시하지 않고 해당 Setting Row 아래 Inline Error와 재시도 수단을 제공한다.
- 위험한 화면 설정을 임시 적용한 뒤 `15초` 확인 Countdown을 시작하고, 시간 안에 유지 의사가 확인되지 않으면 이전 값으로 자동 복구한다.
- Countdown은 화면 재동기화가 끝나 확인 UI가 실제로 표시된 시점부터 시작하며 Application이 Focus를 잃으면 감소를 일시 정지한다.
- 자동 복구 후에는 이전 값이 복원되었다는 Toast를 표시하고 복구 결과를 설정 저장소에 반영한다.
- 화면 설정 확인 Modal에서 `변경 유지`는 Primary Button, `되돌리기`는 Secondary Button으로 배치한다.
- Modal이 열릴 때 Keyboard 초기 Focus는 `되돌리기`에 두고 `Esc`도 즉시 이전 설정으로 되돌리는 동작에 연결한다.
- `Enter`는 현재 Focus된 Button만 실행하며 자동으로 `변경 유지`를 선택하지 않는다.
- Countdown 만료, `되돌리기` 선택, `Esc` 입력은 모두 동일한 복구 경로를 사용해 결과가 달라지지 않게 한다.
- 화면 설정 확인 Modal에는 남은 시간을 초 단위 숫자 Text와 Linear Progress Bar로 함께 표시한다.
- 숫자 Text를 시간 판단의 주 정보로 사용하고 Progress Bar는 전체 `15초` 중 남은 비율을 보조적으로 보여준다.
- Countdown 감소를 색상 변화만으로 알리지 않으며 마지막 구간에도 Flash·Shake·Pulse 같은 긴급 Motion을 사용하지 않는다.
- Progress는 시간이 줄어들수록 감소하는 한 방향으로 표시하고 Countdown 일시 정지 시 숫자와 Bar를 모두 정지한다.
- Reduce Motion에서도 숫자 갱신과 Bar 길이 변화는 유지하되 추가 전환 Animation은 사용하지 않는다.
- 즉시 저장이 성공하면 해당 Setting Row의 Control 영역 오른쪽에 Success Check 아이콘과 `저장됨` Text를 `1.5초` 동안 표시한다.
- 성공 표시는 Layout 공간을 미리 예약하거나 Overlay로 배치해 등장·퇴장할 때 Control 위치가 흔들리지 않게 한다.
- Slider처럼 값이 연속 변경되는 Control은 Drag 또는 Keyboard 연속 입력이 끝난 뒤 한 번만 성공 표시를 갱신한다.
- 성공 Toast는 사용하지 않으며 저장 실패는 사라지는 성공 표시 대신 해당 Row 아래의 지속적인 Inline Error와 재시도 동작으로 처리한다.
- 성공 표시는 `100ms` Fade In/Out을 사용하고 Reduce Motion에서도 동일한 짧은 Fade만 유지한다.
- `기본값 복원`은 전체 설정이나 개별 Row가 아닌 현재 선택된 Category 단위로 제공한다.
- 복원 Control은 오른쪽 Content의 Category Header에 Secondary Button으로 배치하고 복원 대상 Category 이름을 확인 Modal에 명시한다.
- 복원 전에는 반드시 확인 Modal을 표시하며 Modal의 취소·닫기·`Esc`는 아무 값도 변경하지 않는다.
- 각 Setting Row에 개별 복원 아이콘을 반복 배치하지 않고 전체 설정을 한 번에 복원하는 동작도 기본 화면에 노출하지 않는다.
- 기본값과 동일한 Category에서는 복원 Button을 Disabled 처리하고 이유를 `이미 기본값입니다`로 제공한다.
- 복원 확인 후 해당 Category의 기본값을 즉시 적용하고 저장하며 별도의 미리보기·`적용` 단계를 추가하지 않는다.
- 복원 대상에 해상도·화면 모드·출력 Display가 포함되면 기본값 적용 직후 동일한 `15초` 화면 설정 확인 절차를 실행한다.
- 복원이나 저장이 일부 실패하면 성공한 항목과 실패한 항목을 구분하고 실패 Row에 Inline Error·재시도를 제공한다. Category 전체를 성공한 것처럼 표시하지 않는다.
- 복원이 완료되면 Category Header 근처에 `기본값으로 복원됨` 상태를 짧게 표시하고 복원 Button을 Disabled 상태로 갱신한다.
- 설정 화면은 우측 상단 Close 아이콘과 `Esc`로 닫으며 두 입력은 동일한 이전 화면 복귀 동작을 실행한다.
- Close 아이콘은 최소 `48×48px` Hit Area와 접근성 Label `설정 닫기`를 제공하고 Lucide `X`를 사용한다.
- 즉시 저장이 진행 중이면 종료 요청 후 저장 완료 또는 실패 결과를 처리한 뒤 닫고, 입력 중복으로 종료가 여러 번 실행되지 않게 한다.
- 위험 화면 설정 확인 Modal이 열려 있을 때 Close와 `Esc`는 설정 화면을 닫지 않고 먼저 Modal의 `되돌리기` 동작을 실행한다.
- 하단에 중복 `뒤로` Button이나 Apply/Cancel Footer를 추가하지 않는다.

### 8.16 Tooltip

- Tooltip은 아이콘의 의미, 잘린 Label의 전체 Text, Disabled 사유처럼 화면에 항상 노출할 필요가 없는 보조 설명에 사용한다.
- Mouse Pointer가 대상 Hit Area에 `500ms` 머물면 표시하고, Keyboard Focus로 대상에 진입하면 지연 없이 즉시 표시한다.
- Pointer가 대상을 벗어나거나 Keyboard Focus가 이동하면 Tooltip을 닫는다. Tooltip 자체는 기본적으로 Focus를 받거나 상호작용하지 않는다.
- 하나의 Tooltip이 열린 뒤 같은 그룹의 인접 대상 사이를 이동할 때는 재표시 지연을 단축해 연속 탐색을 방해하지 않는다.
- Click을 Tooltip의 유일한 표시 방식으로 사용하지 않으며 핵심 조작법이나 오류 해결 정보를 Tooltip에만 숨기지 않는다.
- Tooltip은 대상 Hit Area에서 `8px` 떨어진 위치에 배치하고 기본 방향 우선순위는 `위→아래→오른쪽→왼쪽`으로 한다.
- 우선 방향에서 화면 Safe Area나 상위 Panel 경계를 벗어나면 다음 방향으로 자동 반전하며 최종 위치는 Viewport 안으로 Clamp한다.
- Mouse Cursor가 아니라 대상 Component의 Bounds를 기준으로 위치를 계산해 Pointer 이동 중 Tooltip이 따라다니지 않게 한다.
- Tooltip이 대상 Component, 현재 Focus Ring 또는 중요한 Control Text를 가리지 않도록 가능한 방향 중 겹침이 가장 적은 위치를 선택한다.
- Tooltip Surface는 Ink Navy Fill, Warm Ivory Text와 대상 방향을 가리키는 작은 꼬리로 구성한다.
- 본문 Text는 `16px/22px`, 내부 Padding은 상하 `8px`·좌우 `12px`, 최대 너비는 `320px`로 한다.
- 긴 설명은 최대 너비 안에서 자연스럽게 줄바꿈하되 제목·본문처럼 복잡한 계층이나 Button을 넣지 않는다.
- 꼬리는 Tooltip 배치 방향에 맞춰 위치를 바꾸며 대상 Bounds의 중앙을 향하되 모서리 Radius를 침범하지 않는다.
- Yellow Fill이나 Ivory Panel형 Tooltip은 기본 스타일로 사용하지 않는다. Tooltip을 선택·주 행동이 아닌 보조 정보로 유지한다.
- Tooltip은 위치 이동 없이 `100ms` Fade In/Out으로 등장·퇴장한다.
- Slide·Scale·Bounce는 사용하지 않으며 자동 배치 방향이 바뀌어도 Motion 방향을 추가하지 않는다.
- Tooltip이 다른 대상으로 즉시 전환될 때는 기존 Tooltip을 Fade Out한 뒤 새 Tooltip을 Fade In하되 전체 전환이 지연되어 탐색을 방해하지 않게 한다.
- Reduce Motion에서도 동일한 `100ms` Fade를 사용한다.

### 8.17 Key Binding

- 조작 설정의 현재 입력은 실제 Keyboard Key를 연상시키는 Keycap과 키 이름 Text로 표시한다.
- Keycap은 Warm Ivory Fill, Ink Navy Border와 Text를 사용해 일반 Label과 입력 가능한 Control을 구분한다.
- `W`처럼 짧은 키는 최소 너비를 유지하고 `Left Shift`, `Mouse 1`처럼 긴 이름은 좌우 Padding을 유지하며 너비가 늘어나게 한다.
- Key 이름은 OS나 Device가 제공하는 원시 Code를 그대로 노출하지 않고 Localization 가능한 표시 이름으로 변환한다.
- Input Field Box나 배경 없는 Text만으로 Key Binding을 표시하지 않는다.
- Keycap의 시각 높이와 최소 너비는 `40px`, 실제 Hit Area의 최소 크기는 `48×48px`, 좌우 Padding은 `12px`로 한다.
- Key 이름 Text는 `16px/22px`, Border는 Ink Navy `2px`, 기본 Radius는 다른 소형 Control과 같은 Token을 사용한다.
- Hit Area는 Keycap 중심을 기준으로 확장하며 인접 Keycap이나 다른 Control의 Hit Area와 겹치지 않게 한다.
- 긴 표시 이름이 Control 열 너비를 넘으면 임의 축약 대신 사전에 정의한 짧은 Localization 이름을 사용하고 Tooltip로 전체 이름을 제공한다.
- Keycap을 Click하거나 Keyboard Focus 상태에서 `Enter/Space`를 누르면 해당 Setting Row 안에서 Rebinding 입력 대기 상태로 전환한다.
- 입력 대기 중에는 Action Label과 Row 위치를 유지하고 Keycap 영역의 Text를 `키 입력 대기…`로 바꿔 어떤 Action을 수정 중인지 계속 확인할 수 있게 한다.
- 다음 유효 Keyboard·Mouse 입력을 받으면 새 Binding 후보로 처리하며, 후보 검증이 끝나기 전까지 기존 Binding을 보존한다.
- `Esc`는 Rebinding을 취소하고 기존 Keycap·Binding·Focus를 복원한다. Rebinding 시작을 위해 중앙 Modal이나 별도 화면으로 이동하지 않는다.
- 한 번에 하나의 Row만 입력 대기 상태가 될 수 있으며 다른 Keycap을 선택하면 기존 대기를 취소한 뒤 새 Row에서 시작한다.
- Rebinding 입력 대기 상태는 옅은 Playful Yellow Fill, Ink Navy `2px` Border, Keyboard 아이콘과 `키 입력 대기…` Text로 표시한다.
- 입력 대기 Keycap은 기본 Keycap과 동일한 최소 높이와 Hit Area를 유지하되 문구 길이에 맞춰 너비가 늘어날 수 있다.
- 색상만으로 대기 상태를 전달하지 않고 아이콘과 명시적 상태 Text를 함께 사용한다.
- 점멸 Border, 반복 Pulse, 움직이는 Ellipsis 같은 지속 Animation은 사용하지 않는다.
- 입력 대기 진입·종료는 `100ms` 색상 Fade만 사용하며 Reduce Motion에서는 즉시 전환한다.
- 새 Binding 후보가 다른 Action에 이미 사용 중이면 값을 즉시 덮어쓰거나 중복 저장하지 않고 충돌 확인 Modal을 표시한다.
- Modal에는 새 키, 변경하려던 Action, 해당 키를 사용 중인 기존 Action과 교환 후 각 Action에 배정될 키를 명시한다.
- 사용자가 `교환`을 선택하면 두 Action의 Binding을 원자적으로 맞바꾸고 함께 저장해 어느 Action도 미지정 상태로 남지 않게 한다.
- `취소`, Modal Close와 `Esc`는 두 Binding을 모두 변경하지 않고 원래 Rebinding Row의 기존 Keycap·Focus로 돌아간다.
- Binding 교환 저장이 실패하면 두 값을 모두 이전 상태로 복구하고 충돌 Modal을 닫은 뒤 해당 Row에 Inline Error·재시도를 제공한다.
- 충돌 Modal에서 `키 교환`은 Primary Button, `취소`는 Secondary Button으로 표시한다.
- Modal이 열릴 때 Keyboard 초기 Focus는 `취소`에 두며 `Esc`와 Close도 취소 동작을 실행한다.
- `Enter`는 현재 Focus된 Button만 실행하고 자동으로 `키 교환`을 선택하지 않는다.
- 키 교환은 위험·삭제 동작이 아니므로 Warning·Error 색상을 사용하지 않는다.
- Rebinding 중 시스템·메뉴 조작에 예약된 키가 입력되면 후보를 저장하지 않고 해당 Row 아래에 지정 불가 사유를 Inline Message로 표시한다.
- 예약 키 입력 후에는 Rebinding 입력 대기 상태를 유지해 사용자가 별도 재시작 없이 다른 키를 바로 입력할 수 있게 한다.
- Inline Message는 Error 아이콘과 `이 키는 메뉴 조작에 사용되어 지정할 수 없습니다`처럼 원인을 설명하는 Text를 함께 사용한다.
- 예약 키 목록과 사유는 입력 코드에 흩어두지 않고 Binding Metadata에서 관리하며 Keyboard·Mouse 입력별 정책을 동일한 검증 경로로 처리한다.
- `Esc`는 항상 Rebinding 취소로 우선 처리하며 Binding 후보로 사용하지 않는다.
- Rebinding 입력 대기에는 자동 Timeout을 두지 않는다.
- 입력 대기는 유효한 키 지정 완료, `Esc`, 다른 Keycap 선택, 설정 화면 종료 요청처럼 사용자가 명시적으로 종료할 때만 끝난다.
- Application Focus를 잃으면 입력 캡처를 일시 정지하고 Focus를 되찾았을 때 같은 대기 상태를 복원해 다른 Application의 입력을 잘못 등록하지 않게 한다.
- Focus 복귀 시 자동으로 임의 키를 지정하거나 대기를 취소하지 않으며 `키 입력 대기…` 상태를 다시 명확하게 표시한다.
- MVP에서는 Action의 Binding을 미지정 상태로 비우는 기능을 제공하지 않고 항상 하나의 유효 키를 유지한다.
- `Delete`와 `Backspace`도 해제 명령으로 처리하지 않으며 예약 정책을 통과하면 일반 Binding 후보로만 검증한다.
- Keycap을 비우는 별도 Button을 Row에 추가하지 않고 Binding 변경은 새 키 지정 또는 충돌 시 교환으로만 수행한다.
- 기본 Binding 복원은 개별 해제가 아니라 앞서 정의한 조작 Category 단위 `기본값 복원` 흐름을 사용한다.
- 향후 보조 Binding Slot을 지원할 때만 Slot별 해제 정책을 별도 검토한다.
- MVP Binding 후보는 단일 Keyboard Key 또는 단일 Mouse Button으로 제한하고 여러 입력을 조합한 Shortcut은 지원하지 않는다.
- `Shift`, `Ctrl`, `Alt`는 각각 독립된 단일 Key로 지정할 수 있지만 `Ctrl+E`, `Shift+Mouse 1` 같은 조합은 등록하지 않는다.
- 입력 대기 중 Modifier를 누르면 다른 키와의 조합을 기다리지 않고 해당 Modifier 자체를 후보로 처리한다.
- 충돌 검사와 표시 이름은 단일 Input 기준으로 처리하며 조합 표기용 `+` Keycap이나 복수 Keycap UI를 만들지 않는다.
- 향후 조합 Binding이 필요한 Action이 생기면 MVP 규칙을 암묵적으로 확장하지 않고 입력 판정·충돌·표시 사양을 별도로 검토한다.

### 8.18 Progress Bar

- Progress Bar는 하나의 Track 안에서 값에 따라 연속적으로 차오르거나 줄어드는 Solid Fill을 기본 형태로 사용한다.
- Fill의 시작점과 진행 방향은 같은 문맥 안에서 일관되게 유지하고 값이 증가할 때 Track 길이도 같은 방향으로 늘어나게 한다.
- 정확한 값이나 남은 시간이 중요한 경우 숫자·단위 Text를 함께 제공하고 Fill 길이나 색상만으로 정보를 전달하지 않는다.
- Segmented Bar는 명확한 횟수·단계처럼 실제 데이터가 구간으로 나뉠 때만 사용하고 장식 목적으로 임의 분절하지 않는다.
- 손으로 그린 불규칙한 외곽은 공통 Progress Bar에 사용하지 않고 코믹한 성격은 아이콘·상태 색상·짧은 Feedback에 제한한다.
- Progress Bar의 기본 Fill은 Playful Yellow, Track은 중립색을 사용한다.
- 실패 가능성·시간 부족·낮은 자원처럼 위험도를 전달할 때만 Warning·Error·Critical Semantic 색상으로 전환한다.
- 집주인 Amber와 도둑 Teal은 해당 역할의 고유 목표·자원임을 직접 나타내는 Bar에만 사용하고 일반 진행률에는 사용하지 않는다.
- 역할색과 위험 상태가 동시에 필요하면 위험 Semantic 색상을 우선하고 역할 정보는 아이콘·Label로 유지한다.
- 색상 변화만으로 의미를 구분하지 않고 상태 아이콘, Label, 숫자 또는 단위를 함께 표시한다.
- Progress Bar 높이는 Compact `8px`, Standard `12px`, Emphasis `16px` 세 Variant로 제한한다.
- Compact는 HUD의 작은 지속 정보, Standard는 메뉴·Countdown·일반 상호작용, Emphasis는 체력·핵심 목표처럼 우선순위가 높은 정보에 사용한다.
- 같은 정보가 화면 상태에 따라 임의로 다른 높이 Variant로 바뀌지 않게 하고 용도는 Component Metadata에서 지정한다.
- `8/12/16px` 외의 임의 높이를 추가하지 않으며 Variant 간 차이는 높이와 연동된 Radius 외에 색상·Motion 규칙을 공유한다.
- 일반 Progress 값 변화는 Fill 길이를 `120ms Ease-out`으로 보간하며 실제 수치 Text는 지연 없이 현재 값으로 갱신한다.
- 체력·내구도처럼 순간 손실량 파악이 중요한 감소에만 이전 Fill 끝을 `300ms` 동안 따라오는 Loss Trail Variant를 사용한다.
- Loss Trail은 실제 현재 값보다 앞에 남는 보조 Layer이며 입력 판정이나 수치 계산에 사용하지 않는다. 회복·증가에는 표시하지 않는다.
- Countdown·채널링처럼 시간이 일정하게 흐르는 Bar는 시간에 맞춰 연속 Linear로 감소시키고 `120ms` 보간과 Loss Trail을 사용하지 않는다.
- Spring·Overshoot는 사용하지 않으며 Reduce Motion에서는 일반 값과 Loss Trail을 즉시 현재 값으로 전환하되 Countdown의 필수 진행 변화는 유지한다.
- 값이 정의된 위험 임계값에 진입하면 Fill을 해당 Semantic 색상으로 바꾸고 경고 아이콘과 상태 Text를 함께 표시한다.
- 위험 진입 순간에는 경고 아이콘 또는 상태 Indicator에 `140ms` 1회 강조만 재생하고 Bar 전체의 반복 Pulse·Flash는 사용하지 않는다.
- 위험 상태가 유지되는 동안에는 Semantic 색상·아이콘·Text를 안정적으로 유지하고 같은 임계값 안에서 값이 바뀔 때 강조를 반복하지 않는다.
- 값이 임계값 밖으로 회복되면 추가 강조 없이 기본 상태로 복귀하며 임계값 경계의 빈번한 왕복을 막기 위해 데이터 측 Hysteresis를 적용한다.
- Reduce Motion에서는 진입 강조를 제거하고 색상·아이콘·Text를 즉시 전환한다.
- Progress Bar에 Text가 필요한 경우 Bar 위쪽 한 Row에 Label을 왼쪽, 현재 값·단위를 오른쪽 정렬한다.
- Label과 값 Row는 Bar의 시작·끝 축에 맞추고 값의 자릿수가 변해도 Bar 너비와 Label 위치가 흔들리지 않게 한다.
- Text와 Bar 사이 간격은 `8px`로 하며 Compact·Standard·Emphasis 모든 높이 Variant에서 Bar 내부에 Text를 넣지 않는다.
- Label 또는 정확한 값이 필요하지 않은 장식적 진행 표시에서는 Text Row 전체를 생략할 수 있지만 한쪽 Text만 임의로 중앙 배치하지 않는다.
- 위험 아이콘·상태 Text는 Label 영역과 결합하되 오른쪽 숫자 값의 읽기 순서를 침범하지 않는다.
- Progress Bar 너비는 Short `160px`, Standard `240px`, Wide `320px` 세 Variant로 제한한다.
- Short는 작은 HUD 자원, Standard는 일반 상호작용·Countdown, Wide는 설정·핵심 목표처럼 Text와 정밀 값이 필요한 영역에 사용한다.
- 각 화면은 Component 생성 시 너비 Variant를 지정하고 상태 변화 중 임의로 다른 너비로 전환하지 않는다.
- 좁은 Viewport에서는 부모 Safe Area 안에서 정렬·Anchor를 조정하되 Bar 자체를 비율로 찌그러뜨리거나 임의의 중간 너비를 추가하지 않는다.
- 부모 전체 너비 Stretch는 전용 Layout Variant가 명시된 경우에만 사용하고 공통 기본값으로 사용하지 않는다.

### 8.19 Loading Indicator

- 전체 작업량이나 진행률을 계산할 수 있는 Loading은 Determinate Progress Bar와 현재 단계·퍼센트 Text를 사용한다.
- 진행률을 알 수 없는 서버 응답·검색·매칭 대기는 Indeterminate Spinner와 현재 상태 Text를 함께 사용한다.
- Loading Type은 작업 시작 시 결정하고 같은 작업 도중 근거 없이 Determinate와 Indeterminate를 반복 전환하지 않는다.
- Button·Setting Row처럼 일부 기능만 대기할 때는 해당 Component 영역에 Inline Loading을 표시하고 나머지 화면 조작은 가능한 범위에서 유지한다.
- Scene 전환·초기 접속처럼 화면 전체를 안전하게 조작할 수 없는 경우에만 Full-screen Loading Overlay를 사용한다.
- 움직이는 점 Text만으로 Loading을 표현하거나 모든 작업을 Full-screen Overlay로 차단하지 않는다.
- Indeterminate Loading의 기본 시각은 `24×24px` 원형 Ring Spinner와 현재 작업을 설명하는 상태 Text 조합으로 한다.
- Ring은 Ink Navy를 기본색으로 사용하고 배경이 어두우면 Warm Ivory Contrast Variant를 사용한다.
- Spinner와 상태 Text 사이 간격은 `12px`로 하며 Text 없이 Spinner만 표시하는 경우에도 접근성 Label을 제공한다.
- Button 안에서는 기존 Label을 유지할 공간이 부족할 때 Spinner로 대체할 수 있지만 Button 너비와 높이는 Loading 전후 동일하게 유지한다.
- Dot Loader나 Custom 모래시계는 공통 Loading Component로 사용하지 않고 특정 연출이 합의된 화면에서만 별도 Asset으로 검토한다.
- Spinner Ring은 일정한 각속도의 Linear Rotation으로 `800ms`마다 한 바퀴 회전한다.
- 회전 방향과 속도는 Loading이 유지되는 동안 바꾸지 않으며 Ease·가속·감속·Bounce를 사용하지 않는다.
- 여러 Spinner가 동시에 표시되어도 각자의 속도는 같게 유지하고 장식 목적으로 위상을 맞추거나 엇갈리게 연출하지 않는다.
- Reduce Motion에서는 Rotation을 제거하고 정적인 Ring과 `처리 중…` 같은 상태 Text를 유지한다.
- 상태 Text나 접근성 상태 알림이 실제 완료·실패 시점에 갱신되므로 Motion 유무와 관계없이 Loading 상태를 판단할 수 있어야 한다.
- Loading Indicator는 작업 시작 후 `200ms`가 지나도 완료되지 않았을 때 표시한다.
- 한 번 표시된 Indicator는 작업이 먼저 완료되더라도 최소 `400ms` 동안 유지한 뒤 완료 상태로 전환해 짧은 Flash를 막는다.
- Indicator 표시 전에도 요청을 시작한 Button·Control은 Pressed 또는 Loading-disabled 상태로 즉시 바뀌어 입력이 접수되었음을 알린다.
- `200ms` 안에 완료된 작업은 Spinner를 표시하지 않고 결과 상태만 반영한다.
- 최소 표시 시간은 실제 작업 완료를 지연시키는 것이 아니라 시각 Indicator의 제거 시점에만 적용하며 중복 요청은 즉시 차단한다.
- Loading이 `5초` 이상 지속되면 상태 Text를 `평소보다 오래 걸리고 있어요`처럼 장기 대기를 설명하는 문구로 변경한다.
- 장기 대기 문구는 실패로 단정하거나 Countdown을 표시하지 않으며 Spinner는 동일한 상태로 유지한다.
- 모든 작업을 공통 `10초`에 강제 실패시키지 않고 실제 Timeout과 재시도 가능 여부는 서버 요청·Scene Load 등 작업별 Metadata에서 관리한다.
- 작업별 Timeout이 발생하면 Loading을 종료하고 Error 아이콘·원인 Text와 가능한 경우 `재시도` Action을 같은 문맥에 표시한다.
- Timeout 이후 늦게 도착한 이전 요청 결과가 현재 UI 상태를 덮어쓰지 않도록 요청 식별자와 상태를 검증한다.
- Loading 작업마다 취소 가능 여부와 취소 Action을 Metadata로 정의하고 안전하게 중단할 수 있는 작업에만 Secondary `취소` Button을 제공한다.
- 서버 검색·매칭처럼 취소 가능한 작업은 Loading 문맥 안에서 즉시 찾을 수 있는 위치에 `취소`를 표시하고 `Esc`도 같은 취소 동작에 연결할 수 있다.
- 저장·Scene 전환처럼 중간 취소가 데이터나 화면 상태를 깨뜨릴 수 있는 작업에는 취소 Control을 표시하지 않는다.
- 취소 요청 후 실제 중단이 확인될 때까지 Loading 상태를 유지하고 중복 취소 입력을 차단한다.
- 취소 실패 시 기존 작업 상태를 임의로 완료 처리하지 않고 Error와 가능한 다음 행동을 표시한다.
- Full-screen Loading은 가능한 경우 현재 화면을 유지하고 기존 Modal Backdrop과 같은 Ink Navy `60%` Overlay 위 중앙에 Spinner와 상태 Text를 배치한다.
- Background Blur는 사용하지 않으며 Overlay가 열린 동안 아래 화면의 Pointer·Keyboard 입력을 모두 차단한다.
- 중앙 Loading Stack은 Spinner, 상태 Text, 선택적 취소 Button 순서로 배치하고 요소 간 계층과 간격을 고정한다.
- Scene이 이미 제거되어 이전 화면을 유지할 수 없는 전환 구간에서만 Black Background를 Fallback으로 사용한다.
- 공통 Full-screen Loading에 별도 일러스트를 필수로 만들지 않는다. 향후 충분한 Asset과 일정이 확보된 화면만 선택적 Illustration Variant를 검토한다.

### 8.20 Empty State

- 목록·검색 결과·초기 데이터가 비어 있을 때 아이콘, 짧은 제목, 원인 또는 안내 설명, Primary Action 하나의 구조를 사용한다.
- 제목은 현재 상태를 직접 설명하고 본문은 사용자가 다음에 할 수 있는 행동이나 비어 있는 이유를 한두 문장으로 안내한다.
- Primary Action은 `새로고침`, `방 만들기`처럼 현재 Empty State를 해결할 가능성이 가장 높은 행동 하나만 제공한다.
- 추가 행동이 꼭 필요하면 Text Link 하나까지 허용하되 동일한 우선순위의 여러 Primary Button을 나열하지 않는다.
- Empty State는 오류가 아니므로 Error 색상·경고 아이콘을 사용하지 않는다. 요청 실패는 별도의 Error State로 처리한다.
- 큰 Custom Illustration을 기본 요구 Asset으로 두지 않으며 Text만 단독으로 놓아 다음 행동을 숨기지 않는다.
- Empty State의 의미 아이콘은 `48×48px` Lucide를 사용하고 작은 Playful Yellow Tape·Doodle 장식을 선택적으로 더한다.
- Lucide 아이콘은 Empty State의 대상이나 가능한 다음 행동을 직접 설명하는 Symbol을 선택하고 Ink Navy를 기본색으로 한다.
- Tape·Doodle은 아이콘 Bounds 바깥의 보조 Layer에 배치하며 Pointer Event, Focus와 접근성 Tree에서 제외한다.
- Yellow 장식은 아이콘보다 낮은 시각적 비중으로 사용하고 제목·설명·Primary Action과 겹치지 않게 한다.
- Empty State별 Custom Illustration을 필수 제작하지 않고 Utility Icon+제한된 공통 장식 Asset을 재사용한다.
- Empty State Stack은 비어 있는 Content 결과 영역의 수평·수직 중앙에 배치하고 Text 영역 최대 너비는 `400px`로 제한한다.
- 목록 Header, 검색·Filter Control과 Navigation은 유지하며 이 요소들을 제외한 남은 결과 영역을 중앙 정렬 기준으로 사용한다.
- Empty State를 별도 Ivory Card나 반복 Panel로 감싸지 않고 기존 Content Background 위에 직접 배치한다.
- 작은 Viewport에서는 Stack을 Safe Area 안에 Clamp하고 상하 공간이 부족하면 수직 중앙보다 위쪽 여백을 우선 확보해 Primary Action이 잘리지 않게 한다.
- 제목·설명은 중앙 정렬하되 긴 번역이 `400px` 안에서 자연스럽게 줄바꿈되도록 한다.
- Empty State 제목은 Ink Navy `22px/700`, 설명은 Ink Navy `16px/24px`를 사용한다.
- 아이콘과 제목 사이는 `16px`, 제목과 설명 사이는 `8px`, 설명과 Primary Action 사이는 `24px`로 한다.
- 선택적 Text Link가 있으면 Primary Action 아래 `12px` 간격으로 배치한다.
- 제목은 최대 두 줄, 설명은 최대 세 줄을 기본 한도로 하며 넘는 문구는 Layout 축소보다 Copy를 먼저 다듬는다.
- Empty State의 제목에 Display Font를 사용하지 않아 기능 안내의 가독성과 다른 정보 계층의 일관성을 유지한다.
- Empty State Stack은 위치 이동 없이 `140ms` Fade In으로 표시한다.
- 데이터가 채워져 Empty State가 사라질 때는 `100ms` Fade Out 후 실제 Content를 표시하고 두 상태가 오래 겹치지 않게 한다.
- Scale·Slide·Bounce와 Doodle 반복 Animation은 사용하지 않는다.
- 검색 조건이 연속 변경될 때는 매 입력마다 Fade를 재시작하지 않고 최종 Empty 결과가 확정된 시점에 한 번만 표시한다.
- Reduce Motion에서는 Fade를 제거하고 즉시 표시·제거한다.

### 8.21 Error State

- 목록이나 화면의 핵심 Content를 불러오지 못한 Error State는 Error 아이콘, 짧은 제목, 이해하기 쉬운 설명과 Primary `재시도` Action으로 구성한다.
- Error State는 실패가 발생한 Content 영역 안에 표시하고 Header·Navigation처럼 여전히 사용할 수 있는 주변 구조는 유지한다.
- 특정 Setting Row나 일부 기능만 실패한 경우 화면 단위 Error State로 확장하지 않고 기존 Inline Error를 사용한다.
- 사용자가 해결할 수 없는 내부 Code·Stack Trace를 본문에 직접 노출하지 않고 필요한 경우 `오류 정보 복사` Text Link로 진단 정보를 제공한다.
- 동일 Error를 Modal·Toast·화면 State에 중복 표시하지 않고 사용자의 다음 행동이 필요한 가장 가까운 문맥 하나를 선택한다.
- 실패한 요청이 기존의 유효한 Content를 보존할 수 있다면 Content를 지우지 않고 Inline/Banner Error와 재시도를 사용한다.
- Error State 의미 아이콘은 Error 색상의 `48×48px` Lucide 경고 Symbol을 사용한다.
- 경고 아이콘은 Error 종류를 가능한 범위에서 구분하되 지나치게 세부적인 Custom Icon Set을 만들지 않는다.
- Error State에는 Tape·Doodle·Custom Illustration이나 코믹한 파손 연출을 사용하지 않는다.
- 제목·설명·재시도보다 아이콘이 과하게 강조되지 않도록 반복 Pulse·Shake·Flash를 적용하지 않는다.
- 색상만으로 오류를 전달하지 않고 경고 형태, 제목과 설명 Text를 항상 함께 제공한다.
- Error State Stack은 실패한 Content 영역 중앙에 배치하고 Empty State와 같은 Text 최대 너비 `400px`를 사용한다.
- 제목은 Ink Navy `22px/700`, 설명은 Ink Navy `16px/24px`를 사용하며 아이콘→제목 `16px`, 제목→설명 `8px`, 설명→Primary Action `24px` 간격을 재사용한다.
- 선택적 `오류 정보 복사` Text Link는 재시도 Button 아래 `12px` 간격으로 배치한다.
- Error State를 별도 Ivory Card로 감싸지 않고 현재 Content Background 위에 직접 표시한다.
- 가로 Banner Layout은 기존 Content를 보존하는 비차단 오류에만 사용하고 전체 Content가 실패한 Error State를 대신하지 않는다.
- `재시도`를 실행하면 Error 제목·설명·아이콘을 유지하고 재시도 Button 내부만 Spinner를 표시하는 Loading 상태로 전환한다.
- 재시도 중 Button의 크기와 위치를 유지하고 중복 입력을 차단하며, 오류 정보 복사 등 요청과 무관한 안전한 Action은 계속 사용할 수 있다.
- 재시도가 성공하면 Error State를 `100ms` Fade Out한 뒤 실제 Content를 표시한다.
- 다시 실패하면 Error State를 새로 등장시키거나 흔들지 않고 원인 Text와 진단 정보만 최신 결과로 갱신하고 Button을 활성화한다.
- 재시도를 Full-screen Loading이나 문맥 없는 중앙 Spinner로 전환하지 않는다.
- 재시도 횟수에 강제 상한을 두지 않되 같은 Error가 `3회` 연속 발생하면 Secondary `뒤로`와 `오류 정보 복사` Text Link를 더 분명하게 노출한다.
- 3회 이전에도 화면을 빠져나갈 기본 Navigation은 유지하며 3회 이후 보조 Action이 Primary `재시도`보다 강하게 보이지 않게 한다.
- 서버가 `Retry-After` 또는 재시도 가능 시각을 제공하면 그 시간 동안 재시도 Button을 Disabled하고 남은 대기 이유를 Button 근처 Text로 표시한다.
- 강제 대기 시간이 끝나면 Button을 자동으로 활성화하되 자동 재요청은 실행하지 않는다.
- Error 원인이나 요청 조건이 바뀌면 연속 실패 횟수를 새 문맥으로 초기화한다.
- `오류 정보 복사`가 성공하면 같은 Text Link 위치를 Success Check 아이콘과 `복사됨` Text로 바꾸고 `1.5초` 후 원래 Link로 복귀한다.
- 성공 피드백 영역은 미리 공간을 확보해 Text 변경으로 Stack 너비나 Action 정렬이 흔들리지 않게 한다.
- 복사 성공 Toast나 Modal을 추가로 띄우지 않는다.
- Clipboard 접근이 실패하면 같은 위치에 Error 아이콘과 `복사하지 못했습니다`를 표시하고 Link를 다시 사용할 수 있게 한다.
- 복사되는 진단 정보에는 인증 Token, 계정 식별 정보와 개인정보를 포함하지 않는다.
- Error State Stack은 위치 이동 없이 `140ms` Fade In으로 표시하고 성공·이탈 시 `100ms` Fade Out한다.
- Error State 전환에 Slide·Scale·Shake·Bounce를 사용하지 않는다.
- 기존 유효 Content 위에 Banner·Inline Error를 표시하는 경우 Content 자체에는 Error State Fade를 적용하지 않는다.
- 같은 Error가 갱신될 때 Stack 전체 Fade를 재시작하지 않고 변경된 Text와 상태만 갱신한다.
- Reduce Motion에서는 Error State를 즉시 표시·제거한다.

### 8.22 Skeleton

- 방 목록·Player 목록처럼 최종 Content의 Row 구조와 크기를 미리 알 수 있는 Loading에 Skeleton을 사용한다.
- Skeleton Row의 높이, Padding, 열 정렬과 항목 간격은 실제 Content와 같게 만들어 Loading 완료 시 Layout Shift가 발생하지 않게 한다.
- Text는 실제 예상 줄 수와 비슷한 중립색 Block으로, 아이콘·Avatar·Button 영역은 해당 Bounds를 닮은 단순 Placeholder로 표시한다.
- 실제 데이터 길이를 아는 것처럼 정밀한 가짜 Text Block을 만들지 않고 주요 정보 계층만 표현한다.
- 구조를 알 수 없는 서버 처리·매칭·저장은 Skeleton으로 표현하지 않고 기존 Spinner+상태 Text를 사용한다.
- Skeleton 자체는 Focus와 Pointer Event를 받지 않으며 접근성 Tree에서는 하나의 `콘텐츠 불러오는 중` 상태로 제공한다.
- Skeleton Placeholder 위에는 낮은 대비의 Shimmer Highlight가 한 방향으로 `1,200ms`마다 통과하도록 한다.
- Shimmer 방향과 속도는 같은 목록 안에서 통일하고 Row마다 위상을 달리하거나 교차 이동시키지 않는다.
- Highlight의 밝기 차이를 작게 제한하고 Playful Yellow·역할색·Semantic 색상을 Shimmer에 사용하지 않는다.
- Skeleton 전체가 밝아졌다 어두워지는 Pulse나 Flash는 사용하지 않는다.
- Reduce Motion에서는 Shimmer를 제거하고 고정된 중립색 Placeholder를 유지한다.
- 목록 Skeleton은 현재 결과 Viewport 안에 완전히 들어가는 실제 Row 개수만큼 표시하되 최대 `6개`로 제한한다.
- Viewport 아래에서 일부만 잘리는 Skeleton Row를 추가하지 않으며 Header·검색 Control 영역은 Row 개수 계산에서 제외한다.
- 작은 Viewport에서 완전한 Row가 하나만 들어가면 최소 `1개`를 표시하고 남는 공간을 억지로 축소 Row로 채우지 않는다.
- 예상 서버 결과 개수를 Skeleton Row 수로 노출하지 않고 Viewport Layout만 기준으로 계산한다.
- Row 수 변경이 필요한 Resize에서는 현재 Loading Layout을 한 번 재계산하되 매 Frame 생성·삭제하지 않는다.
- 데이터가 준비되면 Skeleton을 Fade Out한 뒤 같은 위치의 실제 Row를 Fade In하는 총 `160ms` Cross-fade를 사용한다.
- Skeleton과 실제 Row의 Bounds·열 정렬을 일치시켜 Cross-fade 중 Layout Shift가 발생하지 않게 한다.
- Row별 Stagger·Slide·Scale·Bounce를 사용하지 않고 목록 전체를 하나의 전환 그룹으로 처리한다.
- 전환 중 사용자의 입력은 실제 Row가 표시되고 데이터 Binding이 완료된 시점부터 허용한다.
- Reduce Motion에서는 Skeleton을 즉시 제거하고 실제 Content를 표시한다.

### 8.23 Status Chip

- 로비의 `준비`, `방장`, `참가 중`처럼 짧은 상태를 표시할 때 Radius `8px`의 작은 Rounded Rectangle Chip을 사용한다.
- Status Chip은 상태 아이콘과 짧은 Text Label을 함께 사용해 색상만으로 의미를 전달하지 않는다.
- Chip은 정보를 표시하는 비상호작용 Component가 기본이며 Click 가능한 Filter·Toggle Chip과 같은 동작을 부여하지 않는다.
- 같은 목록 안의 Chip은 높이·아이콘 위치·Text 기준선을 통일하고 번역 길이에 따라 좌우 너비만 늘어나게 한다.
- 완전한 Pill이나 기울어진 Stamp·Sticker를 공통 Status Chip으로 사용하지 않는다. Sticker 연출은 승리·보상 같은 특수 화면에 제한한다.
- Status Chip 높이는 `32px`, 상태 아이콘은 `16×16px`, 좌우 Padding은 `12px`, 아이콘과 Text 간격은 `6px`로 한다.
- Text는 `16px/22px` Medium을 기본으로 하고 한 줄로 표시한다.
- Chip의 최소 너비는 Content로 결정하되 동일한 의미의 Chip은 번역 내에서 가능한 한 너비를 통일한다.
- `32px`보다 작은 Compact Variant나 `40px` 이상의 Button형 Variant를 임의로 추가하지 않는다.
- Chip 자체는 비상호작용이므로 시각 높이 외 별도 Hit Area를 만들지 않는다.
- Status Chip Background는 상태 의미색의 옅은 Tint를 사용하고 아이콘·Text는 Ink Navy로 유지한다.
- 역할 Chip은 Homeowner Amber·Thief Teal Tint, 성공·경고·오류 상태는 각각의 Semantic Tint, 일반 정보는 Warm Ivory Surface를 사용한다.
- 강한 Solid Fill은 Chip보다 우선순위가 높은 Button·경고·핵심 HUD 정보에 남겨두고 공통 Chip에 사용하지 않는다.
- 투명 Background+의미색 Border만으로 상태를 표현하지 않으며 아이콘·Text Label을 항상 병기한다.
- 배경색과 Ink Navy 전경의 대비가 기준에 미달하면 Tint 농도를 낮추거나 전용 접근성 색을 사용하고 전경을 의미색으로 바꾸지 않는다.
- Status Chip Tint는 의미색 `20%`와 Warm Ivory `80%`를 혼합한 색을 기본으로 한다.
- Tint는 동일한 색 공간과 계산 방식으로 Token화해 화면·개발자마다 다른 임의 색을 만들지 않는다.
- 최종 Palette 검증에서 Ink Navy 전경 대비가 부족하면 의미색 비율을 소폭 낮추되 Status Chip 전체의 상대적 농도 체계는 유지한다.
- Hover·Selected 상태가 없는 비상호작용 Chip에서 Tint 농도를 상태에 따라 Animation하지 않는다.
- 로비 `방장` Chip은 Playful Yellow Tint, `준비`는 Success Tint, `미준비`는 Warm Ivory Surface를 사용한다.
- 역할 Chip은 `집주인`에 Homeowner Amber Tint, `도둑`에 Thief Teal Tint를 사용한다.
- 미정·관전·연결 중처럼 역할이나 성공 의미가 없는 상태는 중립 Surface를 사용하고 임의의 역할색을 배정하지 않는다.
- 한 Player에게 여러 상태가 동시에 필요하면 역할 Chip과 권한·준비 Chip을 별도로 배치하고 한 Chip에 여러 색을 섞지 않는다.
- Chip 색상은 정보 의미를 보조하며 실제 Label·아이콘을 생략하지 않는다.
- `방장` Chip은 Lucide Crown, `준비`는 Lucide CircleCheck, `미준비`는 Lucide CircleDashed 아이콘을 사용한다.
- `미준비`에 X·Error 아이콘을 사용하지 않아 실패나 제재 상태로 오해하지 않게 한다.
- `집주인`과 `도둑` 역할 Chip은 Lucide 인물 아이콘 대신 앞서 확정한 각 역할의 Custom Emblem을 사용한다.
- 같은 의미의 Chip은 메뉴·로비·결과 화면에서 동일한 아이콘을 재사용하고 화면마다 대체 Symbol을 만들지 않는다.
- Icon Asset 이름과 Localization Label Key를 Status Metadata에 함께 매핑한다.
- Status Chip의 상태가 바뀌면 기존 아이콘·Text·Tint에서 새 상태로 `120ms` Cross-fade한다.
- Chip 외곽 Bounds와 Player Row Layout은 전환 중 유지하고 Text 길이가 달라질 때는 최종 너비를 먼저 확보한 뒤 내부 요소만 전환한다.
- Scale·Stamp·Bounce·회전과 반복 강조는 사용하지 않는다.
- 여러 Player의 상태가 동시에 바뀌면 각 Chip을 같은 규칙으로 즉시 시작하고 순차 Stagger를 적용하지 않는다.
- Reduce Motion에서는 Cross-fade 없이 즉시 새 상태로 전환한다.
- Player Row에서는 Player 이름을 왼쪽 영역에 두고 Status Chip Group을 오른쪽 정렬한다.
- Chip Group의 순서는 `방장→역할→준비`로 고정하고 Chip 사이 간격은 `8px`로 한다.
- 방장이 아닌 Player는 빈 Placeholder를 남기지 않고 존재하는 역할·준비 Chip을 오른쪽 정렬한다.
- Chip Group은 한 줄을 유지하며 Avatar나 Player 이름 위에 겹쳐 배치하지 않는다.
- Player 이름 영역과 Chip Group 사이에는 최소 `24px` 간격을 확보하고 이름이 길어져도 Chip 영역을 밀어내지 않게 각 영역의 Layout 우선순위를 정의한다.
- 공간이 부족하면 Chip Label은 언어별로 사전에 정의한 공식 Short Label을 사용하고 Chip을 숨기거나 두 번째 줄로 내리지 않는다.
- Short Label로도 공간이 부족하면 Player 이름 영역을 우선 줄이고 이름을 한 줄 말줄임 처리하며 Hover·Keyboard Focus Tooltip로 전체 이름을 제공한다.
- Player 이름의 원문과 표시용 Short Label은 별도로 관리하고 런타임에서 임의 글자 수로 잘라 의미가 달라지지 않게 한다.
- Chip Group의 최소 너비는 현재 표시되는 Chip Content를 기준으로 보존하고 Player 이름이 이 영역을 침범하지 않게 한다.
- 이름 말줄임 여부를 색이나 아이콘으로 별도 표시하지 않고 기존 Tooltip 규칙을 재사용한다.

### 8.24 Count Badge

- 돈보따리·함정·Inventory·알림 개수처럼 짧은 수량을 표시할 때 최소 너비를 가진 작은 Rounded Rectangle Badge를 사용한다.
- 한 자리 숫자에서는 최소 너비를 유지하고 두 자리 이상은 좌우 Padding을 보존하며 가로로 확장한다.
- 숫자는 Noto Sans 계열의 Tabular Numerals를 사용해 값이 바뀌어도 글자 폭과 중심이 흔들리지 않게 한다.
- 표시 상한을 넘으면 `99+`처럼 사전에 정의한 최대 표기를 사용하고 Badge를 계속 늘려 주변 Layout을 밀어내지 않는다.
- 원형 Badge는 한 자리 전용처럼 보이므로 공통 Component로 사용하지 않으며 Sticker 기울기·장식은 적용하지 않는다.
- Count Badge는 상태 이름을 대신하지 않으며 의미가 불명확한 위치에서는 연결된 아이콘·Label 또는 접근성 Label을 함께 제공한다.
- Count Badge의 높이와 최소 너비는 `24px`, 좌우 Padding은 `6px`로 한다.
- 숫자 Text는 `14px/18px Bold`와 Tabular Numerals를 사용하고 수평·수직 중앙 정렬한다.
- Badge Radius는 `8px` Token을 사용하며 두 자리 이상에서도 양 끝이 완전한 Pill로 변하지 않게 한다.
- Icon 모서리에 Overlay할 때 Badge Bounds 전체가 Parent 밖으로 잘리지 않도록 Safe Padding을 확보한다.
- `20px` 이하 Compact나 `28px` 이상 Large Count Badge Variant를 임의로 추가하지 않는다.
- Count Badge 기본 색상은 Ink Navy Fill과 Warm Ivory Text를 사용한다.
- 즉시 확인이 필요한 미확인·긴급 알림 수량에만 Error Fill+Warm Ivory Text Variant를 사용한다.
- 돈보따리·함정 같은 역할 자원은 Count Badge를 역할색으로 채우지 않고 연결된 아이콘·Label의 Amber·Teal로 역할을 표현한다.
- Status Chip의 옅은 Tint 체계를 Count Badge에 적용하지 않는다. 작은 숫자 면적에서는 높은 전경·배경 대비를 우선한다.
- Error Variant는 단순히 수량이 많다는 이유가 아니라 사용자의 즉시 확인이 필요한 의미일 때만 Metadata로 지정한다.
- Count 값이 바뀌면 기존 숫자에서 새 숫자로 `100ms` Cross-fade한다.
- 값 증가·감소 모두 같은 전환을 사용하고 Badge Scale Pop·Bounce·회전은 사용하지 않는다.
- 한 자리와 두 자리 사이가 바뀔 때는 최종 Badge 너비를 먼저 확보한 뒤 숫자만 전환해 중심과 Anchor가 흔들리지 않게 한다.
- 값이 연속 변경되면 중간 Animation을 누적하지 않고 최신 값으로 Cross-fade를 갱신한다.
- Reduce Motion에서는 숫자를 즉시 변경한다.
- Count가 `0`일 때의 표시 여부는 Count Badge 용도 Metadata로 관리한다.
- 함정·돈보따리·Inventory Slot처럼 `없음` 자체가 플레이 판단에 필요한 자원·용량은 `0` Badge를 유지한다.
- 미확인 알림·새 항목처럼 Count가 없으면 추가 의미가 없는 Indicator는 `0`에서 Badge 전체를 숨긴다.
- 숨김과 표시 전환은 Count 값 Cross-fade 규칙을 따르되 Parent 아이콘·Label의 위치와 Hit Area를 바꾸지 않는다.
- 모든 Badge에 동일한 `0` 정책을 강제하거나 화면 코드에서 개별 예외를 하드코딩하지 않는다.
- Count Badge는 아이콘 우측 상단에 겹치는 Overlay Variant와 Label 오른쪽에 나란히 놓는 Inline Variant를 제공한다.
- 미확인 알림·Inventory Slot처럼 Parent 아이콘에 종속된 수량은 Overlay를 사용한다.
- 돈보따리·함정·목표 수량처럼 플레이 중 지속적으로 읽는 Text형 자원은 Inline을 사용한다.
- Variant는 Count 용도 Metadata로 지정하고 같은 정보가 화면 상태에 따라 Overlay와 Inline 사이를 임의로 전환하지 않는다.
- Overlay Badge가 Parent의 Click Hit Area를 별도로 가로채지 않게 하고 Inline Badge는 주변 Label의 Text 기준선과 정렬한다.
- Overlay Badge는 Parent 아이콘의 우측·상단 Bounds에서 각각 `4px` 바깥으로 Offset해 아이콘을 과하게 가리지 않게 한다.
- Parent가 화면 Safe Area나 Panel 경계에 가까워 Badge가 잘릴 경우 바깥 Offset 방향을 안쪽으로 반전하고 Viewport 안에 Clamp한다.
- Inline Badge는 Label 또는 연결 아이콘과 `8px` 간격을 두고 수직 중앙·Text 기준선을 맞춘다.
- Overlay와 Inline 모두 값 변경에 따라 기준 Anchor를 옮기지 않으며 Badge는 필요한 방향으로만 가로 확장한다.
- 화면마다 다른 Offset·Gap을 사용하지 않고 `4px`와 `8px`를 배치 Token으로 관리한다.

### 8.25 Interaction Prompt

- 공통 인게임 Interaction Prompt는 화면 중앙 아래에 Keycap, 행동 동사와 대상 이름 순서로 표시한다.
- 기본 문장 구조는 `[Keycap] 행동 · 대상`으로 통일해 `E 열기 · 금고`처럼 입력과 결과를 한 번에 읽게 한다.
- Keycap은 앞서 정의한 Key Binding Component의 시각 규칙을 재사용하되 HUD용 표시이므로 Click 가능한 Control로 처리하지 않는다.
- 행동 동사를 먼저 읽고 대상을 보조로 확인할 수 있게 Text 계층을 나누며 Localization 문법이 다른 언어는 문장 전체 Template로 관리한다.
- Crosshair 바로 옆이나 화면 오른쪽 고정 Panel에 배치하지 않아 조준점과 지속 HUD를 가리지 않게 한다.
- Interaction 대상이 없으면 Prompt 전체를 숨기고 빈 Keycap이나 일반 도움말을 같은 위치에 남기지 않는다.
- Interaction Prompt Anchor는 Crosshair 중심을 기준으로 아래 `96px`에 두고 수평 중앙 정렬한다.
- 화면 하단이나 특정 Resolution Pixel 좌표를 기준으로 고정하지 않으며 Crosshair 위치가 접근성 설정으로 이동하면 Prompt도 같은 Offset 관계를 유지한다.
- Prompt의 전체 Bounds가 Safe Area와 다른 중앙 HUD 요소를 침범하면 Crosshair와의 `96px` 관계를 우선 유지하면서 가장 가까운 안전 위치로 Clamp한다.
- Camera FOV·무기 Animation·화면 흔들림에는 Prompt Anchor를 연동하지 않아 HUD가 흔들리지 않게 한다.
- Interaction 대상의 World Position을 따라다니거나 화면 가장자리까지 이동하지 않는다.
- Interaction Prompt는 Ink Navy `85%` Fill의 Compact Panel 위에 Warm Ivory Text와 Keycap을 배치한다.
- Panel은 내용 Bounds에 맞춰 가로로 확장하고 Radius `8px`를 사용하며 화면 중앙을 과하게 가리는 고정 폭을 사용하지 않는다.
- Background Blur, 강한 Drop Shadow와 불투명 Black Panel을 사용하지 않는다.
- Keycap은 Panel 안에서도 Warm Ivory Fill+Ink Navy Border·Text를 유지해 입력 요소와 문구를 구분한다.
- 밝거나 복잡한 3D Background에서도 Panel·Text 대비를 검사하고 Navy Alpha를 화면별로 임의 변경하지 않는다.
- Interaction Prompt Panel의 최소 높이는 `56px`, 내부 Padding은 상하 `8px`·좌우 `12px`로 한다.
- 기존 시각 높이 `40px` Keycap과 Text Group 사이 간격은 `12px`로 하고 두 요소를 수직 중앙 정렬한다.
- 행동 동사는 Warm Ivory `18px/700`, 대상 이름은 Warm Ivory `16px/400`으로 표시하며 구분점 `·`은 대상 Text와 같은 계층을 사용한다.
- 행동·대상 Text는 한 줄을 기본으로 하고 전체 Prompt가 너무 길면 대상 이름에 공식 Short Label을 적용한 뒤 Tooltip가 아닌 별도 접근성 Label로 전체 문장을 제공한다.
- Panel의 최소 너비를 임의로 키우지 않고 최대 너비는 Safe Area 안에서 관리해 중앙 시야를 과하게 덮지 않게 한다.
- Interaction 대상이 생기면 Prompt를 위치 이동 없이 `100ms` Fade In으로 표시하고 대상이 사라지면 `80ms` Fade Out한다.
- Slide·Scale·Bounce와 World Position 추적 Motion을 사용하지 않는다.
- Fade 중에도 Crosshair 기준 Anchor와 Panel Bounds 중심을 유지한다.
- 짧은 순간에 표시·숨김 요청이 반복되면 Animation을 누적하지 않고 최신 Visibility 상태로 전환한다.
- Reduce Motion에서는 Fade를 제거하고 Prompt를 즉시 표시·숨김 처리한다.
- Interaction 대상이 다른 유효 대상으로 바뀌면 Panel Surface는 유지하고 Keycap·행동·대상 Text Group만 `80ms` Cross-fade한다.
- 새 대상이 최소 `80ms` 동안 유효하게 유지된 경우에만 Prompt 내용을 갱신해 Crosshair 경계의 작은 흔들림을 걸러낸다.
- 안정화 시간 중에는 직전 유효 Prompt를 유지하고 잘못된 새 대상 Text를 잠깐 표시하지 않는다.
- Keycap·행동·대상 중 하나만 바뀌어도 Text Group 전체를 같은 시점에 전환해 서로 다른 대상 정보가 섞이지 않게 한다.
- Reduce Motion에서는 안정화 규칙은 유지하되 내부 콘텐츠를 즉시 교체한다.
- 길게 눌러야 하는 Hold Interaction은 기존 Prompt Content 아래에 Standard Progress Bar를 추가하는 Variant를 사용한다.
- 문장 Template은 `[Keycap] 길게 누르기 · 행동/대상`처럼 Hold 입력임을 Text로 명시하고 Bar만으로 조작 방식을 전달하지 않는다.
- Progress Fill은 실제 Hold 시간과 일치하는 Linear 값으로 증가하며 임의 Ease·Loss Trail·Spring을 적용하지 않는다.
- Hold가 완료되면 Progress를 `100%`로 확정한 뒤 결과 Feedback으로 전환하고 완료 전에 대상·입력 조건이 끊기면 해당 취소 규칙에 따라 처리한다.
- Keycap 원형 Ring이나 Keycap 내부 Fill을 기본 Hold 표현으로 사용하지 않는다.
- Reduce Motion에서도 실제 진행률 변화는 정보 전달에 필수이므로 Linear Fill을 유지하고 부가 강조 Motion만 제거한다.
- Hold Progress Bar는 Standard Width `240px`, Standard Height `12px`를 사용하고 Prompt Content와의 세로 간격은 `8px`로 한다.
- Hold Variant Panel은 Bar와 Padding을 포함하도록 아래 방향으로 높이만 확장하며 Keycap·Text Row의 수직 위치를 임의로 바꾸지 않는다.
- Bar는 Prompt Panel 안에서 수평 중앙 정렬하고 Panel 너비가 더 넓어져도 `240px`를 Stretch하지 않는다.
- Text 길이 때문에 Panel이 `240px`보다 좁아지는 Layout은 허용하지 않고 Hold Variant의 최소 Content 너비를 Bar 기준으로 확보한다.
- 다른 화면의 Hold Prompt에서 임의로 Short·Wide Progress Width를 사용하지 않는다.
- Hold 완료가 확정되면 Bar Fill을 `100%` 상태로 고정한 뒤 Prompt 내부를 Success Check 아이콘과 `완료` Text로 전환한다.
- 완료 전환은 `140ms`의 1회 강조만 사용하며 Panel Scale·Bounce·반복 Pulse는 적용하지 않는다.
- Success Check와 `완료`는 `400ms` 동안 유지한 뒤 기존 Prompt 퇴장 규칙인 `80ms` Fade Out으로 종료한다.
- 완료가 확정되기 전에 성공 상태를 선표시하지 않으며, 별도의 Toast나 Banner를 중복 노출하지 않는다.
- Reduce Motion에서는 `140ms` 강조를 제거하고 완료 콘텐츠를 즉시 전환하되 `400ms` 확인 시간은 유지한다.
- 대상은 유효하지만 현재 조건이 부족해 상호작용할 수 없으면 Prompt를 숨기지 않고 Disabled Variant로 표시한다.
- Disabled Variant는 기존 Disabled Keycap 시각을 재사용하고 `[Keycap] 불가 행동 · 조건 부족 사유` 구조의 짧고 직접적인 문구를 사용한다. 예: `열 수 없음 · 열쇠 필요`.
- 조건 부족 사유는 게임 시스템이 전달한 상태를 표시할 뿐 UI에서 조건이나 게임 규칙을 추론하지 않는다.
- Disabled 상태를 Error Toast·Modal·반복 경고 Motion으로 중복 알리지 않으며, 색상만이 아니라 Keycap 상태와 Text로 사용 불가임을 함께 전달한다.
- 같은 대상을 바라보는 동안 조건이 충족되어 Disabled에서 Available로 바뀌면 Panel Surface는 유지하고 Keycap·행동·대상 Text Group만 `80ms` Cross-fade한다.
- Available 전환에서 Prompt Fade In·Scale Pop·성공 연출을 다시 실행하지 않아 시야를 방해하거나 조건 충족을 행동 완료로 오인하게 하지 않는다.
- Reduce Motion에서는 Panel 유지 원칙과 상태 판정은 그대로 두고 내부 콘텐츠를 즉시 교체한다.
- 입력을 시도했지만 권한·상태 문제로 상호작용이 거절되면 같은 Prompt Panel 내부를 Error 아이콘과 `실패 · 짧은 사유` Text로 전환한다.
- 거절 피드백은 `1초` 동안 표시한 뒤 대상의 현재 Available 또는 Disabled 상태로 복귀하며 별도의 Toast·Modal·화면 흔들림을 사용하지 않는다.
- 실패 사유는 게임 시스템이 전달한 Localization Key를 사용하고 UI에서 원인이나 재시도 가능 여부를 임의로 추론하지 않는다.
- Reduce Motion에서도 `1초` 확인 시간은 유지하되 전환 강조 Motion은 제거한다.
- Hold 입력이 완료 전에 중단되면 Progress Bar를 게임 시스템이 전달한 현재 진행률에서 멈추고 `중단됨` Text를 중립 색상으로 `400ms` 표시한다.
- 중단 피드백 후에는 시스템이 전달한 현재 Prompt 상태로 전환하며 UI가 진행률의 초기화·보존 여부를 임의로 결정하지 않는다.
- Hold 중단은 일반적으로 발생할 수 있는 입력 상태이므로 Error Color·화면 흔들림·경고 Toast를 사용하지 않는다.
- Reduce Motion에서도 `400ms` 확인 시간은 유지하고 부가 전환 Motion만 제거한다.

### 8.26 Status Effect Feedback

- 상태이상 공통 피드백은 적용 순간의 **Entry Alert**와 효과가 유지되는 동안의 **Persistent Status Indicator**를 함께 사용하는 2단계 구조로 설계한다.
- Entry Alert는 플레이어가 방금 발생한 상태 변화와 원인을 빠르게 인지하도록 돕는 일시적 피드백이며, 지속 시간이나 남은 상태를 대신하지 않는다.
- Persistent Status Indicator는 현재 적용 중인 상태를 계속 확인하는 정보 영역이며 Entry Alert가 종료되어도 효과가 유지되는 동안 남는다.
- 두 단계는 같은 상태 아이콘과 공식 상태명 Localization Key를 공유해 서로 다른 효과로 오인하지 않게 한다.
- UI는 게임 시스템이 전달한 상태 적용·해제·지속 정보를 표현하며 상태 판정이나 효과 규칙을 자체 계산하지 않는다.
- 상태이상을 화면 전체 색상 효과만으로 전달하지 않고 아이콘과 Text를 함께 사용한다.
- Entry Alert와 Persistent Status Indicator는 왼쪽 하단 `CombatStatus` 위의 전용 **Status Tray**에 배치한다.
- 상태 적용 시 Status Tray 안에서 아이콘과 상태명이 일시적으로 확장되고, Entry Alert 종료 후 같은 자리에서 Persistent Indicator로 축소되어 위치 관계를 유지한다.
- Status Tray는 `CombatStatus`와 함께 왼쪽 하단 정보군으로 읽히게 하되 중앙 Interaction Prompt·Crosshair와 상단 System Notice 영역을 침범하지 않는다.
- Tray의 기준 Anchor는 기존 HUD Safe Area와 `CombatStatus` 배치를 따르며 Camera Motion이나 World Position에 연동하지 않는다.
- Persistent Status Indicator는 높이 `40px`의 Compact Pill로 만들고 `24px` 상태 아이콘과 `16px` 공식 상태명을 함께 표시한다.
- Surface는 Ink Navy `85%` Fill을 사용하고 상태별 의미색은 아이콘 또는 제한된 Accent에만 적용해 3D 배경 위 가독성을 유지한다.
- Pill Radius는 공통 Component 규칙과 같은 `8px`를 사용하고 아이콘만 남긴 축약형을 기본 상태로 사용하지 않는다.
- 상태 구분은 Accent Color에만 의존하지 않고 아이콘 형태와 상태명 Text를 항상 함께 제공한다.
- Entry Alert는 높이 `56px`의 Expanded Card로 만들고 `32px` 상태 아이콘과 `18px/700` 공식 상태명을 주 정보로 표시한다.
- 게임 시스템이 상태 적용 원인을 제공할 때만 상태명 아래에 `16px/400` 보조 문구를 추가한다.
- 원인 정보가 없으면 빈 두 번째 줄이나 Placeholder를 남기지 않고 Single-line Layout으로 수직 중앙 정렬한다.
- Entry Alert도 Persistent Indicator와 같은 Navy `85%` Surface·상태 아이콘·제한적 Accent를 사용해 하나의 Component Family로 인식되게 한다.
- Entry Alert는 `140ms` Fade+가로 확장으로 등장하고 `1.1초` 동안 확장 상태를 유지한 뒤 `160ms`에 Persistent Indicator로 축소한다.
- 전체 전환 시간은 `1.4초`로 관리하고 Bounce·Overshoot·반복 Pulse를 사용하지 않는다.
- 축소 과정에서도 Status Tray의 기준 Anchor를 유지해 `CombatStatus`와 다른 Indicator가 불필요하게 흔들리지 않게 한다.
- Reduce Motion에서는 확장·축소 Motion을 제거하고 Expanded Card를 즉시 표시한 뒤 `1.1초` 후 Compact 상태로 즉시 전환한다.
- 게임 시스템이 정확한 남은 지속 시간을 제공하는 상태만 Persistent Indicator 오른쪽에 초 단위 Timer를 표시한다.
- Timer 숫자는 폭 변화가 적은 Tabular Numeral을 사용하고 상태명과 명확한 간격을 두어 이름의 일부로 읽히지 않게 한다.
- 종료 시점을 알 수 없거나 조건에 따라 해제되는 상태는 Timer 영역 자체를 생략하고 `--`, 무한대 기호나 추정 시간을 표시하지 않는다.
- UI는 전달받은 남은 시간을 표시할 뿐 자체 Countdown을 근거로 상태를 해제하거나 가짜 Progress Ring을 생성하지 않는다.
- 게임 규칙상 동시에 유지될 수 있는 서로 다른 상태가 여러 개면 `CombatStatus`에 가까운 아래쪽 슬롯부터 위쪽으로 `8px` 간격의 수직 Stack을 구성한다.
- `케이블타이 속박 > 체력 소진 기절 > 마취총 수면 > 테이저건 행동 불가 > 정상`은 상위 상태가 하위 상태를 제거하는 상호 배타적 행동 제한 상태이므로 서로 Stack하지 않는다.
- Indicator 순서는 게임 시스템이 전달한 상태 우선순서를 그대로 사용하며 UI가 색상·남은 시간·적용 시각을 근거로 임의 재정렬하지 않는다.
- 새 효과의 Entry Alert는 자신의 Stack Slot 안에서 오른쪽으로 확장하고 다른 Indicator의 너비나 Anchor를 밀지 않는다.
- 상태 추가·해제로 Stack 위치가 바뀔 때도 중앙 HUD 쪽으로 확장하지 않고 왼쪽 하단 Safe Area 안에서 정렬을 유지한다.
- 상태가 해제되면 해당 Persistent Indicator를 `120ms` Fade Out하고 남은 Indicator는 `140ms Ease-out`으로 빈 Slot을 정리한다.
- 일반적인 상태 해제에는 `회복됨` Text, Success Check, Toast나 별도 완료 연출을 추가하지 않는다.
- 게임 시스템이 중요한 회복 사건을 별도 공지로 전달한 경우에만 기존 System Notice 규칙을 사용하며 Status Tray가 이를 임의 생성하지 않는다.
- Reduce Motion에서는 해제 Indicator를 즉시 제거하고 남은 Slot도 즉시 재정렬한다.
- 이미 표시 중인 같은 상태가 다시 적용되면 Indicator를 중복 생성하거나 Entry Alert를 다시 확장하지 않는다.
- 재적용 시 게임 시스템이 전달한 Timer·강도 등 변경 정보만 기존 Pill 안에서 갱신하고 상태 아이콘 Accent를 `140ms` 한 번 강조한다.
- 같은 상태가 완전히 해제된 뒤 새로 적용된 경우에만 신규 상태로 판단해 Entry Alert를 다시 표시한다.
- Reduce Motion에서는 `140ms` Accent 강조를 제거하고 변경 정보만 즉시 갱신한다.
- 상태이상 Accent는 집주인 Amber·도둑 Teal 같은 Role Color와 분리하고 게임 시스템이 전달한 Severity에 따라 Warning·Error·Critical Semantic Color를 사용한다.
- Severity가 제공되지 않은 상태는 Warm Ivory Accent를 사용하며 UI가 효과 이름이나 남은 시간을 근거로 심각도를 추정하지 않는다.
- 같은 상태는 Entry Alert와 Persistent Indicator에서 동일한 Semantic Accent를 유지한다.
- Semantic Color와 관계없이 상태 아이콘 형태와 공식 상태명 Text를 항상 함께 표시해 색상만으로 상태를 구분하지 않는다.
- 수면·테이저·기절·속박 등 상태별 Screen VFX는 화면 가장자리 중심의 보조 Layer로 사용하고 중앙 Crosshair와 Interaction Prompt 영역의 가독성을 유지한다.
- 상태 Screen VFX만으로 적용 여부를 전달하지 않고 Status Tray의 아이콘·상태명 Indicator를 항상 함께 제공한다.
- 반복적인 Full-screen Flash, 고주파 Flicker와 지속적인 Camera Shake를 상태 기본 연출로 사용하지 않는다.
- 여러 상태 VFX가 동시에 활성화되어도 Alpha와 Post-processing 효과를 단순 합산하지 않고 미리 정의된 시각 우선순위와 강도 상한을 적용한다.
- Reduce Motion에서는 이동·왜곡·흔들림을 제거하고 가장자리 Tint·Vignette 같은 정적인 대체 표현과 Status Indicator를 유지한다.
- 상태 때문에 행동이 차단된 경우 플레이어가 해당 입력을 실제로 시도한 순간에만 기존 Interaction Prompt 위치에 `[Keycap] 행동 불가 · 상태명`을 표시한다.
- 행동 차단 Prompt는 `800ms` 동안 유지하고 같은 사유의 반복 입력은 `1초`에 한 번만 노출해 입력 연타로 UI가 깜빡이지 않게 한다.
- 행동 차단 여부와 원인 상태명은 게임 시스템이 전달한 값을 사용하고 UI가 현재 상태 목록만 보고 차단 규칙을 추론하지 않는다.
- 차단 피드백에 별도 Toast·Modal·화면 흔들림을 추가하지 않으며 기존 Disabled Interaction Prompt의 표면과 Text 규칙을 재사용한다.

#### 수면 상태

- 수면 상태 아이콘은 **감긴 눈+작은 Z**를 결합한 Custom Status Icon으로 제작해 다른 행동 불가 상태와 형태로 구분한다.
- Screen VFX는 화면 상·하단의 부드러운 Ink Navy Vignette로 눈꺼풀 이미지를 암시하고, 가장자리에는 작은 Z 낙서 `2~3개`만 사용한다.
- `GAME_RULES.md`의 수면 규칙에 따라 환경에는 어두운 Overlay와 Blur를 적용해 인물·물체·정확한 위치 정보를 명확히 식별하기 어렵게 한다. Crosshair·Interaction Prompt·Status Tray를 포함한 HUD Text는 Blur 대상에서 제외해 선명하게 유지한다.
- 눈꺼풀이 반복해서 열리고 닫히는 Animation, Full-screen Blackout과 반복 Flash는 사용하지 않는다.
- Reduce Motion에서는 Z 이동이나 눈꺼풀 변형 없이 정적인 Vignette·Z 표시와 Status Indicator만 유지한다.
- 수면 적용 시 Navy Vignette는 `240ms` Fade In하고 상태 해제 시 `180ms` Fade Out한다.
- Z 낙서는 `1.8초` 주기로 위쪽 `6px`만 천천히 이동하며 Scale 변화·회전·Opacity Pulse를 함께 사용하지 않는다.
- 여러 Z의 Loop 시작 시점을 분산해 같은 순간에 일제히 움직이는 기계적인 인상을 피한다.
- Reduce Motion에서는 Vignette Fade와 Z 이동을 제거하고 정적인 Vignette·Z 구성을 즉시 표시·해제한다.

#### 테이저 상태

- 테이저 상태 아이콘은 **번개에 감긴 손**을 단순화한 Custom Status Icon으로 제작해 전기 충격과 행동 제한을 함께 전달한다.
- Screen VFX는 화면 좌우 가장자리의 각진 전기 낙서를 사용하고 Crosshair·Interaction Prompt가 있는 중앙 영역에는 전기 선을 배치하지 않는다.
- 적용 순간 가장자리 전기 Accent를 `120ms` 한 번 강조한 뒤 `300ms`에 낮은 강도의 정적인 전기 흔적으로 전환한다.
- 유지 중에는 Full-screen Glitch, RGB Color Separation, 화면 Noise와 반복 섬광을 사용하지 않는다.
- Reduce Motion에서는 적용 순간 강조를 제거하고 정적인 가장자리 전기 흔적과 Status Indicator만 표시한다.

#### 체력 소진 기절 상태

- 체력 소진 기절 상태 아이콘은 **어지러운 머리+별**을 결합한 Custom Status Icon으로 제작해 수면·테이저와 형태를 구분한다.
- 적용 순간 화면 가장자리에 만화식 충격선을 `160ms` 한 번 표시한 뒤 낮은 채도의 Vignette와 가장자리 별 `2~3개`만 유지한다.
- 충격선과 별은 Crosshair·Interaction Prompt·Status Tray를 침범하지 않고 화면 중앙은 선명하게 유지한다.
- Camera Roll, 중앙 Blur, 지속 Camera Shake와 반복 충격선 Animation은 사용하지 않는다.
- Reduce Motion에서는 적용 순간 충격선을 제거하고 정적인 저채도 Vignette·별과 Status Indicator만 표시한다.

#### 케이블타이 속박 상태

- 케이블타이 속박 상태 아이콘은 **케이블타이로 묶인 손목**을 단순화한 Custom Status Icon으로 제작해 물리적 구속 상태를 직접 전달한다.
- Screen VFX는 화면 좌우 하단에서 안쪽을 향하는 얇은 케이블타이 띠를 사용하고 중앙 Crosshair·Interaction Prompt 영역까지 연장하지 않는다.
- 적용 시 타이 띠가 안쪽으로 조여지는 동작을 `180ms` 한 번만 보여준 뒤 정적인 가장자리 형태로 유지한다.
- 화면 전체를 압축·왜곡하거나 중앙 시야를 좁히는 Mask, 반복 조임 Motion과 Camera Shake를 사용하지 않는다.
- Reduce Motion에서는 조임 Motion을 제거하고 정적인 타이 띠와 Status Indicator를 즉시 표시한다.

#### 복합 상태 Screen VFX

- 여러 상태의 Screen VFX가 동시에 활성화되면 게임 시스템이 전달한 시각 우선순위가 가장 높은 VFX `1개`만 화면에 표시한다.
- 화면에서 생략된 상태도 Status Tray의 Persistent Indicator에서는 모두 유지해 적용 사실을 숨기지 않는다.
- 최우선 상태가 해제되거나 우선순위가 바뀌면 이전 VFX와 새 VFX를 `160ms` Cross-fade한다.
- 여러 VFX의 Tint·Vignette·낙서·Post-processing을 단순 합성하거나 Alpha를 누적하지 않는다.
- Reduce Motion에서는 Cross-fade 없이 새 최우선 상태의 정적 대체 VFX로 즉시 교체한다.

### 8.27 Escape Phase Notice

- 탈출 단계가 게임 시스템에서 확정되면 기존 상단 중앙 `Banner Rail`에 **출구 아이콘+단계명+공통 한 줄 안내**를 표시한다.
- 6분 본게임에서 탈출 단계는 경기 시작 5분 후, 남은 시간 `01:00`에 시작한다. `05:42`처럼 남은 시간이 1분보다 많은 상태와 `탈출 경로 활성화` Banner를 함께 표시하지 않는다.
- 승인된 Common HUD Escape Phase Style Frame v2의 `본게임 / 01:00` 조합을 구현 기준으로 사용한다. 기존 Common HUD Base Style Frame v1의 `05:42 / 탈출 경로 활성화` 조합은 탐색 기록이며 상태 조합의 기준이 아니다.
- 집주인의 전환 Banner가 끝나면 왼쪽 Objective를 `돈보따리 반출을 막으세요`로 갱신한다. 도둑 개인의 탈출 자체보다 돈보따리 반출 저지라는 실제 승리 조건을 우선해 표현한다.
- 돈보따리를 소지하지 않은 도둑의 전환 Banner가 끝나면 Objective를 `돈보따리를 확보하고 탈출하세요`로 갱신한다. 빈 Money Bag Slot을 유지하며 다른 플레이어가 가진 돈보따리의 위치·방향·거리를 추가하지 않는다.
- 돈보따리를 운반 중인 도둑의 전환 Banner가 끝나면 Objective를 `돈보따리를 들고 탈출 지점으로 이동하세요`로 갱신한다. 보유 Slot과 `-10%`, `공격·장비 불가` 제약을 지속 표시하되 탈출 경로의 위치·방향·거리는 추가하지 않는다.
- 탈출 단계에서 Money Bag을 떨어뜨린 도둑은 사건 Notice가 끝나면 Objective를 `돈보따리를 다시 확보하고 탈출하세요`로 갱신한다. 빈 Money Bag Slot을 표시하고 운반 제약과 Disabled 장비 상태를 즉시 해제하며 떨어진 Money Bag의 위치·방향·거리는 추가하지 않는다.
- Banner는 순간적인 단계 전환 인지를 담당하고, 표시가 끝난 뒤에는 같은 목표 정보를 현재 `Objective` HUD가 이어서 제공한다.
- 전환 Banner의 출구 아이콘·단계명·보조 안내는 모든 역할이 공통으로 사용한다. 역할별 목표 문구는 Banner 종료 후 시스템이 전달한 Localization Key에 따라 Objective HUD에 표시한다.
- UI는 탈출 단계 진입 조건이나 역할별 목표를 자체 판정하지 않고 확정된 Phase와 Objective 데이터만 표시한다.
- Full-screen Cinematic, 조작 차단 Overlay와 중앙 Crosshair를 가리는 대형 Text는 사용하지 않는다.
- Banner와 Objective가 동시에 서로 다른 단계 문구를 보여주지 않도록 같은 확정 상태 Snapshot을 사용한다.
- 탈출 단계 Banner는 기존 Banner Motion Token을 재사용해 `180ms` Slide+Fade In, `2.5초` 유지, `140ms` Fade Out으로 표시한다.
- Banner 퇴장 시작과 동시에 `Objective` HUD의 단계·목표 정보를 `160ms` Cross-fade로 갱신해 공지와 지속 정보 사이의 공백을 만들지 않는다.
- Banner 표시 요청이 중복되면 Animation을 재시작하지 않고 같은 확정 Phase의 공지를 한 번만 표시한다.
- Reduce Motion에서는 Slide를 제거하고 기존 접근성 규칙과 같은 `100ms` Fade만 사용하며 정보 유지 시간 `2.5초`는 보존한다.
- 탈출 단계 Banner는 기본 너비 `640px`, 최대 너비 `800px` 범위에서 Localization Text 길이에 따라 가로로 확장한다.
- 출구 아이콘은 `32px`, 단계명은 `24px/700`, 역할별 한 줄 목표는 `16px/500`으로 구성해 단계명과 행동 목표의 계층을 분리한다.
- 공통 단계 전환 Accent는 Highlight Yellow를 사용하고 배경 전체에는 Homeowner Amber·Thief Teal Role Color를 사용하지 않는다.
- 역할 차이는 시스템이 제공한 목표 문구로 전달하며 공통 출구 아이콘과 단계명 색상을 역할별로 바꾸지 않는다.
- Banner Surface는 기존 Ink Navy+Warm Ivory 규칙과 Radius를 재사용하고 장식 Illustration이나 큰 역할 Emblem을 추가하지 않는다.

### 8.28 Escaped Thief Spectating

- 먼저 탈출한 도둑의 개인 결과가 `탈출함`으로 확정됐지만 전체 경기가 계속되면 **탈출 도둑 관전 HUD**로 전환한다. 기존 Personal Result Waiting Card는 사용하지 않는다.
- 중립 배경, Full-screen Dim, 중앙 대기 Card와 Spinner를 만들지 않고 유효한 동료 도둑의 정상 1인칭 화면을 그대로 사용한다.
- 관전 대상은 아직 탈출하지 않았고 접속 중이며 속박되지 않은 동료 도둑으로 제한한다. 대상이 유효하지 않게 되면 시스템이 제공한 다음 유효 대상을 표시한다.
- 자동차 탈출 아바타는 주행 연출 종료 후 제거할 수 있고 하수구는 탈출 완료 즉시 제거한다. 자동차 연출을 위해 몸이 남아 있어도 이미 탈출한 플레이어를 유효 관전 대상으로 표시하거나 경기 복귀 행동을 제공하지 않는다. 시각 연출을 위해 Host의 탈출·경기 종료 판정을 UI가 지연하지 않는다.
- 유효한 관전 대상이 없으면 별도 대기 화면으로 폴백하지 않는다. Host가 종료 조건을 확정하면 공통 결과 화면으로 전환한다.
- 관전 판정 준비 여부는 기존 변경 알림 수신 후 다시 읽는다. 준비되지 않음은 `판단 불가`이며 준비된 판정의 `대상 없음`과 구분한다. 빈 명부·빈 대상·준비 `false`만으로 결과나 로비 화면으로 전환하지 않는다. 예정 읽기 표면과 구현 상태는 `UI_UX_STRATEGY.md` 8.10을 따른다.
- 전환 중 관전 UI를 알림마다 파괴·재생성하거나 대기 Card·Spinner로 바꾸지 않는다. 무효 대상의 실시간 카메라·HUD는 계속 노출하지 않는다. 임의 지연으로 상태를 확정하지 않으며 재연결·복구 안내를 사용하지 않는다.
- 관전 HUD에는 중립색 Compact Label로 `관전 중`과 대상 닉네임을 표시하고, 경기 국면과 남은 시간은 시스템 Snapshot을 그대로 사용한다.
- 관전자의 이전 Health, Weapon, Ammo, Inventory와 Interaction Prompt는 제거하고 관전 대상에게 원래 공개되는 정보만 표시한다.
- 집주인 시점, Free Camera, 벽 너머 Outline·방향·거리·Map Marker, 발견하지 않은 Sewer 위치, Money Bag·탈출 경로의 숨은 상태와 최종 보상 예상값은 표시하지 않는다.
- 가시성 제한은 UI의 표시 분기만 믿지 않고 공급 단계에서 적용한다. 전달되지 않은 값을 Placeholder나 추정값으로 만들지 않는다.
- 관전 진입과 대상 전환은 위치·Scale 연출 없이 `120ms` Cross-fade를 사용한다. Reduce Motion에서는 즉시 전환한다.
- 관전 상태를 승리 Celebration으로 표현하지 않는다. `탈출함`은 개인 결과이며 팀 최종 승패와 보상은 경기 종료 전 확정해 보이지 않는다.
- 속박된 도둑은 구조 가능한 상태이므로 자신의 1인칭 화면과 속박 피드백을 유지한다. `체포됨`은 경기 종료와 동시에 확정되므로 체포자 전용 관전·대기 화면은 없다.
- 설정·경기 나가기·게임 종료는 기존 In-game Menu 정책과 Action Metadata를 따른다.

### 8.29 Match Result Screen

- 전체 경기 결과 화면은 Host가 경기 국면을 `종료`로 확정한 뒤 접속 중인 모든 플레이어에게 동시에 표시한다. 먼저 탈출한 플레이어에게도 탈출 직후에는 표시하지 않는다.
- 기존 Match Result Style Frame과 Personal Result Waiting Card의 구체 Layout·크기·Motion은 탐색 기록으로만 남기며 현재 구현 기준으로 사용하지 않는다.
- 상세 결과 화면은 추후 별도 재설계에서 정보 구조와 시각 구성을 확정한다. 다만 알파에는 최소 공통 결과 화면과 정상 파티 복귀를 포함하며 상세 통계 완성과 분리해 연결한다.
- 전체 경기 종료 후 Host에게 `파티 로비로 돌아가기`, 비-Host에게 Host의 복귀를 기다리는 안내를 제공한다. 세션을 떠나는 `경기 나가기`와 혼동하지 않게 표현하며, 복귀 시 같은 세션·방 코드·Host·접속 파티원·희망 역할을 유지하고 준비·카운트다운을 초기화한다. 직전 배정 역할은 다음 경기에서 기존 규칙에 따라 재배정하고 이탈자 자리는 예약하지 않는다.
- 로비 상태 준비 완료 전에는 복귀 완료나 참가 재개방을 선표시하지 않는다. 기존 입장·퇴장 신호와 별도인 Network 복귀 완료 신호·조건을 따르며 씬 로드 완료만으로 이를 추정하지 않는다. 복귀 시 이전 로비 구독을 해제하고 새 로비 연결·현재 값 표시를 완료해 화면만 열리고 목록·권한·카운트다운이 갱신되지 않는 상태를 방지한다.
- 방이 닫힌 채 복귀하지 못하는 상태는 개발 중간 상태일 뿐 알파 완료가 아니다. `첫 경기 → 전체 결과 → 같은 파티 로비 복귀 → 다음 경기 시작`을 통합 검증하고, 일정상 범위를 바꾸려면 별도 재승인을 받는다.
- 반드시 다룰 정보 범주는 팀 최종 승패와 판정 이유, 플레이어별 역할과 최종 결과, 역할별 획득·손실 재화 및 상세 항목, 시스템이 기록한 결과 통계, 다음 행동이다.
- 결과 통계는 기절·수면·테이저·속박 적용 횟수, 종료 시 속박 여부, 함정·금고·Money Bag·탈출 기여처럼 실제로 기록 가능한 사건을 후보로 삼는다. 정확한 항목과 Snapshot Schema는 별도 계약에서 확정한다.
- 경기 중 속박은 상태이고 종료 시점까지 유지돼 `체포됨`으로 전환된 경우에도 속박 횟수와 종료 시 속박 여부는 별도 통계로 보존한다.
- UI는 승패, 개인 결과, 재화, 기여도와 통계를 계산하거나 추론하지 않고 소유 모듈이 확정한 Snapshot을 표시한다.
- 집주인 저지 보상은 최종 `체포됨` 인원을 기준으로 한 번만 표시하며 속박 통계를 별도 보상으로 중복 합산하지 않는다.
- 결과 화면은 메뉴·로비보다 분명한 승부의 마무리를 제공하되 공포·잔혹함·과도한 조롱보다 코믹한 경쟁 톤을 유지한다.
- 승패와 개인 결과는 색상에만 의존하지 않고 Text와 아이콘을 함께 사용한다. 숫자에는 Tabular Numeral을 사용한다.
- 제공되지 않은 통계는 UI가 `0`으로 만들어 채우지 않으며 미제공·로딩·실패를 구분한다.
- 개인 탈출 결과 확정과 전체 경기 보상 정산 확정을 혼동하지 않는다. 이미 확정된 결과·보상은 나가기·복귀로 덮어쓰지 않는다. 조기 세션 이탈자의 미수령 보상은 후속 Match Result 계약에서 정하며 `나가면 보상을 잃습니다`나 지급 보장을 새로 단정하지 않는다.
- 결과 화면을 자동으로 닫거나 행동을 자동 실행하지 않는다. 가능한 다음 행동과 권장 행동은 시스템의 Action Metadata를 따른다.

### 8.30 In-game Menu

- 정식 온라인 경기 중 `Esc`로 여는 화면은 `일시정지`가 아닌 **게임 메뉴**로 명명한다.
- 게임 메뉴가 열려 있는 동안에도 경기 시간과 다른 플레이어의 Gameplay는 계속 진행되며 UI가 Time Scale이나 네트워크 Simulation을 멈추지 않는다.
- 메뉴 안에는 `메뉴를 열어도 경기는 계속됩니다.`를 지속적으로 표시해 플레이어가 안전한 정지 상태로 오인하지 않게 한다.
- 경기 진행 안내는 Warning 아이콘과 Text를 함께 사용하고 색상만으로 긴급성을 전달하지 않는다.
- 메뉴를 닫으면 현재 Gameplay HUD로 복귀하되 메뉴가 열린 사이 변한 경기 상태는 시스템 Snapshot을 기준으로 즉시 동기화한다.
- 게임 메뉴는 화면 전체 Modal 대신 오른쪽에 고정되는 너비 `440px` Side Panel로 구성한다.
- Panel 밖 Gameplay 영역에는 Ink Navy `20%` Dim만 적용하고 Background Blur를 사용하지 않아 경기 상황을 계속 확인할 수 있게 한다.
- Panel 상단에는 `게임 메뉴` 제목과 경기 진행 Warning을 배치하고 Action 목록의 첫 번째에는 `계속하기` Primary Button을 둔다.
- Side Panel은 1920×1080 기준 화면 오른쪽 Safe Area에 맞추고 21:9에서도 중앙 Gameplay 시야 쪽으로 불필요하게 확장하지 않는다.
- Gameplay HUD는 Panel 아래에서 계속 갱신하되 Panel과 겹치는 오른쪽 HUD 요소를 메뉴가 열린 동안 중복 표시하지 않는다.
- 게임 메뉴 Action은 위에서부터 `계속하기`, `설정`, `경기 나가기`, `게임 종료` 순서로 배치한다.
- `계속하기`만 Primary로 사용하고 `설정`은 Secondary, `경기 나가기`와 `게임 종료`의 최초 진입 Action은 중립 Secondary로 표시한다.
- `경기 나가기`와 `게임 종료`는 즉시 실행하지 않고 각각 기존 Danger Confirmation Modal을 거친다.
- 관전 중을 포함해 `경기 나가기`는 확인 후 세션을 떠나 메인 메뉴로 이동하고, `게임 종료`는 애플리케이션을 종료한다. 결과 화면의 `파티 로비로 돌아가기`는 세션을 유지하는 Host의 전원 복귀이므로 별도 행동이다.
- 자발적 나가기는 `스스로 나감` 사유를 사용하고 네트워크 오류 Card나 오류 문구로 표시하지 않는다. 목적지가 같아도 연결 오류와 같은 사건으로 취급하지 않는다. 경기 중 나가기의 현재 예외 및 수정·검증 대기는 `UI_UX_STRATEGY.md` 8.3에 기록한다.
- Host가 `경기 나가기` 또는 `게임 종료`를 선택하면 세션이 종료되고 정상 결과를 확정하지 못할 경우 전원의 누적 재화·랭킹 보상이 지급되지 않을 수 있음을 Modal에 명시한다.
- 일반 참가자의 이탈 결과와 각 Action 가능 여부는 게임 시스템이 전달한 Metadata와 Localization 문구를 사용한다.
- 확인을 건너뛰어 `메인 메뉴`로 즉시 이동하는 별도 Action은 제공하지 않는다. `경기 나가기` 확인·퇴장 후 메인 메뉴로 이동하는 것은 허용된 정상 경로다.
- Side Panel의 내부 Padding은 `32px`로 하고 `게임 메뉴` 제목은 Black Han Sans `32px`를 사용한다.
- 경기 진행 Warning Card는 최소 높이 `72px`, Warning 아이콘 `24px`, 본문 `16px`로 구성하고 문구는 최대 2줄 안에서 읽히게 한다.
- Action Button은 Panel Content 너비를 채우는 높이 `56px`로 만들고 일반 Action 사이 간격은 `12px`로 한다.
- `설정`과 `경기 나가기` 사이에는 `24px` Group Gap을 두어 안전한 기능과 이탈·종료 행동을 시각적으로 분리한다.
- Panel의 세로 공간이 부족하면 Action Button 크기를 줄이지 않고 Content 영역을 Scroll하되 제목·Warning·`계속하기`는 상단에 고정한다.
- 게임 메뉴를 열면 Panel은 화면 오른쪽 바깥 `24px` 지점에서 `180ms` Slide+Fade In하고 Gameplay Dim은 `160ms` Fade In한다.
- 메뉴를 닫으면 Panel은 오른쪽으로 `140ms` Slide+Fade Out하고 Dim도 같은 시점에 Fade Out한다.
- Panel 등장 완료를 기다리지 않고 입력 Focus를 즉시 메뉴 Scope로 제한하되 초기 Keyboard Focus는 `계속하기`에 둔다.
- 메뉴 최상위에서 `Esc`를 다시 누르면 `계속하기`와 동일하게 Panel을 닫고 Gameplay 입력 Context로 복귀한다.
- Animation 진행 중 `Esc`가 반복 입력되면 Motion을 Queue하지 않고 최신 Open·Closed 상태로 전환한다.
- Reduce Motion에서는 Slide를 제거하고 Panel과 Dim에 `100ms` Fade만 사용한다.
- 게임 메뉴에서 `설정`을 선택하면 오른쪽 Anchor를 유지한 채 Side Panel 너비를 `440px`에서 `880px`로 확장한다.
- 인게임 설정 화면은 별도의 축소형 Component를 만들지 않고 기존 설정의 `240px` Category Navigation과 오른쪽 Content 2열 구조를 재사용한다.
- 설정 Panel 상단에는 `메뉴를 열어도 경기는 계속됩니다.` Warning을 고정해 Category나 Content를 Scroll해도 경기 진행 사실이 계속 보이게 한다.
- 설정 화면에서도 Panel 밖 Gameplay 영역의 Ink Navy `20%` Dim과 Background Blur 없음 규칙을 유지한다.
- 인게임 설정 최상위에서 `Esc`를 누르면 Gameplay로 바로 복귀하지 않고 `880px` 설정 Panel을 `440px` 게임 메뉴 Panel로 축소하며, 이전에 Focus했던 `설정` Button으로 Focus를 되돌린다.
- 설정 Panel을 다시 열 때는 같은 게임 메뉴 세션 동안 선택 Category·Scroll·마지막 Focus를 복원하고, 게임 메뉴를 완전히 닫았다가 재진입하면 설정 화면의 기본 Category·첫 활성 항목으로 초기화한다.
- 게임 메뉴에서 설정으로 전환할 때 Panel의 오른쪽 끝은 고정하고 왼쪽 경계만 `180ms Ease Out`으로 이동해 너비를 `440px`에서 `880px`로 확장한다.
- 기존 게임 메뉴 Content는 전환 시작과 함께 `80ms` Fade Out하고, 설정 Content는 확장 시작 `80ms` 뒤부터 `120ms` Fade In한다.
- 게임 메뉴로 돌아갈 때는 같은 순서를 반대로 적용해 설정 Content를 먼저 Fade Out한 뒤 오른쪽 Anchor를 유지하며 Panel을 축소하고 게임 메뉴 Content를 표시한다.
- 전환 Motion 중에는 두 화면의 Interactive 요소를 동시에 활성화하지 않으며, 설정 진입 완료 후 선택 Category에 Focus를 두고 복귀 완료 후 `설정` Button에 Focus를 둔다.
- Reduce Motion에서는 너비를 즉시 `440px↔880px`로 전환하고 Content에 `100ms` Fade만 적용한다.
- 인게임 설정 Header 왼쪽에는 왼쪽 화살표 아이콘과 `게임 메뉴` Label을 결합한 Back Button을 배치하고, 그 오른쪽에 `설정` 제목을 둔다.
- Header에는 별도의 `X` Close Button을 두지 않는다. Mouse의 Back Button과 Keyboard의 `Esc`가 모두 `440px` 게임 메뉴로 돌아가는 동일한 계층 이동을 수행하게 한다.
- Back Button은 Icon-only가 아닌 Text 결합형으로 제공해 목적지를 명확히 하고, 접근성 이름은 `게임 메뉴로 돌아가기`로 설정한다.
- Back Button 또는 `Esc`로 복귀하면 기존 게임 메뉴의 `설정` Button에 Focus를 복원한다.
- 너비 `880px` 인게임 설정 Panel에는 좌우 Padding `32px`를 적용하고, 내부 가로 공간 `816px`를 Category Navigation `240px`·열 사이 Gap `32px`·설정 Content `544px`로 분할한다.
- Header와 최소 높이 `72px`의 경기 진행 Warning은 Panel 상단에 고정하고, 그 아래 설정 Content 영역만 세로로 독립 Scroll한다.
- Category Navigation은 Content Scroll에 따라 움직이지 않으며, Category 목록 자체가 세로 공간을 넘을 때만 Navigation 내부 Scroll을 별도로 허용한다.
- Content Scrollbar는 기존 설정 Scrollbar 규격인 Visual `8px`·Hit Area `20px`·최소 Thumb `40px`를 그대로 사용하고 Layout이 흔들리지 않도록 Gutter를 예약한다.
- 인게임 설정에서도 음량·감도·접근성 등 일반 항목은 조작 즉시 적용하고 자동 저장하며, 화면 하단에 별도의 공통 `적용`·`취소` Button을 두지 않는다.
- 해상도·화면 모드처럼 화면 표시를 잃을 위험이 있는 항목만 기존 화면 설정 확인 Modal을 사용하고 UI 표시가 완료된 시점부터 `15초` 안에 유지 여부를 확인받는다.
- 화면 설정 확인 Modal은 `변경 사항 유지`와 `이전 설정으로 복구`를 제공하며, Countdown 만료 또는 `Esc` 입력 시 새 설정을 취소하고 이전 화면 설정으로 즉시 복구한다.
- 화면 설정 확인 중에는 Back Button과 Category·Content 조작을 잠그고 Focus를 Modal 안에 제한하며, 복구 또는 유지가 끝나면 변경을 시작했던 Setting Row로 Focus를 되돌린다.
- 일반 항목의 저장 실패는 해당 Setting Row의 현재 값 옆 Inline Error로 알리고, 다른 설정 조작이나 게임 메뉴 복귀를 일괄 차단하지 않는다.

### 8.31 Network Connection Feedback

#### 알파 적용 기준 (2026-09-07, S15P21E101-229·236)

- 알파에서는 재연결·자동 복구·복구 유예 구간을 제공하지 않는다. SDK 연결 종료 통보 후 기존 퇴장 흐름에 연결 종료 안내와 메인 메뉴 이동을 연결한다. `재연결 중`, Spinner를 통한 복구 진행 표시, 복구 카운트다운과 `연결이 복구되었습니다` Toast는 표시하지 않는다.
- 일시적인 지연이나 품질 저하 자체를 최종 연결 종료로 취급하지 않는다. 연결 불안정 Banner·축소 아이콘은 유효한 시스템 상태가 공급되는 경우에만 사용할 수 있는 표현 규격이며, 해당 데이터 공급이나 알파 배선이 완료됐다는 뜻은 아니다. UI가 복구 유예 타이머나 연결 판정을 만들지 않는다.
- 연결 종료 안내는 공통 Card·Network 아이콘·Error 상태 표현을 재사용하되 자동 복구 Overlay를 먼저 보여주지 않는다. 종료된 Gameplay의 입력은 차단하고 공통 제목은 `연결이 종료되었습니다`로 한다. 원인을 모르면 구체적인 원인을 만들어 붙이지 않는다.
- 본문은 Network가 최초 확정해 전달한 종료 사유에 맞춘다. 진행 중 경기의 최종 이탈 안내에는 `현재 경기에는 다시 참가할 수 없습니다.`를 사용할 수 있다. Host 여부만으로 전체 세션 종료나 결과·보상 영향을 단정하지 않으며 필요한 값이 공급되지 않으면 해당 안내를 생략한다.
- `메인 메뉴로` Primary와 `게임 종료` Secondary를 제공하고 초기 Focus는 `메인 메뉴로`에 둔다. `다시 연결` 버튼, `Esc`·Backdrop Click으로 닫기, 종료된 Gameplay로 돌아가는 행동은 제공하지 않는다. 중복 종료 통보로 안내·화면 전환을 반복하지 않는다.
- 방 참가 화면에서는 Host의 경기 씬 로드 전파 직전부터 신규·재참가가 차단된 경기의 실패 사유를 전달받으면 기존 `이미 경기가 시작된 방입니다.`를 유지한다. `다른 방 코드를 입력해 주세요.`라는 다음 행동 안내 원칙은 유지한다. 이는 참가 실패 안내이며 기존 참가자의 연결 종료 안내와 구분한다. 최신 Network 보고에서 실제 거절 사유와 기존 본문 표시를 확인했으며 다음 행동 안내·동시 진입·이탈 후 재참가까지 실측 완료로 확대하지 않는다. UI가 인원수·시간으로 사유를 추정하지 않는다.
- 세션을 유지하는 전원 파티 복귀에는 퇴장 신호나 연결 종료 안내를 사용하지 않는다. 활성 파티가 있을 때 `LobbyExitNoticeStore`의 지난 퇴장 안내가 파티 화면을 덮지 않도록 기존 소비 가드를 유지한다.
- 아래 자동 복구 관련 문구·Motion·수치는 **알파 이후 참고 설계**다. 과거 시안과 승인 이력은 보존하되 알파 구현 요구로 적용하지 않는다. 정책·구현 상태·후속 검증은 `UI_UX_STRATEGY.md` 8.3을 함께 확인한다.

#### 알파 이후 참고 설계 — 자동 복구 도입 시 재검토

- 정식 온라인 경기의 네트워크 피드백은 **연결 불안정 Banner → 연결 끊김 재연결 Overlay**의 2단계 구조를 사용한다.
- 일시적인 지연이나 패킷 품질 저하는 Gameplay를 가리지 않는 상단 Banner로 알리고 플레이 입력은 유지한다.
- 실제 연결이 끊겨 정상적인 Gameplay 상태를 보장할 수 없으면 중앙 재연결 Overlay로 전환해 Gameplay 입력을 차단하고 연결 복구 상태를 우선 전달한다.
- 두 단계 모두 색상만으로 상태를 구분하지 않고 Network 아이콘·명확한 상태 Text·필요한 행동을 함께 제공한다.
- 공포 연출이나 장난스러운 문구보다 현재 연결 상태와 복구 가능 여부를 직설적으로 전달한다.
- 연결 불안정 상태는 기존 인게임 Banner Rail의 상단 중앙 타이머 아래 예약 영역에 Warning Banner로 표시한다.
- Banner 제목은 `연결이 불안정합니다`, 보조 문구는 `입력이 늦게 반영될 수 있습니다.`를 사용한다.
- 상태 아이콘과 상단 Accent에는 Warning Yellow를 사용하고 Surface는 기존 Ink Navy, Text는 Warm Ivory를 유지한다.
- Ping·패킷 손실률 같은 기술 수치는 기본 Banner에 노출하지 않는다. 플레이어가 즉시 이해할 수 있는 영향만 전달한다.
- 연결 불안정 Banner는 `5초` 동안 전체 문구를 표시하고 상태가 계속되면 작은 Network Warning 상태 아이콘으로 자동 축소한다.
- 1인칭 Gameplay의 Pointer Lock 상태에서는 Banner의 `X`를 표시하거나 Pointer 선택을 요구하지 않는다. 게임 메뉴처럼 Pointer UI Context가 열린 경우에만 `X`를 제공해 `5초` 전에 즉시 축소할 수 있게 한다.
- `X`와 자동 축소는 실제 상태 해결이 아니라 표시 형태 변경으로만 처리하며 작은 Network Warning 상태 아이콘을 HUD 예약 영역에 남긴다.
- 연결 상태가 안정되면 Banner 또는 축소 아이콘을 자동 제거하며, 같은 불안정 상태가 유지되는 동안 Banner를 반복해서 다시 열지 않는다.
- 불안정 상태가 실제 연결 끊김으로 상승하면 축소 여부와 관계없이 Warning 표시를 제거하고 재연결 Overlay로 즉시 전환한다.
- 축소 Network Warning 아이콘은 상단 중앙 경기 정보 묶음의 오른쪽에 `12px` 간격을 두고 `40×40px` 예약 영역 안에 `28px`로 배치한다.
- 아이콘은 Warning Yellow와 연결 이상 형태를 함께 사용하고 반복 점멸·Pulse·회전 Animation을 적용하지 않는다.
- Pointer Lock Gameplay 중에는 축소 아이콘을 읽기 전용 상태 표시로만 사용하며 조준이나 카메라 입력을 가로채지 않는다.
- 게임 메뉴처럼 Pointer UI Context가 열리면 아이콘에 Hover·Keyboard Focus가 가능하고, Tooltip으로 `연결이 불안정합니다`와 `입력이 늦게 반영될 수 있습니다.`를 다시 제공한다.
- Pointer UI Context에서 축소 아이콘을 선택하면 현재 상태가 유효한 경우에만 전체 Banner를 다시 펼친다. 다시 펼친 Banner에도 동일한 `5초` 자동 축소 규칙을 적용한다.
- 재연결 Overlay는 Host가 최종 연결 해제로 판정하기 전의 일시적인 연결 확인·자동 복구 단계에서만 사용한다.
- Overlay가 열린 동안 Gameplay 입력을 차단하고 시스템이 자동 복구를 시도하며, 복구되면 최신 Host Snapshot을 동기화한 뒤 Gameplay로 돌아간다.
- 자동 복구의 대기 시간과 재시도 횟수는 네트워크 시스템 Metadata를 표시할 수 있으나 UI 명세에서 고정 수치로 정하지 않는다.
- Host가 최종 연결 해제로 확정하면 재연결 시도를 종료하고 연결 종료 안내로 전환한다. 이 시점 이후 같은 진행 중 경기의 재참가 Action은 제공하지 않는다.
- `GAME_RULES.md`에서 돈보따리·좌석·장비 등에 정의한 연결 해제 처리는 Host의 최종 연결 해제 판정 시점에 적용한다.
- 자동 복구 Overlay는 마지막으로 렌더링된 Gameplay 위에 Ink Navy `60%` Dim을 적용하고 Background Blur는 사용하지 않는다.
- 화면 중앙에는 너비 `560px` Card를 배치하고 Network 상태 아이콘 `48px`, 제목, 본문, `24px` Spinner와 시스템이 제공한 현재 상태를 위에서 아래 순서로 구성한다.
- 자동 복구 단계의 제목은 `연결을 확인하고 있습니다`, 본문은 `게임에 다시 연결하는 중입니다.`를 사용해 최종 연결 해제와 구분한다.
- 자동 복구 중에는 Action Button을 제공하지 않고 `Esc`·Backdrop Click으로 Overlay를 닫을 수 없으며 Keyboard·Mouse Gameplay 입력을 모두 차단한다.
- Spinner는 상태가 진행 중임을 보조하는 역할만 하며 회전 Animation이 없어도 제목·본문만으로 현재 상태를 이해할 수 있게 한다.
- Screen Reader에는 제목→본문→현재 상태 순서로 알리고, 재시도마다 동일한 전체 문구를 반복 낭독하지 않고 상태 Text가 의미 있게 바뀔 때만 갱신한다.
- Host가 최종 연결 해제로 확정하면 자동 복구 Card의 Layout을 유지한 채 Spinner를 제거하고 Error 상태의 연결 종료 안내로 전환한다.
- 연결 종료 안내의 공통 제목은 `연결이 종료되었습니다`를 사용한다.
- 일반 참가자에게는 `현재 경기에는 다시 참가할 수 없습니다.`를 표시하고, Host에게는 `세션이 종료되어 경기 결과와 보상이 확정되지 않았습니다.`를 표시한다.
- 역할별 문구와 보상 안내는 시스템이 전달한 Host 여부·결과 확정 Metadata를 사용하며 UI가 연결 원인이나 보상 지급 여부를 자체 추론하지 않는다.
- Action은 `메인 메뉴로` Primary와 `게임 종료` Secondary 순서로 제공하고 `다시 연결` Button은 표시하지 않는다.
- 초기 Keyboard Focus는 `메인 메뉴로`에 두며 `Esc`와 Backdrop Click으로 안내를 닫거나 마지막 Gameplay 화면으로 돌아갈 수 없다.
- 일시적인 연결 확인이 시작되면 Gameplay 입력은 즉시 차단하되 Overlay는 상태가 `200ms` 이상 지속될 때만 `160ms` Fade In한다. 짧은 중단에 Card가 순간적으로 점멸하지 않게 한다.
- Overlay 등장에는 Scale·Slide·Bounce를 사용하지 않고 Dim과 Card의 Opacity만 전환한다.
- 자동 복구에 성공하면 최신 Host Snapshot 동기화를 완료하고 UI 상태를 갱신한 뒤 Overlay를 `120ms` Fade Out한다.
- Overlay가 완전히 사라진 뒤 Gameplay 입력 Context를 복원하고 기존 Notification Rail에 `연결이 복구되었습니다` Success Toast를 표시한다.
- 최종 연결 해제로 판정되면 Overlay를 닫거나 다시 등장시키지 않고 자동 복구 Card 내용만 `120ms` Cross-fade해 연결 종료 안내로 전환한다.
- Reduce Motion에서는 Overlay 등장·퇴장과 실패 전환을 모두 `100ms` Fade로 통일하며 기능적 입력 차단·Snapshot 동기화 순서는 유지한다.

### 8.32 Lobby Minimal HUD and Trap Selection

- 승인된 Lobby Style Frame v2를 파티 로비의 시각 기준으로 사용한다.
- 3D 연습 공간에서는 큰 플레이어 목록·연습 규칙·상시 함정 목록·대형 Action Bar를 상시 표시하지 않고, 방 정보와 현재 행동에 필요한 UI만 작은 반투명 Cluster로 유지한다.
- 희망 역할과 준비 현황은 캐릭터 머리 위 World-space Marker에 역할 아이콘·상태 아이콘·짧은 Text를 함께 표시한다.
- 집주인은 Homeowner Amber의 House/Key, 도둑은 Thief Teal의 Money Bag을 사용하고 준비 완료에는 Check와 `준비` Text를 함께 제공한다.
- World-space Marker는 캐릭터를 가리지 않는 작은 반투명 Ink Navy Backing을 사용하며 거리·겹침·Occlusion 처리의 정확한 수치는 후속 구현 명세에서 확정한다.
- 기본 상태의 오른쪽 하단에는 상시 함정 목록 대신 `G 함정 선택` Input Hint와 현재 선택 함정·수량만 간결하게 표시한다.
- 여러 함정 선택이 가능한 상태에서 `G`를 누르고 있는 동안 중앙 Radial Menu를 열고 Mouse 방향으로 Slot을 가리킨 뒤 `G`를 놓아 선택한다.
- Pointer가 중앙 Dead Zone으로 돌아온 상태에서 `G`를 놓으면 선택을 취소한다.
- Radial Menu가 열리면 Crosshair를 숨기고 비필수 HUD와 World-space Marker를 약화하며 Gameplay 배경에는 Ink Navy Dim만 적용한다. Background Blur와 온라인 경기 시간 정지는 사용하지 않는다.
- 현재 MVP처럼 사용 가능한 함정이 레고 1종뿐이면 `G` 입력으로 해당 함정을 바로 선택하고, 선택 가능한 함정이 2종 이상일 때 Radial Menu를 사용한다.
- Wheel의 빈 Slot을 가상의 함정으로 채우지 않으며 노출 Slot과 수량은 게임 시스템이 전달한 Inventory Metadata를 따른다.
- Hold 인식 시간, Wheel 크기, Dead Zone, Mouse 선택 임계값과 Marker 표시 거리는 후속 Unity 구현 명세에서 확정한다.
- 로컬 플레이어가 준비를 완료해도 Countdown 전까지 이동·사격·함정 설치가 가능한 로비 연습 Gameplay와 Crosshair를 유지한다.
- Ready 상태에서는 상단 안내를 `준비 완료 · 방장을 기다리는 중…`으로 바꾸고 하단에 역할 Lock·`준비 완료` 상태와 `준비 해제`만 간결하게 표시한다.
- Ready 상태에서는 역할 전환을 잠그되 큰 Disabled Button이나 중앙 Modal을 추가하지 않는다.
- 모든 플레이어가 준비되어 5초 Countdown이 시작되면 이동·사격·함정 설치·역할 변경·준비 해제·게임 시작 입력을 모두 잠근다.
- Countdown 중 Crosshair와 하단 Interactive HUD는 숨기고 방 정보·방 조작·World-space Marker는 Context를 알 수 있을 정도의 낮은 Opacity로 약화한다.
- Countdown은 큰 불투명 Card 대신 약한 Ink Navy Dim 위에 **큰 숫자 → 최종 역할 → 입력 잠금 안내** 순서의 중앙 정보 묶음을 사용한다.
- 숫자는 얇은 원형 진행 Ring과 함께 표시하고 Active Segment에만 Playful Yellow를 사용한다. 최종 역할은 역할 아이콘·Text·역할색을 함께 사용한다.
- Countdown 배경에는 Blur와 공포·Red Warning 연출을 사용하지 않으며 3D 로비가 계속 보이게 한다.

### 8.33 Homeowner HUD and Trap Placement

- 집주인 HUD는 Common HUD Shell을 그대로 사용하고, 역할 정보는 우측 하단의 작은 Homeowner Amber Utility Strip 하나로 제한한다.
- Utility Strip의 정보 우선순위는 `현재 선택 함정·수량 → G 함정 선택 → 케이블타이 수량 → 집주인 역할 표식`이다.
- 상시 3칸 장비 Card나 함정 목록 Panel을 사용하지 않으며, 역할 장비는 Gameplay View보다 낮은 시각 강도를 유지한다.
- 현재 MVP처럼 함정이 레고 1종이면 `G`로 바로 선택하고, 서버가 선택 가능한 함정 2종 이상을 전달할 때만 4-Slot Radial Menu를 연다.
- Radial Menu는 `G` Hold 동안만 표시하고 Mouse 방향으로 가리킨 뒤 `G` Release로 선택한다. 중앙 Dead Zone Release는 취소한다.
- Radial Menu 중 World는 Ink Navy 28~32% Dim, 비필수 HUD는 약 45% Opacity, Crosshair는 Hidden으로 전환하며 Blur와 Time Pause는 사용하지 않는다.
- 빈 Radial Slot은 Dash로만 표시하고 미확정 함정, Lock 또는 Coming Soon 정보를 만들지 않는다.
- 설치 Preview는 집주인에게만 보이며 함정 Model Ghost와 실제 감지 범위 Ground Ring을 함께 표시한다.
- 설치 가능은 Pale Mint Outline과 Check, 설치 불가는 Coral Red Outline과 Circle-Slash를 함께 사용해 색상에만 의존하지 않는다.
- 설치 진행은 중앙 Modal 대신 Crosshair 인접 180×70px 이내 Micro Feedback으로 표시한다. `Binding Keycap`, 원형 Progress, 진행률, `키를 놓으면 취소`만 노출한다.
- 설치 불가 사유는 한 번에 한 줄만 표시하며 우선순위가 가장 높은 원인 하나를 사용한다.
- 설치 완료 전에는 함정 수량을 차감하지 않고 Host 승인 완료 시점에만 갱신한다. 완료 뒤 1초 활성화 준비 상태는 World Marker와 짧은 안내로 표현한다.
- 설치 승인 직후 1초 준비 상태는 실제 함정에 붙은 Amber Pulse Bracket과 Segmented Ring으로 표시하고 별도 Sound를 재생하지 않는다.
- 준비가 끝난 활성 함정에는 감지 범위, Glow, 방향·거리 또는 전역 Marker를 남기지 않는다.
- 집주인이 발동하지 않은 자신의 함정을 직접 조준하고 Inventory 여유가 있을 때만 `함정 회수 / 1초 동안 유지` Context Prompt를 표시한다.
- 회수 진행도 설치와 같은 Crosshair 인접 Micro Feedback을 사용하며 Host 완료 승인 전에는 World Object와 보유 수량을 변경하지 않는다.
- 함정 Inventory `4/4`에서는 회수를 시작하지 않고 Disabled Keycap, Amber Warning 형태, `회수 불가 / 함정 슬롯이 가득 찼습니다`를 표시한다. Hold 시간과 Progress는 숨긴다.
- 회수 완료는 Host 승인과 함께 World Trap 제거와 수량 증가를 같은 상태 갱신으로 반영하며 Pale Mint Slim Notice로 짧게 확인시킨다.
- Keycap 문자는 시안의 `E`, `G`를 그대로 Hardcode하지 않고 Unity Input System의 Binding Display Metadata를 사용한다.

### 8.34 Thief HUD, Money Bag and Team Status

- 도둑 HUD는 Common HUD Shell과 집주인 HUD의 구조를 공유하고 역할색과 아이콘만 Thief Teal·Money Bag 중심으로 바꾼다.
- 좌측 Teammate Status는 World-space Marker로 옮기지 않고 Objective 아래 3행 Compact Rail로 표시한다. World-space 표현은 동료 위치 정보를 노출하므로 사용하지 않는다.
- 각 동료 행에는 이름, 상태 아이콘, 짧은 상태 Label만 표시하며 Health, 방향, 거리, 층, 방 이름, Map Marker와 벽 너머 Outline을 제공하지 않는다.
- 정상은 Thief Teal Dot+`정상`, 수면은 Zz+`수면`, 기절은 Critical Fill과 행동 불가 형태+`기절`을 함께 사용한다.
- 테이저건 행동 불가는 Team Rail에 표시하지 않고 개인 화면 효과와 World Character Animation으로만 전달한다.
- Money Bag은 일반 장비와 분리된 목표물 Slot으로 표시한다. 미보유는 Outline+`돈보따리 없음`, 보유는 Filled Silhouette+`돈보따리 보유`를 사용한다.
- Money Bag 운반 중에는 Taser·일반 장비를 Disabled 처리하고 보유 Slot 옆에 `-10%`와 `공격·장비 불가`를 아이콘과 Text로 함께 표시한다.
- 획득 순간의 `한탕 성공! / 돈보따리 운반 중`은 Transient Notice이며, 지속 상태 판독은 Objective와 Utility Strip이 담당한다.
- Money Bag Drop Binding은 Input System Metadata를 받기 전 임의 Keycap으로 확정하지 않는다.
- 속박 동료는 Cable Tie 형태, Critical Accent와 `속박 · 구조 필요` Label을 함께 사용한다. 동료 위치·방향·거리는 노출하지 않는다.
- 구조 행동을 시작하기 전에는 `가위 보유` 여부와 가위가 필요하다는 안내만 표시하고, 실제 Hold Progress와 입력 Keycap은 Context Interaction 단계에서만 제공한다.
- 경기 진행 중 `탈출함`, `이탈`은 Host가 확정한 상태를 Compact Rail에 지속 표시한다. `체포됨`은 경기 종료와 동시에 확정되므로 공통 결과 화면에서 표시한다. `탈출함`은 승리와 동일하지 않으므로 축하 연출이나 보상 표현을 사용하지 않는다.
- Money Bag을 떨어뜨리면 Slim Critical Notice에 사건과 제공된 원인을 표시하고 Objective를 재확보 행동으로 전환한다. 운반 제한은 즉시 해제하고 Taser와 일반 장비 상태를 정상 구조로 복구한다.
- 떨어진 Money Bag은 플레이어 시야에 들어온 실제 World Object로만 판독하며 전역 Marker, 방향, 거리, Minimap과 벽 너머 Outline을 자동 제공하지 않는다.
- 본인이 케이블타이에 속박되면 무기를 숨기고 묶인 손을 화면 하단에 낮게 표시하며, `속박` Persistent Status Pill과 좌우 하단 Cable Tie VFX를 함께 사용한다. 중앙 Crosshair와 시야는 유지한다.
- 본인 속박은 남은 시간 없는 조건 해제 상태로 표시하고 자력 해제 Action·Countdown을 제공하지 않는다. 가위를 보유 중이어도 Inventory에는 유지하되 `사용 불가`로 표시한다.
- 가위 없는 자유 도둑이 속박 동료를 조준하면 `구조 불가 · 가위 필요` Disabled Interaction Prompt를 표시하고 Hold Progress는 숨긴다.
- 가위를 가진 자유 도둑이 구조를 시작하면 `[Binding] 길게 누르기 · 동료 구조`, `3초 동안 유지`와 `240×12px` Linear Progress를 표시한다. 시안의 Keycap 문자는 Runtime Input Metadata 예시이며 Hardcode하지 않는다.
- Rescue Progress는 Host가 예약한 단일 구조자의 값만 표시하고 여러 플레이어의 진행도를 합산하거나 UI가 성공을 선판정하지 않는다.
- 구조가 취소되면 Host가 전달한 현재 Progress를 고정하고 중립색 `중단됨`을 `400ms` 표시한 뒤 `0`으로 초기화된 현재 Prompt로 돌아간다. Error Color·Toast·화면 흔들림을 사용하지 않는다.
- 구조 완료는 Progress `100%` 승인 뒤 Check+`구조 완료`를 `400ms` 한 번만 표시하고, 별도 Toast·Banner·축하 연출을 중복하지 않는다.
- 구조 완료 시 구조 대상은 최대 체력의 `50%`로 복귀하고 일반 장비와 가위를 유지한다. 무적 Shield·Glow·회복 Aura·`회복됨` 알림은 표시하지 않는다.

### 8.35 Personal Status Effect Visual Validation

- 개인 상태이상 Style Frame은 승인된 Thief HUD Base의 왼쪽 하단 Status Tray와 중앙 시야 보존 원칙을 기준으로 제작한다.
- 수면 Entry는 `56px` Expanded Card에 `수면 / 마취총 피격`을 표시하고, `1.1초` 유지 뒤 같은 위치의 `40px` Persistent Pill `수면 + 남은 시간`으로 전환한다. 두 상태를 한 화면에 함께 표시하지 않는다.
- 수면 Persistent는 `5초` Host Timer를 표시하고 환경 식별을 방해하는 어두운 Overlay+Blur를 유지하되 HUD는 선명하게 분리한다.
- 테이저 Persistent는 `3초` Host Timer와 `행동 불가` Text를 사용한다. 개인 화면에만 표시하고 Team Rail에는 추가하지 않는다.
- 기절 Persistent는 `15초` Host Timer, `체력 0 / 100`, 낮아진 1인칭 Camera와 가장자리 별·저채도 Vignette를 사용하며 조기 구조 Interaction을 제공하지 않는다.
- 속박 Persistent는 `속박` Pill, 묶인 손과 정적인 하단 Cable Tie VFX를 사용하고 Timer를 생략한다. 상단 Entry Alert를 동시에 유지하지 않으며 자력 해제 Action을 제공하지 않는다.
- 기존 `GetOut_ThiefHUD_SelfBound_StyleFrame_v1.png`는 Entry와 Persistent가 동시에 보이는 탐색 초안으로 남기고, 지속 상태 구현 기준은 `GetOut_StatusEffect_BoundPersistent_StyleFrame_v1.png`로 대체한다.
- 상호 배타적 행동 제한 상태의 시각 우선순위는 게임 규칙의 `속박 > 기절 > 수면 > 테이저 행동 불가 > 정상`을 그대로 사용한다. 높은 상태로 전환되면 낮은 Pill과 VFX를 제거하고 이전 상태를 예약하거나 복원하지 않는다.
- 같은 상태 재적용은 신규 Entry를 반복하지 않고 기존 Persistent Pill의 남은 시간만 갱신한다. 일반 해제 시 별도 완료 알림을 만들지 않는다.

## 9. 텍스트 어조 규칙

문구 어조는 **상황별 분리**를 사용한다. 모든 문장을 장난스럽게 만들지 않고, 플레이 판단에 필요한 정보와 감정을 더하는 문구를 구분한다.

### 9.1 명확하고 직설적으로 작성하는 영역

- 조작 안내와 입력 Prompt
- 승리·패배 조건과 현재 목표
- 시간, 체력, 보유 수량과 진행률
- 오류 원인과 복구 행동
- 네트워크 연결, 권한과 시스템 상태
- 접근성·설정 항목

작성 원칙:

- 먼저 해야 할 행동을 짧게 제시한다.
- 재미를 위해 원인이나 해결 방법을 숨기지 않는다.
- 한 문구 안에서 비유와 의성어를 중복 사용하지 않는다.
- 예: `F 길게 눌러 금고 열기`, `방 코드를 확인하세요`, `호스트를 기다리는 중…`

### 9.2 장난스러운 표현을 허용하는 영역

- 파티 로비의 준비·역할 반응
- 함정이 작동한 직후의 짧은 사건 알림
- 보상, 하이라이트와 결과 화면
- 로딩 중 보조 문구와 반복 플레이를 방해하지 않는 Flavor Text

작성 원칙:

- 핵심 정보와 분리된 짧은 보조 문구로 사용한다.
- 상대를 모욕하거나 실제 범죄를 미화하는 표현은 피한다.
- 같은 문구가 반복되어 피로해지지 않도록 노출 빈도를 제한한다.
- 예: `딱 걸렸어!`, `계획대로야!`, `간발의 차이로 탈출!`

### 9.3 혼합형 알림 구조

사건 알림에는 다음 두 단계 구조를 우선 사용한다.

1. 장난스러운 짧은 Headline으로 사건의 감정을 전달한다.
2. 명확한 본문으로 상태와 다음 행동을 설명한다.

예시:

- `딱 걸렸어!` / `함정에 걸려 잠시 이동할 수 없습니다.`
- `금고가 위험해!` / `도둑이 금고 해제를 시작했습니다.`
- `한탕 성공!` / `돈보따리를 들고 탈출 지점으로 이동하세요.`

장난스러운 Headline을 생략해도 플레이 판단이 가능해야 한다.

### 9.4 한국어 문체와 문장부호

한국어는 상황별 혼합형 문체를 사용한다.

| 영역 | 문체 | 예시 |
| --- | --- | --- |
| 메뉴·버튼 | 짧은 명사형 또는 행동형 | `방 만들기`, `준비 완료`, `로비 나가기` |
| 안내·오류 | 정중하고 직접적인 지시형 | `방 코드를 확인하세요.` |
| 진행 상태 | 간결한 서술형 | `호스트를 기다리는 중…` |
| 사건 Headline | 짧고 친근한 반말 | `딱 걸렸어!`, `계획대로야!` |

문장부호 규칙:

- 메뉴, 버튼, 탭과 Label에는 마침표를 사용하지 않는다.
- 완전한 안내·오류 문장에는 마침표를 사용한다.
- 느낌표는 한 문구에 최대 한 개만 사용한다.
- 말줄임표는 점 세 개 `...` 대신 단일 문자 `…`를 사용한다.
- 장난스러운 Headline과 명확한 본문을 한 문장으로 섞지 않는다.
- 반복되는 감탄사, 초성체와 인터넷 유행어를 기본 시스템 문구로 사용하지 않는다.

## 10. Typography 운용 방식

Typography는 **제목용 폰트와 정보용 폰트를 분리하는 2-Font System**을 사용한다.

- 제목용 폰트: `Black Han Sans`. 로고, 큰 화면 제목, 결과 제목과 짧은 사건 Headline에만 사용
- 정보용 폰트: `Noto Sans KR`. 메뉴, 버튼, HUD, 본문, 수치, 오류와 설정에 사용
- 제목용 폰트 사용량은 전체 텍스트의 약 10% 이내로 제한한다.
- 한 컴포넌트 안에서 두 폰트를 장식적으로 혼합하지 않는다.
- 정보용 폰트는 현재 HUD에서 사용 중인 `Noto Sans KR`로 확정한다.
- `Black Han Sans`는 기본 제공 Weight인 Regular 400을 사용한다.

`Noto Sans KR`은 다음 3개 Weight만 사용한다.

| Weight | 용도 |
| --- | --- |
| Regular 400 | 본문, 설명, 보조 정보 |
| Medium 500 | 메뉴, 버튼, HUD Label과 입력 안내 |
| Bold 700 | 중요 수치, 경고와 승패 핵심 정보 |

Weight만으로 상태를 전달하지 않으며 색상, 아이콘, 위치와 문구를 함께 사용한다. 임의의 중간 Weight 또는 가짜 Bold를 추가하지 않는다.

### 10.1 1920×1080 Balanced Type Scale

| Token | Font / Weight | Size / Line Height | 주요 용도 |
| --- | --- | --- | --- |
| `Caption/S` | Noto Sans KR 400 | `16 / 22px` | 보조 설명, 상태 부연, 버전 정보 |
| `Body/M` | Noto Sans KR 400 | `18 / 28px` | 본문, 도움말, 오류 원인과 복구 안내 |
| `Label/L` | Noto Sans KR 500 | `22 / 28px` | 버튼, 입력 안내, HUD Label과 메뉴 보조 항목 |
| `Heading/M` | Noto Sans KR 700 | `32 / 40px` | 패널·Modal 제목, 중요한 상태 제목 |
| `Display/L` | Black Han Sans 400 | `44 / 52px` | 메인 메뉴 주요 항목, 화면 제목, 짧은 사건 Headline |
| `HUD Number/L` | Noto Sans KR 700 | `44 / 52px` | 타이머와 즉시 판단해야 하는 핵심 수치 |
| `Display/XL` | Black Han Sans 400 | `64 / 72px` | 역할 소개, 결과 제목과 큰 섹션 제목 |

`Display/L`과 `HUD Number/L`은 크기는 같지만 Font Family와 목적이 다르므로 별도 토큰으로 관리한다.

### 10.2 Type Scale 사용 규칙

- 한국어와 영어에 동일한 Size Token을 사용한다.
- 번역이 길다는 이유로 개별 문구의 글자 크기를 임의로 줄이지 않는다.
- 먼저 문구 단축, 컨테이너 확장과 허용된 줄바꿈으로 해결한다.
- `Caption/S`보다 작은 텍스트는 상시 정보에 사용하지 않는다.
- `Display/XL`은 한 화면에 하나만 사용한다.
- 긴 본문에는 Black Han Sans를 사용하지 않는다.
- TMP Auto Size는 기본 해결책으로 사용하지 않으며, 불가피할 때는 컴포넌트별 최소 크기와 적용 이유를 기록한다.

### 10.3 영문 Capitalization

영문은 UI 역할에 따라 표기 방식을 분리한다.

| 영역 | 규칙 | 예시 |
| --- | --- | --- |
| 게임 로고 | ALL CAPS | `GETOUT` |
| 화면 제목·메뉴명 | Title Case | `Create Room`, `Join Room`, `Settings` |
| 행동 버튼 | sentence case | `Create room`, `Try again`, `Leave lobby` |
| 설명·오류·시스템 문장 | sentence case | `Check the room code and try again.` |
| 약어와 입력 키 | 공식 표기 유지 | `HUD`, `FPS`, `WASD`, `Esc` |

- Title Case를 본문이나 긴 알림에 사용하지 않는다.
- ALL CAPS는 로고와 승인된 약어 외에는 사용하지 않는다.
- 동일한 기능은 화면마다 Capitalization을 바꾸지 않는다.
- 한국어와 영어의 텍스트 크기는 같은 Semantic Token을 사용한다.

### 10.4 핵심 게임 용어

| 한국어 UI | 영어 UI | 사용 기준 |
| --- | --- | --- |
| 집주인 | `Homeowner` | 플레이 역할. 네트워크 방장을 뜻하는 Host와 구분 |
| 도둑 | `Thief` / `Thieves` | 단수·복수를 문맥에 맞게 사용 |
| 방장 | `Room Host` | UI에서 `Host` 단독 사용을 피하여 집주인과 혼동 방지 |
| 금고 | `Safe` | 주택에 있는 금고. `Vault`는 사용하지 않음 |
| 함정 | `Trap` | 함정 종류명 앞뒤에서 일관되게 사용 |
| 돈보따리 | `Money Bag` | 핵심 목표물. `Loot Bag`, `Cash Bag`은 사용하지 않음 |

- 위 표는 플레이어에게 노출되는 Localization 문구 기준이다.
- 기존 Network Enum과 코드 식별자는 별도 기술 계약을 따르며 UI 용어 확정을 이유로 임의 변경하지 않는다.
- 같은 대상을 화면별로 다른 동의어로 바꾸지 않는다.

비교 결과:

- **채택 — `Black Han Sans`**: 현대적이고 경쟁적인 무게가 강하며, 정돈된 글자와 장난스러운 테이프 모티브의 대비가 가장 명확함
- 미채택 — `Do Hyeon`: 친근하고 코믹하지만 현대적 경쟁감이 상대적으로 약함
- 미채택 — `Gasoek One`: 소동의 존재감은 강하지만 작은 제목과 영문 활용 범위가 제한적임

채택 폰트는 `Noto Sans KR`과 `Black Han Sans`이며, 미채택 후보의 파일이나 라이선스가 프로젝트에 포함되어 있다고 간주하지 않는다. 실제 배포에 사용하는 원본과 해당 OFL 사본·출처·해시는 `Assets/UI/Fonts`에, 배포 고지는 `Assets/StreamingAssets/ThirdPartyNotices`에 보관한다.

진행 상태 표기 원칙: 로컬 파일 생성, 검증 통과, Git 커밋·원격 작업 브랜치 반영, 모듈 dev/main 병합은 서로 다른 상태다. 어느 브랜치에 반영됐는지 명시하며 실제 병합 전에는 “모듈 통합 완료”라고 표기하지 않는다.

2026-08-31 현황 갱신: 원본 4종, 두 폰트의 OFL 원본·배포 사본, TMP 에셋 4종, 7개 타입 토큰 및 OS 폰트 폴백 제거는 Task 102 작업 브랜치의 `cd037258`까지 커밋·푸시됐다. 원본 해시, 실제 500/700 굵기, 한영 글리프 및 로컬 화면 흐름 검사는 통과했다. `UX/UI/dev`와 `UX/UI/main` 병합은 아직 보류 중이다. 검증 환경과 미검증 범위는 [폰트 기반 정비 검증 기록](UI_FONT_FOUNDATIONS_VALIDATION.md)을 따른다.

Task 103의 화면별 토큰 적용·작은 글자 정리·영문 잘림 보완·버튼 계층 및 Hover/Focus 분리는 `fix/S15P21E101-103-ui-type-buttons`에서 구현과 격리 검증을 마쳤다. 일반 버튼 56px과 메인 Menu Item 64px을 구분하며, 카운트다운 숫자는 160/192의 화면 전용 예외다. 한영 레이아웃 14조합과 PlayMode 자동 검사 135건을 통과했지만 실제 네트워크 접속 검사는 아니다. Git 전달 상태는 해당 브랜치와 Jira 기록, 검증 상세는 [타이포그래피·버튼 검증 기록](UI_TYPOGRAPHY_BUTTONS_VALIDATION.md)을 기준으로 확인한다. Figma 동기화는 Task 104이며, 정식 Unity 버전·Bootstrap·Network 의존성을 갖춘 통합 검증과 MR 병합은 별도로 남아 있다.

## 11. 화면별 강도

| 화면 | 정보 정돈 | 장난 표현 | 적용 기준 |
| --- | --- | --- | --- |
| 메인 메뉴 | 높음 | 중간 | 단순한 텍스트 메뉴, 선택 항목에만 테이프 포인트 |
| 파티 로비 | 높음 | 중간~높음 | 역할·준비·카운트다운 순간에 캐릭터성 강화 |
| 공통 HUD | 매우 높음 | 낮음 | 조준과 상황 판단을 방해하지 않음 |
| 역할별 HUD | 매우 높음 | 낮음~중간 | 동일 구조, 역할색과 아이콘 중심 차별화 |
| 함정·상호작용 | 높음 | 중간 | 성공·실패·작동 순간에 짧은 사건 연출 |
| 결과 화면 | 중간 | 높음 | 경기 중 발생한 웃긴 사건을 회상할 수 있게 표현 |

## 12. 메인 메뉴 방향

- 시간대: 해 질 무렵
- 배경: 평화로운 주택 전경
- 사건 암시: 열린 창문, 사다리 등 수상한 단서를 약하게 표시
- 구성: Full-bleed 배경과 왼쪽 텍스트 메뉴
- 가독성: 왼쪽에 어두운 Gradient를 사용하고 고정 패널은 두지 않음
- 로고: MVP에서는 임시 `GetOut` Wordmark 사용
- 선택 표현: 노란 테이프 또는 손그림 포인트를 선택 항목에만 표시
- 배경 제작: MVP에서는 1920×1080 정적 이미지 우선

## 13. 참고 자료에서 취할 원리

- Mecha Chameleon: 장난스러운 분위기, 강한 색채 포인트와 단순한 텍스트 메뉴
- Crab Game: 배경을 살리는 절제된 메뉴 구조와 빠른 이해
- 기존 GetOut 그래픽: 과장된 형태, 밝은 색, 생활용품과 함정의 코믹한 조합

참고 작품의 화면을 그대로 복제하지 않는다. 단순한 정보 구조, 배경과 UI의 분리, 순간적인 장난 포인트라는 원리만 GetOut에 맞게 재해석한다.

## 14. 아직 결정하지 않은 항목

다음 항목은 현재 확정하지 않았다.

- 메인 메뉴·파티 로비에 현재 Tone & Manner를 적용한 최종 Style Frame
- 실제 3D Gameplay 배경 위 HUD·상태효과·네트워크 피드백의 대비 검증과 미세 조정
- Unity uGUI용 Sprite 분리·9-slice Border·Atlas와 Prefab Variant의 최종 제작 수치
- 자동 복구 대기 시간·재시도 횟수 등 네트워크 구현 설정값 — 알파 이후 별도 티켓에서 검토하며 알파 대기·복구 UI에 적용하지 않음
- 실제 사용자 테스트 결과를 반영한 크기·문구·Motion 조정

## 15. 다음 결정 권장 순서

1. 메인 메뉴에 Tone & Manner Style Frame 적용
2. 파티 로비에 동일 Foundation과 역할 표현 적용
3. 실제 Gameplay Capture 위 HUD·상태효과·네트워크 피드백 Contrast 검증
4. Unity uGUI Component·9-slice·Prefab Variant 구현 명세 작성
5. 한국어·영어와 Keyboard·Mouse 사용성 테스트

Typography, 핵심 한·영 용어, 아이콘·Semantic Color Foundation과 MVP 범용 Component의 구조·크기·상태 사양은 확정되었다. 다음 단계에서는 문서 규칙을 실제 화면에 적용해 배경 대비와 시각적 강도를 검증한다.

## 16. 관련 자료

- UI/UX 전략: `UI_UX_STRATEGY.md`
- UI/UX 진행 현황: `../../UI_UX_PROGRESS.md`
- 색상 계획 발표 자료: `../../GetOut_UI_ToneAndManner_Presentation.html`
- 색상 계획 이미지: `../../GetOut_UI_ToneAndManner_ColorPlan_1920x1080.png`
- Main Menu Style Frame v1: `ui_ux/styleframes/GetOut_MainMenu_StyleFrame_v1.png`
- Lobby / Waiting Style Frame v1: `ui_ux/styleframes/GetOut_Lobby_Waiting_StyleFrame_v1.png`
- Lobby / Waiting Style Frame v2 Default: `ui_ux/styleframes/GetOut_Lobby_Waiting_StyleFrame_v2_Default.png`
- Lobby / Waiting Style Frame v2 G Hold: `ui_ux/styleframes/GetOut_Lobby_Waiting_StyleFrame_v2_GHold.png`
- Lobby / Ready Style Frame v1: `ui_ux/styleframes/GetOut_Lobby_Ready_StyleFrame_v1.png`
- Lobby / Countdown Style Frame v1: `ui_ux/styleframes/GetOut_Lobby_Countdown_StyleFrame_v1.png`
- Common HUD / Base Style Frame v1: `ui_ux/styleframes/GetOut_CommonHUD_Base_StyleFrame_v1.png`
- Common HUD / Escape Phase Style Frame v2: `ui_ux/styleframes/GetOut_CommonHUD_EscapePhase_StyleFrame_v2.png`
- Common HUD / Escape Phase Style Frame v2 Spec: `ui_ux/styleframes/GetOut_CommonHUD_EscapePhase_StyleFrame_v2_spec.md`
- Homeowner HUD / Base Style Frame v1: `ui_ux/styleframes/GetOut_HomeownerHUD_Base_StyleFrame_v1.png`
- Homeowner HUD / Escape Phase Persistent Style Frame v1: `ui_ux/styleframes/GetOut_HomeownerHUD_EscapePhasePersistent_StyleFrame_v1.png`
- Homeowner HUD / Escape Phase Persistent Style Frame v1 Spec: `ui_ux/styleframes/GetOut_HomeownerHUD_EscapePhasePersistent_StyleFrame_v1_spec.md`
- Homeowner HUD / G Hold Style Frame v1: `ui_ux/styleframes/GetOut_HomeownerHUD_GHold_StyleFrame_v1.png`
- Homeowner HUD / Placement Progress Style Frame v1: `ui_ux/styleframes/GetOut_HomeownerHUD_PlacementProgress_StyleFrame_v1.png`
- Homeowner HUD / Placement Blocked Style Frame v1: `ui_ux/styleframes/GetOut_HomeownerHUD_PlacementBlocked_StyleFrame_v1.png`
- Homeowner HUD / ImageGen Prompts: `ui_ux/styleframes/GetOut_HomeownerHUD_StyleFrame_v1_prompts.md`
- Homeowner HUD / Trap Arming Style Frame v1: `ui_ux/styleframes/GetOut_HomeownerHUD_TrapArming_StyleFrame_v1.png`
- Homeowner HUD / Trap Recovery Available Style Frame v1: `ui_ux/styleframes/GetOut_HomeownerHUD_TrapRecoveryAvailable_StyleFrame_v1.png`
- Homeowner HUD / Trap Recovery Progress Style Frame v1: `ui_ux/styleframes/GetOut_HomeownerHUD_TrapRecoveryProgress_StyleFrame_v1.png`
- Homeowner HUD / Trap Recovery Blocked Style Frame v1: `ui_ux/styleframes/GetOut_HomeownerHUD_TrapRecoveryBlocked_StyleFrame_v1.png`
- Homeowner HUD / Trap Recovery Complete Style Frame v1: `ui_ux/styleframes/GetOut_HomeownerHUD_TrapRecoveryComplete_StyleFrame_v1.png`
- Homeowner HUD / Trap Lifecycle ImageGen Prompts: `ui_ux/styleframes/GetOut_HomeownerHUD_TrapLifecycle_StyleFrame_v1_prompts.md`
- Thief HUD / Base Style Frame v1: `ui_ux/styleframes/GetOut_ThiefHUD_Base_StyleFrame_v1.png`
- Thief HUD / Escape Phase No Bag Style Frame v1: `ui_ux/styleframes/GetOut_ThiefHUD_EscapePhaseNoBag_StyleFrame_v1.png`
- Thief HUD / Escape Phase No Bag Style Frame v1 Spec: `ui_ux/styleframes/GetOut_ThiefHUD_EscapePhaseNoBag_StyleFrame_v1_spec.md`
- Thief HUD / Escape Phase Carrying Style Frame v1: `ui_ux/styleframes/GetOut_ThiefHUD_EscapePhaseCarrying_StyleFrame_v1.png`
- Thief HUD / Escape Phase Carrying Style Frame v1 Spec: `ui_ux/styleframes/GetOut_ThiefHUD_EscapePhaseCarrying_StyleFrame_v1_spec.md`
- Thief HUD / Escape Phase Dropped Style Frame v1: `ui_ux/styleframes/GetOut_ThiefHUD_EscapePhaseDropped_StyleFrame_v1.png`
- Thief HUD / Escape Phase Dropped Style Frame v1 Spec: `ui_ux/styleframes/GetOut_ThiefHUD_EscapePhaseDropped_StyleFrame_v1_spec.md`
- Thief HUD / Money Bag Carrying Style Frame v1: `ui_ux/styleframes/GetOut_ThiefHUD_MoneyBagCarrying_StyleFrame_v1.png`
- Thief HUD / Team Crisis Style Frame v1: `ui_ux/styleframes/GetOut_ThiefHUD_TeamCrisis_StyleFrame_v1.png`
- Thief HUD / ImageGen Prompts: `ui_ux/styleframes/GetOut_ThiefHUD_StyleFrame_v1_prompts.md`
- Thief HUD / Bound Rescue Style Frame v1: `ui_ux/styleframes/GetOut_ThiefHUD_BoundRescue_StyleFrame_v1.png`
- Thief HUD / Teammate Outcomes Style Frame v1: `ui_ux/styleframes/GetOut_ThiefHUD_TeammateOutcomes_StyleFrame_v1.png`
- Thief HUD / Money Bag Dropped Style Frame v1: `ui_ux/styleframes/GetOut_ThiefHUD_MoneyBagDropped_StyleFrame_v1.png`
- Thief HUD / Supplement ImageGen Prompts: `ui_ux/styleframes/GetOut_ThiefHUD_Supplement_StyleFrame_v1_prompts.md`
- Thief HUD / Self Bound Style Frame v1: `ui_ux/styleframes/GetOut_ThiefHUD_SelfBound_StyleFrame_v1.png`
- Thief HUD / Rescue Blocked No Scissors Style Frame v1: `ui_ux/styleframes/GetOut_ThiefHUD_RescueBlockedNoScissors_StyleFrame_v1.png`
- Thief HUD / Rescue Progress Style Frame v1: `ui_ux/styleframes/GetOut_ThiefHUD_RescueProgress_StyleFrame_v1.png`
- Thief HUD / Rescue Cancelled Style Frame v1: `ui_ux/styleframes/GetOut_ThiefHUD_RescueCancelled_StyleFrame_v1.png`
- Thief HUD / Rescue Complete Style Frame v1: `ui_ux/styleframes/GetOut_ThiefHUD_RescueComplete_StyleFrame_v1.png`
- Thief HUD / After Rescue 50 Style Frame v1: `ui_ux/styleframes/GetOut_ThiefHUD_AfterRescue50_StyleFrame_v1.png`
- Thief HUD / Rescue Flow ImageGen Prompts: `ui_ux/styleframes/GetOut_ThiefHUD_RescueFlow_StyleFrame_v1_prompts.md`
- Status Effect / Sleep Entry Style Frame v1: `ui_ux/styleframes/GetOut_StatusEffect_SleepEntry_StyleFrame_v1.png`
- Status Effect / Sleep Persistent Style Frame v1: `ui_ux/styleframes/GetOut_StatusEffect_SleepPersistent_StyleFrame_v1.png`
- Status Effect / Taser Persistent Style Frame v1: `ui_ux/styleframes/GetOut_StatusEffect_TaserPersistent_StyleFrame_v1.png`
- Status Effect / Knockdown Persistent Style Frame v1: `ui_ux/styleframes/GetOut_StatusEffect_KnockdownPersistent_StyleFrame_v1.png`
- Status Effect / Bound Persistent Style Frame v1: `ui_ux/styleframes/GetOut_StatusEffect_BoundPersistent_StyleFrame_v1.png`
- Status Effect / Personal ImageGen Prompts: `ui_ux/styleframes/GetOut_StatusEffect_Personal_StyleFrame_v1_prompts.md`
- 제목용 후보 `Black Han Sans`: <https://fonts.google.com/specimen/Black+Han+Sans>
- 제목용 후보 `Do Hyeon`: <https://fonts.google.com/specimen/Do+Hyeon>
- 제목용 후보 `Gasoek One`: <https://fonts.google.com/specimen/Gasoek+One>
- 정보용 후보 `Noto Sans KR`: <https://fonts.google.com/noto/specimen/Noto+Sans+KR>
- 범용 기능 아이콘 `Lucide`: <https://lucide.dev/icons/>
- Lucide 디자인 규격: <https://lucide.dev/contribute/icon-design-guide>
- Lucide 라이선스: <https://lucide.dev/license>
- Figma Menu Wireframes: <https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z/GetOut_Lobby_Wireframe_v1?node-id=32-252&p=f>
- Figma Lobby Wireframes: <https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z/GetOut_Lobby_Wireframe_v1?node-id=0-1&p=f>
- Figma Join Wireframes: <https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z/GetOut_Lobby_Wireframe_v1?node-id=48-252&p=f>

## 17. 변경 기록

| 날짜 | 변경 내용 |
| --- | --- |
| 2026-09-08 | S256 Checkbox / Base v1 사용자 디자인 승인: 14개 상태·한영 예시 8개, 기존 체크 아이콘 재사용, 440px 기본 Row와 긴 Label 높이 확장, Control 반경 4px·Row 반경 8px·Hover 4%·Pressed 8% 확정. Git 통합·Unity 실제 입력 검증은 별도 |
| 2026-09-08 | S253 Slider / Base v1 사용자 디자인 승인: 21개 상태·한영 예시 8개, 최소 64px 행의 긴 라벨 높이 확장, 640px 기본 배치와 끝점 여유, 저대비 보조 진행선+Handle·숫자 병기 확정. Git 통합·Unity 실제 입력 검증은 별도 |
| 2026-09-07 | S236 후속 회신: 기존 참가 거절 본문 유지와 제한된 실측 범위, 별도 복귀 완료 신호·새 로비 구독, 자동차 주행 연출 후 아바타 제거 예외 반영. UI 실행 목록은 `UI_ALPHA_RETURN_WORK_CHECKLIST.md`로 분리 |
| 2026-09-07 | S236: 경기 씬 로드 전파 전 참가 차단, 같은 파티 복귀의 유지·초기화 항목, 경기 나가기 목적지와 퇴장/복귀 신호 경계, 관전 준비 상태 재조회 및 알파 완료 기준 반영. 미수령 보상 계약과 구현·실측 대기는 분리 유지 |
| 2026-09-07 | S229: 알파 신규·재참가 차단과 연결 종료 안내 기준 명시. 재연결·자동 복구·유예 및 관련 UI는 알파 보류하고 기존 8.31 시안을 후속 참고 설계로 분리. 문서 반영은 런타임 구현·실측 완료와 별개 |
| 2026-09-03 | 탈출 단계 승인 시안 5종의 상단 단계명 `분게임` 잔존 오타를 `본게임`으로 교정하고 1920×1080 규격 재검증 |
| 2026-09-03 | 돈보따리 Drop 이후 도둑의 탈출 단계 지속 HUD 사용자 승인, 재확보 Objective·빈 목표물 Slot·장비 복구를 유지하고 사건 Notice·운반 제약·위치 정보는 제거 |
| 2026-09-03 | 돈보따리 운반 도둑의 탈출 단계 지속 HUD 사용자 승인, Objective·Money Bag 보유 Slot·`-10%`·`공격·장비 불가`를 유지하고 Transient Notice와 위치 정보는 제거 |
| 2026-09-03 | 돈보따리 미보유 도둑의 탈출 단계 지속 HUD 사용자 승인, Objective를 `돈보따리를 확보하고 탈출하세요`로 갱신하고 빈 목표물 Slot·위치 정보 비노출 유지 |
| 2026-09-03 | 집주인 탈출 단계 지속 HUD 사용자 승인, 전환 Banner 제거 후 Objective를 실제 승리 조건인 `돈보따리 반출을 막으세요`로 갱신하고 위치 정보 비노출 유지 |
| 2026-09-03 | Common HUD 탈출 단계의 잘못된 `05:42 / 탈출 경로 활성화` 조합을 폐기하고 사용자 승인 `본게임 / 01:00` Style Frame v2와 국면·타이머 표시 규칙을 확정 |
| 2026-09-03 | 개인 결과 대기 화면을 폐기하고 탈출 도둑의 동료 1인칭 관전, 공급 단계 정보 제한, 경기 종료와 동시 체포·공통 결과 전환, 결과 통계 책임 경계를 확정 |
| 2026-08-28 | 구조 취소·완료·50% 복귀와 개인 수면 Entry/Persistent·테이저·기절·속박 Persistent Style Frame v1 생성, 수면 Blur 규칙과 상호 배타 상태 우선순위 정합성 보완 |
| 2026-08-27 | Thief HUD Self Bound·Rescue Blocked No Scissors·Rescue Progress Style Frame v1 생성, 속박 구조 흐름 사용자 검토 시작 |
| 2026-08-27 | Thief HUD Base·Money Bag Carrying·Team Crisis Style Frame v1 사용자 승인, 기본·운반·수면·기절 방향 확정 |
| 2026-08-27 | Thief HUD Bound Rescue·Teammate Outcomes·Money Bag Dropped 보완 Style Frame v1 생성, 사용자 검토 시작 |
| 2026-08-27 | Figma 도둑 HUD의 큰 Team·Equipment Panel을 축소한 Base·Money Bag Carrying·Team Crisis Style Frame v1 생성, 사용자 검토 시작 |
| 2026-08-27 | Trap Recovery Inventory Full·Complete 보완 Style Frame v1 사용자 승인, 집주인 HUD 시각 검증 완료 |
| 2026-08-27 | Trap Recovery Inventory Full·Complete 보완 Style Frame v1 생성, 사용자 검토 시작 |
| 2026-08-27 | Trap Arming·Recovery Available·Recovery Progress Style Frame v1 사용자 승인, 회수 예외 상태 보완 시작 |
| 2026-08-27 | Homeowner HUD Trap Arming·Recovery Available·Recovery Progress Style Frame v1 생성, 사용자 검토 시작 |
| 2026-08-27 | Homeowner HUD Base·G Hold·Placement Progress·Placement Blocked Style Frame v1 사용자 승인 |
| 2026-08-27 | Common HUD 기준을 확장한 Homeowner HUD Base·G Hold·Placement Progress·Placement Blocked Style Frame v1 생성, 사용자 검토 시작 |
| 2026-08-27 | Common HUD / Base Style Frame v1 사용자 승인, 역할별 HUD 공통 Shell 기준본으로 확정 |
| 2026-08-27 | 승인된 로비 Minimal HUD 원칙을 인게임에 확장한 Common HUD / Base Style Frame v1 생성, 사용자 검토 시작 |
| 2026-08-27 | Lobby Ready·Countdown Style Frame v1 사용자 진행 승인, Ready는 Gameplay 유지·Countdown은 큰 Panel 없는 숫자 중심 입력 잠금 상태로 확정 |
| 2026-08-27 | Lobby Style Frame v2 Default·G Hold 사용자 승인, 간소 HUD·World-space 상태 Marker·G 기반 Trap Selection을 로비 시각 기준으로 확정 |
| 2026-08-27 | Lobby Style Frame v1의 시야 점유 문제를 반영해 상시 Panel을 축소하고 World-space 상태 Marker·G Hold Trap Radial Menu를 적용한 v2 검토본 생성 |
| 2026-08-27 | Figma Lobby / Waiting 구조에 승인된 톤앤매너를 적용한 Style Frame v1 생성, 사용자 검토 시작 |
| 2026-08-27 | 톤앤매너 최종 검증용 Main Menu Style Frame v1 사용자 승인, 메인 메뉴 검증 기준본으로 확정 |
| 2026-08-27 | 축소 Network 아이콘을 상단 경기 정보 우측 12px Gap·40px 영역·28px Yellow로 확정하고 Pointer UI Tooltip·Banner 재열기, Gameplay 읽기 전용 규칙 적용 |
| 2026-08-27 | FPS Pointer Lock 충돌을 막기 위해 연결 불안정 Banner를 5초 후 자동 축소하고 Pointer UI Context에서만 X로 조기 축소하도록 보완 |
| 2026-08-27 | 연결 확인 입력 즉시 차단+Overlay 200ms 지연/160ms Fade In, 복구 후 Snapshot 동기화·120ms Fade Out+Success Toast, 실패 120ms Card Cross-fade 확정 |
| 2026-08-27 | 최종 연결 종료 Card를 공통 제목+일반 참가자/Host 문구로 분리하고 메인 메뉴 Primary·게임 종료 Secondary, 다시 연결 없음·Esc 닫기 불가로 확정 |
| 2026-08-27 | 자동 복구 Overlay를 Gameplay Navy 60% Dim·Blur 없음, 중앙 560px Card와 Network 48px·Spinner 24px, 확인 중 문구, Button·Esc 없음으로 확정 |
| 2026-08-27 | 재연결 Overlay를 Host 최종 연결 해제 전 자동 복구 단계로 한정하고 최종 판정 후 재참가 불가·연결 종료 안내 전환, 복구 수치는 시스템 Metadata 사용으로 확정 |
| 2026-08-27 | 연결 불안정 Banner의 제목·보조 문구, Warning Yellow Accent, 기술 수치 미노출, 닫은 뒤 축소 아이콘 유지와 안정 시 자동 제거 규칙 확정 |
| 2026-08-27 | 온라인 경기 네트워크 피드백을 연결 불안정 상단 Banner→연결 끊김 중앙 재연결 Overlay의 2단계 구조로 확정 |
| 2026-08-27 | 인게임 일반 설정 즉시 적용·자동 저장과 별도 적용 버튼 없음, 화면 설정만 15초 유지 확인·Esc/만료 시 이전 설정 복구, Modal Focus 제한 규칙 확정 |
| 2026-08-27 | 880px 인게임 설정 Panel을 Padding 32px, Category 240px+Gap 32px+Content 544px로 확정하고 Header·72px Warning 고정, Content 독립 Scroll 적용 |
| 2026-08-27 | 인게임 설정 Header를 `← 게임 메뉴` Back Button+`설정` 제목으로 확정하고 별도 X 제거, Back·Esc의 게임 메뉴 복귀와 설정 Button Focus 복원 규칙 적용 |
| 2026-08-27 | 인게임 설정 Panel의 우측 Anchor 고정 440→880px 180ms Ease Out 확장, 메뉴 80ms Fade Out·설정 120ms Fade In, Reduce Motion 즉시 크기 전환+100ms Fade 확정 |
| 2026-08-27 | 인게임 설정을 우측 Anchor 유지 440→880px Panel 확장으로 확정하고 기존 240px Category+Content 구조 재사용, 경기 진행 Warning 고정, Esc의 게임 메뉴 복귀 규칙 적용 |
| 2026-08-27 | 게임 메뉴 Motion을 Panel 우측 24px에서 180ms In·140ms Out, Dim 160ms In으로 확정하고 Continue 초기 Focus·Esc 닫기·Reduce Motion 100ms Fade 적용 |
| 2026-08-27 | 게임 메뉴 Panel을 Padding 32px·제목 32px, Warning 72px/아이콘24/본문16, Button 56px·Gap12, 설정-이탈 Group Gap24로 확정 |
| 2026-08-27 | 게임 메뉴 Action을 계속하기→설정→경기 나가기→게임 종료로 확정하고 이탈·종료 확인 Modal, Host 세션/보상 위험 안내, 즉시 메인 메뉴 없음 적용 |
| 2026-08-27 | 인게임 메뉴를 우측 440px Side Panel+Gameplay Navy 20% Dim·Blur 없음으로 확정하고 상단 제목/Warning·첫 Continue Primary 배치 |
| 2026-08-27 | 온라인 경기 Esc 화면을 일시정지가 아닌 게임 메뉴로 확정하고 메뉴 중 경기 지속·상시 안내·복귀 시 상태 동기화 규칙 추가 |
| 2026-08-27 | 일반 참가자 조기 로비 복귀에 재참가 불가·결과/파티 유지 확인 Modal을 적용하고 초기 Focus 계속 기다리기·최종 Error Action으로 확정 |
| 2026-08-27 | 개인 결과 대기 Action을 설정·로비 복귀·게임 종료 Secondary로 확정하고 Primary 없음, Host 로비 복귀 Disabled+사유, 종료 확인 Modal 적용 |
| 2026-08-27 | GAME_RULES 대조에 따라 개인 결과 대기 화면에서 관전·진행 정보를 제거하고 개인 확정 결과+경기 남은 시간만 표시하도록 정정 |
| 2026-08-27 | 결과 진입 Focus를 시스템 권장 Primary로 설정하되 자동 실행 없음, Esc 단독 이탈 금지, 재시도→Secondary→Primary Tab 순서로 확정 |
| 2026-08-27 | 결과 상세 데이터 지연·실패 시 승패 Header·Action은 유지하고 Summary·Player Row만 Skeleton·Inline Error로 대체하며 이탈 행동을 막지 않도록 확정 |
| 2026-08-27 | 결과 화면을 최대 1200px·1080p Safe Margin 80px·21:9 중앙 16:9 유지로 확정하고 세로 부족 시 Player Row만 Scroll하도록 지정 |
| 2026-08-26 | 결과 화면 Motion을 배경 200ms Fade, Header·Money Bag 220ms 96→100% Scale+Fade, Summary·Row·Button Group 60ms 간격 160ms Fade로 확정 |
| 2026-08-26 | 결과 행동 영역을 하단 중앙 최대 3개 Button·Gap 16px로 확정하고 시스템 권장 행동 1개만 Primary, 자동 선택·Countdown 없음으로 지정 |
| 2026-08-26 | 플레이어 결과 Row를 높이 56px, 이름→역할 Chip→개인 결과 Chip→기여 최대 2개로 확정하고 현재 플레이어만 Yellow 2px Outline 적용 |
| 2026-08-26 | 결과 핵심 요약을 Money Bag 포함 최대 3개 가로 Summary Card, 아이콘 32px·Label 16px·값 24px로 확정하고 미제공 항목 Card 생략 |
| 2026-08-26 | 결과 Header를 Black Han Sans 48px·역할 아이콘 40px·Money Bag Illustration 96px로 확정하고 승리 Yellow Burst·패배 Error 기울기 구도 적용 |
| 2026-08-26 | 공통 결과 화면을 승패 Header→Money Bag 핵심 요약→플레이어 결과·기여 Row→다음 행동 Button 구조로 확정하고 역할별로 Layout 공유 |
| 2026-08-26 | 개인 결과 대기 화면을 200ms 지연 후 160ms Fade In, 최소 400ms 유지, 경기 남은 시간 120ms Cross-fade로 확정하고 빠른 결과 시 생략하도록 지정 |
| 2026-08-26 | 개인 결과 대기 Card를 560px·Padding 32px Warm Ivory, 결과 아이콘 48px·결과명 24/700·안내 18/400·남은 시간 16/500+Spinner 24px로 확정 |
| 2026-08-26 | 개인 결과 대기를 관전 없는 중립 배경+Navy 60% Overlay+중앙 Card의 개인 결과·대기 안내·경기 남은 시간 구조로 확정하고 경기 진행 정보 제외 |
| 2026-08-26 | 탈출 Banner를 기본 640px·최대 800px, 출구 아이콘 32px·단계명 24/700·목표 16/500, 공통 Yellow Accent로 확정 |
| 2026-08-26 | 탈출 단계 Banner를 180ms In·2.5초 유지·140ms Out으로 표시하고 퇴장 시작 시 Objective를 160ms Cross-fade로 갱신하도록 확정 |
| 2026-08-26 | 탈출 단계 공지를 상단 Banner Rail의 출구 아이콘+단계명+역할별 한 줄 목표로 표시한 뒤 Objective HUD가 이어받는 구조로 확정 |
| 2026-08-26 | 복합 상태 Screen VFX는 시스템 최우선 1개만 표시하고 나머지는 Tray에 유지하며 우선 상태 변경 시 160ms Cross-fade하도록 확정 |
| 2026-08-26 | 케이블타이 속박을 묶인 손목 아이콘+좌우 하단 타이 띠, 적용 180ms 1회 조임 후 정적 유지로 확정하고 화면 압축·중앙 Mask 제외 |
| 2026-08-26 | 체력 소진 기절을 어지러운 머리+별 아이콘, 160ms 가장자리 만화식 충격선 후 저채도 Vignette+별 2~3개 유지로 확정하고 Roll·Blur·Shake 제외 |
| 2026-08-26 | 테이저 상태를 번개에 감긴 손 아이콘+좌우 가장자리 전기 낙서, 120ms 1회 강조 후 300ms 정적 흔적으로 확정하고 Full-screen Glitch·반복 섬광 제외 |
| 2026-08-26 | 수면 Motion을 Vignette 240ms In·180ms Out, Z 1.8초 주기 상향 6px 이동으로 확정하고 Reduce Motion에서 정적으로 대체 |
| 2026-08-26 | 수면 상태를 감긴 눈+작은 Z 아이콘, 상·하단 Navy 눈꺼풀 Vignette+가장자리 Z 2~3개로 확정하고 중앙 Blur·반복 눈감김을 제외 |
| 2026-08-26 | 상태로 차단된 행동 입력 시 기존 Prompt 위치에 `[Keycap] 행동 불가 · 상태명`을 800ms 표시하고 같은 사유는 1초 1회로 제한하도록 확정 |
| 2026-08-26 | 상태별 Screen VFX를 화면 가장자리 보조 Layer로 제한하고 중앙 HUD 가독성·Indicator 병행·Flash/Flicker/Shake 금지·Reduce Motion 대체를 확정 |
| 2026-08-26 | 상태이상 Accent를 Role Color와 분리하고 시스템 Severity의 Warning·Error·Critical을 사용하며 미제공 시 Ivory로 처리하도록 확정 |
| 2026-08-26 | 유지 중인 같은 상태 재적용 시 중복·Entry 재확장 없이 기존 Pill 정보 갱신+아이콘 Accent 140ms 1회 강조, 완전 해제 후만 신규 Entry로 확정 |
| 2026-08-26 | 상태 해제를 Indicator 120ms Fade Out+남은 Slot 140ms 재정렬로 처리하고 일반 해제에는 회복 알림·성공 연출을 추가하지 않도록 확정 |
| 2026-08-26 | 복수 상태 Indicator를 CombatStatus 위 8px 간격 수직 Stack·시스템 우선순서로 배치하고 Entry Alert는 자기 슬롯에서만 확장하도록 확정 |
| 2026-08-26 | 상태이상 남은 시간은 시스템이 정확한 값을 제공할 때만 Pill 우측 Tabular Numeral 초 단위로 표시하고 미상 상태는 Timer 자체를 생략하도록 확정 |
| 2026-08-26 | 상태이상 Entry Alert Motion을 140ms Fade+가로 확장, 1.1초 유지, 160ms 축소의 총 1.4초로 확정하고 Reduce Motion 즉시 전환 적용 |
| 2026-08-26 | 상태이상 Entry Alert를 높이 56px Expanded Card, 아이콘 32px+상태명 18/700, 원인 제공 시만 보조 문구 16/400으로 확정 |
| 2026-08-26 | Persistent Status Indicator를 높이 40px Compact Pill, 아이콘 24px+상태명 16px, Navy 85% Surface+제한적 상태 Accent로 확정 |
| 2026-08-26 | 상태이상 Entry Alert·Persistent Indicator를 좌측 하단 CombatStatus 위 Status Tray에 묶고 같은 자리에서 확장→축소하도록 확정 |
| 2026-08-26 | 상태이상 공통 피드백을 적용 순간 Entry Alert+유지 중 Persistent Status Indicator의 2단계 구조로 확정 |
| 2026-08-26 | Hold 중단을 전달받은 진행률에서 정지+중립 `중단됨` 400ms 표시 후 현재 상태 전환, 초기화·보존은 게임 규칙을 따르도록 확정 |
| 2026-08-26 | 상호작용 거절 피드백을 Prompt 내부 Error 아이콘+`실패 · 짧은 사유`로 1초 표시 후 현재 상태 복귀, 별도 Toast·Shake 없음으로 확정 |
| 2026-08-26 | Disabled→Available 전환을 Panel 유지+내부 Group 80ms Cross-fade, 재등장·성공 Motion 없음으로 확정 |
| 2026-08-26 | 조건 부족 상호작용을 Prompt 유지+Disabled Keycap+짧은 사유 Text로 표시하고 별도 Error 알림은 사용하지 않는 방식으로 확정 |
| 2026-08-26 | Hold 완료 피드백을 100% 확정 후 Success Check+`완료`로 전환, 140ms 1회 강조·400ms 유지 후 종료로 확정 |
| 2026-08-26 | Hold Progress 크기를 240×12px Standard, Prompt Content Gap 8px·Panel 내부 중앙 정렬로 확정 |
| 2026-08-26 | Hold Interaction을 기존 Prompt 아래 Standard Linear Progress Bar+길게 누르기 Text Variant로 확정 |
| 2026-08-26 | Interaction 대상 전환을 80ms 안정화 후 Panel 유지·내부 Group 80ms Cross-fade로 확정 |
| 2026-08-26 | Interaction Prompt Motion을 위치 이동 없는 Fade In 100ms·Fade Out 80ms, Reduce Motion 즉시로 확정 |
| 2026-08-26 | Interaction Prompt 크기를 Min Height 56px·Padding 8/12px·Gap 12px, 행동 18/700·대상 16/400으로 확정 |
| 2026-08-26 | Interaction Prompt 표면을 Navy 85% Compact Panel+Ivory Text, Radius 8px·Blur 없음으로 확정 |
| 2026-08-26 | Interaction Prompt 위치를 Crosshair 중심 아래 96px·수평 중앙, Safe Area Clamp·Camera Motion 비연동으로 확정 |
| 2026-08-26 | Interaction Prompt를 화면 중앙 아래 `[Keycap] 행동 · 대상`, 기존 Keycap 재사용·비상호작용 방식으로 확정 |
| 2026-08-26 | Count Badge 위치를 Overlay 우측·상단 4px 바깥 Offset, Inline Gap 8px, 경계 시 안쪽 반전으로 확정 |
| 2026-08-26 | Count Badge 배치를 알림·Inventory=우측 상단 Overlay, 지속 자원=Label 오른쪽 Inline Variant로 확정 |
| 2026-08-26 | Count 0 정책을 자원·용량은 표시, 미확인 알림은 Badge 숨김으로 용도 Metadata에서 분리하도록 확정 |
| 2026-08-26 | Count 값 Motion을 숫자 100ms Cross-fade, Scale Pop 없음·자릿수 변경 시 Anchor 고정으로 확정 |
| 2026-08-26 | Count Badge 색상을 기본 Navy Fill+Ivory Text, 긴급 알림만 Error Fill+Ivory Text로 확정 |
| 2026-08-26 | Count Badge 크기를 높이·최소 너비 24px, Padding X 6px, Text 14/18 Bold, Radius 8px로 확정 |
| 2026-08-26 | Count Badge를 최소 너비 Rounded Rectangle+Tabular Numerals, 자릿수 가변·최대 99+ 방식으로 확정 |
| 2026-08-26 | Player Row 공간 부족 시 Chip 공식 Short Label 유지, 이름만 말줄임+Tooltip, Chip 숨김·줄바꿈 없음으로 확정 |
| 2026-08-26 | Player Row를 이름 왼쪽·Chip 오른쪽, 방장→역할→준비 순서·Gap 8px·한 줄 배치로 확정 |
| 2026-08-26 | Status Chip 상태 Motion을 아이콘·Text·Tint 120ms Cross-fade, Layout 고정·Stagger 없음으로 확정 |
| 2026-08-26 | 로비 Chip 아이콘을 방장 Crown·준비 CircleCheck·미준비 CircleDashed·역할 Custom Emblem으로 확정 |
| 2026-08-26 | 로비 Chip 색상을 방장 Yellow·준비 Success·미준비 Ivory·집주인 Amber·도둑 Teal Tint로 확정 |
| 2026-08-26 | Status Chip Tint를 의미색 20%+Warm Ivory 80% 혼합 Token으로 확정 |
| 2026-08-26 | Status Chip 색상을 의미색 옅은 Tint Background+Navy Icon·Text, 일반 상태 Ivory로 확정 |
| 2026-08-26 | Status Chip 크기를 높이 32px·아이콘 16px·Padding X 12px·Gap 6px·Text 16/22로 확정 |
| 2026-08-26 | Status Chip을 Radius 8px Rounded Rectangle+아이콘+Text의 비상호작용 상태 표시로 확정 |
| 2026-08-26 | Skeleton→Content를 같은 Layout의 총 160ms Cross-fade, Stagger 없음·Reduce Motion 즉시로 확정 |
| 2026-08-26 | Skeleton Row 수를 Viewport에 완전히 들어가는 만큼, 최소 1개·최대 6개로 확정 |
| 2026-08-26 | Skeleton Motion을 낮은 대비 단방향 Shimmer 1200ms 반복, Reduce Motion 고정 Block으로 확정 |
| 2026-08-26 | Skeleton을 구조가 알려진 목록 Loading에만 사용하고 실제 Row 크기·간격 재사용, 불명 작업은 Spinner로 확정 |
| 2026-08-26 | Error State Motion을 Fade In 140ms·Fade Out 100ms, 반복 갱신 시 재등장 없음, Reduce Motion 즉시로 확정 |
| 2026-08-26 | 오류 정보 복사 성공을 같은 위치 Check+복사됨 1.5초, 실패는 Inline Error로 확정 |
| 2026-08-26 | Error 재시도는 횟수 제한 없이 유지하되 3회 실패 후 뒤로·오류 복사를 강조하고 Retry-After를 준수하도록 확정 |
| 2026-08-26 | Error 재시도를 Button 내 Spinner+기존 Error 유지, 성공 시 100ms Fade Out, 재실패 시 문구 갱신으로 확정 |
| 2026-08-26 | Error State 배치·Typography를 Empty State의 중앙·400px·22/16px·16/8/24px 규칙 재사용으로 확정 |
| 2026-08-26 | Error State 아이콘을 Error 색상 48px Lucide 경고 Symbol, 장식·반복 Motion 없음으로 확정 |
| 2026-08-26 | 화면·목록 Error State를 아이콘+제목+설명+재시도 Primary, 부분 오류는 Inline으로 분리하도록 확정 |
| 2026-08-26 | Empty State Motion을 위치 이동 없는 Fade In 140ms·Fade Out 100ms, Reduce Motion 즉시로 확정 |
| 2026-08-26 | Empty State Typography를 제목 22/700·설명 16/24, 요소 Gap 16·8·24px로 확정 |
| 2026-08-26 | Empty State를 남은 결과 영역 중앙, Text Max Width 400px, 별도 Card 없이 배치하도록 확정 |
| 2026-08-26 | Empty State 아이콘을 48px Lucide+선택적 Yellow Tape·Doodle 비상호작용 장식으로 확정 |
| 2026-08-26 | Empty State를 아이콘+짧은 제목+설명+Primary Action 1개, 선택적 Text Link 구조로 확정 |
| 2026-08-26 | Full-screen Loading을 현재 화면+Navy 60% Overlay+중앙 Loader, Blur 없음·Black Fallback으로 확정 |
| 2026-08-26 | Loading 취소를 작업별 Metadata로 제어하고 안전한 작업에만 Secondary 취소·선택적 Esc를 제공하도록 확정 |
| 2026-08-26 | Loading 5초 후 장기 대기 문구로 전환하고 실제 Timeout·재시도는 작업별 Metadata로 관리하도록 확정 |
| 2026-08-26 | Loading Indicator를 시작 200ms 후 표시, 표시 시 최소 400ms 유지하고 Control은 즉시 요청 상태로 전환하도록 확정 |
| 2026-08-26 | Spinner Motion을 800ms Linear Rotation, Reduce Motion 정적 Ring+상태 Text로 확정 |
| 2026-08-26 | Indeterminate Loading을 24px 원형 Ring Spinner+상태 Text, Gap 12px 구성으로 확정 |
| 2026-08-26 | Loading을 진행률 확인 가능=Progress Bar, 불가=Spinner+상태 Text, 전체 차단은 Scene 전환에만 제한하도록 확정 |
| 2026-08-26 | Progress Bar 너비를 Short 160px·Standard 240px·Wide 320px 세 용도 고정 Variant로 확정 |
| 2026-08-26 | Progress Label·값을 Bar 위 좌우 정렬, Text-Bar Gap 8px, Bar 내부 Text 없음으로 확정 |
| 2026-08-26 | Progress 위험 진입을 Semantic 색+아이콘·Text와 140ms 1회 강조, 반복 Pulse 없음으로 확정 |
| 2026-08-26 | Progress 값 변화는 120ms Ease-out, 체력 등 급감만 300ms Loss Trail, Countdown은 연속 Linear로 확정 |
| 2026-08-26 | Progress Bar 높이를 Compact 8px·Standard 12px·Emphasis 16px 세 용도 고정 Variant로 확정 |
| 2026-08-26 | Progress Bar 색상을 기본 Yellow, 위험 Semantic 우선, 역할 고유 정보만 Amber·Teal로 사용하는 체계로 확정 |
| 2026-08-26 | Progress Bar 기본 형태를 단일 Track 안의 연속 Solid Fill, 중요 값은 숫자·단위 Text 병기로 확정 |
| 2026-08-26 | MVP Binding을 단일 Keyboard Key·Mouse Button으로 제한하고 Modifier 조합 Shortcut은 제외하도록 확정 |
| 2026-08-26 | MVP Key Binding은 미지정·개별 해제를 허용하지 않고 새 키 교체·충돌 교환만 지원하도록 확정 |
| 2026-08-26 | Rebinding 입력 대기를 Timeout 없이 명시적 완료·취소로만 종료하고 App Focus 이탈 시 캡처 일시 정지하도록 확정 |
| 2026-08-26 | Rebinding 예약 키를 저장하지 않고 Inline 사유 표시 후 입력 대기를 유지하며 Esc는 항상 취소하도록 확정 |
| 2026-08-26 | Rebinding 충돌 Modal을 키 교환=Primary, 취소=Secondary·초기 Focus·Esc 동작으로 확정 |
| 2026-08-26 | Rebinding 충돌을 두 Action·교환 결과를 보여주는 Modal에서 키 교환 또는 취소하는 방식으로 확정 |
| 2026-08-26 | Rebinding 입력 대기를 옅은 Yellow Fill+Navy Border+Keyboard 아이콘·문구, 반복 Motion 없음으로 확정 |
| 2026-08-26 | Rebinding을 Keycap 선택 후 Row 내 키 입력 대기, 다음 유효 입력 후보 처리, Esc 취소 방식으로 확정 |
| 2026-08-26 | Keycap 크기를 Visual 40px·Hit Area 48px·Padding X 12px·Text 16/22·Border 2px로 확정 |
| 2026-08-26 | Key Binding 표시를 Ivory Fill+Navy Border·Text의 가변 너비 Keycap 방식으로 확정 |
| 2026-08-26 | Tooltip Motion을 위치 이동 없는 100ms Fade In/Out으로 확정 |
| 2026-08-26 | Tooltip을 Navy Fill+Ivory 16/22 Text+방향 꼬리, Padding 8×12px, Max Width 320px로 확정 |
| 2026-08-26 | Tooltip 위치를 대상 8px 간격, 위→아래→오른쪽→왼쪽 자동 배치·경계 반전 방식으로 확정 |
| 2026-08-26 | Tooltip 표시를 Mouse Hover 500ms, Keyboard Focus 즉시, 대상 이탈 시 닫기 방식으로 확정 |
| 2026-08-26 | 설정 화면 종료를 우측 상단 Close+Esc로 통일하고 위험 설정 Modal 해결을 우선하도록 확정 |
| 2026-08-26 | Category 기본값 복원을 확인 즉시 적용·저장하고 위험 화면 항목은 기존 15초 확인 흐름으로 연결하도록 확정 |
| 2026-08-26 | 기본값 복원을 현재 Category 단위, Header Secondary Button+확인 Modal 방식으로 확정 |
| 2026-08-26 | 즉시 저장 성공을 해당 Row의 Check+저장됨 1.5초 표시, 연속 입력 종료 후 1회 피드백으로 확정 |
| 2026-08-26 | 화면 설정 확인 Countdown을 남은 초 Text+Linear Progress Bar 병행 표시로 확정 |
| 2026-08-26 | 화면 설정 확인 Modal을 유지=Primary, 되돌리기=Secondary·초기 Focus·Esc 동작으로 확정 |
| 2026-08-26 | 위험한 화면 설정 확인 Countdown을 UI 표시 시점부터 15초, 미확인 시 이전 값 자동 복구로 확정 |
| 2026-08-26 | 설정 적용을 일반 항목 즉시 저장, 해상도·화면 모드 등 위험 항목만 확인·자동 복구하는 혼합 방식으로 확정 |
| 2026-08-26 | Setting Section 제목을 Navy 22px/700+Yellow 4×24px Marker, 위 32px·아래 12px 간격으로 확정 |
| 2026-08-26 | Category 내부 설정을 항상 펼쳐진 Section 제목+연속 Setting Row 구조로 확정 |
| 2026-08-26 | Setting Row를 최소 72px, 상하 Padding 12px, 열 Gap 32px, 중립 1px Divider로 확정 |
| 2026-08-26 | Setting Row를 왼쪽 Label·설명/오른쪽 Control·값의 2열 구조, 복잡한 항목만 세로형 예외로 확정 |
| 2026-08-26 | 설정 Scrollbar Hover·Drag를 Navy Thumb 8→12px 120ms 확대, Reduce Motion 즉시 전환으로 확정 |
| 2026-08-26 | 설정 Scrollbar를 Overflow 시 표시, 시각 8px·Hit Area 20px·최소 Thumb 40px 방식으로 확정 |
| 2026-08-26 | 설정 화면 세션 동안 Category별 Scroll·마지막 Focus 위치 유지, 재진입 시 초기화 방식으로 확정 |
| 2026-08-26 | 설정 Category Content 전환을 총 140ms Fade Out/In, Reduce Motion 즉시 교체 방식으로 확정 |
| 2026-08-26 | 설정 Category Keyboard Focus를 항목 전체 바깥 Navy 2px Ring+2px Gap으로 확정 |
| 2026-08-26 | 설정 Category Keyboard를 방향키 Focus 이동, Enter/Space 선택, Tab Content 진입 방식으로 확정 |
| 2026-08-26 | 선택 Category를 왼쪽 Yellow 4px Marker+옅은 Yellow 배경+Navy Bold Text로 확정 |
| 2026-08-26 | 설정 Category 항목을 24px Lucide 아이콘+Text Label, 간격 12px 구성으로 확정 |
| 2026-08-26 | 설정 Category Navigation 크기를 너비 240px, 항목 높이 56px, 간격 8px로 확정 |
| 2026-08-26 | 설정 Category Navigation을 왼쪽 세로 목록+Yellow Marker와 오른쪽 Content의 2열 구조로 확정 |
| 2026-08-26 | Dropdown Disabled를 중립색 Token+현재 값·Chevron 유지, Focus·입력·Hover·Motion 비활성화 방식으로 확정 |
| 2026-08-26 | Dropdown Motion을 4px Slide+Fade와 Chevron 180° 회전, 열기 140ms·닫기 100ms로 확정 |
| 2026-08-26 | Dropdown Keyboard를 Enter/Space 열기, 방향키 탐색, Enter 확정, Esc 취소 방식으로 확정 |
| 2026-08-26 | Dropdown 선택 항목을 Yellow Fill+Navy Text·Check, Hover를 옅은 중립색으로 확정 |
| 2026-08-26 | Dropdown 목록을 Trigger 아래 Popover로 열고 최대 6개 노출 후 내부 Scroll하는 방식으로 확정 |
| 2026-08-26 | Dropdown 기본 형태를 Input Field 재사용 Box+오른쪽 Chevron 방식으로 확정 |
| 2026-08-26 | Slider Disabled를 중립색 Token+현재 Handle·값 유지, Focus·Hover·Drag·Keyboard·Motion 비활성화 방식으로 확정 |
| 2026-08-26 | Slider Focus를 Row 전체 Navy 2px Ring, Hover·Drag를 Handle 24→28px 120ms 확대 방식으로 확정 |
| 2026-08-26 | Slider Keyboard Step을 음량 5%·감도 0.1, Shift 큰 Step 10%·0.5, Home/End 최솟값·최댓값으로 확정 |
| 2026-08-26 | Slider Track 320×8px, Handle 24px, Row 64px와 최소 40px 드래그 영역 확정 |
| 2026-08-26 | Slider를 중립 Track+Playful Yellow 진행 구간+Ink Navy Handle+숫자 Label 방식으로 확정 |
| 2026-08-26 | Switch·Checkbox Disabled를 중립색 Token으로 전환하고 현재 값 형태 유지·Focus/Motion 비활성화 |
| 2026-08-26 | Switch·Checkbox Keyboard Focus를 Label 포함 Row 전체의 Ink Navy 2px Ring으로 확정 |
| 2026-08-25 | Switch Knob 120ms 이동·Checkbox Check 100ms Fade 및 Reduce Motion 80ms 색/Fade 규칙 확정 |
| 2026-08-25 | Switch 52×28px·Knob 20px, Checkbox 28px, Label 간격 12px, Row 최소 48px 확정 |
| 2026-08-25 | Switch On·Checkbox Checked를 Playful Yellow Fill+Ink Navy Knob·Check로 확정 |
| 2026-08-25 | 즉시 적용 Boolean=Switch, 다중 선택·동의=Checkbox로 선택 Component 용도 분리 |
| 2026-08-25 | Input 검증을 문자·최대길이 즉시 차단, 필수·형식 Focus 이탈/제출, 서버 제출 후의 단계별 방식으로 확정 |
| 2026-08-25 | Input Field Disabled=중립색·입력 불가, Read-only=기본색·선택/복사 가능+Lock 아이콘으로 상태 분리 |
| 2026-08-25 | Input Field Error를 #E66050 2px Border+20px 아이콘+Inline Message로 확정하고 Fill·흔들림 제외 |
| 2026-08-25 | Input Field Focus를 기존 Border+외부 Playful Yellow 2px Ring+Caret로 확정하고 Layout 이동 금지 |
| 2026-08-25 | Input Field 너비를 Short 320px·Standard 400px 두 Variant로 확정 |
| 2026-08-25 | Input Field Label 22/28px Medium, 입력값·Placeholder 18/28px Regular 및 Label 간격 8px 확정 |
| 2026-08-25 | 단일 행 Input Field 높이 56px와 좌우 Padding 16px를 확정하고 일반 Button과 높이 통일 |
| 2026-08-25 | Input Field를 Warm Ivory Fill+Ink Navy 2px Border+Ink Navy 텍스트의 닫힌 외곽형으로 확정 |
| 2026-08-25 | Inline Message 등장·교체를 위치 이동 없는 120ms Fade로 확정하고 Reduce Motion에서도 유지 |
| 2026-08-25 | Inline Message Layout을 검증 Form=28px 사전 예약, 드문 안내=필요 시 확장으로 상황별 분리 |
| 2026-08-25 | Inline Message를 일반 도움말 16/22px+16px 아이콘, 오류·필수 조건 18/28px+20px 아이콘으로 상황별 분리 |
| 2026-08-25 | Inline Message를 관련 입력 아래 Semantic 아이콘+문구+2px Accent Line의 무배경 선형 안내로 확정 |
| 2026-08-25 | Banner를 위쪽 16px Vertical Slide+Fade로 등장 180ms·퇴장 140ms 처리하고 Reduce Motion Fade 규칙 확정 |
| 2026-08-25 | Banner 닫기를 Critical·Error=해결 전 불가, Warning·Info=명시적 닫기 가능으로 상태별 분리 |
| 2026-08-25 | Banner를 한 번에 1개만 표시하고 Critical>Error>Warning>Info 우선순위·대기 건수 규칙 확정 |
| 2026-08-25 | Banner 너비 560~800px, Padding 16px 24px, 24px 아이콘과 최대 2줄 규칙 확정 |
| 2026-08-25 | Banner를 Ink Navy 카드+Warm Ivory 텍스트의 Toast 확장형으로 정하고 Semantic Color는 아이콘·상단 Accent에 제한 |
| 2026-08-25 | Banner를 상단 중앙 전용 Rail에 배치하고 인게임에서는 타이머 아래 예약 영역을 사용하도록 확정 |
| 2026-08-25 | Toast를 우측 24px Slide+Fade로 등장 160ms·퇴장 120ms 처리하고 Reduce Motion Fade 규칙 확정 |
| 2026-08-25 | Toast 너비 320~400px, 상하 16px·좌우 20px Padding, 24px 아이콘과 본문 최대 2줄 규칙 확정 |
| 2026-08-25 | Toast를 Ink Navy 카드+Warm Ivory 텍스트로 정하고 Semantic Color는 아이콘·측면 Accent에만 사용 |
| 2026-08-25 | Toast 최대 3개, Success·일반 3초, Warning·Error 5초 및 중복 횟수 병합 규칙 확정 |
| 2026-08-25 | Toast를 우측 상단 Notification Rail에 배치하고 상·우 32px Safe Margin 및 아래 방향 적층 규칙 확정 |
| 2026-08-25 | 알림을 Inline Message·Toast·Banner 3단계로 분리하고 Modal은 필수 결정 상황에만 사용하도록 확정 |
| 2026-08-25 | Modal 등장 96→100% Scale+Fade 160ms, 퇴장 100→98% Scale+Fade 120ms 및 Reduce Motion Fade 규칙 확정 |
| 2026-08-25 | Modal 닫기를 Esc·명시적 닫기·취소로 제한하고 Backdrop 클릭 닫기 금지 및 Danger 취소 동작 통일 |
| 2026-08-25 | Modal Button을 우측 가로 정렬하고 Secondary·취소는 왼쪽, Primary·Danger는 오른쪽에 배치 |
| 2026-08-25 | 일반 Modal 외곽 Padding 32px, 제목·본문 16px, 본문·Button 32px의 Balanced 간격 확정 |
| 2026-08-25 | 일반 확인·오류 Modal 기준 너비를 640px로 확정하고 정보량이 많은 화면은 Large Modal·Panel로 분리 |
| 2026-08-25 | Modal Backdrop을 Ink Navy 60% Dim으로 확정하고 MVP Background Blur 제외 |
| 2026-08-25 | Modal을 Warm Ivory Surface+Ink Navy 2px Border+절제된 그림자의 밝은 카드형으로 확정 |
| 2026-08-25 | Danger Button은 손그림 화살표·흔들림 없이 위치 피드백과 Ink Navy Focus Ring만 사용하는 절제형 연출로 확정 |
| 2026-08-25 | Danger 행동을 최초 Secondary 진입과 확인 Modal의 Error Fill 최종 실행으로 단계적 강조하고 안전한 초기 Focus 규칙 추가 |
| 2026-08-25 | Disabled 색상을 Surface #D2CEC5, Border #85868A, Label #454B55의 선명한 Warm Neutral로 확정 |
| 2026-08-25 | Disabled 이유를 핵심 Primary=상시 Helper Text, 보조 기능=Tooltip·인접 안내 영역으로 중요도별 분리 |
| 2026-08-25 | Disabled Button을 숨김·전체 투명도 대신 가독성을 유지하는 저채도 중립색 Variant로 확정 |
| 2026-08-25 | Button 상태 전환을 Hover·Focus 120ms, Pressed 80ms, Default 복귀 140ms의 균형형 속도로 확정 |
| 2026-08-25 | Button Hover=-2px+Yellow 화살표, Focus=Yellow Ring, Pressed=+2px의 위치·표식 피드백 방식 확정 |
| 2026-08-25 | Button 기본 색상을 Primary=Ink Navy Fill, Secondary=Warm Ivory Fill+Navy Border, Text=투명 배경으로 확정 |
| 2026-08-25 | Button 너비를 콘텐츠 기반, 최소 160px, 좌우 Padding 24px로 정하고 행동 그룹 내 동일 너비 규칙 확정 |
| 2026-08-25 | 일반 Button 높이를 56px로 확정하고 큰 메인 메뉴 항목을 별도 Menu Item Component로 분리 |
| 2026-08-25 | Button 계층을 Primary·Secondary·Text 3단계로 제한하고 Danger를 Semantic Variant로 분리 |
| 2026-08-25 | 따뜻한 코믹형 Semantic Color를 Success #59BE70, Warning #F4B942, Error #E66050, Critical #BF3655로 확정하고 대비 조합 규칙 추가 |
| 2026-08-25 | 역할색·Playful Yellow와 성공·경고·오류·치명적 상태의 Semantic Color Token을 분리하는 정책 확정 |
| 2026-08-25 | 역할 Badge를 역할색 배경 Fill과 Ink Navy 아이콘 조합으로 확정 |
| 2026-08-25 | 역할 Badge 최소 크기를 40×40px로 정하고 Compact 40·Standard 48+ 크기별 단순화 규칙 확정 |
| 2026-08-25 | Homeowner·Thief 역할 Emblem의 외곽을 동일한 둥근 사각형 Badge로 확정 |
| 2026-08-25 | 역할 아이콘을 Homeowner=`집 지붕+열쇠구멍/함정`, Thief=`복면+Money Bag`의 복합 문장형 Emblem으로 확정 |
| 2026-08-25 | MVP 커스텀 Filled Silhouette 1차 제작 범위를 Homeowner, Thief, Safe, Money Bag, Trap, Cable Tie 6종으로 확정 |
| 2026-08-25 | 범용 기능 아이콘 라이브러리를 `Lucide`로 확정하고 원본 규격과 ISC·Feather 유래 MIT 고지 규칙 추가 |
| 2026-08-25 | 범용 아이콘은 단일 오픈소스 라이브러리, GetOut 핵심 아이콘과 장식 Sprite는 커스텀 제작하는 방식으로 확정 |
| 2026-08-25 | 아이콘을 기능·탐색 Outline, 핵심 게임 오브젝트 Filled Silhouette, 장식 Hand-drawn Doodle로 분리 |
| 2026-08-25 | 핵심 용어를 집주인/Homeowner, 도둑/Thief, 방장/Room Host, 금고/Safe, 함정/Trap, 돈보따리/Money Bag으로 확정 |
| 2026-08-25 | 한국어를 메뉴·버튼 명사형, 안내·오류 정중한 지시형, 사건 Headline 친근한 반말로 분리하고 문장부호 규칙 확정 |
| 2026-08-25 | 영문 표기를 로고 ALL CAPS, 화면 제목·메뉴명 Title Case, 행동·설명·오류 sentence case로 확정 |
| 2026-08-25 | 1920×1080 기준 Balanced Type Scale과 16·18·22·32·44·64px 단계, 행간 및 용도 확정 |
| 2026-08-25 | `Noto Sans KR` Weight를 Regular 400, Medium 500, Bold 700의 3단계로 확정 |
| 2026-08-25 | 정보용 Font Family를 `Noto Sans KR`로 확정 |
| 2026-08-25 | 제목용 Font Family를 `Black Han Sans Regular 400`으로 확정 |
| 2026-08-25 | 제목용·정보용 폰트를 분리하는 2-Font System 확정, 정보용 `Noto Sans KR` 및 제목용 3개 비교 후보 기록 |
| 2026-08-25 | 문구 어조를 상황별 분리로 확정하고 명확한 정보 영역, 장난 표현 영역과 혼합형 알림 구조 추가 |
| 2026-08-25 | 프로젝트 대상과 감정 목표, `계획된 소동`, 색상 계획, 모티브, 재질, 형태 규칙과 공통 UI Style Frame 합의 내용으로 최초 작성 |
