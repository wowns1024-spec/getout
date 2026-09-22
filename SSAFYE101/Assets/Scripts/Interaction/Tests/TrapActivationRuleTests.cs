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
            _rule = new TrapActivationRule(_placements, _catalog, _moneyBag, _restraints);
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

        // 잔존형 시험 정의 — 함정 단위 잔존을 쓰는 첫 종류(밀가루 포대)가 가질 모양을
        // 미리 세운다. 종류 값은 SetUp이 등록하지 않는 바나나를 빌려 쓴다. 이 티켓의
        // 관심사는 재무장 문법이지 특정 종류가 아니다.
        //
        // 앞 국면은 맞은 한 명에게 피해만, 뒤 국면은 지나는 모두에게 시야 차단만.
        // 15초 동안은 앞 국면이 다시 열리지 않는다 — 그 수명이 곧 쿨다운이다.
        private static TrapEffect LingeringHit() =>
            new TrapEffect(true, 1f, 0f, IncapacitationKind.None, 12f, true, false);

        // 뒤 국면에 적용할 값이 없어도 된다 — 국면이 존재하는 것 자체가 재무장 중
        // 앞 국면을 막는 역할을 한다(밀가루 구름이 그 모양이다).
        private static TrapEffect LingeringCloud() =>
            new TrapEffect(false, 1f, 0f, IncapacitationKind.None, 0f, false, false);

        private static TrapDefinition LingeringDefinition() =>
            new TrapDefinition(TrapKind.Banana, 1f, TrapSurfaceKind.Ceiling, 1f,
                LingeringHit(), LingeringCloud(), requiresSpaceBelow: false, rearmSeconds: 15f);

        private int PlaceArmedLingering()
        {
            _catalog.Register(LingeringDefinition());
            int id = _placements.Place(Homeowner, TrapKind.Banana, 0);
            _placements.MarkArmed(id);
            return id;
        }

        // "준비 시간에는 양측의 공격과 피해 판정을 비활성화한다" — 준비 시간에 밟은 함정은 발동하지
        // 않고 소모되지도 않는다(사용자 확정 2026-09-07).
        //
        // <b>한때 이 문을 열었다가 되돌렸다</b>(2026-09-18). "시작 전에 밟아 보는 자리"를 만들려 한
        // 것인데, 준비 시간에는 담장(PrepBoundary_FenceLine)이 도둑을 집 밖에 붙들어 둔다 — 실측한
        // 스폰 자리가 집주인만 담장 안, 도둑 넷은 전부 밖이다. 집주인은 자기 함정을 밟아도 발동하지
        // 않으므로 준비 시간에 함정을 밟을 사람이 애초에 없었다. 연습 자리는 대기방이 맡는다.
        [Test]
        public void 준비_시간에는_밟아도_발동하지_않는다()
        {
            int id = PlaceArmedLego();

            TrapActivationResult result = _rule.TryTrigger(id, ActorAt(ThiefA, PlayerRole.Thief, -30f));

            Assert.That(result.Triggered, Is.False);
            Assert.That(result.Reason, Is.EqualTo(TrapActivationDenyReason.PreparationLocked));
            Assert.That(_placements.TryGet(id, out _), Is.True, "막혔으니 그대로 남는다");
        }

        // 면을 없애는 종류(붕괴)도 예외가 아니다 — 준비 시간에는 다 같이 막힌다.
        [Test]
        public void 준비_시간에는_면을_없애는_함정도_발동하지_않는다()
        {
            _catalog.Register(new TrapDefinition(TrapKind.Collapse, 1f, TrapSurfaceKind.Floor, 1f,
                LegoEffect(), removesSurface: true));
            int id = _placements.Place(Homeowner, TrapKind.Collapse, 0);
            _placements.MarkArmed(id);

            TrapActivationResult result = _rule.TryTrigger(id, ActorAt(ThiefA, PlayerRole.Thief, -30f));

            Assert.That(result.Triggered, Is.False);
            Assert.That(result.Reason, Is.EqualTo(TrapActivationDenyReason.PreparationLocked));
        }

        [Test]
        public void 본게임에서는_면을_없애는_함정도_발동한다()
        {
            _catalog.Register(new TrapDefinition(TrapKind.Collapse, 1f, TrapSurfaceKind.Floor, 1f,
                LegoEffect(), removesSurface: true));
            int id = _placements.Place(Homeowner, TrapKind.Collapse, 0);
            _placements.MarkArmed(id);

            TrapActivationResult result = _rule.TryTrigger(id, ActorAt(ThiefA, PlayerRole.Thief, 10f));

            Assert.That(result.Triggered, Is.True);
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

        // "케이블타이에 묶인 도둑은 추가 피해, 넉백, 테이저건 행동 불가, 마취총 수면 효과에
        //  면역이다" — 무기가 VictimRestrained로 막는 것과 같은 조항이다.
        [Test]
        public void 발동_묶인_도둑에게는_함정이_터지지_않는다()
        {
            int id = PlaceArmedLego();
            _restraints.Restrain(ThiefA);

            TrapActivationResult result = _rule.TryTrigger(id, Actor(ThiefA, PlayerRole.Thief));

            Assert.That(result.Triggered, Is.False);
            Assert.That(result.Reason, Is.EqualTo(TrapActivationDenyReason.VictimRestrained));
        }

        // 거부는 소모가 아니다 — 묶인 동안 헛돌지 않고 그대로 남아 있다가, 가위로 풀려나
        // 다시 움직이는 순간 정상 발동한다.
        [Test]
        public void 발동_묶인_동안_소모되지_않고_풀리면_다시_터진다()
        {
            int id = PlaceArmedLego();
            _restraints.Restrain(ThiefA);
            _rule.TryTrigger(id, Actor(ThiefA, PlayerRole.Thief));

            Assert.That(_placements.TryGet(id, out _), Is.True, "묶인 동안 소모되면 안 된다");

            _restraints.Release(ThiefA);
            TrapActivationResult after = _rule.TryTrigger(id, Actor(ThiefA, PlayerRole.Thief));

            Assert.That(after.Triggered, Is.True);
        }

        // 묶인 사람만 면역이다 — 같은 함정에 다른 도둑이 들어오면 그대로 터진다.
        [Test]
        public void 발동_묶이지_않은_다른_도둑은_그대로_걸린다()
        {
            int id = PlaceArmedLego();
            _restraints.Restrain(ThiefA);
            _rule.TryTrigger(id, Actor(ThiefA, PlayerRole.Thief));

            TrapActivationResult other = _rule.TryTrigger(id, Actor(ThiefB, PlayerRole.Thief));

            Assert.That(other.Triggered, Is.True);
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
            TrapActivationRule rule = new TrapActivationRule(_placements, catalog, _moneyBag, _restraints);
            int id = PlaceArmedLego();

            Assert.That(rule.TryTrigger(id, Actor(ThiefA, PlayerRole.Thief)).Triggered, Is.True);
            Assert.That(_placements.TryGet(id, out _), Is.True, "소모되지 않는 함정은 장부에 남는다");
            Assert.That(rule.TryTrigger(id, Actor(ThiefB, PlayerRole.Thief)).Triggered, Is.True);
        }

        [Test]
        public void 발동_카탈로그_미등록_종류는_배선_오류로_던진다()
        {
            TrapActivationRule rule = new TrapActivationRule(_placements, new TrapCatalog(), _moneyBag, _restraints);
            int id = PlaceArmedLego();

            Assert.Throws<System.Collections.Generic.KeyNotFoundException>(
                () => rule.TryTrigger(id, Actor(ThiefA, PlayerRole.Thief)));
        }

        [Test]
        public void 생성자_null_배선은_던진다()
        {
            Assert.Throws<ArgumentNullException>(() => new TrapActivationRule(null, _catalog, _moneyBag, _restraints));
            Assert.Throws<ArgumentNullException>(() => new TrapActivationRule(_placements, null, _moneyBag, _restraints));
            Assert.Throws<ArgumentNullException>(() => new TrapActivationRule(_placements, _catalog, null, _restraints));
            Assert.Throws<ArgumentNullException>(() => new TrapActivationRule(_placements, _catalog, _moneyBag, null));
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

        // ④ 재무장은 별도 시계를 두지 않는다 — 남은 효과의 수명이 곧 쿨다운이다.
        [Test]
        public void 잔존_중에는_다른_도둑이_들어와도_앞_국면이_열리지_않는다()
        {
            int id = PlaceArmedLingering();

            // 첫 도둑이 포대를 터뜨린다 — 명중이므로 피해가 들어간다.
            TrapActivationResult first = _rule.TryTrigger(id, ActorAt(ThiefA, PlayerRole.Thief, 10f));
            Assert.That(first.Triggered, Is.True);
            Assert.That(first.Effect.Damage, Is.EqualTo(12f), "명중은 피해를 준다");

            // 아직 한 번도 겹치지 않은 두 번째 도둑이 5초 뒤에 구름으로 들어온다.
            // 호출자는 이 배우에게 처음이므로 앞 국면을 요청하지만, 구름이 살아 있으므로
            // 규칙이 뒤 국면으로 덮어쓴다.
            TrapActivationResult second = _rule.TryTrigger(id, ActorAt(ThiefB, PlayerRole.Thief, 15f));
            Assert.That(second.Triggered, Is.True);
            Assert.That(second.Effect.Damage, Is.EqualTo(0f), "구름은 피해를 주지 않는다");
            Assert.That(second.Effect.DropsMoneyBag, Is.False, "구름은 돈보따리를 떨어뜨리지 않는다");
        }

        [Test]
        public void 잔존이_끝나면_다시_앞_국면이_열린다()
        {
            int id = PlaceArmedLingering();
            _rule.TryTrigger(id, ActorAt(ThiefA, PlayerRole.Thief, 10f));

            // 15초 수명이 끝난 뒤 — 구름이 걷히는 것이 곧 재무장이다.
            TrapActivationResult again = _rule.TryTrigger(id, ActorAt(ThiefB, PlayerRole.Thief, 25.1f));

            Assert.That(again.Triggered, Is.True);
            Assert.That(again.Effect.Damage, Is.EqualTo(12f), "재무장 후에는 다시 명중이다");
        }

        // 재무장을 두지 않은 종류는 이 문을 지나지 않는다 — 국면은 호출자가 정한 그대로다.
        [Test]
        public void 재무장이_없으면_국면은_호출자가_준_그대로다()
        {
            _catalog.Register(SlimeDefinition());
            int id = _placements.Place(Homeowner, TrapKind.Slime, 0);
            _placements.MarkArmed(id);

            _rule.TryTrigger(id, ActorAt(ThiefA, PlayerRole.Thief, 10f));
            TrapActivationResult other = _rule.TryTrigger(id, ActorAt(ThiefB, PlayerRole.Thief, 11f));

            Assert.That(other.Triggered, Is.True);
            Assert.That(_placements.TryGet(id, out TrapPlacement placement), Is.True);
            Assert.That(placement.RearmAtSeconds, Is.EqualTo(0f), "재무장 시각을 적지 않는다");
        }

        // 남기는 효과가 없어도 재무장은 성립한다 — 어떤 함정도 발동으로 소모되지 않으므로
        // "다시 터지기까지의 간격"은 뒤 국면과 별개의 축이다(주먹 기계는 팔이 들어와야 한다).
        [Test]
        public void 뒤_국면이_없어도_재무장만_둘_수_있다()
        {
            TrapDefinition armOnly = new TrapDefinition(
                TrapKind.Banana, 1f, TrapSurfaceKind.Wall, 1f,
                LingeringHit(), default, requiresSpaceBelow: false, rearmSeconds: 0.9f);
            Assert.That(armOnly.HasRearm, Is.True);
            Assert.That(armOnly.HasLingering, Is.False);

            _catalog.Register(armOnly);
            int id = _placements.Place(Homeowner, TrapKind.Banana, 0);
            _placements.MarkArmed(id);

            Assert.That(_rule.TryTrigger(id, ActorAt(ThiefA, PlayerRole.Thief, 10f)).Triggered, Is.True);

            // 재무장 중에는 다른 도둑이 들어와도 아무 일이 없다 — 뒤 국면이 없으므로
            // 국면이 Linger로 덮이는 순간 적용할 값 자체가 사라진다.
            TrapActivationResult during = _rule.TryTrigger(id, ActorAt(ThiefB, PlayerRole.Thief, 10.5f));
            Assert.That(during.Triggered, Is.False);
            Assert.That(during.Reason, Is.EqualTo(TrapActivationDenyReason.NoLingeringPhase));

            // 시간이 지나면 다시 열린다.
            Assert.That(_rule.TryTrigger(id, ActorAt(ThiefB, PlayerRole.Thief, 11f)).Triggered, Is.True);
        }

        [Test]
        public void 재무장_시간은_음수일_수_없다()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() =>
                new TrapDefinition(TrapKind.Banana, 1f, TrapSurfaceKind.Wall, 1f,
                    LingeringHit(), default, requiresSpaceBelow: false, rearmSeconds: -1f));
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

        // --- 사용 한도(2026-09-21: "작동 3번되면 사라지게 하자") ---

        // 한도만 다른 슬라임 — 두 국면을 가져 체류가 횟수를 세지 않는다는 것까지 본다.
        private static TrapDefinition LimitedSlime(int maxActivations) =>
            new TrapDefinition(TrapKind.Slime, 1f, TrapSurfaceKind.Floor, 1f,
                SlimeEffect(), SlimeEffect(), maxActivations: maxActivations);

        private int PlaceArmedSlime(int maxActivations)
        {
            _catalog.Register(LimitedSlime(maxActivations));
            int id = _placements.Place(Homeowner, TrapKind.Slime, 0);
            _placements.MarkArmed(id);
            return id;
        }

        [Test]
        public void 재사용형은_한도까지만_발동하고_사라진다()
        {
            int id = PlaceArmedSlime(3);

            Assert.That(_rule.TryTrigger(id, Actor(ThiefA, PlayerRole.Thief)).Removed, Is.False);
            Assert.That(_rule.TryTrigger(id, Actor(ThiefB, PlayerRole.Thief)).Removed, Is.False);

            TrapActivationResult third = _rule.TryTrigger(id, Actor(ThiefA, PlayerRole.Thief));
            Assert.That(third.Triggered, Is.True, "세 번째도 효과는 그대로 들어간다");
            Assert.That(third.Removed, Is.True, "세 번째 발동으로 사라진다");
            Assert.That(_placements.TryGet(id, out _), Is.False);

            // 사라진 자리는 더 이상 발동하지 않는다.
            Assert.That(_rule.TryTrigger(id, Actor(ThiefB, PlayerRole.Thief)).Reason,
                Is.EqualTo(TrapActivationDenyReason.TrapGone));
        }

        [Test]
        public void 체류는_사용_횟수를_세지_않는다()
        {
            int id = PlaceArmedSlime(3);

            // 앞 국면 한 번 뒤, 같은 배우가 올라선 채 뒤 국면이 여러 번 들어와도 닳지 않는다.
            Assert.That(_rule.TryTrigger(id, Actor(ThiefA, PlayerRole.Thief)).Removed, Is.False);
            for (int i = 0; i < 5; i++)
            {
                Assert.That(_rule.TryTrigger(id, Actor(ThiefA, PlayerRole.Thief), TrapPhase.Linger).Removed, Is.False);
            }

            Assert.That(_placements.TryGet(id, out TrapPlacement placement), Is.True);
            Assert.That(placement.ActivationCount, Is.EqualTo(1));
        }

        [Test]
        public void 한도가_없으면_계속_발동한다()
        {
            // 바닥 붕괴가 이 갈래다 — 실물이 곧 구멍이라 사라지면 되돌릴 주인이 없어진다.
            int id = PlaceArmedSlime(0);

            for (int i = 0; i < 6; i++)
            {
                Assert.That(_rule.TryTrigger(id, Actor(ThiefA, PlayerRole.Thief)).Removed, Is.False);
            }

            Assert.That(_placements.TryGet(id, out _), Is.True);
        }
    }
}
