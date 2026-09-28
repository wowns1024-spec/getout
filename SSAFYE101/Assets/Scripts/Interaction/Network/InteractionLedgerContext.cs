using System;
using System.Collections.Generic;
using Fusion;
using UnityEngine;
using UnityEngine.SceneManagement;
using GetOut.Core;

namespace GetOut.Interaction.Network
{
    // Host 공유 장부의 합성 지점 — 모든 어댑터가 같은 장부 실물을 읽게 하는 한 곳.
    //
    // 장부(속박·좌석·돈보따리·인벤토리)는 순수 C# 객체고 경기당 하나여야 한다 —
    // 어댑터마다 따로 만들면 "가위를 든 사실"이 어댑터마다 달라진다. 씬에 이 컴포넌트를
    // 하나 두고 어댑터들이 참조한다. 상태 복제는 각 어댑터 몫(장부는 Host 메모리).
    //
    // 후속 티켓에서 함정·문·종료 판정 장부가 같은 자리에 추가된다.
    public sealed class InteractionLedgerContext : MonoBehaviour
    {
        // [테스트전용] 실값 미정 — 규칙 코드가 아니라 설정 공급 지점이라 인스펙터 기본값.
        [SerializeField] private float _maxInteractDistance = 3f;
        [SerializeField] private float _repickupBlockSeconds = 0.5f;
        [SerializeField] private int _generalSlots = 2;
        [SerializeField] private int _cableTieMaxStack = 4;
        [SerializeField] private float _carDepartureHoldSeconds = 2f;
        [SerializeField] private int _carSeatCount = 4;
        // [테스트전용] 함정 값 — 원문 확정(설치 2초·회수 1초·작동 준비 1초)과 미정(반경·둔화·한도).
        // GAME_RULES 원문은 "함정 소지 한도는 4개, 맵 동시 설치 한도는 6개"이나, 준비 시간에
        // 전 종류를 각 4개씩 기본 지급하기로 하면서(2026-09-03 사용자 확정) 소지 한도를 28로
        // 올렸다 — 종류 합산 한도라 종류가 늘어도 지급이 잘리지 않게 여유를 둔다. 원문 개정은 팀 확인 안건.
        [SerializeField] private int _trapMaxCarried = 28;
        // 동시에 깔려 있을 수 있는 함정 수 — 총량을 여기서 잡는다(사용자 확정 2026-09-09).
        // 지급은 종류당 4개라 종류가 늘면 받는 양도 늘지만, 깔 수 있는 수는 여기 고정이라
        // 종류 확장이 강함을 더하지 않고 선택지만 넓힌다. 함정은 비소모라 회수·재배치가 되고,
        // 그래서 이 한도가 「어디에 깔까」를 실제 선택으로 만든다. 집이 넓어 6은 너무 적었다.
        [SerializeField] private int _trapMaxActivePlacements = 16;
        // 설치는 <b>즉시</b>다(사용자 결정 2026-09-18). 원문의 「정확히 2초」를 눌러 둔 값이었는데
        // 함정을 여러 개 까는 흐름에서 매번 2초가 붙어 손이 묶였다.
        //
        // ⚠️ 0 은 못 쓴다 — TrapPlacementSettings 생성자가 「홀드 시간은 0보다 커야 한다」로 막는다.
        // 홀드 규칙(IHoldInteractionRule)의 시작·지속·완료 갈래가 시간 위에 서 있어, 0 으로 두면
        // 게이지가 도는 구간 자체가 사라져 취소·재검증 경로가 의미를 잃는다.
        // 0.01 은 한 틱(64Hz = 0.0156초)보다 짧아 <b>첫 틱에 완료</b>된다 — 화면에서는 즉시다.
        [SerializeField] private float _trapPlaceHoldSeconds = 0.01f;
        [SerializeField] private float _trapRetrieveHoldSeconds = 1f;
        // 함정 설치·회수의 유효 거리 — 공용 3m 와 따로 둔다.
        //
        // ★ 함정만 천장을 쓴다. 다른 기믹의 대상(문 손잡이·금고·자동차)은 눈높이 언저리에 있어
        // 3m 로 충분하지만, 천장은 Game Main 실측(2026-09-18) 454곳의 중앙값이 바닥에서 4.35m 다.
        // 공용값을 올리면 문·금고까지 멀리서 열리므로 여기만 연다.
        //
        // 4m 는 조준 사거리(TrapSiteProbeSettings.AimRange)와 같은 값이다 — 「조준선에 잡히면
        // 설치 판정도 받는다」가 성립해, 초록이 안 뜨는 자리를 헤매지 않는다. 거리를 재는 원점도
        // 조준과 같은 눈이다(NetworkTrapPlacementAuthority.DistanceOrigin).
        [SerializeField] private float _trapPlacementDistance = 4f;

        // <b>구멍 크기는 맵이 아니라 여기서 정한다.</b>
        //
        // 예전에는 밟은 타일 하나를 그대로 꺼서, 타일이 큰 층은 큰 구멍 작은 층은 작은 구멍이
        // 났다 — 같은 함정인데 지하는 2m 1층은 4m 였다(실측 2026-09-18). 맵을 2m 격자로 쪼갠
        // 뒤로는 타일이 구멍 크기를 정하지 않고, 이 값이 정한다. 발자국 안에 중심이 든 타일을
        // 모두 끄므로 타일이 몇 장이든 구멍은 같은 크기다.
        //
        // 바닥 붕괴 4m, 바운스 천장 박치기 2m (사용자 결정 2026-09-18).
        [SerializeField] private float _collapseFootprintMeters = 4f;

        // <b>감지 박스가 꺼질 묶음에서 차지하는 비율.</b> 0.75 면 4m 구멍에 3m 감지다.
        //
        // 감지 구(프리팹 SphereCollider 0.6 + 사람 캡슐 0.5 = 실효 1.1m)만으로는 4m 구멍의 <b>한가운데
        // 2.2m</b> 밖에 못 잡아, 가장자리를 밟으면 안 터졌다(사용자 지적 2026-09-20). 그렇다고 구를
        // 키우면 설치 간격·관통 검사·미리보기 원반이 전부 그 값을 읽어 설치가 방 한가운데서만 된다
        // (TrapDefinition.RemovesSurface 주석의 경고). 그래서 밀가루 낙하 기둥과 같은 수법으로
        // <b>자식 박스 트리거를 따로 단다</b> — 감지만 넓어지고 설치 판정은 그대로다.
        //
        // <b>사람 캡슐 반지름(0.5m)이 여기에 더해진다.</b> 물리는 두 형상의 표면이 닿는 순간을 겹침으로
        // 치므로, 상자 한 변이 3m 면 <b>실제로 걸리는 넓이는 4m</b> — 구멍과 같아져 꼭짓점을 밟아도
        // 터졌다(사용자 실측 2026-09-20 "꼭짓점 밟으니 터지던데"). 느껴지는 3m 를 만들려면 상자는
        // 3 − 2×0.5 = 2m, 즉 4m 구멍의 <b>0.5</b> 다.
        // 0.75 — 4m 구멍이면 3m 상자, 캡슐 반경 0.5 를 더해 구멍 전체가 감지된다. 0.5 는 한가운데 3m 만 잡아 가장자리
        // 0.5m 띠를 밟으면 안 터졌다(FloorCollapseView.FitTriggerToHole 의 의도 "구멍 전체를 밟으면"과 어긋남, 2026-09-28).
        [SerializeField, Range(0.1f, 1f)] private float _collapseTriggerFillRatio = 0.75f;

        public float CollapseTriggerFillRatio => _collapseTriggerFillRatio;
        [SerializeField] private float _bounceCeilingHoleMeters = 2f;

        public float CollapseFootprintMeters => _collapseFootprintMeters;

        // <b>이 장부가 연습장인가</b> — 대기방(로비 축구장)만 참이다.
        //
        // 참이면 경기 전(경과 음수)에도 쏠 수 있고 탄약이 줄지 않는다. 거짓이면 원문대로
        // "준비 시간에는 양측의 공격과 피해 판정을 비활성화한다"가 그대로 산다.
        //
        // 예전에는 이 둘을 「경과가 음수인가」 하나로 갈랐다. 그래서 대기방을 열었더니 본게임의
        // 준비 60초까지 같이 열려 무한사격이 됐다(사용자 지적 2026-09-18). 자리가 다르면 신호도
        // 달라야 한다 — 로비 장부만 이 값을 켠다.
        [SerializeField] private bool _isPracticeRange;

        public bool IsPracticeRange => _isPracticeRange;
        public float BounceCeilingHoleMeters => _bounceCeilingHoleMeters;
        [SerializeField] private float _trapMinPlayerDistance = 1f;
        // "서로 다른 함정의 트리거 경계 사이에는 최소 0.5m 간격을 둔다" — 원문 값.
        [SerializeField] private float _trapMinTrapSpacing = 0.5f;
        // 감지 반경 셋은 측정에 쓰이지 않는다 — 진실은 실물 프리팹의 감지 트리거(사용자 결정 2026-09-07). 프리팹 미배선 시 후퇴값.
        [SerializeField] private float _legoDetectionRadius = 0.5f;
        [SerializeField] private float _legoArmingSeconds = 1f;
        // GAME_RULES: "이동속도를 3초 동안 30% 감소" — 배수 0.7이 그 문장이다.
        [SerializeField] private float _legoMoveSpeedMultiplier = 0.7f;
        [SerializeField] private float _legoEffectSeconds = 3f;

        // 부딪힌 순간의 저항. 밟고도 그대로 뛰어 지나가면 함정을 밟았다는 것이 손에 안 남는다 —
        // 둔화는 지나간 뒤에야 느껴지는 값이라 그 역할을 못 한다.
        //
        // 0.5 → 0.3 → 0.1 → 0.3 으로 돌아왔다(2026-09-13~14 플레이). 0.1초가 짧아 보였던 것은
        // 길이 문제가 아니라 <b>두 번 걸렸기 때문</b>이었다 — 한 사람의 몸이 콜라이더 둘로
        // 세어져 앞 국면이 두 번 열렸다. 그쪽은 어댑터의 체류 집합에서 닫았다
        // (NetworkPlacedTrapAuthority). 레고의 값은 둔화 3초 쪽이고 이쪽은 밟았다는 신호만
        // 준다. 날아가는 주먹은 이 값이 아니라 _punchStunSeconds 를 쓴다.
        //
        // <b>이 값은 프리팹(InteractionSystems)에 적혀 있다.</b> [SerializeField] 인데 파일에
        // 없으면 유니티가 아티팩트에 구워 둔 옛 기본값을 계속 써서, 여기만 고치면 안 먹는다.
        [SerializeField] private float _trapStumbleSeconds = 0.3f;
        // <b>감지를 넓혔다</b>(사용자 지시 2026-09-21 "바나나 트리거 늘려"). 실물 트리거가
        // 반경 0.30m(지름 0.6m)라 전 함정 중 가장 좁았고, 피해도 넉백뿐이라 밟히지 않으면
        // 한 칸을 쓸 이유가 없었다 — 자리값 계산에서 꼴찌였다. 레고와 같은 급(지름 1.2m)으로
        // 올린다. 진실은 프리팹의 트리거 구이고(PlacedTrap_Banana, 0.30 → 0.60) 이 값은
        // 그것을 못 찾았을 때의 후퇴값이라 같이 맞춰 둔다.
        [SerializeField] private float _bananaDetectionRadius = 0.6f;
        [SerializeField] private float _bananaArmingSeconds = 1f;
        [SerializeField] private float _bananaKnockbackMeters = 6f;

        // <b>바나나에는 재무장을 두지 않는다.</b> 넉백이 41.46m/s(6m × 6.91)라 실효 반경
        // 1.0m(감지 0.5 + 사람 캡슐 0.5)를 0.024초에 벗어난다 — 한 틱도 안 걸리므로 재무장이
        // 막을 재진입 자체가 없다(사용자 확정 2026-09-14). 두면 다른 도둑이 그 사이에 밟아도
        // 안 터지는 손해만 남는다. 재무장은 함정 단위라 배우를 가리지 않는다.
        // 거리(m) → Player 넉백 세기(초기 속도 m/s) 변환 계수. Player 넉백은 초기 속도를 1초 잔존율
        // 0.001로 감쇠시키므로 이동 거리 ≈ 초기 속도 ÷ ln(1000) ≈ 속도 ÷ 6.9 — 그 역수가 이 값이다.
        // Player 감쇠 설정의 사본이라 그쪽이 감쇠를 바꾸면 여기도 바꾼다(설정 자산을 직접 읽으려면
        // Player 어셈블리 참조가 생겨 두지 않는다). 실제 몇 m 밀리는지는 플레이테스트에서 맞춘다.
        [SerializeField] private float _knockbackSpeedPerMeter = 6.91f;
        // 주먹 기계 — 벽 전용. 반경은 "옆을 스치면 걸린다"라 레고보다 넓게 잡는다(복도 폭 절반쯤).
        // 넉백은 바나나와 같은 6m다. 서열이 아니라 방향으로 갈리게 한다 — 바나나는 가던
        // 방향으로 더 보내고(제동 상실) 주먹은 가려는 방향의 반대로 되돌려 보낸다(진행 차단).
        [SerializeField] private float _punchDetectionRadius = 1.2f;
        [SerializeField] private float _punchArmingSeconds = 1f;
        [SerializeField] private float _punchKnockbackMeters = 6f;
        // 팔이 나갔다 들어오는 연출이 0.75초(예비 0.08 + 타격 0.08 + 정지 0.14 + 복귀 0.45)다.
        // 그 사이에 다른 도둑이 지나면 팔이 이미 나와 있는데 또 때린 것이 되므로, 연출보다
        // 길게 잡아 기계가 제 자리로 돌아온 뒤에만 다시 열리게 한다.
        [SerializeField] private float _punchRearmSeconds = 0.9f;

        // <b>날아가는 내내 조작을 뺏는다.</b> 멈칫(0.5초)으로는 비행 끝에 조작이 돌아와 공중에서
        // 방향을 틀 수 있었다. 넉백이 멎는 시각에 맞춘 값이다 — 초기 속도는 6m × 6.91 = 41.46m/s,
        // 감쇠는 Player 의 "1초 후 잔존율" 0.001, 정지 문턱 0.1m/s 라
        //   t = ln(0.1 / 41.46) / ln(0.001) = 0.873초, 그 사이 이동 5.99m (사양 6m와 일치).
        // 행동 불가는 넉백을 죽이지 않는다 — 이동 의도만 끊고 넉백은 intent 를 거치지 않는다
        // (PlayerMovementCalculator: "중력·넉백은 죽이지 않는다"). 그래서 밀리면서 못 움직인다.
        [SerializeField] private float _punchStunSeconds = 0.9f;
        // 바닥 붕괴 — 타일 하나가 통째로 꺼지므로 감지 반경을 타일보다 작게 잡는다(타일 2~4m).
        // 타일만큼 키우면 가장자리에 서 있어도 터져 "밟았다"가 아니게 된다.
        [SerializeField] private float _collapseDetectionRadius = 0.6f;
        [SerializeField] private float _collapseArmingSeconds = 1f;
        // 밀가루 포대 — 천장 전용. 반경은 "머리 위를 지나면 떨어진다"라 사람 폭보다 조금 넓게.
        // <b>자루의 발자국</b>. 설치 때 이 반경의 구가 벽을 물면 거부되므로 "벽에 반쯤 박힌
        // 자루"가 안 생긴다. 걸리는 범위가 아니다 — 그쪽은 낙하 기둥(FlourFallColumn)이고,
        // 둘을 같은 크기로 맞춘 근거는 그쪽 주석에 있다.
        [SerializeField] private float _flourDetectionRadius = 1.145f;
        [SerializeField] private float _flourArmingSeconds = 1f;
        // 바운스 패드 — 바닥 전용. 밟으면 수직으로 쏜다(Player 428, IDamageable.ApplyLaunch).
        // 발사 속도 12 = 중력 -9.81 에서 정점 7.3m·1.22초 — 실내 천장(3~4.7m)은 전부 닿고 야외에선 7m 뜬다.
        // 행동 불가는 발동 틱이 아니라 <b>천장에 닿는 순간</b> 건다(사용자 확정 2026-09-17: 천장 박치기). 천장이 없으면
        // 기절 없이 그냥 내려온다. 접촉 감시 창 3초 = 올라갔다 내려오는 시간(1.22 × 2)보다 길게.
        // 재무장 3초 = 같은 이유 — 수직 발사라 같은 자리에 떨어지므로, 짧으면 착지하자마자 다시 쏘아 올려 무한히 튄다.
        [SerializeField] private float _bounceDetectionRadius = 0.6f;
        [SerializeField] private float _bounceArmingSeconds = 1f;
        [SerializeField] private float _bounceLaunchSpeed = 12f;
        [SerializeField] private float _bounceCeilingWindowSeconds = 3f;
        [SerializeField] private float _bounceStunSeconds = 1f;
        // 밟는 순간부터 착지까지 조작이 없다 — 주먹 기계와 같은 태도(사용자 결정 2026-09-20).
        // 상승 약 1초 + 매달림 1초 + 낙하 약 1초.
        [SerializeField] private float _bounceTriggerStunSeconds = 3f;
        [SerializeField] private float _bounceRearmSeconds = 3f;
        // 구름 수명. 이 값이 곧 재무장 간격이다 — 남은 효과의 수명이 그 역할을 한다.
        [SerializeField] private float _flourCloudSeconds = 15f;
        // 명중 피해. "함정 피해는 단독으로 기절에 도달하지 않는다" — 최대 체력 100 기준 12%라
        // 다섯 번을 맞아야 기절이고(최대 체력 100), 기절 복귀가 50%이므로 그 뒤로도 세 번이
        // 더 필요하다. 함정만으로 체포 사슬(체력 소진 → 기절 → 케이블타이)이 완성되면 근접
        // 무기의 자원 판단이 무의미해진다 — 무기 공격이 선행되어야 마지막 한 방이 되는 선이다.
        //
        // 프라이팬(25)의 80%로 근접 무기에 가깝지만, <b>같은 함정을 다섯 번 밟을 수는 없다</b>.
        // 한 번 터지면 구름이 15초 서서 그 자리가 도둑에게 표시되고 그 동안 재발동하지
        // 않으므로, 다섯 번은 서로 다른 함정 다섯 개를 뜻한다(동시 설치 한도 16). 접근과
        // 쿨다운을 지불하는 근접 무기와 서열이 뒤집히지 않는 것은 피해 크기가 아니라
        // 이 빈도 제약이 잡아 준다.
        [SerializeField] private float _flourHitDamage = 10f;

        // 함정 명중 피해 — 밸런스 조정 (사용자 확정 2026-09-18). 넷 다 <b>밟는(맞는) 순간</b>의 피해다.
        //
        // <b>2026-09-21 재조정</b>: 집주인이 너무 약하다는 실기 결론에서 함정 피해를 한 단계 올렸다
        // (레고 5→20, 주먹 10→15, 밀가루 10→15, 바운스 15→20, 붕괴 0→30). 같은 판에서 함정은
        // <b>한 자리에서 세 번만</b> 일하게 됐으므로(TrapUseLimit) 총량이 아니라 한 방의 무게로
        // 값을 옮긴 것이다 — 도둑 체력 100 기준, 함정 둘을 밟으면 방망이 한 대 값이 된다.
        //
        // <b>2026-09-22 일괄 -5</b>(사용자 확정 "함정 데미지 있는 것들 일괄 5씩 깎아"): 레고 15, 주먹 10,
        // 밀가루 10, 붕괴 25. 바운스는 같은 날 한 번 더 내려 <b>10</b>이다(사용자 확정 "바운스패드도 10").
        // 서열은 그대로다 — 레고가 여전히 가장 세고 붕괴는 최초 발동만.
        // 값의 진실은 InteractionSystems 프리팹이고 여기 기본값은 그 사본이다(둘을 같이 옮긴다).
        //
        // <b>레고가 가장 세다.</b> 감지 구가 0.54m 로 가장 작아 "밟기 어려운 대신 비싸다"를 값으로
        // 준 것이다(사용자 확정 2026-09-21 "크기 작은 대신 하이리스크 하이리턴"). 넘어짐(0.7배
        // 3초)도 그대로 남는다.
        //
        // ⚠️ <b>레고는 원문과 어긋나는 값이다.</b> GAME_RULES 273행이 "직접 피해나 완전 기절은
        // 주지 않는다"라고 적고 있고, 그래서 여기가 0 이었다. 20 은 그 문장을 크게 바꾸는
        // 결정이므로 기획 쪽에 원문 개정이 필요하다 — 코드만 바꿔 두면 다음 사람이 273행을
        // 근거로 되돌린다.
        [SerializeField] private float _legoHitDamage = 15f;
        [SerializeField] private float _punchHitDamage = 10f;

        // 바닥 붕괴의 <b>최초 발동</b> 피해(사용자 확정 2026-09-21 "처음 걸릴 때는 데미지 주고
        // 이미 붕괴된 바닥은 그냥 바닥 떨어지는 거니 데미지 안 주는 거고").
        //
        // 「최초만」을 따로 세지 않는다 — 한 번 꺼지면 감지 구가 토큰 크기로 잠들어
        // (FloorCollapseView.NarrowRootSphere) 두 번째 사람은 <b>발동시키지 않고</b> 그냥 뚫린
        // 구멍에 빠진다. 규칙이 이미 그 모양이라 값만 얹으면 된다.
        //
        // 낙하 거리가 자리마다 갈린다는 예전 반론(실측 2026-09-11, 1.5~4m 315곳 / 4~8m 197곳)은
        // 「낙하 자체를 피해로 환산하지 말자」는 뜻이었다. 이 값은 낙하 피해가 아니라 <b>밟은
        // 순간의 피해</b>라 자리에 따라 달라지지 않는다.
        [SerializeField] private float _collapseHitDamage = 25f;

        // 바운스는 <b>천장에 부딪히는 순간</b>의 피해다(사용자 확정 2026-09-18 "박치기가 피해다").
        // 밟는 순간에는 0 이고, 위가 뚫려 있으면(야외·뚫린 홀) 접촉을 못 찾아 피해도 기절도 없다 —
        // TrapEffect.LaunchStunDamage 로 실려 기절과 같은 자리에서 적용된다.
        [SerializeField] private float _bounceHitDamage = 10f;
        // 함정에 당한 직후 잠깐 못 움직이는 길이. <b>종류별 값이 아니라 하나를 공유한다.</b>
        //
        // 밀가루는 뒤집어써서, 바운스 패드는 천장에 박혀서 — 원인은 달라도 결과는 "잠깐
        // 아무것도 못 한다"로 같다. 값을 종류마다 두면 같은 상태가 함정 수만큼 생기고,
        // 나중에 하나만 고쳐 서로 어긋난다.
        //
        // <b>기절이 아니라 행동 불가(테이저건과 같은 칸)다.</b> 기절(KnockedOut)을 쓰면
        // 안 된다 — 원문이 기절을 15초 고정으로 못박았고 행동 제한 우선순위에 '체력 소진
        // 기절'이 별도 칸으로 서 있다. 1초짜리를 거기 넣으면 같은 이름의 규칙이 둘이 된다.
        // 행동 불가는 기절보다 낮은 칸이라 겹쳐도 순위가 성립한다.
        //
        // 길이는 속박 홀드(3초)보다 짧게 둔다. 그래야 밟자마자 묶이는 체포 사슬이 열리지
        // 않는다 — 함정 피해가 단독으로 기절에 도달하지 않는다는 선과 같은 이유다.
        [SerializeField] private float _trapStaggerSeconds = 1f;
        // <b>한 자리에서 몇 번까지 일하는가</b>(사용자 확정 2026-09-21 "작동 3번되면 사라지게 하자,
        // 4번 되기 전에 회수할 수 있다 치고"). 회수해 다시 깔면 횟수는 처음부터다 — 새 기록이라
        // 그렇게 된다. 바닥 붕괴만 빠진다(TrapDefinition.MaxActivations 주석).
        //
        // 상수로 둔다: 종류마다 다르게 할 이유가 아직 없고, 프리팹 인스펙터로 흩어 두면
        // 「세 번」이 종류별로 어긋난다.
        //
        // <b>2026-09-22 두 번으로</b>(사용자 확정 "3회 사용 시 사라지는 거를 2회로 줄여"). 바운스는 두 번째
        // 박치기가 끝난 뒤에 사라진다 — 실물 소멸이 비행 감시를 기다린다(NetworkPlacedTrapAuthority.TickDeferredDespawn).
        private const int TrapUseLimit = 2;

        [SerializeField] private float _slimeDetectionRadius = 0.5f;
        [SerializeField] private float _slimeArmingSeconds = 1f;
        [SerializeField] private float _slimeMoveSpeedMultiplier = 0.5f;
        // 체류형이라 짧다 — 겹쳐 있는 동안 매 틱 갱신되고, 벗어나면 이 시간 뒤 풀린다.
        // 길게 잡으면 "위에 있는 동안"이 아니라 "밟으면 오래 느려짐"이 된다.
        [SerializeField] private float _slimeEffectSeconds = 1.5f;

        // 무기 — 원문 고정값(수면 5초·행동 불가 3초·마취총 6발·테이저 3발)과 설정값(사거리·재사용·근접 피해).
        // 근접 피해량은 원문에 수치가 없어 임시값이다(HealthSettings 최대 체력 100 기준).
        [SerializeField] private float _tranquilizerRange = 25f;
        [SerializeField] private float _taserRange = 15f;
        [SerializeField] private float _rangedReuseSeconds = 0.6f;
        // 근접 사거리 = 공격자 원점 → 상대 원점 거리(무기별). 사용자 확정 2026-09-07: 프라이팬 2.0, 야구방망이는 더 길게(2.6 임시).
        //
        // 프라이팬 2.0 -> 2.4 (사용자 플레이 2026-09-18 "너무 짧다"). <b>원점 사이 거리</b>라
        // 아바타 반지름이 양쪽에서 먹혀, 2.0 일 때 실제로 닿아야 하는 표면 간격은 1m 남짓이었다.
        //
        // 방망이도 같이 올린다(2.6 -> 3.0). <b>둘의 차이 0.6 을 유지하는 것이 기준이다</b> —
        // "야구방망이는 더 길게"가 원래 의도인데(2026-09-07 확정), 프라이팬만 올리면 0.2 로
        // 좁아져 무기 구분이 흐려진다. 길이는 두 무기를 가르는 축이므로 같이 움직인다.
        [SerializeField] private float _fryingPanReach = 2.4f;
        [SerializeField] private float _baseballBatReach = 3f;
        // 근접 조준 두께(눈→시선 구 캐스트 반경). 부채꼴 각을 대체(조준층 통일 2026-09-06 밤) — 손맛은 하네스에서 조정.
        [SerializeField] private float _meleeCastRadius = 0.5f;
        [SerializeField] private float _fryingPanReuseSeconds = 0.35f;
        [SerializeField] private float _baseballBatReuseSeconds = 1.2f;
        // 프라이팬 15 · 방망이 35(사용자 확정 2026-09-21). 도둑 넷이 한 번씩 휘둘러도
        // 집주인(도둑 수 비례 HP)이 즉사하지 않는 선이 방망이 35 이고, 프라이팬은 그 40%대로
        // 「주운 무기」와 「집에서 잡히는 무기」의 서열을 둔다. 재사용이 0.35초(방망이 1.2초)라
        // 초당 피해는 프라이팬이 약 1.5배다 — 난타와 한 방의 갈림이 값의 전부다.
        [SerializeField] private float _fryingPanDamage = 15f;
        [SerializeField] private float _baseballBatDamage = 35f;
        // 무기별 — 팬은 난타라 작게, 방망이는 한 방이라 크게(집주인이 도둑을 자기 함정 쪽으로 민다).
        [SerializeField] private float _fryingPanKnockbackMeters = 1.0f;
        [SerializeField] private float _baseballBatKnockbackMeters = 3.0f;

        // 설치 지점 측정 조정값 — 시선 사거리·주변 탐색 반경·관통 검사 여유. 규칙 값이 아니라 "어떻게 재는가"라
        // TrapPlacementSettings와 따로 둔다. Host 사이트 소스와 클라이언트 미리보기가 같은 값을 읽는다.
        [SerializeField] private float _trapAimRange = 4f;
        // <b>가장 큰 설치 금지 여유보다 커야 한다.</b> 이 반경으로 주변 콜라이더를 모아 금지 영역을
        // 판정하므로, 금고의 3m 고리를 담으려면 그보다 넓어야 한다(2026-09-21: 3 → 4).
        // 타일 스냅은 이 값을 쓰지 않는다 — 제 상수를 따로 둔다(TrapSiteProbe.TileSnapRadiusMeters).
        [SerializeField] private float _trapSiteSearchRadius = 4f;
        [SerializeField] private float _trapObstructionClearance = 0.05f;

        public float KnockbackSpeedPerMeter => _knockbackSpeedPerMeter;
        // 구름 뷰가 수명을 정의와 같은 값으로 읽는다 — 뷰에 따로 적으면 둘이 어긋난다.
        public float FlourCloudSeconds => _flourCloudSeconds;
        public TrapSiteProbeSettings TrapSiteProbeSettings =>
            new TrapSiteProbeSettings(_trapAimRange, _trapSiteSearchRadius, _trapObstructionClearance);
        public WeaponAmmoLedger WeaponAmmo { get; private set; }
        public WeaponUseRule WeaponRule { get; private set; }

        public RestraintLedger Restraints { get; private set; }
        // 행동 불가의 원인(Host) — 거는 어댑터가 적고 릴레이가 읽어 복제한다(개인 상태 표시 B4a).
        public IncapacitationCauseLedger IncapacitationCauses { get; private set; }
        // 천장에 매달려 있는 사람 — 그동안은 넉백이 안 들어간다(LaunchHangLedger 주석).
        public LaunchHangLedger LaunchHang { get; private set; }
        public CarSeats CarSeats { get; private set; }
        public MoneyBagLedger MoneyBag { get; private set; }
        public EquipmentInventory Equipment { get; private set; }
        public DoorLedger Doors { get; private set; }
        public TrapInventory TrapInventory { get; private set; }

        // 총 소지 한도 — 클라이언트 피어도 인스펙터 값으로 안다(장부와 달리 복제가 필요 없다).
        public int TrapMaxCarried => _trapMaxCarried;
        public TrapPlacementLedger TrapPlacements { get; private set; }
        public TrapCatalog TrapCatalog { get; private set; }
        public TrapActivationRule TrapActivation { get; private set; }
        public TrapPlacementSettings TrapPlacementSettings { get; private set; }

        // 돈보따리 어댑터의 자기 등록 — 함정 발동(강제 드롭)처럼 장부를 직접 지나간 변경의
        // 실물 동기화를 다른 어댑터가 부를 수 있게 하는 통로.
        public NetworkMoneyBagAuthority MoneyBagAuthority { get; set; }

        // 장비 매니저의 자기 등록 — 바닥 실물의 스폰·디스폰을 한 곳이 맡는다(자동 교환의
        // 교환품 재스폰을 바닥 실물 어댑터가 부른다).
        public NetworkEquipmentManager EquipmentManager { get; set; }

        // 종료 판정 어댑터의 자기 등록 — 탈출 확정·종료 판정 합류 지점을 다른 어댑터가 부른다.
        public NetworkMatchAuthority MatchAuthority { get; set; }

        // 자동차 어댑터의 자기 등록 — 이탈 정리처럼 좌석 장부를 직접 비운 쪽이 좌석 복제
        // 동기화를 부르는 통로(돈보따리와 같은 문법). null = 자동차 미스폰(5분 전).
        public NetworkCarAuthority CarAuthority { get; set; }

        // 경기 국면·시계 공급자 — MatchBridgeInstaller가 NetworkServicesMatchBridge로 채운다
        // (역할 공급과 같은 문법). null = 미배선. 스폰 배선은 [테스트전용] 자체 시계로
        // 국면을 흉내 내고, 조기 종료 통보는 갈 곳이 없어 건너뛴다.
        public IMatchPhaseBridge MatchPhaseBridge { get; set; }

        // 스폰 배선의 자기 등록 — 시작 조건 검사(MatchBridgeInstaller)가 지연 해석으로 찾는다.
        public NetworkMatchSpawner MatchSpawner { get; set; }

        // [테스트전용] 시계 미배선 시의 본게임 경과 초 — 어댑터 7곳에 흩어져 있던 스텁을
        // 한 곳으로 모았다. 탈출 창 안의 값이라 검증 씬에서 탈출이 열려 있다.
        //
        // <b>경기 길이를 줄이면 같이 내려야 한다</b>(2026-09-21: 창이 300~360 → 240~300 으로
        // 옮겨져 330 이 경찰 도착 이후가 됐다 — 그대로 두면 단독 검증 씬에서 탈출이 닫힌 채
        // 판이 끝나 있는 것으로 읽힌다).
        [SerializeField] private float _matchElapsedSecondsStub = 270f;

        // 브리지는 있는데 시계가 아직 없는 한 박자(경기 백엔드 스폰 전)의 값 — "경기 전"이다. 준비 시간처럼
        // 음수라 탈출 창은 닫히고 도둑 문 잠금·공격 금지가 걸린다. 여기서 스텁(330)을 돌려주면 그 한 박자
        // 동안 탈출 창이 열리고 준비 잠금이 풀리는 fail-open이 된다.
        public const float BeforeMatchElapsedSeconds = -1f;

        // 본게임 경과 초 — 스냅샷이 실어 규칙(EscapeTimeWindow·재획득 금지·준비 잠금)이 읽는다.
        // 브리지가 있으면 그 시계(없으면 경기 전), 브리지가 없으면(단독 검증 씬) 스텁. 국면을 올리는
        // 시계와 같은 값이라 "국면은 탈출인데 홀드는 거절"이 생기지 않는다.
        public float MatchElapsedSeconds
        {
            get
            {
                if (MatchPhaseBridge != null)
                {
                    return MatchPhaseBridge.TryGetMatchElapsedSeconds(out float seconds) ? seconds : BeforeMatchElapsedSeconds;
                }
                return _matchElapsedSecondsStub;
            }
        }

        // 종료 판정 장부 — 도둑 명부가 필요해(역할 확정 후) Awake가 아니라 경기 시작
        // 배선이 지연 생성한다. null = 판이 아직 시작 전(단독 검증 씬 포함).
        public MatchResolution Match { get; private set; }

        public void InitializeMatch(IReadOnlyList<int> thiefActorIds)
        {
            Match = new MatchResolution(thiefActorIds, MoneyBag, Restraints);
        }

        // 상호작용 대상 레지스트리 — 어댑터가 Spawned에서 스스로 등록하고 릴레이가 읽는다.
        // 매 눌림마다 씬 전체를 뒤지지 않기 위한 구조(FindObjectsByType 할당 제거).
        private readonly List<IHostInteractable> _interactables = new List<IHostInteractable>();
        public IReadOnlyList<IHostInteractable> Interactables => _interactables;

        public void RegisterInteractable(IHostInteractable interactable)
        {
            if (!_interactables.Contains(interactable))
            {
                _interactables.Add(interactable);
            }
        }

        public void UnregisterInteractable(IHostInteractable interactable)
        {
            _interactables.Remove(interactable);
        }

        // 거부·취소 통지의 통로 — 어댑터는 요청자(PlayerRef)만 알고, 그 클라이언트로 가는
        // 길(아바타의 입력 릴레이)은 모른다. 릴레이가 Spawned(Host)에서 자기 입력 권한자로
        // 등록하고, 어댑터는 여기에 맡긴다. 릴레이가 없으면(아바타 부재·이탈 직후) 조용히
        // 버린다 — 통지는 표시용이지 판정이 아니다.
        private readonly Dictionary<PlayerRef, InteractionInputRelay> _relays = new Dictionary<PlayerRef, InteractionInputRelay>();

        public void RegisterRelay(PlayerRef player, InteractionInputRelay relay)
        {
            _relays[player] = relay;
        }

        // 손에 든 것 조회 — 어댑터가 "지금 무엇을 들었나"로 갈라야 할 때(빠루 자동 사용).
        // 릴레이가 답한다(IInteractionStateQuery.HeldItem). 릴레이가 없으면 None.
        public HeldItemKind GetHeldItem(PlayerRef player) =>
            _relays.TryGetValue(player, out InteractionInputRelay relay) && relay != null
                ? relay.HeldItem
                : HeldItemKind.None;

        public void UnregisterRelay(PlayerRef player, InteractionInputRelay relay)
        {
            if (_relays.TryGetValue(player, out InteractionInputRelay current) && current == relay)
            {
                _relays.Remove(player);
            }
        }

        // 관전 대상 집합(미확정·비속박 도둑)이 바뀌었을 수 있다 — 모든 피어에서, 복제 변경 감지가 낸다.
        // Network 표면(NotifySpectatorTargetsChanged)으로 넘기는 것은 설치 컴포넌트 한 곳뿐이다.
        public event Action SpectatorTargetsChanged;

        public void NotifySpectatorTargetsChanged() => SpectatorTargetsChanged?.Invoke();

        public void NotifyDenied(PlayerRef player, in InteractionDenial denial)
        {
            if (_relays.TryGetValue(player, out InteractionInputRelay relay) && relay != null)
            {
                relay.HostNotifyDenied(in denial);
            }
        }

        // 홀드 시도의 결과를 그 배우에게 알린다 — 완료·취소·거절 전부(421). 취소·거절은 NotifyDenied 로도
        // 나가지만(공통 토스트), 그쪽은 「왜 거부됐나」라 어느 시도의 결과인지가 없다. 여기는 시도 번호를 단다.
        public void NotifyHoldResult(PlayerRef player, in InteractionHoldResult result)
        {
            if (_relays.TryGetValue(player, out InteractionInputRelay relay) && relay != null)
            {
                relay.HostNotifyHoldResult(in result);
            }
        }

        // 함정 작업(설치·회수)의 결과를 그 배우에게 알린다 — 완료·취소·거부 전부. 거부·취소는 NotifyDenied 로도
        // 나가지만(공통 토스트), 함정 UI 는 "어느 작업이 어떻게 끝났나"를 한 줄로 받는다(TrapWorkFeed). 순번은 릴레이가 붙인다.
        public void NotifyTrapWork(PlayerRef player, TrapWorkKind kind, TrapKind trap, int placementId, TrapWorkOutcome outcome,
            HoldDenyReason denyReason, HoldCancelReason cancelReason)
        {
            if (_relays.TryGetValue(player, out InteractionInputRelay relay) && relay != null)
            {
                relay.HostNotifyTrapWork(kind, trap, placementId, outcome, denyReason, cancelReason);
            }
        }

        // 피격·넉백·상태이상 같은 순간 사건이 진행 중이던 행위를 끊는 공용 입구 — 홀드(하수구·자동차·속박·
        // 회수·빠루), 금고 조작 모드, 함정 설치. 매 틱 재검증은 상태만 보므로 순간 사건은 그 사건을 낸
        // 어댑터(무기 명중·함정 발동)가 여기로 밀어 넣는다(GAME_RULES 164·184·298·322행, 금고 절).
        // 어느 하나도 진행 중이 아니면 아무 일도 없다(멱등).
        public void HostCancelActorActions(PlayerRef victim, HoldCancelReason reason)
        {
            for (int i = _interactables.Count - 1; i >= 0; i--)
            {
                IHostInteractable candidate = _interactables[i];
                if (candidate is NetworkHoldAuthorityBase hold && hold.HasHolder && hold.Holder == victim)
                {
                    hold.HostRequestCancelHold(victim, reason);
                }
                if (candidate is NetworkSafeAuthority safe)
                {
                    safe.HostRequestReleaseOperation(victim);
                }
            }
            if (_relays.TryGetValue(victim, out InteractionInputRelay relay) && relay != null)
            {
                relay.HostCancelPlacement(reason);
            }
        }

        // 멀티 피어 에디터 검증에서는 FindFirstObjectByType이 다른 피어 씬의 컨텍스트를
        // 집을 수 있다 — 자기 씬 것만 찾는다. 정식 배선(부트스트랩 주입)까지의 안전판.
        public static InteractionLedgerContext FindInScene(Scene scene)
        {
            foreach (InteractionLedgerContext candidate in FindObjectsByType<InteractionLedgerContext>(FindObjectsSortMode.None))
            {
                if (candidate.gameObject.scene == scene)
                {
                    return candidate;
                }
            }
            return null;
        }

        // 역할 공급자 — RoleSourceInstaller가 RoleSnapshotSource로 채운다
        // (Network → 우리 참조는 순환이라 주입은 Interaction 몫). 로비 백엔드는 로비
        // 씬과 함께 사라지므로 게임 씬의 역할 소스는 NetworkServices의 역할 스냅샷이다.
        public IActorRoleSource RoleSource { get; set; }

        // 기절 공급자 — RoleSourceInstaller가 IncapacitationQuerySource(Player의
        // IIncapacitationQuery 브리지)로 채운다. [테스트전용] 스텁은 "기절자 없음" —
        // 케이블타이 시작이 전부 거부되는 것이 미배선의 정직한 기본값이다
        // (아무나 묶이는 통과값보다 안전).
        private sealed class NoKnockouts : IKnockoutSource
        {
            public bool TryGetKnockoutRemaining(int actorId, out float remainingSeconds)
            {
                remainingSeconds = 0f;
                return false;
            }
        }

        private static readonly IKnockoutSource _noKnockouts = new NoKnockouts();
        private IKnockoutSource _knockoutSource;

        public IKnockoutSource KnockoutSource
        {
            get => _knockoutSource ?? _noKnockouts;
            set => _knockoutSource = value;
        }

        // 상태이상 공급자 — 스냅샷의 상태이상 칸(종류 구분)을 채운다. 기절 공급자와 같은
        // 브리지 실물이 둘 다 구현한다. [테스트전용] 스텁은 "상태 없음" — 홀드가 상태이상으로
        // 취소되지 않고 좌석 승계가 일어나지 않는 것이 미배선의 기본값이다(실물이 없으면
        // 상태이상을 걸 주체도 없다).
        private sealed class NoIncapacitation : IIncapacitationSource
        {
            public bool TryGetIncapacitation(int actorId, out IncapacitationKind kind)
            {
                kind = IncapacitationKind.None;
                return false;
            }
        }

        private static readonly IIncapacitationSource _noIncapacitation = new NoIncapacitation();
        private IIncapacitationSource _incapacitationSource;

        public IIncapacitationSource IncapacitationSource
        {
            get => _incapacitationSource ?? _noIncapacitation;
            set => _incapacitationSource = value;
        }

        // <b>기절 중 덮어쓰기 방지.</b> 체력 층(HealthCalculator.ApplyIncapacitation)은 지금 상태보다 낮은
        // 단계를 버린다 — 기절(KnockedOut) 위에 테이저·함정의 행동 불가(Disabled)는 걸리지 않는다. 그런데
        // 이쪽 원인 장부(IncapacitationCauses)와 진행 중 행위 취소는 그 거부를 모르고 그대로 적어, 기절해
        // 누운 도둑이 테이저·함정에 닿으면 화면 상태가 "행동 불가·테이저"로 바뀌고 남은 시간 표시가 어긋났다
        // (사용자 지적 2026-09-22 "기절 중엔 덮어씌워지면 안 되지"). 체력 층과 같은 잣대(같은 단계 이상만
        // 받는다)로 미리 거른다 — 조회는 복제 상태라 Host 판정 지점에서 그대로 읽힌다.
        public bool AcceptsStatus(int actorId, IncapacitationKind kind)
        {
            return !IncapacitationSource.TryGetIncapacitation(actorId, out IncapacitationKind current) || kind >= current;
        }

        // "기절·수면 중에는 넉백을 받지 않는다"의 잣대를 발사(바운스)에도 쓴다 — Player 는 기절 중 발사를
        // 버리지 않고 보류했다가 회복 첫 틱에 쏘아 올려, 일어나자마자 천장에 박는 그림이 됐다.
        public bool IsKnockbackImmune(int actorId)
        {
            return IncapacitationSource.TryGetIncapacitation(actorId, out IncapacitationKind current)
                && HealthRules.IsKnockbackImmune(current);
        }

        // 설치 지점 공급자 — 실측(조준 레이캐스트·표면 분류·좌표 잠금)은 배치 입력 해석이
        // 착륙할 때 교체. [테스트전용] 스텁은 "지점 없음" — 설치 시작이 전부 거부되는 것이
        // 미배선의 정직한 기본값이다.
        private sealed class NoSites : ITrapSiteSource
        {
            public bool TryGetPlacementSite(int actorId, out TrapPlacementSite site)
            {
                site = default;
                return false;
            }

            public bool TryLockSite(int actorId) => false;

            public void ReleaseSite(int actorId) { }
        }

        private static readonly ITrapSiteSource _noSites = new NoSites();
        private ITrapSiteSource _trapSiteSource;

        // 배우별 실물 — 아바타의 설치 어댑터(NetworkTrapPlacementAuthority)가 자기 배우의 지점을 시선 광선으로
        // 재고 잠근다(Spawned에서 등록). 눈·물리 씬이 아바타에 있으니 측정도 아바타 쪽이 맡는 것이 맞다.
        // 위의 단일 공급자(setter)는 검증·교체용 덮어쓰기로 남긴다 — 꽂혀 있으면 배우별 실물보다 우선한다.
        private readonly Dictionary<int, ITrapSiteSource> _actorSites = new Dictionary<int, ITrapSiteSource>();

        public void RegisterTrapSiteSource(int actorId, ITrapSiteSource source)
        {
            _actorSites[actorId] = source;
        }

        public void UnregisterTrapSiteSource(int actorId, ITrapSiteSource source)
        {
            if (_actorSites.TryGetValue(actorId, out ITrapSiteSource current) && current == source)
            {
                _actorSites.Remove(actorId);
            }
        }

        // 읽는 쪽에는 언제나 같은 전달자를 준다 — 규칙(TrapPlacementRule)이 생성 시점의 공급자를 붙잡아 두는
        // 구조라, 실물이 설치자(Start)보다 늦게 꽂히거나 교체되면 그 규칙은 판 끝까지 스텁("지점 없음")에
        // 묶였다. 전달자는 호출 시점의 실물(덮어쓰기 → 배우별 실물 → 없으면 스텁)로 넘긴다.
        private sealed class LiveSites : ITrapSiteSource
        {
            private readonly InteractionLedgerContext _owner;

            public LiveSites(InteractionLedgerContext owner)
            {
                _owner = owner;
            }

            private ITrapSiteSource Current(int actorId)
            {
                if (_owner._trapSiteSource != null)
                {
                    return _owner._trapSiteSource;
                }
                return _owner._actorSites.TryGetValue(actorId, out ITrapSiteSource source) ? source : _noSites;
            }

            public bool TryGetPlacementSite(int actorId, out TrapPlacementSite site) => Current(actorId).TryGetPlacementSite(actorId, out site);

            public bool TryLockSite(int actorId) => Current(actorId).TryLockSite(actorId);

            public void ReleaseSite(int actorId) => Current(actorId).ReleaseSite(actorId);
        }

        private LiveSites _liveSites;

        public ITrapSiteSource TrapSiteSource
        {
            get => _liveSites ??= new LiveSites(this);
            set => _trapSiteSource = value;
        }

        private void Awake()
        {
            Restraints = new RestraintLedger();
            IncapacitationCauses = new IncapacitationCauseLedger();
            LaunchHang = new LaunchHangLedger();
            CarSeats = new CarSeats(new CarEscapeSettings(_carDepartureHoldSeconds, _maxInteractDistance, _carSeatCount));
            MoneyBag = new MoneyBagLedger(Restraints, new MoneyBagSettings(_repickupBlockSeconds, _maxInteractDistance));
            WeaponSettings weaponSettings = new WeaponSettings(
                tranquilizerAmmo: 6, taserAmmo: 5, sleepSeconds: 5f, disableSeconds: 3f,
                _tranquilizerRange, _taserRange, _rangedReuseSeconds,
                _fryingPanReach, _baseballBatReach, _meleeCastRadius, _fryingPanReuseSeconds, _baseballBatReuseSeconds,
                _fryingPanDamage, _baseballBatDamage,
                _fryingPanKnockbackMeters, _baseballBatKnockbackMeters);
            WeaponAmmo = new WeaponAmmoLedger(weaponSettings);
            WeaponRule = new WeaponUseRule(WeaponAmmo, Restraints, MoneyBag, CarSeats, weaponSettings, _isPracticeRange);
            Equipment = new EquipmentInventory(Restraints, MoneyBag, CarSeats,
                new EquipmentInventorySettings(_generalSlots, _repickupBlockSeconds, _maxInteractDistance, _cableTieMaxStack));
            Doors = new DoorLedger(Restraints, CarSeats, new DoorSettings(_maxInteractDistance));

            TrapInventory = new TrapInventory(_trapMaxCarried);
            TrapPlacements = new TrapPlacementLedger(_trapMaxActivePlacements);
            TrapPlacementSettings = new TrapPlacementSettings(
                _trapPlaceHoldSeconds, _trapRetrieveHoldSeconds, _trapPlacementDistance,
                _trapMinPlayerDistance, _trapMinTrapSpacing);
            TrapCatalog = new TrapCatalog();
            // 레고 — 정의 데이터의 첫 인스턴스. 값 확정은 밸런싱 몫, 추후 ScriptableObject로 이동.
            TrapCatalog.Register(new TrapDefinition(
                TrapKind.Lego,
                _legoDetectionRadius,
                // "레고 함정은 바닥, 계단, 벽, 천장, 가구 윗면·측면 등 모든 유효 표면에 설치할 수 있다"
                // (GAME_RULES 290행). 맵 층이 분류를 붙이기 전에는 Floor 하나로 좁혀 두었는데, Level이
                // 씬 프리팹 36개에 분류를 붙여(2026-09-09) 이제 원문대로 연다.
                //
                // Static(움직이지 않는 표면)에서 계단만 뺀 조합이다. 빼는 이유가 셋 다 다르다.
                //   계단  설치 포즈를 표면 법선으로 정렬하는데 계단 챌면을 맞으면 레고가 벽처럼 서고
                //         경사 콜라이더면 기울어 뜬다 — 계단 형상과 그림이 안 맞는다(사용자 확정).
                //   문·대형 이동 오브젝트  설치물이 부모를 따라가야 하는데(원문 292행) 그 종속을
                //         구현하지 않기로 했다 — 열리는 문에 붙은 함정이 공중에 뜬다.
                //
                // Ground(울타리 안 마당 지면)는 2026-09-22 사용자 확정으로 열었다. 바닥형 넷(레고·바나나·
                // 슬라임·바운스)만 받는다 — 붕괴는 지형에 구멍을 못 뚫고, 밀가루는 천장이 없고, 주먹은 벽
                // 전용이라 지면과 무관하다. 바운스는 야외에서 천장이 없어 피해 없이 뜨기만 한다(원문 그대로).
                TrapSurfaceKind.Floor | TrapSurfaceKind.Wall | TrapSurfaceKind.Ceiling
                    | TrapSurfaceKind.FurnitureTop | TrapSurfaceKind.FurnitureSide | TrapSurfaceKind.Ground,
                _legoArmingSeconds,
                new TrapEffect(
                    alertsOnTrigger: true,
                    moveSpeedMultiplier: _legoMoveSpeedMultiplier,
                    effectSeconds: _legoEffectSeconds,
                    // 완전 기절은 여전히 주지 않는다(GAME_RULES 273행) — KnockedOut 이 그 문장이
                    // 막는 것이고, 이쪽은 밟은 순간 0.1초 멈칫하는 저항이다. 둔화 3초와 길이가
                    // 다르므로 축을 따로 적는다.
                    //
                    // ⚠️ 같은 273행의 "직접 피해도 주지 않는다"는 <b>깨진다</b> — 사용자 확정으로
                    // 피해 5 를 싣는다(2026-09-18). 원문 개정이 필요한 자리다.
                    incapacitationOnTrigger: IncapacitationKind.Disabled,
                    damage: _legoHitDamage,
                    dropsMoneyBag: true,
                    consumedOnTrigger: false,
                    incapacitationSeconds: _trapStumbleSeconds),
                maxActivations: TrapUseLimit));
            // 바나나 — 넉백 축의 첫 인스턴스. 둔화·피해 없이 밀어내기만 한다.
            TrapCatalog.Register(new TrapDefinition(
                TrapKind.Banana,
                _bananaDetectionRadius,
                TrapSurfaceKind.Floor | TrapSurfaceKind.Ground,   // 마당 지면 허용(레고 주석 참조)
                _bananaArmingSeconds,
                new TrapEffect(
                    alertsOnTrigger: true,
                    moveSpeedMultiplier: 1f,
                    effectSeconds: 0f,
                    incapacitationOnTrigger: IncapacitationKind.None,
                    damage: 0f,
                    dropsMoneyBag: true,
                    consumedOnTrigger: false,
                    knockbackDistanceMeters: _bananaKnockbackMeters),
                maxActivations: TrapUseLimit));
            // 슬라임 — 두 국면을 다 가진 첫 함정이고, 두 국면의 값이 같다. 겹침 보고가 매 틱
            // 들어오고 소모되지 않으므로 "위에 있는 동안 둔화"가 지속시간 갱신으로 성립한다.
            // 효과 시간을 짧게 둔 이유가 그것이다.
            // <b>두 국면의 값이 하나만 다르다 — 돈보따리다.</b> 한때 둘 다 거짓이었는데
            // 원문과 어긋나 있었다("함정에 걸리면 기절 여부와 관계없이 즉시 떨어뜨린다").
            // 이력을 뒤져도 그 문장이 레고 한정이었던 적이 없다.
            //
            // 그때 거짓으로 둔 이유는 진짜였다 — 슬라임은 소모되지 않고 뒤 국면 보고가 매
            // 틱 들어오므로, 양쪽 다 참이면 그 자리가 돈보따리 영구 봉쇄 구역이 된다. 다만
            // 해법이 "둘 다 거짓"이 아니라 <b>국면 분리</b>였다. 바나나·밀가루가 이미 그
            // 형태다(앞 참 / 뒤 거짓). 슬라임만 두 국면에 같은 객체를 넘겨 그 분리를 못
            // 하고 있었다.
            //
            // 밟는 순간 한 번 떨어뜨리고, 그 위에 서 있는 동안은 다시 떨어뜨리지 않는다.
            // 다시 주워도 앞 국면이 열리지 않으므로 그대로 들고 간다 — 잃는 것은 줍는 데
            // 드는 시간뿐이고, 그 시간이 하필 둔화 중이라 비싸다. 나갔다 다시 밟으면 또
            // 떨어지는데 그건 도둑이 자기 발로 들어간 것이라 봉쇄가 아니다.
            TrapEffect slimeTrigger = new TrapEffect(
                alertsOnTrigger: true,
                moveSpeedMultiplier: _slimeMoveSpeedMultiplier,
                effectSeconds: _slimeEffectSeconds,
                incapacitationOnTrigger: IncapacitationKind.None,
                damage: 0f,
                dropsMoneyBag: true,
                consumedOnTrigger: false);
            TrapEffect slimeLinger = new TrapEffect(
                alertsOnTrigger: true,
                moveSpeedMultiplier: _slimeMoveSpeedMultiplier,
                effectSeconds: _slimeEffectSeconds,
                incapacitationOnTrigger: IncapacitationKind.None,
                damage: 0f,
                dropsMoneyBag: false,
                consumedOnTrigger: false);
            TrapCatalog.Register(new TrapDefinition(
                TrapKind.Slime,
                _slimeDetectionRadius,
                TrapSurfaceKind.Floor | TrapSurfaceKind.Ground,   // 마당 지면 허용(레고 주석 참조)
                _slimeArmingSeconds,
                slimeTrigger,
                slimeLinger,
                maxActivations: TrapUseLimit));
            // 주먹 기계 — 벽에서 가로로 민다. 밀려난 곳에 무엇이 있느냐가 이 함정의 값이라
            // (좁은 복도면 반대편 벽, 계단 옆이면 굴러떨어짐, 붕괴 구멍 옆이면 빠짐) 넉백을
            // 근접 무기보다 세게 잡았다. 기절은 주지 않는다 — 미는 것으로 끝내야 밀려난 곳이
            // 값이 되고, 기절까지 주면 그 조합을 볼 수 없다.
            //
            // 원점이 설치면 법선이라 벽에서 곧장 바깥으로 밀린다(318의 방향 축). 설치 자세가
            // 로컬 위쪽을 표면 법선에 맞추므로 팔이 나가는 방향과 밀리는 방향이 같다 — 연출과
            // 판정이 어긋나지 않는다. 복도 끝을 막는 벽에 깔면 되밀리고 옆벽에 깔면 옆으로
            // 밀리므로, 어느 쪽으로 밀지를 집주인이 벽으로 고른다(사용자 확정 2026-09-13).
            //
            // 함정 자리를 원점으로 쓰던 것을 법선으로 바꿨다 — 자리를 쓰면 방향이 "자리 →
            // 피해자"라 비스듬히 지나가는 사람은 그만큼 옆으로 밀리고 감지 반경 가장자리에서는
            // 벽을 따라 미끄러졌다. 집주인이 고른 것은 벽이므로 방향도 벽만 본다.
            //
            // 바나나의 "진행 방향 반대"를 쓰면 벽을 따라 앞으로 미끄러져 벽 함정의 뜻이
            // 사라지고, 바나나와 축도 겹친다.
            //
            // 뒤 국면이 없다 — 팔이 들어간 뒤 같은 자리에 서 있어도 다시 맞지 않는다.
            // 다시 맞으려면 감지 범위를 나갔다 들어와야 한다.
            TrapCatalog.Register(new TrapDefinition(
                TrapKind.Punch,
                _punchDetectionRadius,
                // 벽과 가구 측면 — 같은 문법(수직면)이라 하나를 허용하면 다른 하나도 성립한다.
                TrapSurfaceKind.Wall | TrapSurfaceKind.FurnitureSide,
                _punchArmingSeconds,
                new TrapEffect(
                    alertsOnTrigger: true,
                    moveSpeedMultiplier: 1f,
                    effectSeconds: 0f,
                    // 맞는 순간부터 <b>착지할 때까지</b> 조작이 없다. 없으면 앞으로 달려드는 사람은
                    // 자기 이동 입력이 넉백을 계속 상쇄해 맞았다는 저항이 없다 — 실측(2026-09-13)에서
                    // 돌진하면 그대로 밀고 들어갔다. Disabled 는 넉백 면역이 아니라
                    // (IsKnockbackImmune 은 기절·수면만) 밀림은 그대로 간다.
                    incapacitationOnTrigger: IncapacitationKind.Disabled,
                    damage: _punchHitDamage,
                    dropsMoneyBag: true,
                    consumedOnTrigger: false,
                    knockbackDistanceMeters: _punchKnockbackMeters,
                    knockbackOrigin: TrapKnockbackOrigin.SurfaceNormal,
                    incapacitationSeconds: _punchStunSeconds),
                rearmSeconds: _punchRearmSeconds,
                maxActivations: TrapUseLimit));
            // 바닥 붕괴 — 밟으면 그 자리 타일이 꺼진다. 떨어지는 것은 피해자에게 적용하는 값이
            // 아니라 월드가 바뀐 결과이고, 중력이 알아서 한다.
            //
            // <b>밟은 순간의 피해는 연다</b>(_collapseHitDamage 주석). 낙하 자체를 피해로 환산하지
            // 않는다는 예전 결론은 그대로다 — 이 값은 자리와 무관한 발동 피해이고, 두 번째부터는
            // 감지 구가 잠들어 발동하지 않으므로 자연히 「최초 발동만」이 된다.
            //
            // RequiresSpaceBelow — 떨어질 곳이 없는 자리(최하층·야외)에는 깔 수 없다.
            // 비소모다: 뚫린 구멍이 남는 것이 이 함정의 지속 효과이고, 장부에 기록이 남아야
            // 회수(구멍 메우기)와 설치 한도 계산이 성립한다.
            TrapCatalog.Register(new TrapDefinition(
                TrapKind.Collapse,
                _collapseDetectionRadius,
                TrapSurfaceKind.Floor,
                _collapseArmingSeconds,
                new TrapEffect(
                    alertsOnTrigger: true,
                    moveSpeedMultiplier: 1f,
                    effectSeconds: 0f,
                    incapacitationOnTrigger: IncapacitationKind.None,
                    damage: _collapseHitDamage,
                    dropsMoneyBag: true,
                    consumedOnTrigger: false,
                    // 운반자만 떨어지고 화물은 구멍 테두리에 남는다 — 층을 가르는 것이
                    // 이 함정의 고유값이라, 같이 떨구면 주워서 올라오면 그만이 된다.
                    moneyBagDropSpot: TrapMoneyBagDropSpot.HoleEdge),
                requiresSpaceBelow: true,
                removesSurface: true));
            // 밀가루 포대 — 국면의 값이 서로 다른 첫 함정이고, 천장을 쓰는 첫 종류다.
            //
            // 앞 국면(명중)은 맞은 그 한 명에게 피해와 돈보따리 드롭. 뒤 국면(구름)은 값이
            // 비어 있다시피 하다 — 구름의 일은 시야를 가리는 것이고, 그것은 피해자에게
            // 적용하는 수치가 아니라 월드에 실물이 서 있는 결과다(바닥 붕괴의 낙하와 같은 형태).
            //
            // 뒤 국면이 존재하는 것 자체가 값이다. 이것이 있어서 구름이 살아 있는 동안
            // 뒤따라 들어온 도둑이 명중 피해를 다시 받지 않는다(322의 재무장 규칙).
            //
            // 소모되지 않는다 — 포대는 한 번 터지면 비지만 구름이 걷히면 다시 채워진다고 본다.
            // 회수·재배치가 성립해야 하므로 장부에 기록이 남아야 한다.
            TrapCatalog.Register(new TrapDefinition(
                TrapKind.Flour,
                _flourDetectionRadius,
                TrapSurfaceKind.Ceiling,
                _flourArmingSeconds,
                new TrapEffect(
                    alertsOnTrigger: true,
                    moveSpeedMultiplier: 1f,
                    effectSeconds: _trapStaggerSeconds,
                    incapacitationOnTrigger: IncapacitationKind.Disabled,
                    damage: _flourHitDamage,
                    dropsMoneyBag: true,
                    consumedOnTrigger: false),
                // 뒤 국면은 적용할 값이 없다. 구름이 하는 일은 시야를 가리는 것이고
                // 그것은 피해자에게 적용하는 수치가 아니라 월드에 실물이 서 있는 결과다
                // (바닥 붕괴의 낙하와 같은 형태). 이 국면이 존재하는 것 자체가 값이다 —
                // 구름이 살아 있는 동안 뒤따라 들어온 도둑이 명중 피해를 다시 받지 않는다.
                new TrapEffect(
                    alertsOnTrigger: false,
                    moveSpeedMultiplier: 1f,
                    effectSeconds: 0f,
                    incapacitationOnTrigger: IncapacitationKind.None,
                    damage: 0f,
                    dropsMoneyBag: false,
                    consumedOnTrigger: false),
                rearmSeconds: _flourCloudSeconds,
                maxActivations: TrapUseLimit));
            // 바운스 패드 — 밟은 도둑이 수직으로 발사되어 천장에 부딪히고 기절한 채 떨어진다(기획 확정).
            //
            // 효과 축이 둘로 갈린다: 발동 틱에는 <b>발사만</b> 하고(행동 불가 없음 — 있으면 Player가 "행동 불가 중
            // 발사"로 보고 버린다), <b>천장에 닿는 순간</b> 행동 불가 1초를 따로 건다. 천장 타일은 콜라이더는 두고
            // 보이기만 구멍으로(BounceCeilingView). 천장이 없으면(뚫린 홀·야외) 기절 없이 그냥 내려온다 — 위층을
            // 훔쳐보는 대가는 없다(사용자 확정 2026-09-17).
            //
            // 소모되지 않는다(팀 결정 09-04 — 함정은 발동 시 소모되지 않고 은닉만 풀린다). 대신 재무장으로
            // 되튐을 막는다 — 수직 발사는 같은 자리에 떨어진다.
            TrapCatalog.Register(new TrapDefinition(
                TrapKind.Bounce,
                _bounceDetectionRadius,
                TrapSurfaceKind.Floor | TrapSurfaceKind.Ground,   // 마당 지면 허용(레고 주석 참조)
                _bounceArmingSeconds,
                new TrapEffect(
                    alertsOnTrigger: true,
                    moveSpeedMultiplier: 1f,
                    effectSeconds: 0f,
                    // 행동 불가는 <b>떠오른 것을 관측한 틱</b>에 감시가 건다(NetworkPlacedTrapAuthority).
                    // 밟는 틱에 걸면 Player 가 「행동 불가 중 발사」로 보고 발사를 보류하고(기절·수면 중
                    // 발사를 버리지 않는 규칙), 그러면 뜨지 않으니 천장도 안 뚫린다 — 실측 2026-09-20.
                    // 뜨는 동안 조작이 없다는 뜻은 그대로다: 발사와 같은 틱에 걸린다.
                    incapacitationOnTrigger: IncapacitationKind.None,
                    // 밟는 순간에는 피해가 없다 — 아픈 것은 패드가 아니라 천장이다.
                    damage: 0f,
                    dropsMoneyBag: true,
                    consumedOnTrigger: false,
                    launchUpwardSpeed: _bounceLaunchSpeed,
                    launchStunWindowSeconds: _bounceCeilingWindowSeconds,
                    launchStunSeconds: _bounceStunSeconds,
                    // 박치기 피해 — 천장에 닿는 그 순간에만 실린다. 위가 뚫려 있으면(야외·뚫린 홀)
                    // 접촉을 못 찾고 창이 지나 기절도 피해도 없이 내려온다.
                    launchStunDamage: _bounceHitDamage,
                    incapacitationSeconds: _bounceTriggerStunSeconds),
                rearmSeconds: _bounceRearmSeconds,
                maxActivations: TrapUseLimit));
            TrapActivation = new TrapActivationRule(TrapPlacements, TrapCatalog, MoneyBag, Restraints);
        }

        // [테스트전용] 공급자 미배선이면 도둑 통과값 — 기존 검증 씬(로비 없는 단독 실행)을
        // 살리는 폴백이고, 공급자가 채워지는 순간 실측(Unassigned 거부 포함)으로 바뀐다.
        public bool TryGetRole(int actorId, out PlayerRole role)
        {
            if (RoleSource != null)
            {
                return RoleSource.TryGetRole(actorId, out role);
            }
            role = PlayerRole.Thief;
            return true;
        }
    }
}
