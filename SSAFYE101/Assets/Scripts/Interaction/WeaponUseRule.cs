using GetOut.Core;

namespace GetOut.Interaction
{
    // 명중이 피해자에게 일으키는 것. Applies가 거짓이면 아무 효과도 없다(면역·무효 적중).
    // 실제 적용(체력·상태이상)은 Player의 IDamageable이 하고, 여기서는 "무엇을 얼마나"만 정한다.
    public readonly struct WeaponHitEffect
    {
        public readonly bool Applies;
        public readonly WeaponHitBlockReason BlockReason;
        public readonly float Damage;
        public readonly float KnockbackMeters;
        public readonly IncapacitationKind Incapacitation;
        public readonly float IncapacitationSeconds;
        public readonly MoneyBagDropCause? MoneyBagDrop; // 값이 있으면 운반 중이던 돈보따리를 즉시 떨어뜨린다

        private WeaponHitEffect(bool applies, WeaponHitBlockReason blockReason, float damage, float knockbackMeters,
            IncapacitationKind incapacitation, float incapacitationSeconds, MoneyBagDropCause? moneyBagDrop)
        {
            Applies = applies;
            BlockReason = blockReason;
            Damage = damage;
            KnockbackMeters = knockbackMeters;
            Incapacitation = incapacitation;
            IncapacitationSeconds = incapacitationSeconds;
            MoneyBagDrop = moneyBagDrop;
        }

        public static WeaponHitEffect Blocked(WeaponHitBlockReason reason) =>
            new WeaponHitEffect(false, reason, 0f, 0f, IncapacitationKind.None, 0f, null);

        public static WeaponHitEffect Melee(float damage, float knockbackMeters) =>
            new WeaponHitEffect(true, WeaponHitBlockReason.None, damage, knockbackMeters, IncapacitationKind.None, 0f, null);

        public static WeaponHitEffect Status(IncapacitationKind kind, float seconds, MoneyBagDropCause drop) =>
            new WeaponHitEffect(true, WeaponHitBlockReason.None, 0f, 0f, kind, seconds, drop);
    }

    public enum WeaponHitBlockReason
    {
        None = 0,
        VictimRestrained,     // 234행: 묶인 도둑은 추가 피해·넉백·행동 불가·수면에 면역
        FriendlyMelee,        // (미사용) 도둑 간 근접 무효 — 09-04 사용자 결정으로 유효 처리. 값은 append 규칙으로 보존
        UndecidedRule,        // 384행: 맵 마취총이 집주인에게 적중했을 때의 규칙은 미정 — 임의 확정 금지
    }

    public readonly struct WeaponUseVerdict
    {
        public readonly bool Allowed;
        public readonly WeaponUseDenyReason Reason;

        private WeaponUseVerdict(bool allowed, WeaponUseDenyReason reason)
        {
            Allowed = allowed;
            Reason = reason;
        }

        public static WeaponUseVerdict Allow() => new WeaponUseVerdict(true, WeaponUseDenyReason.None);
        public static WeaponUseVerdict Deny(WeaponUseDenyReason reason) => new WeaponUseVerdict(false, reason);
    }

    // 무기 사용 규칙 — 발사·휘두르기의 시작 허가와 명중 효과. 명중 판정(광선·부채꼴)은 어댑터가
    // 물리로 하고, 이 클래스는 "쏴도 되는가"와 "맞으면 무엇이 일어나는가"만 답한다.
    //
    // 담당 공백을 Interaction이 맡기로 함(사용자 결정 2026-09-04). 투사체를 눈으로 보이게 하라는
    // 391행은 어댑터의 즉발 광선으로 시작하고(MVP), 실물 투사체는 후속이다.
    public sealed class WeaponUseRule
    {
        private readonly WeaponAmmoLedger _ammo;
        private readonly RestraintLedger _restraints;
        private readonly MoneyBagLedger _moneyBag;
        private readonly CarSeats _carSeats;
        private readonly WeaponSettings _settings;

        /// <param name="practiceRange">
        /// <b>연습장인가.</b> 참이면 경기 전(경과 음수)에도 쏠 수 있고 <b>탄약이 줄지 않는다</b> —
        /// 대기방(로비 축구장)이 그 자리다.
        ///
        /// 거짓이면 원문 그대로 막는다: "준비 시간에는 양측의 공격과 피해 판정을 비활성화한다".
        /// <b>본게임의 준비 60초는 이쪽이다</b> — 담장으로 갈려 서로 닿지도 않는 시간에 무한사격을
        /// 열어 둘 이유가 없다(사용자 지적 2026-09-18).
        ///
        /// 예전에는 이 둘을 「경과가 음수인가」 하나로 갈랐다. 그래서 대기방을 열었더니 본게임
        /// 준비 시간까지 같이 열렸다. 자리가 다르면 신호도 달라야 한다.
        /// </param>
        public WeaponUseRule(WeaponAmmoLedger ammo, RestraintLedger restraints, MoneyBagLedger moneyBag, CarSeats carSeats, in WeaponSettings settings, bool practiceRange = false)
        {
            _practiceRange = practiceRange;
            _ammo = ammo ?? throw new System.ArgumentNullException(nameof(ammo));
            _restraints = restraints ?? throw new System.ArgumentNullException(nameof(restraints));
            _moneyBag = moneyBag ?? throw new System.ArgumentNullException(nameof(moneyBag));
            _carSeats = carSeats ?? throw new System.ArgumentNullException(nameof(carSeats));
            _settings = settings;
        }

        private readonly bool _practiceRange;

        public WeaponSettings Settings => _settings;

        public static bool IsWeapon(EquipmentKind kind)
        {
            switch (kind)
            {
                case EquipmentKind.TranquilizerGun:
                case EquipmentKind.TaserGun:
                case EquipmentKind.FryingPan:
                case EquipmentKind.BaseballBat:
                    return true;
                default:
                    return false;
            }
        }

        public static bool IsRanged(EquipmentKind kind) =>
            kind == EquipmentKind.TranquilizerGun || kind == EquipmentKind.TaserGun;

        // 시작 허가. 허가되면 탄약을 그 자리에서 소모하고 재사용 시각을 찍는다(392행) —
        // 빗나가도 돌려주지 않으므로 어댑터는 이 뒤에 명중 판정만 한다.
        public WeaponUseVerdict TryBeginUse(in ActorSnapshot attacker, in EquipmentItem weapon, float now)
        {
            if (!IsWeapon(weapon.Kind))
            {
                return WeaponUseVerdict.Deny(WeaponUseDenyReason.NoWeapon);
            }
            // "준비 시간에는 양측의 공격과 피해 판정을 비활성화한다" — 본게임 경과가 음수면 준비 시간.
            //
            // ★ <b>쏘는 것은 연다</b>(팀 요청 2026-09-18 — 시작 전에 조작을 익힐 자리가 없었다).
            //   원문이 막는 것 둘 중 <b>피해 판정은 그대로 막고</b> 공격 동작만 푼다. 맞아도 아무 일이
            //   일어나지 않는 것은 명중 적용부가 지킨다(InteractionInputRelay.PreparationBlocksHit).
            //
            // ⚠️ <b>탄약도 안 줄인다.</b> 마취총 6발·테이저 3발이라 연습으로 비우면 본게임을 빈손으로
            //   시작한다 — 연습할 자리를 만들려다 경기를 망치는 셈이다. 쿨다운(연사 간격)은 그대로
            //   적용해 스팸은 막는다.
            // 경기 전(경과 음수)에 쏠 수 있는 것은 <b>연습장뿐</b>이다. 본게임의 준비 60초는 원문대로 막는다.
            bool preparation = attacker.MatchElapsedSeconds < 0f;
            if (preparation && !_practiceRange)
            {
                return WeaponUseVerdict.Deny(WeaponUseDenyReason.PreparationLocked);
            }
            if (attacker.IsIncapacitated)
            {
                return WeaponUseVerdict.Deny(WeaponUseDenyReason.ActorIncapacitated);
            }
            if (_restraints.IsRestrained(attacker.ActorId))
            {
                return WeaponUseVerdict.Deny(WeaponUseDenyReason.ActorRestrained);
            }
            // "돈보따리를 든 캐릭터는 … 무기로 공격하거나 일반 장비를 사용할 수 없다"(131행)
            if (_moneyBag.CarrierId == attacker.ActorId)
            {
                return WeaponUseVerdict.Deny(WeaponUseDenyReason.CarryingMoneyBag);
            }
            // "탑승한 도둑은 무기로 공격하거나 일반 장비를 사용할 수 없지만 … 하차할 수 있다"(165행)
            if (_carSeats.IsAboard(attacker.ActorId))
            {
                return WeaponUseVerdict.Deny(WeaponUseDenyReason.AboardCar);
            }
            if (_ammo.IsOnCooldown(attacker.ActorId, weapon.Kind, now))
            {
                return WeaponUseVerdict.Deny(WeaponUseDenyReason.Cooldown);
            }
            // 준비 시간에는 탄을 쓰지 않는다 — 위 주석. 쿨다운만 찍고 나간다.
            if (preparation)
            {
                _ammo.MarkUsed(attacker.ActorId, now);
                return WeaponUseVerdict.Allow();
            }
            if (!_ammo.TryConsume(in weapon))
            {
                return WeaponUseVerdict.Deny(WeaponUseDenyReason.NoAmmo);
            }
            _ammo.MarkUsed(attacker.ActorId, now);
            return WeaponUseVerdict.Allow();
        }

        // 명중 효과. 피해자 사실(역할·상태·탑승)은 어댑터가 장부에서 읽어 넘기고, 속박은 여기서 장부를 본다.
        public WeaponHitEffect ResolveHit(
            EquipmentKind weapon, PlayerRole attackerRole, int victimActorId, PlayerRole victimRole,
            IncapacitationKind victimState, bool victimAboardCar)
        {
            return ResolveHit(in _settings, weapon, attackerRole, victimRole, victimState, victimAboardCar,
                _restraints.IsRestrained(victimActorId));
        }

        // 명중 효과의 순수 형태 — 장부 없이 사실만 받는다. 클라이언트 십자선(AimState)이 복제 상태로 같은 판정을
        // 돌리는 입구다(설치 미리보기의 JudgeSite 정적화와 같은 문법). Host 인스턴스 판정은 이것에 위임한다.
        public static WeaponHitEffect ResolveHit(
            in WeaponSettings settings, EquipmentKind weapon, PlayerRole attackerRole, PlayerRole victimRole,
            IncapacitationKind victimState, bool victimAboardCar, bool victimRestrained)
        {
            // "케이블타이에 묶인 도둑은 추가 피해, 넉백, 테이저건 행동 불가, 마취총 수면 효과에 면역이다."
            if (victimRestrained)
            {
                return WeaponHitEffect.Blocked(WeaponHitBlockReason.VictimRestrained);
            }
            switch (weapon)
            {
                case EquipmentKind.TaserGun:
                    // 379행: 집주인뿐 아니라 다른 도둑에게도 적중. 138행: 맞으면 돈보따리 즉시 드롭.
                    return WeaponHitEffect.Status(IncapacitationKind.Disabled, settings.DisableSeconds, MoneyBagDropCause.Tasered);
                case EquipmentKind.TranquilizerGun:
                    // 384행: 마취총이 집주인에게 적중했을 때의 규칙은 미정 — 임의 확정 금지. 탄약은 이미 소모됐다.
                    if (victimRole == PlayerRole.Homeowner)
                    {
                        return WeaponHitEffect.Blocked(WeaponHitBlockReason.UndecidedRule);
                    }
                    return WeaponHitEffect.Status(IncapacitationKind.Asleep, settings.SleepSeconds, MoneyBagDropCause.Asleep);
                case EquipmentKind.FryingPan:
                case EquipmentKind.BaseballBat:
                    // 도둑 간 근접 적중도 유효(사용자 확정 2026-09-04 — GAME_RULES 383행 "도둑 간 적중은 무효"는 개정 대상).
                    float damage = weapon == EquipmentKind.FryingPan ? settings.FryingPanDamage : settings.BaseballBatDamage;
                    // 372행: 수면 중 근접 피격은 피해만, 넉백 없음. 169행: 탑승 중엔 좌석에서 밀리지 않는다.
                    bool noKnockback = victimState == IncapacitationKind.Asleep || victimAboardCar;
                    return WeaponHitEffect.Melee(damage, noKnockback ? 0f : settings.KnockbackFor(weapon));
                default:
                    return WeaponHitEffect.Blocked(WeaponHitBlockReason.None);
            }
        }
    }
}
