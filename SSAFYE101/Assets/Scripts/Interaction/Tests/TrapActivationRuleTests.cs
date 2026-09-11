using System;
using NUnit.Framework;
using GetOut.Core;

namespace GetOut.Interaction.Tests
{
    // GAME_RULES 함정 운용 절의 발동 판정 단위 검증.
    public class TrapActivationRuleTests
    {
        private const int Homeowner = 1;
        private const int ThiefA = 2;
        private const int ThiefB = 3;

        private TrapPlacementLedger _placements;
        private TrapCatalog _catalog;
        private RestraintLedger _restraints;
        private MoneyBagLedger _moneyBag;
        private TrapActivationRule _rule;

        // 레고 원문 값: 이동속도 30% 감소 3초, 직접 피해·기절 없음, 돈보따리 드롭, 발동 시 소모.
        private static TrapEffect LegoEffect() =>
            new TrapEffect(true, 0.7f, 3f, IncapacitationKind.None, 0f, true, true);

        private static TrapDefinition LegoDefinition() =>
            new TrapDefinition(TrapKind.Lego, 1f, TrapSurfaceKind.Floor, 1f, LegoEffect());

        // 슬라임 값: 체류형이라 소모되지 않고 돈보따리도 떨어뜨리지 않는다.
        private static TrapEffect SlimeEffect() =>
            new TrapEffect(true, 0.5f, 1.5f, IncapacitationKind.None, 0f, false, false);

        // 두 국면의 값이 같은 첫 사례 — "위에 있는 동안 둔화"가 뒤 국면으로 성립한다.
        private static TrapDefinition SlimeDefinition() =>
            new TrapDefinition(TrapKind.Slime, 1f, TrapSurfaceKind.Floor, 1f, SlimeEffect(), SlimeEffect());

        [SetUp]
        public void SetUp()
        {
            _placements = new TrapPlacementLedger(6);
            _catalog = new TrapCatalog();
            _catalog.Register(LegoDefinition());
            _restraints = new RestraintLedger();
            _moneyBag = new MoneyBagLedger(_restraints, new MoneyBagSettings(0.5f, 3f));
            _rule = new TrapActivationRule(_placements, _catalog, _moneyBag);
        }

        private static ActorSnapshot Actor(int id, PlayerRole role) =>
            new ActorSnapshot(id, role, 0f, true, IncapacitationKind.None, 100f);

        private int PlaceArmedLego()
        {
            int id = _placements.Place(Homeowner, TrapKind.Lego, 0);
            _placements.MarkArmed(id);
            return id;
        }

        private static ActorSnapshot ActorAt(int id, PlayerRole role, float matchElapsedSeconds) =>
            new ActorSnapshot(id, role, 0f, true, IncapacitationKind.None, matchElapsedSeconds);

        // "준비 시간에는 양측의 공격과 피해 판정을 비활성화한다" — 도둑 문 잠금과 같은 맥락(사용자 확정 2026-09-07).
        [Test]
        public void 준비_시간에는_도둑이_밟아도_발동하지_않고_소모되지_않는다()
        {
            int id = PlaceArmedLego();

            TrapActivationResult result = _rule.TryTrigger(id, ActorAt(ThiefA, PlayerRole.Thief, -30f));

            Assert.That(result.Triggered, Is.False);
            Assert.That(result.Reason, Is.EqualTo(TrapActivationDenyReason.PreparationLocked));
            Assert.That(_placements.TryGet(id, out _), Is.True);
        }

        [Test]
        public void 본게임_시작_정각부터_발동한다()
        {
            int id = PlaceArmedLego();

            Assert.That(_rule.TryTrigger(id, ActorAt(ThiefA, PlayerRole.Thief, 0f)).Triggered, Is.True);
            Assert.That(_placements.TryGet(id, out _), Is.False);
        }

        [Test]
        public void 발동_활성_함정에_도둑이_겹치면_소모되고_효과를_돌려준다()
        {
            int id = PlaceArmedLego();

            TrapActivationResult result = _rule.TryTrigger(id, Actor(ThiefA, PlayerRole.Thief));

            Assert.That(result.Triggered, Is.True);
            Assert.That(result.Effect.MoveSpeedMultiplier, Is.EqualTo(0.7f));
            Assert.That(result.Effect.EffectSeconds, Is.EqualTo(3f));
            // "발동한 함정은 소모된다" — 장부에서 사라진다
            Assert.That(_placements.TryGet(id, out _), Is.False);
        }

        [Test]
        public void 발동_준비_중이면_무시된다()
        {
            int id = _placements.Place(Homeowner, TrapKind.Lego, 0); // MarkArmed 없이 Arming 상태

            TrapActivationResult result = _rule.TryTrigger(id, Actor(ThiefA, PlayerRole.Thief));

            Assert.That(result.Triggered, Is.False);
            Assert.That(result.Reason, Is.EqualTo(TrapActivationDenyReason.NotArmed));
            // "준비 상태에서도 ... 발동·소모되지 않는다" — 함정은 그대로 남는다
            Assert.That(_placements.TryGet(id, out _), Is.True);
        }

        [Test]
        public void 발동_집주인은_자기_함정을_밟아도_발동하지_않는다()
        {
            int id = PlaceArmedLego();

            TrapActivationResult result = _rule.TryTrigger(id, Actor(Homeowner, PlayerRole.Homeowner));

            Assert.That(result.Triggered, Is.False);
            Assert.That(result.Reason, Is.EqualTo(TrapActivationDenyReason.NotThief));
            Assert.That(_placements.TryGet(id, out _), Is.True);
        }

        [Test]
        public void 발동_동시_겹침의_두_번째_보고는_사라진_기록을_만난다()
        {
            int id = PlaceArmedLego();
            _rule.TryTrigger(id, Actor(ThiefA, PlayerRole.Thief));

            TrapActivationResult second = _rule.TryTrigger(id, Actor(ThiefB, PlayerRole.Thief));

            Assert.That(second.Triggered, Is.False);
            Assert.That(second.Reason, Is.EqualTo(TrapActivationDenyReason.TrapGone));
        }

        [Test]
        public void 발동_운반자면_돈보따리가_바닥에_떨어진다()
        {
            _moneyBag.ReleaseFromSafe();
            _moneyBag.TryPickUp(Actor(ThiefA, PlayerRole.Thief));
            int id = PlaceArmedLego();

            TrapActivationResult result = _rule.TryTrigger(id, Actor(ThiefA, PlayerRole.Thief));

            Assert.That(result.Triggered, Is.True);
            Assert.That(result.MoneyBagDropped, Is.True);
            Assert.That(_moneyBag.Location, Is.EqualTo(MoneyBagLocation.OnGround));
            Assert.That(_moneyBag.CarrierId, Is.Zero);
        }

        [Test]
        public void 발동_비운반자는_돈보따리에_아무_일도_없다()
        {
            _moneyBag.ReleaseFromSafe();
            _moneyBag.TryPickUp(Actor(ThiefB, PlayerRole.Thief)); // 다른 도둑이 운반 중
            int id = PlaceArmedLego();

            TrapActivationResult result = _rule.TryTrigger(id, Actor(ThiefA, PlayerRole.Thief));

            Assert.That(result.Triggered, Is.True);
            Assert.That(result.MoneyBagDropped, Is.False);
            Assert.That(_moneyBag.CarrierId, Is.EqualTo(ThiefB), "남의 돈보따리는 떨어지지 않는다");
        }

        [Test]
        public void 발동_소모되지_않는_정의면_함정이_남아_다시_발동한다()
        {
            // 재사용형 함정(후속 확장) — ConsumedOnTrigger=false 정의를 별도 종류 없이
            // 같은 카탈로그 구조로 검증한다. 정의만 바뀌고 판정 코어는 그대로다.
            TrapCatalog catalog = new TrapCatalog();
            catalog.Register(new TrapDefinition(TrapKind.Lego, 1f, TrapSurfaceKind.Floor, 1f,
                new TrapEffect(true, 0.7f, 3f, IncapacitationKind.None, 0f, false, false)));
            TrapActivationRule rule = new TrapActivationRule(_placements, catalog, _moneyBag);
            int id = PlaceArmedLego();

            Assert.That(rule.TryTrigger(id, Actor(ThiefA, PlayerRole.Thief)).Triggered, Is.True);
            Assert.That(_placements.TryGet(id, out _), Is.True, "소모되지 않는 함정은 장부에 남는다");
            Assert.That(rule.TryTrigger(id, Actor(ThiefB, PlayerRole.Thief)).Triggered, Is.True);
        }

        [Test]
        public void 발동_카탈로그_미등록_종류는_배선_오류로_던진다()
        {
            TrapActivationRule rule = new TrapActivationRule(_placements, new TrapCatalog(), _moneyBag);
            int id = PlaceArmedLego();

            Assert.Throws<System.Collections.Generic.KeyNotFoundException>(
                () => rule.TryTrigger(id, Actor(ThiefA, PlayerRole.Thief)));
        }

        [Test]
        public void 생성자_null_배선은_던진다()
        {
            Assert.Throws<ArgumentNullException>(() => new TrapActivationRule(null, _catalog, _moneyBag));
            Assert.Throws<ArgumentNullException>(() => new TrapActivationRule(_placements, null, _moneyBag));
            Assert.Throws<ArgumentNullException>(() => new TrapActivationRule(_placements, _catalog, null));
        }

        // --- 재사용형(체류형) 함정 ---

        [Test]
        public void 재사용형_발동해도_장부에_남아_다시_발동한다()
        {
            _catalog.Register(SlimeDefinition());
            int id = _placements.Place(Homeowner, TrapKind.Slime, 0);
            _placements.MarkArmed(id);

            TrapActivationResult first = _rule.TryTrigger(id, Actor(ThiefA, PlayerRole.Thief));

            Assert.That(first.Triggered, Is.True);
            // "재사용형 함정(정의값 false)이 생긴다" — 소모되지 않으므로 기록이 남는다.
            Assert.That(_placements.TryGet(id, out _), Is.True);

            // 겹침 보고는 체류하는 동안 매 틱 들어온다 — 이미 걸린 배우이므로 뒤 국면이고,
            // 그 국면이 있어야 "위에 있는 동안 둔화"가 지속시간 갱신으로 성립한다.
            TrapActivationResult second = _rule.TryTrigger(id, Actor(ThiefA, PlayerRole.Thief), TrapPhase.Linger);

            Assert.That(second.Triggered, Is.True);
            Assert.That(second.Effect.MoveSpeedMultiplier, Is.EqualTo(0.5f));
            Assert.That(_placements.TryGet(id, out _), Is.True);
        }

        [Test]
        public void 뒤_국면이_없으면_체류_보고는_아무_일도_하지_않는다()
        {
            // 레고는 밟는 순간만 있다 — 그 위에 계속 서 있어도 둔화가 갱신되지 않는다.
            // (SetUp이 이미 레고를 등록해 둔다)
            int id = PlaceArmedLego();

            TrapActivationResult result = _rule.TryTrigger(id, Actor(ThiefA, PlayerRole.Thief), TrapPhase.Linger);

            Assert.That(result.Triggered, Is.False);
            Assert.That(result.Reason, Is.EqualTo(TrapActivationDenyReason.NoLingeringPhase));
            // 거부됐으므로 소모도 일어나지 않는다 — 레고는 소모형인데 기록이 남아야 한다.
            Assert.That(_placements.TryGet(id, out _), Is.True);
        }

        [Test]
        public void 체류_국면은_소모하지도_돈보따리를_떨어뜨리지도_않는다()
        {
            // 두 국면이 다른 함정: 밟는 순간은 소모·드롭, 남아 있는 동안은 둔화만.
            TrapEffect onTrigger = new TrapEffect(true, 1f, 0f, IncapacitationKind.None, 0f, true, true);
            TrapEffect lingering = new TrapEffect(true, 0.5f, 1f, IncapacitationKind.None, 0f, false, false);
            _catalog.Register(new TrapDefinition(TrapKind.Slime, 1f, TrapSurfaceKind.Floor, 1f, onTrigger, lingering));
            _moneyBag.ReleaseFromSafe();
            Assert.That(_moneyBag.TryPickUp(Actor(ThiefA, PlayerRole.Thief)).Allowed, Is.True);
            int id = _placements.Place(Homeowner, TrapKind.Slime, 0);
            _placements.MarkArmed(id);

            TrapActivationResult result = _rule.TryTrigger(id, Actor(ThiefA, PlayerRole.Thief), TrapPhase.Linger);

            Assert.That(result.Triggered, Is.True);
            Assert.That(result.Effect.MoveSpeedMultiplier, Is.EqualTo(0.5f), "뒤 국면 값이 와야 한다");
            // 앞 국면이 소모형·드롭이어도 체류 중에는 둘 다 일어나지 않는다.
            Assert.That(_placements.TryGet(id, out _), Is.True);
            Assert.That(result.MoneyBagDropped, Is.False);
            Assert.That(_moneyBag.CarrierId, Is.EqualTo(ThiefA));
        }

        [Test]
        public void 재사용형_드롭_없음이면_운반자가_밟아도_돈보따리를_유지한다()
        {
            _catalog.Register(SlimeDefinition());
            _moneyBag.ReleaseFromSafe();
            Assert.That(_moneyBag.TryPickUp(Actor(ThiefA, PlayerRole.Thief)).Allowed, Is.True);
            int id = _placements.Place(Homeowner, TrapKind.Slime, 0);
            _placements.MarkArmed(id);

            TrapActivationResult result = _rule.TryTrigger(id, Actor(ThiefA, PlayerRole.Thief));

            Assert.That(result.Triggered, Is.True);
            // 남아 있는 함정이 매 틱 떨어뜨리면 그 자리가 돈보따리 영구 봉쇄 구역이 된다.
            Assert.That(result.MoneyBagDropped, Is.False);
            Assert.That(_moneyBag.CarrierId, Is.EqualTo(ThiefA));
        }
    }
}
