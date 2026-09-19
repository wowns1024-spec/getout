using System;
using GetOut.Core;

namespace GetOut.Interaction
{
    // 함정이 발동했을 때 무엇을 하는가 — 함정 정의의 효과 축.
    //
    // 축을 값으로 분리해 두는 이유: 후속 함정(바닥 붕괴·스파이크 등)이 들어올 때
    // 발동 판정 코어를 고치는 대신 이 값들의 조합만 바뀌게 하기 위해서다.
    // 효과를 실제로 적용하는 것(이동속도 감소·비명 재생)은 각각 Player·Sound 층의
    // 일이고, 이 struct는 "무엇을 적용해야 하는가"만 싣는다.
    public readonly struct TrapEffect : IRuleSettings
    {
        // 발동 시 소리로 위치 정보를 만드는가. "함정 발동 위치는 UI 마커, 방향, 거리로
        // 표시하지 않고 도둑의 비명과 공간 음향으로만 전달한다" — 가청 반경 수치는
        // 아직 확정된 규칙이 없어 Sound 층 몫으로 남긴다.
        public readonly bool AlertsOnTrigger;

        // 이동 축. 1이면 둔화 없음. 레고 함정은 "이동속도를 3초 동안 30% 감소"이므로 0.7.
        // "이동속도 감소는 중첩되지 않으며 다시 적용되면 지속시간만 갱신한다" — 중첩
        // 처리는 효과를 적용하는 층의 일이고, 정의는 값만 공급한다.
        public readonly float MoveSpeedMultiplier;
        public readonly float EffectSeconds;

        // 행동 축. 레고는 "직접 피해나 완전 기절은 주지 않는다"라 None.
        public readonly IncapacitationKind IncapacitationOnTrigger;

        // 행동 불가가 몇 초인가. <b>이동 축과 지속 시간을 나눠 쓴다.</b> 둘이 한 값을 쓰면
        // "3초 둔화 + 0.1초 흠칫"처럼 길이가 다른 조합을 적을 수 없다 — 레고가 정확히 그
        // 모양이다(둔화 3초는 규칙이 정한 값이고, 부딪힌 순간의 저항은 그것과 무관하다).
        // 적지 않으면 EffectSeconds 를 그대로 쓴다(밀가루가 그 경우다).
        public readonly float IncapacitationSeconds;

        // 피해 축. 레고는 0.
        public readonly float Damage;

        // "돈보따리를 든 도둑이 집주인이 설치한 함정에 걸리면 기절 여부와 관계없이
        //  돈보따리를 즉시 떨어뜨린다" — 함정 공통 성질이지만 종류별로 끌 수 있게 값으로 둔다.
        public readonly bool DropsMoneyBag;

        // 발동해도 남는가. 팀 결정(2026-09-04): 함정은 발동 시 소모되지 않고 은닉만 풀린다 —
        // GAME_RULES 289·305행("발동하면 즉시 소모")은 개정 대상. 값으로 남겨 종류별로 되돌릴 수 있다.
        public readonly bool ConsumedOnTrigger;

        // 넉백 축. 0이면 밀려나지 않는다. "밟으면 일정거리 밀려나가는" 계열(바나나)의 자리 —
        // 정의는 거리와 방향을 공급하고, 실제 밀어내는 이동은 효과를 적용하는 층의 일이다.
        public readonly float KnockbackDistanceMeters;

        // 어디에서 밀어내는가. 기본값은 바나나의 방식(피해자 진행 방향 반대)이라
        // 기존 정의는 이 값을 적지 않아도 동작이 같다.
        public readonly TrapKnockbackOrigin KnockbackOrigin;

        // 돈보따리를 어디에 떨어뜨리는가. DropsMoneyBag이 거짓이면 쓰이지 않는다.
        // 좌표는 어댑터가 내고 여기서는 자리만 고른다 — 코어는 월드를 모른다.
        public readonly TrapMoneyBagDropSpot MoneyBagDropSpot;

        // 발사 축(바운스 패드). 0이면 쏘지 않는다. 값은 Player가 수직 초기 속도(m/s)로 읽는다 —
        // 넉백과 다른 통로(IDamageable.ApplyLaunch)인 이유는 넉백이 지수 감쇠라 포물선이 안 나오기 때문이다.
        // 기절·수면·행동 불가 중인 대상에게는 Player가 버린다(넉백 면역 목록과 같다).
        public readonly float LaunchUpwardSpeed;

        // 발사 뒤 <b>천장에 닿았을 때</b> 몇 초 동안 행동 불가를 거는가(사용자 확정 2026-09-17: 천장 박치기).
        // 발동 축(IncapacitationOnTrigger)과 다른 시각에 거는 이유: 발동 틱에 걸면 Player가 "행동 불가 중 발사"로
        // 보고 버린다. 천장이 없으면(야외·뚫린 홀) 기절 없이 그냥 내려온다. 기절이 <b>공중에서</b> 걸려 낙하 중
        // 조작이 없다 — 상태 규칙이 이미 그렇다(기절은 이동 차단).
        //
        // LaunchStunWindowSeconds 는 발사 뒤 천장 접촉을 기다리는 최대 시간 — 올라갔다 내려오는 시간보다 길게
        // 잡는다. 지나면 접촉 감시를 그만둔다(착지 뒤 낮은 문턱을 지나며 "천장"에 닿는 오판을 막는다).
        public readonly float LaunchStunWindowSeconds;
        public readonly float LaunchStunSeconds;

        /// <summary>
        /// 천장에 부딪히는 <b>그 순간</b>의 피해. 0 이면 없다.
        ///
        /// <para>
        /// <b><see cref="Damage"/> 와 다른 축이다.</b> 저쪽은 밟는(맞는) 순간이고 이쪽은 박치기다 —
        /// 바운스 패드는 아픈 것이 <b>천장</b>이지 패드가 아니다. 그래서 위가 뚫려 있으면
        /// (야외·뚫린 홀) 아무 피해도 없어야 한다(사용자 확정 2026-09-18).
        /// </para>
        ///
        /// <para>
        /// 그 조건은 이미 구현돼 있다 — 천장 접촉을 못 찾고 창이 지나면 기절도 자국도 없이 내려온다
        /// (NetworkPlacedTrapAuthority 의 감시 목록). 이 값은 <b>그 기절과 같은 자리</b>에서 실린다.
        /// </para>
        /// </summary>
        public readonly float LaunchStunDamage;

        public bool Launches => LaunchUpwardSpeed > 0f;

        // 생성자를 거쳤으면 항상 참 (중립 배수 1도 0보다 크다) — default 우회 탐지용.
        public bool IsInitialized => MoveSpeedMultiplier > 0f;

        // 넉백·시야 차단은 중립값이 0(없음)이라 기본 인자로 둔다 — 배수 0이 위험한
        // 이동 축과 달리, 채워지지 않아도 조용히 최강이 되는 길이 없다.
        public TrapEffect(
            bool alertsOnTrigger,
            float moveSpeedMultiplier,
            float effectSeconds,
            IncapacitationKind incapacitationOnTrigger,
            float damage,
            bool dropsMoneyBag,
            bool consumedOnTrigger,
            float knockbackDistanceMeters = 0f,
            TrapKnockbackOrigin knockbackOrigin = TrapKnockbackOrigin.VictimMotion,
            TrapMoneyBagDropSpot moneyBagDropSpot = TrapMoneyBagDropSpot.VictimFeet,
            float incapacitationSeconds = 0f,
            float launchUpwardSpeed = 0f,
            float launchStunWindowSeconds = 0f,
            float launchStunSeconds = 0f,
            float launchStunDamage = 0f)
        {
            if (launchStunDamage < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(launchStunDamage), "박치기 피해는 음수일 수 없다 (0 = 없음).");
            }
            if (launchUpwardSpeed < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(launchUpwardSpeed), "발사 속도는 음수일 수 없다 (0 = 쏘지 않음).");
            }
            if (launchStunWindowSeconds < 0f || launchStunSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(launchStunSeconds), "천장 접촉 대기 시간·행동 불가 길이는 음수일 수 없다.");
            }
            // 이 검사가 없으면 default(TrapEffect)의 배수 0이 "완전 이동 불가 함정"으로 읽힌다.
            // 중립값은 1(둔화 없음)이지 0이 아니므로, 채워지지 않은 효과 블록이 조용히
            // 최강 함정이 되는 길을 막는다.
            if (moveSpeedMultiplier <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(moveSpeedMultiplier), "이동속도 배수는 0보다 커야 한다 (1 = 둔화 없음).");
            }
            if (effectSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(effectSeconds), "효과 지속 시간은 음수일 수 없다.");
            }
            if (damage < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(damage), "피해량은 음수일 수 없다.");
            }
            if (knockbackDistanceMeters < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(knockbackDistanceMeters), "넉백 거리는 음수일 수 없다 (0 = 넉백 없음).");
            }
            if (incapacitationSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(incapacitationSeconds), "행동 불가 시간은 음수일 수 없다 (0 = 이동 축과 같은 길이).");
            }

            AlertsOnTrigger = alertsOnTrigger;
            MoveSpeedMultiplier = moveSpeedMultiplier;
            EffectSeconds = effectSeconds;
            IncapacitationOnTrigger = incapacitationOnTrigger;
            IncapacitationSeconds = incapacitationSeconds > 0f ? incapacitationSeconds : effectSeconds;
            Damage = damage;
            DropsMoneyBag = dropsMoneyBag;
            ConsumedOnTrigger = consumedOnTrigger;
            KnockbackDistanceMeters = knockbackDistanceMeters;
            KnockbackOrigin = knockbackOrigin;
            MoneyBagDropSpot = moneyBagDropSpot;
            LaunchUpwardSpeed = launchUpwardSpeed;
            LaunchStunWindowSeconds = launchStunWindowSeconds;
            LaunchStunSeconds = launchStunSeconds;
            LaunchStunDamage = launchStunDamage;
        }
    }
}
