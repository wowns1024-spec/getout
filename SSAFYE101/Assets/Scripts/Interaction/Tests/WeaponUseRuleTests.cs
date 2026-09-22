using GetOut.Core;
using NUnit.Framework;

namespace GetOut.Interaction.Tests
{
    // 무기 사용 규칙 — 시작 허가(준비 시간·탄약·상태)와 명중 효과(면역·무효·수면 넉백 없음).
    public class WeaponUseRuleTests
    {
        private RestraintLedger _restraints;
        private MoneyBagLedger _moneyBag;
        private CarSeats _carSeats;
        private WeaponAmmoLedger _ammo;
        private WeaponUseRule _rule;

        private static readonly EquipmentItem Tranq = new EquipmentItem(1, EquipmentKind.TranquilizerGun, true);
        private static readonly EquipmentItem Taser = new EquipmentItem(2, EquipmentKind.TaserGun, true);
        private static readonly EquipmentItem Pan = new EquipmentItem(3, EquipmentKind.FryingPan, false);
        private static readonly EquipmentItem Crowbar = new EquipmentItem(4, EquipmentKind.Crowbar, false);

        [SetUp]
        public void SetUp()
        {
            _restraints = new RestraintLedger();
            _moneyBag = new MoneyBagLedger(_restraints, new MoneyBagSettings(0.5f, 3f));
            _carSeats = new CarSeats(new CarEscapeSettings(2f, 3f, 4));
            _ammo = new WeaponAmmoLedger(WeaponSettings.Default);
            _rule = new WeaponUseRule(_ammo, _restraints, _moneyBag, _carSeats, WeaponSettings.Default);
        }

        private static ActorSnapshot Actor(int id, PlayerRole role, float elapsed = 10f,
            IncapacitationKind state = IncapacitationKind.None) =>
            new ActorSnapshot(id, role, 0f, true, state, elapsed);

        [Test]
        public void 마취총은_6발이고_7발째는_NoAmmo다()
        {
            for (int i = 0; i < 6; i++)
            {
                Assert.That(_rule.TryBeginUse(Actor(1, PlayerRole.Homeowner), Tranq, now: i * 10f).Allowed, Is.True, $"{i + 1}발");
            }
            WeaponUseVerdict seventh = _rule.TryBeginUse(Actor(1, PlayerRole.Homeowner), Tranq, now: 100f);
            Assert.That(seventh.Allowed, Is.False);
            Assert.That(seventh.Reason, Is.EqualTo(WeaponUseDenyReason.NoAmmo));
        }

        [Test]
        public void 테이저건은_5발이다()
        {
            // 원문 388행은 3발이었다 — 집주인 체력이 도둑 수에 비례해 오르면서 5발로 올렸다
            // (사용자 확정 2026-09-21).
            for (int i = 0; i < 5; i++) _rule.TryBeginUse(Actor(2, PlayerRole.Thief), Taser, now: i * 10f);
            Assert.That(_rule.TryBeginUse(Actor(2, PlayerRole.Thief), Taser, now: 100f).Reason, Is.EqualTo(WeaponUseDenyReason.NoAmmo));
        }

        [Test]
        public void 탄약은_무기_인스턴스별이다_다른_마취총은_따로_6발()
        {
            EquipmentItem other = new EquipmentItem(9, EquipmentKind.TranquilizerGun, false);
            for (int i = 0; i < 6; i++) _rule.TryBeginUse(Actor(1, PlayerRole.Homeowner), Tranq, now: i * 10f);
            Assert.That(_rule.TryBeginUse(Actor(1, PlayerRole.Homeowner), other, now: 100f).Allowed, Is.True);
        }

        [Test]
        public void 근접_무기는_탄약이_없고_재사용_시간만_있다_프라이팬이_방망이보다_빠르다()
        {
            Assert.That(_rule.TryBeginUse(Actor(1, PlayerRole.Homeowner), Pan, now: 0f).Allowed, Is.True);
            Assert.That(_rule.TryBeginUse(Actor(1, PlayerRole.Homeowner), Pan, now: 0.1f).Reason, Is.EqualTo(WeaponUseDenyReason.Cooldown));
            Assert.That(_rule.TryBeginUse(Actor(1, PlayerRole.Homeowner), Pan, now: 0.4f).Allowed, Is.True, "프라이팬 0.35초");
            EquipmentItem bat = new EquipmentItem(7, EquipmentKind.BaseballBat, false);
            Assert.That(_rule.TryBeginUse(Actor(2, PlayerRole.Homeowner), bat, now: 0f).Allowed, Is.True);
            Assert.That(_rule.TryBeginUse(Actor(2, PlayerRole.Homeowner), bat, now: 0.9f).Reason, Is.EqualTo(WeaponUseDenyReason.Cooldown), "방망이 1.2초");
            Assert.That(_rule.TryBeginUse(Actor(2, PlayerRole.Homeowner), bat, now: 1.3f).Allowed, Is.True);
        }

        // "준비 시간에는 양측의 공격과 피해 판정을 비활성화한다" — 본게임의 준비 60초는 원문대로 막는다.
        //
        // 한때 여기를 열었다가 되돌렸다(2026-09-18). "시작 전에 조작을 익힐 자리"를 준비 시간에
        // 만들려 한 것인데, 그 시간에는 담장이 도둑을 집 밖에 붙들어 두어 서로 닿지도 않는다.
        // 연습 자리는 대기방(로비 축구장)이 맡고, 그쪽은 아래 연습장 스위치로 연다.
        [Test]
        public void 준비_시간에는_쏠_수_없다()
        {
            WeaponUseVerdict v = _rule.TryBeginUse(Actor(1, PlayerRole.Homeowner, elapsed: -30f), Tranq, now: 0f);

            Assert.That(v.Allowed, Is.False);
            Assert.That(v.Reason, Is.EqualTo(WeaponUseDenyReason.PreparationLocked));
            Assert.That(_ammo.Remaining(Tranq), Is.EqualTo(6), "막혔으니 탄약도 그대로다");
        }

        // <b>연습장(대기방)은 경기 전에도 쏠 수 있고 탄약이 줄지 않는다.</b>
        // 본게임과 같은 「경과 음수」를 쓰지만 스위치가 갈라 준다 — 그 둘을 한 신호로 묶었더니
        // 대기방을 열자 본게임 준비 시간까지 같이 열렸다(사용자 지적 2026-09-18).
        [Test]
        public void 연습장에서는_경기_전에도_쏠_수_있고_탄약은_안_줄어든다()
        {
            var practice = new WeaponUseRule(_ammo, _restraints, _moneyBag, _carSeats, WeaponSettings.Default,
                practiceRange: true);

            WeaponUseVerdict v = practice.TryBeginUse(Actor(1, PlayerRole.Homeowner, elapsed: -30f), Tranq, now: 0f);

            Assert.That(v.Allowed, Is.True, "연습장에서는 발사가 허가된다");
            // 연습으로 탄을 비우면 본게임을 빈손으로 시작한다 — 마취총은 6발뿐이다.
            Assert.That(_ammo.Remaining(Tranq), Is.EqualTo(6), "연습장 발사는 탄약을 쓰지 않는다");
        }

        // 쿨다운(연사 간격)은 연습장에서도 그대로다 — 탄이 안 줄어든다고 스팸까지 열리면 안 된다.
        [Test]
        public void 연습장에서도_연사_간격은_지킨다()
        {
            var practice = new WeaponUseRule(_ammo, _restraints, _moneyBag, _carSeats, WeaponSettings.Default,
                practiceRange: true);

            Assert.That(practice.TryBeginUse(Actor(1, PlayerRole.Homeowner, elapsed: -30f), Tranq, now: 0f).Allowed, Is.True);
            Assert.That(practice.TryBeginUse(Actor(1, PlayerRole.Homeowner, elapsed: -30f), Tranq, now: 0.1f).Reason,
                Is.EqualTo(WeaponUseDenyReason.Cooldown));
        }

        [Test]
        public void 수면_기절_속박_중엔_공격할_수_없다()
        {
            Assert.That(_rule.TryBeginUse(Actor(1, PlayerRole.Homeowner, state: IncapacitationKind.Asleep), Tranq, 0f).Reason,
                Is.EqualTo(WeaponUseDenyReason.ActorIncapacitated));
            _restraints.Restrain(3);
            Assert.That(_rule.TryBeginUse(Actor(3, PlayerRole.Thief), Taser, 0f).Reason, Is.EqualTo(WeaponUseDenyReason.ActorRestrained));
        }

        [Test]
        public void 탑승_중엔_공격할_수_없다()
        {
            Assert.That(_carSeats.TryBoard(Actor(8, PlayerRole.Thief, elapsed: 330f)).Allowed, Is.True);
            Assert.That(_rule.TryBeginUse(Actor(8, PlayerRole.Thief), Taser, 0f).Reason, Is.EqualTo(WeaponUseDenyReason.AboardCar));
        }

        [Test]
        public void 무기가_아니면_NoWeapon()
        {
            Assert.That(_rule.TryBeginUse(Actor(1, PlayerRole.Thief), Crowbar, 0f).Reason, Is.EqualTo(WeaponUseDenyReason.NoWeapon));
        }

        [Test]
        public void 묶인_도둑은_피해_넉백_상태이상에_면역이다()
        {
            _restraints.Restrain(5);
            Assert.That(_rule.ResolveHit(EquipmentKind.FryingPan, PlayerRole.Homeowner, 5, PlayerRole.Thief, IncapacitationKind.None, false).BlockReason,
                Is.EqualTo(WeaponHitBlockReason.VictimRestrained));
            Assert.That(_rule.ResolveHit(EquipmentKind.TranquilizerGun, PlayerRole.Homeowner, 5, PlayerRole.Thief, IncapacitationKind.None, false).Applies, Is.False);
        }

        [Test]
        public void 마취총은_도둑을_5초_재우고_돈보따리를_떨어뜨린다()
        {
            WeaponHitEffect e = _rule.ResolveHit(EquipmentKind.TranquilizerGun, PlayerRole.Homeowner, 5, PlayerRole.Thief, IncapacitationKind.None, false);
            Assert.That(e.Applies, Is.True);
            Assert.That(e.Incapacitation, Is.EqualTo(IncapacitationKind.Asleep));
            Assert.That(e.IncapacitationSeconds, Is.EqualTo(5f));
            Assert.That(e.MoneyBagDrop, Is.EqualTo(MoneyBagDropCause.Asleep));
            Assert.That(e.Damage, Is.Zero);
        }

        [Test]
        public void 테이저건은_누구에게나_3초_행동_불가와_돈보따리_드롭이다()
        {
            WeaponHitEffect toOwner = _rule.ResolveHit(EquipmentKind.TaserGun, PlayerRole.Thief, 1, PlayerRole.Homeowner, IncapacitationKind.None, false);
            WeaponHitEffect toThief = _rule.ResolveHit(EquipmentKind.TaserGun, PlayerRole.Thief, 6, PlayerRole.Thief, IncapacitationKind.None, false);
            Assert.That(toOwner.Incapacitation, Is.EqualTo(IncapacitationKind.Disabled));
            Assert.That(toThief.Incapacitation, Is.EqualTo(IncapacitationKind.Disabled));
            Assert.That(toOwner.IncapacitationSeconds, Is.EqualTo(3f));
            Assert.That(toThief.MoneyBagDrop, Is.EqualTo(MoneyBagDropCause.Tasered));
        }

        [Test]
        public void 마취총이_집주인에게_맞으면_규칙_미정이라_효과를_주지_않는다()
        {
            WeaponHitEffect e = _rule.ResolveHit(EquipmentKind.TranquilizerGun, PlayerRole.Thief, 1, PlayerRole.Homeowner, IncapacitationKind.None, false);
            Assert.That(e.Applies, Is.False);
            Assert.That(e.BlockReason, Is.EqualTo(WeaponHitBlockReason.UndecidedRule));
        }

        // 방망이는 「한 방」이다 — 피해가 크고 재사용이 길고 넉백이 크다(사용자 확정 2026-09-09).
        // 큰 넉백은 집주인이 도둑을 자기 함정 쪽으로 밀어내라고 준 것이라, 팬보다 작아지면 설계가 뒤집힌다.
        [Test]
        public void 방망이는_팬보다_넉백이_크다_한_방_무기다()
        {
            WeaponSettings settings = WeaponSettings.Default;
            Assert.That(settings.KnockbackFor(EquipmentKind.BaseballBat),
                Is.GreaterThan(settings.KnockbackFor(EquipmentKind.FryingPan)), "방망이 넉백이 더 커야 한다");
            Assert.That(settings.BaseballBatReuseSeconds,
                Is.GreaterThan(settings.FryingPanReuseSeconds), "방망이 재사용이 더 길어야 한다");
            Assert.That(settings.BaseballBatDamage,
                Is.GreaterThan(settings.FryingPanDamage), "방망이 피해가 더 커야 한다");
        }

        [Test]
        public void 근접은_도둑끼리도_유효하고_집주인이_치면_피해와_넉백이다()
        {
            Assert.That(_rule.ResolveHit(EquipmentKind.BaseballBat, PlayerRole.Thief, 6, PlayerRole.Thief, IncapacitationKind.None, false).Applies,
                Is.True, "도둑 간 근접 유효(사용자 확정 09-04)");
            WeaponHitEffect e = _rule.ResolveHit(EquipmentKind.BaseballBat, PlayerRole.Homeowner, 6, PlayerRole.Thief, IncapacitationKind.None, false);
            Assert.That(e.Applies, Is.True);
            Assert.That(e.Damage, Is.EqualTo(WeaponSettings.Default.BaseballBatDamage));
            Assert.That(e.KnockbackMeters, Is.EqualTo(WeaponSettings.Default.BaseballBatKnockbackMeters));
            Assert.That(e.MoneyBagDrop, Is.Null, "근접 피격은 기절하지 않는 한 돈보따리를 떨어뜨리지 않는다(137행)");
        }

        [Test]
        public void 수면_중이거나_탑승_중인_피해자는_근접_피해만_받고_넉백은_없다()
        {
            Assert.That(_rule.ResolveHit(EquipmentKind.FryingPan, PlayerRole.Homeowner, 6, PlayerRole.Thief, IncapacitationKind.Asleep, false).KnockbackMeters, Is.Zero);
            WeaponHitEffect aboard = _rule.ResolveHit(EquipmentKind.FryingPan, PlayerRole.Homeowner, 6, PlayerRole.Thief, IncapacitationKind.None, true);
            Assert.That(aboard.KnockbackMeters, Is.Zero);
            Assert.That(aboard.Damage, Is.GreaterThan(0f));
        }

        [Test]
        public void 도둑이_집주인을_근접으로_치는_것은_유효하다()
        {
            Assert.That(_rule.ResolveHit(EquipmentKind.FryingPan, PlayerRole.Thief, 1, PlayerRole.Homeowner, IncapacitationKind.None, false).Applies, Is.True);
        }

        // 정적 명중 효과(클라이언트 십자선이 장부 없이 돌리는 형태)는 인스턴스 판정과 같은 답을 낸다.
        [Test]
        public void ResolveHit_Static_MatchesInstance()
        {
            const int victim = 7;
            WeaponSettings settings = WeaponSettings.Default;
            EquipmentKind[] weapons = { EquipmentKind.TaserGun, EquipmentKind.TranquilizerGun, EquipmentKind.FryingPan, EquipmentKind.BaseballBat, EquipmentKind.Crowbar };
            PlayerRole[] roles = { PlayerRole.Thief, PlayerRole.Homeowner };
            IncapacitationKind[] states = { IncapacitationKind.None, IncapacitationKind.Asleep };
            foreach (bool restrained in new[] { false, true })
            {
                if (restrained) { _restraints.Restrain(victim, 1); } else { _restraints.Release(victim); }
                foreach (EquipmentKind weapon in weapons)
                foreach (PlayerRole attacker in roles)
                foreach (PlayerRole victimRole in roles)
                foreach (IncapacitationKind state in states)
                foreach (bool aboard in new[] { false, true })
                {
                    WeaponHitEffect expected = _rule.ResolveHit(weapon, attacker, victim, victimRole, state, aboard);
                    WeaponHitEffect actual = WeaponUseRule.ResolveHit(in settings, weapon, attacker, victimRole, state, aboard, restrained);
                    Assert.AreEqual(expected.Applies, actual.Applies, $"{weapon}/{attacker}->{victimRole}/{state}/aboard={aboard}/restrained={restrained}");
                    Assert.AreEqual(expected.BlockReason, actual.BlockReason);
                    Assert.AreEqual(expected.Damage, actual.Damage);
                    Assert.AreEqual(expected.KnockbackMeters, actual.KnockbackMeters);
                    Assert.AreEqual(expected.Incapacitation, actual.Incapacitation);
                }
            }
        }

        // 십자선 규칙: 속박된 도둑은 몸에 닿아도 효과가 없다(빨강), 테이저는 누구나, 마취총은 도둑만.
        [Test]
        public void ResolveHit_Static_CrosshairRules()
        {
            WeaponSettings settings = WeaponSettings.Default;
            Assert.IsFalse(WeaponUseRule.ResolveHit(in settings, EquipmentKind.TaserGun, PlayerRole.Thief, PlayerRole.Thief, IncapacitationKind.None, false, victimRestrained: true).Applies);
            Assert.IsTrue(WeaponUseRule.ResolveHit(in settings, EquipmentKind.TaserGun, PlayerRole.Thief, PlayerRole.Homeowner, IncapacitationKind.None, false, false).Applies);
            Assert.IsTrue(WeaponUseRule.ResolveHit(in settings, EquipmentKind.TaserGun, PlayerRole.Thief, PlayerRole.Thief, IncapacitationKind.None, false, false).Applies);
            Assert.IsTrue(WeaponUseRule.ResolveHit(in settings, EquipmentKind.TranquilizerGun, PlayerRole.Homeowner, PlayerRole.Thief, IncapacitationKind.None, false, false).Applies);
            Assert.IsFalse(WeaponUseRule.ResolveHit(in settings, EquipmentKind.TranquilizerGun, PlayerRole.Thief, PlayerRole.Homeowner, IncapacitationKind.None, false, false).Applies);
        }
    }
}
