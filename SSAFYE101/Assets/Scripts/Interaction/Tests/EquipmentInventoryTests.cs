using System;
using NUnit.Framework;
using GetOut.Core;

namespace GetOut.Interaction.Tests
{
    // GAME_RULES 「인벤토리와 MVP 장비」 절의 단위 검증.
    public class EquipmentInventoryTests
    {
        private const int Homeowner = 1;
        private const int ThiefA = 2;
        private const int ThiefB = 3;
        private const float MaxDist = 3f;
        private const float Ban = 0.5f;

        private RestraintLedger _restraints;
        private MoneyBagLedger _moneyBag;
        private CarSeats _carSeats;
        private EquipmentInventory _inventory;

        [SetUp]
        public void SetUp()
        {
            _restraints = new RestraintLedger();
            _moneyBag = new MoneyBagLedger(_restraints, new MoneyBagSettings(0.5f, MaxDist));
            _carSeats = new CarSeats(new CarEscapeSettings(2f, MaxDist, 4));
            _inventory = new EquipmentInventory(_restraints, _moneyBag, _carSeats,
                new EquipmentInventorySettings(2, Ban, MaxDist, 4));
        }

        private static ActorSnapshot Actor(
            int id,
            PlayerRole role,
            float distance = 1f,
            bool sight = true,
            IncapacitationKind incapacitation = IncapacitationKind.None,
            float atSeconds = 100f)
            => new ActorSnapshot(id, role, distance, sight, incapacitation, atSeconds);

        // --- 줍기 → 버리기 왕복(대기방 신고: 버리면 사라진다) ---

        [Test]
        public void 왕복_주운것을_버리면_바닥_장부에_다시_올라온다()
        {
            _inventory.GrantBasicWeapon(ThiefA, EquipmentKind.TaserGun);
            EquipmentItem bat = _inventory.CreateGroundItem(EquipmentKind.BaseballBat);
            Assert.IsTrue(_inventory.TryPickUp(Actor(ThiefA, PlayerRole.Thief), bat.ItemId, false).Allowed);
            Assert.IsFalse(_inventory.TryGetGroundItem(bat.ItemId, out _), "주웠으면 바닥에서 빠진다");

            EquipmentDropResult drop = _inventory.TryDrop(Actor(ThiefA, PlayerRole.Thief),
                EquipmentKind.BaseballBat, hasValidGroundSpot: true);

            Assert.IsTrue(drop.Allowed, "버리기가 허가돼야 한다");
            Assert.AreEqual(bat.ItemId, drop.DroppedItemId, "버린 것은 주웠던 그 물건이다");
            Assert.IsTrue(_inventory.TryGetGroundItem(drop.DroppedItemId, out EquipmentItem onGround),
                "바닥 장부에 다시 올라와야 어댑터가 실물을 세운다");
            Assert.AreEqual(EquipmentKind.BaseballBat, onGround.Kind);
            Assert.IsFalse(_inventory.Carries(ThiefA, EquipmentKind.BaseballBat), "손에서는 빠진다");
        }

        [Test]
        public void 왕복_버린것을_다시_주울_수_있다()
        {
            _inventory.GrantBasicWeapon(ThiefA, EquipmentKind.TaserGun);
            EquipmentItem bat = _inventory.CreateGroundItem(EquipmentKind.BaseballBat);
            _inventory.TryPickUp(Actor(ThiefA, PlayerRole.Thief), bat.ItemId, false);
            EquipmentDropResult drop = _inventory.TryDrop(Actor(ThiefA, PlayerRole.Thief),
                EquipmentKind.BaseballBat, hasValidGroundSpot: true);

            // 재획득 금지가 풀린 뒤(Ban 0.5초) 같은 물건을 다시 줍는다.
            EquipmentPickupResult again = _inventory.TryPickUp(
                Actor(ThiefA, PlayerRole.Thief, atSeconds: 200f), drop.DroppedItemId, false);

            Assert.IsTrue(again.Allowed, "버린 것을 다시 주울 수 있어야 한다: " + again.Reason);
        }

        // --- 기본 무기 회수(대기방 역할 교체) ---

        [Test]
        public void 기본무기회수_지급품만_빠지고_주운것은_손에_남는다()
        {
            _inventory.GrantBasicWeapon(ThiefA, EquipmentKind.TaserGun);
            EquipmentItem bat = _inventory.CreateGroundItem(EquipmentKind.BaseballBat);
            Assert.IsTrue(_inventory.TryPickUp(Actor(ThiefA, PlayerRole.Thief), bat.ItemId, false).Allowed);

            Assert.IsTrue(_inventory.RemoveBasicWeapon(ThiefA));

            Assert.IsFalse(_inventory.TryGetBasicWeapon(ThiefA, out _), "지급품은 거둬져야 한다");
            Assert.IsTrue(_inventory.Carries(ThiefA, EquipmentKind.BaseballBat), "주운 것은 남아야 한다");
        }

        [Test]
        public void 기본무기회수_뒤_다른_총을_다시_지급할_칸이_남는다()
        {
            _inventory.GrantBasicWeapon(Homeowner, EquipmentKind.TaserGun);
            EquipmentItem pan = _inventory.CreateGroundItem(EquipmentKind.FryingPan);
            Assert.IsTrue(_inventory.TryPickUp(Actor(Homeowner, PlayerRole.Homeowner), pan.ItemId, false).Allowed);

            _inventory.RemoveBasicWeapon(Homeowner);
            Assert.DoesNotThrow(() => _inventory.GrantBasicWeapon(Homeowner, EquipmentKind.TranquilizerGun));

            Assert.IsTrue(_inventory.TryGetBasicWeapon(Homeowner, out EquipmentItem issued));
            Assert.AreEqual(EquipmentKind.TranquilizerGun, issued.Kind);
            Assert.IsTrue(_inventory.Carries(Homeowner, EquipmentKind.FryingPan), "역할을 바꿔도 주운 것은 안 사라진다");
        }

        [Test]
        public void 기본무기회수_지급품이_없으면_거짓이고_아무것도_안_건드린다()
        {
            EquipmentItem bat = _inventory.CreateGroundItem(EquipmentKind.BaseballBat);
            Assert.IsTrue(_inventory.TryPickUp(Actor(ThiefB, PlayerRole.Thief), bat.ItemId, false).Allowed);

            Assert.IsFalse(_inventory.RemoveBasicWeapon(ThiefB));
            Assert.IsTrue(_inventory.Carries(ThiefB, EquipmentKind.BaseballBat));
        }

        // --- 획득: 기본 경로와 선점 ---

        [Test]
        public void 획득_빈_칸이면_손에_들어오고_바닥에서_사라진다()
        {
            EquipmentItem scissors = _inventory.CreateGroundItem(EquipmentKind.Scissors);

            EquipmentPickupResult result = _inventory.TryPickUp(Actor(ThiefA, PlayerRole.Thief), scissors.ItemId, false);

            Assert.That(result.Allowed, Is.True);
            Assert.That(result.ExchangedItemId, Is.Zero);
            Assert.That(_inventory.Carries(ThiefA, EquipmentKind.Scissors), Is.True);
            Assert.That(_inventory.TryGetGroundItem(scissors.ItemId, out _), Is.False);
            Assert.That(_inventory.GetEquipmentFlags(ThiefA), Is.EqualTo(EquipmentFlags.Scissors));
        }

        [Test]
        public void 획득_동시_요청의_두_번째는_사라진_아이템을_만나_거부된다()
        {
            EquipmentItem scissors = _inventory.CreateGroundItem(EquipmentKind.Scissors);
            _inventory.TryPickUp(Actor(ThiefA, PlayerRole.Thief), scissors.ItemId, false);

            EquipmentPickupResult second = _inventory.TryPickUp(Actor(ThiefB, PlayerRole.Thief), scissors.ItemId, false);

            Assert.That(second.Allowed, Is.False);
            Assert.That(second.Reason, Is.EqualTo(EquipmentPickupDenyReason.ItemNotOnGround));
        }

        // --- 획득: 배우 상태 차단 ---

        [Test]
        public void 획득_기절_수면_속박_탑승_돈보따리_전부_거부된다()
        {
            EquipmentItem pan = _inventory.CreateGroundItem(EquipmentKind.FryingPan);

            Assert.That(_inventory.TryPickUp(Actor(ThiefA, PlayerRole.Thief, incapacitation: IncapacitationKind.Asleep), pan.ItemId, false).Reason,
                Is.EqualTo(EquipmentPickupDenyReason.ActorIncapacitated));

            _restraints.Restrain(ThiefA);
            Assert.That(_inventory.TryPickUp(Actor(ThiefA, PlayerRole.Thief), pan.ItemId, false).Reason,
                Is.EqualTo(EquipmentPickupDenyReason.ActorRestrained));
            _restraints.Release(ThiefA);

            _carSeats.TryBoard(Actor(ThiefA, PlayerRole.Thief));
            Assert.That(_inventory.TryPickUp(Actor(ThiefA, PlayerRole.Thief), pan.ItemId, false).Reason,
                Is.EqualTo(EquipmentPickupDenyReason.AboardCar));
            _carSeats.Disembark(ThiefA);

            _moneyBag.ReleaseFromSafe();
            _moneyBag.TryPickUp(Actor(ThiefA, PlayerRole.Thief));
            Assert.That(_inventory.TryPickUp(Actor(ThiefA, PlayerRole.Thief), pan.ItemId, false).Reason,
                Is.EqualTo(EquipmentPickupDenyReason.CarryingMoneyBag));
        }

        // --- 획득: 역할 제한 ---

        [Test]
        public void 획득_역할_전용_장비는_상대_역할이_주울_수_없다()
        {
            EquipmentItem scissors = _inventory.CreateGroundItem(EquipmentKind.Scissors);
            EquipmentItem cableTie = _inventory.CreateGroundItem(EquipmentKind.CableTie);

            Assert.That(_inventory.TryPickUp(Actor(Homeowner, PlayerRole.Homeowner), scissors.ItemId, false).Reason,
                Is.EqualTo(EquipmentPickupDenyReason.WrongRole));
            Assert.That(_inventory.TryPickUp(Actor(ThiefA, PlayerRole.Thief), cableTie.ItemId, false).Reason,
                Is.EqualTo(EquipmentPickupDenyReason.WrongRole));
        }

        [Test]
        public void 획득_공용_장비는_양쪽_역할이_주울_수_있다()
        {
            EquipmentItem pan = _inventory.CreateGroundItem(EquipmentKind.FryingPan);
            EquipmentItem mapGun = _inventory.CreateGroundItem(EquipmentKind.TranquilizerGun);

            Assert.That(_inventory.TryPickUp(Actor(Homeowner, PlayerRole.Homeowner), pan.ItemId, false).Allowed, Is.True);
            // "맵에서 별도 획득 장비로 생성되는 마취총과 테이저건은 역할 제한 없는 일반 장비"
            Assert.That(_inventory.TryPickUp(Actor(ThiefA, PlayerRole.Thief), mapGun.ItemId, false).Allowed, Is.True);
        }

        // --- 획득: 거리·시야 ---

        [Test]
        public void 획득_거리_초과는_거부_정확히_최대_거리는_허용()
        {
            EquipmentItem pan = _inventory.CreateGroundItem(EquipmentKind.FryingPan);
            Assert.That(_inventory.TryPickUp(Actor(ThiefA, PlayerRole.Thief, distance: MaxDist + 0.01f), pan.ItemId, false).Reason,
                Is.EqualTo(EquipmentPickupDenyReason.TooFar));
            Assert.That(_inventory.TryPickUp(Actor(ThiefA, PlayerRole.Thief, distance: MaxDist), pan.ItemId, false).Allowed, Is.True);
        }

        [Test]
        public void 획득_시야가_막히면_거부된다()
        {
            EquipmentItem pan = _inventory.CreateGroundItem(EquipmentKind.FryingPan);
            Assert.That(_inventory.TryPickUp(Actor(ThiefA, PlayerRole.Thief, sight: false), pan.ItemId, false).Reason,
                Is.EqualTo(EquipmentPickupDenyReason.NoLineOfSight));
        }

        // --- 기본 무기와 자동 교환 ---

        [Test]
        public void 기본무기_지급_후_자유_칸은_하나다()
        {
            _inventory.GrantBasicWeapon(ThiefA, EquipmentKind.TaserGun);
            EquipmentItem scissors = _inventory.CreateGroundItem(EquipmentKind.Scissors);

            Assert.That(_inventory.TryPickUp(Actor(ThiefA, PlayerRole.Thief), scissors.ItemId, false).Allowed, Is.True);
            Assert.That(_inventory.HasFreeGeneralSlot(ThiefA), Is.False);
        }

        [Test]
        public void 자동교환_기본_무기는_남고_자유_칸_장비가_떨어진다()
        {
            _inventory.GrantBasicWeapon(ThiefA, EquipmentKind.TaserGun);
            EquipmentItem scissors = _inventory.CreateGroundItem(EquipmentKind.Scissors);
            _inventory.TryPickUp(Actor(ThiefA, PlayerRole.Thief), scissors.ItemId, false);
            EquipmentItem crowbar = _inventory.CreateGroundItem(EquipmentKind.Crowbar);

            EquipmentPickupResult result = _inventory.TryPickUp(Actor(ThiefA, PlayerRole.Thief), crowbar.ItemId, true);

            Assert.That(result.Allowed, Is.True);
            Assert.That(result.ExchangedItemId, Is.EqualTo(scissors.ItemId));
            Assert.That(_inventory.Carries(ThiefA, EquipmentKind.Crowbar), Is.True);
            Assert.That(_inventory.Carries(ThiefA, EquipmentKind.Scissors), Is.False);
            Assert.That(_inventory.TryGetGroundItem(scissors.ItemId, out EquipmentItem dropped), Is.True);
            Assert.That(dropped.ItemId, Is.EqualTo(scissors.ItemId), "인스턴스가 같은 id로 이어져야 쿨다운 유지가 성립한다");
        }

        [Test]
        public void 자동교환_유효_표면이_없으면_획득째_거부되고_상태가_변하지_않는다()
        {
            _inventory.GrantBasicWeapon(ThiefA, EquipmentKind.TaserGun);
            EquipmentItem scissors = _inventory.CreateGroundItem(EquipmentKind.Scissors);
            _inventory.TryPickUp(Actor(ThiefA, PlayerRole.Thief), scissors.ItemId, false);
            EquipmentItem crowbar = _inventory.CreateGroundItem(EquipmentKind.Crowbar);

            EquipmentPickupResult result = _inventory.TryPickUp(Actor(ThiefA, PlayerRole.Thief), crowbar.ItemId, false);

            Assert.That(result.Reason, Is.EqualTo(EquipmentPickupDenyReason.NoDropSurface));
            Assert.That(_inventory.Carries(ThiefA, EquipmentKind.Scissors), Is.True);
            Assert.That(_inventory.TryGetGroundItem(crowbar.ItemId, out _), Is.True);
        }

        [Test]
        public void 자동교환_떨어뜨린_본인은_05초_동안_재획득_금지_경과_후_허용()
        {
            _inventory.GrantBasicWeapon(ThiefA, EquipmentKind.TaserGun);
            EquipmentItem scissors = _inventory.CreateGroundItem(EquipmentKind.Scissors);
            _inventory.TryPickUp(Actor(ThiefA, PlayerRole.Thief, atSeconds: 100f), scissors.ItemId, false);
            EquipmentItem crowbar = _inventory.CreateGroundItem(EquipmentKind.Crowbar);
            _inventory.TryPickUp(Actor(ThiefA, PlayerRole.Thief, atSeconds: 100f), crowbar.ItemId, true);

            // 금지 시한 안 — 가위를 다시 주우려면 빠루가 교환으로 떨어져야 하지만, 그 전에
            // 재획득 금지가 먼저 걸린다.
            EquipmentPickupResult blocked = _inventory.TryPickUp(Actor(ThiefA, PlayerRole.Thief, atSeconds: 100.4f), scissors.ItemId, true);
            Assert.That(blocked.Reason, Is.EqualTo(EquipmentPickupDenyReason.RepickupBlocked));

            // "정확히 0.5초" — 경과 시점부터는 허용 (금지는 그 앞까지)
            EquipmentPickupResult allowed = _inventory.TryPickUp(Actor(ThiefA, PlayerRole.Thief, atSeconds: 100.5f), scissors.ItemId, true);
            Assert.That(allowed.Allowed, Is.True);
        }

        [Test]
        public void 자동교환_다른_플레이어의_즉시_획득은_막지_않는다()
        {
            _inventory.GrantBasicWeapon(ThiefA, EquipmentKind.TaserGun);
            EquipmentItem scissors = _inventory.CreateGroundItem(EquipmentKind.Scissors);
            _inventory.TryPickUp(Actor(ThiefA, PlayerRole.Thief, atSeconds: 100f), scissors.ItemId, false);
            EquipmentItem crowbar = _inventory.CreateGroundItem(EquipmentKind.Crowbar);
            _inventory.TryPickUp(Actor(ThiefA, PlayerRole.Thief, atSeconds: 100f), crowbar.ItemId, true);

            EquipmentPickupResult other = _inventory.TryPickUp(Actor(ThiefB, PlayerRole.Thief, atSeconds: 100.1f), scissors.ItemId, false);
            Assert.That(other.Allowed, Is.True);
        }

        [Test]
        public void 기본무기_중복_지급과_잘못된_종류는_던진다()
        {
            _inventory.GrantBasicWeapon(ThiefA, EquipmentKind.TaserGun);
            Assert.Throws<InvalidOperationException>(() => _inventory.GrantBasicWeapon(ThiefA, EquipmentKind.TaserGun));
            Assert.Throws<ArgumentException>(() => _inventory.GrantBasicWeapon(ThiefB, EquipmentKind.Scissors));
        }

        [Test]
        public void 락픽_발급은_던진다()
        {
            // 락픽은 게임에서 제외됐다 — 금고 단계 생략은 빠루가 담당한다.
            // 발급 입구가 막히면 획득·드롭·전달·소모 어디에도 락픽이 나타날 수 없다.
            Assert.Throws<ArgumentException>(() => _inventory.CreateGroundItem(EquipmentKind.Lockpick));
        }

        // --- 케이블타이 전용 슬롯 ---

        [Test]
        public void 케이블타이_전용_슬롯에_중첩되고_일반_칸을_쓰지_않는다()
        {
            _inventory.GrantBasicWeapon(Homeowner, EquipmentKind.TranquilizerGun);
            for (int i = 0; i < 4; i++)
            {
                EquipmentItem tie = _inventory.CreateGroundItem(EquipmentKind.CableTie);
                Assert.That(_inventory.TryPickUp(Actor(Homeowner, PlayerRole.Homeowner), tie.ItemId, false).Allowed, Is.True);
            }

            Assert.That(_inventory.CableTieCount(Homeowner), Is.EqualTo(4));
            Assert.That(_inventory.HasFreeGeneralSlot(Homeowner), Is.True, "케이블타이는 일반 칸을 차지하지 않는다");
            Assert.That(_inventory.GetEquipmentFlags(Homeowner) & EquipmentFlags.CableTie, Is.EqualTo(EquipmentFlags.CableTie));
        }

        [Test]
        public void 케이블타이_한도_4개_도달_시_자동_교환_없이_거부된다()
        {
            for (int i = 0; i < 4; i++)
            {
                EquipmentItem tie = _inventory.CreateGroundItem(EquipmentKind.CableTie);
                _inventory.TryPickUp(Actor(Homeowner, PlayerRole.Homeowner), tie.ItemId, false);
            }
            EquipmentItem fifth = _inventory.CreateGroundItem(EquipmentKind.CableTie);

            // 유효 표면이 있어도 "다른 장비와 자동 교환하지 않는다"
            EquipmentPickupResult result = _inventory.TryPickUp(Actor(Homeowner, PlayerRole.Homeowner), fifth.ItemId, true);

            Assert.That(result.Reason, Is.EqualTo(EquipmentPickupDenyReason.CableTieStackFull));
            Assert.That(_inventory.TryGetGroundItem(fifth.ItemId, out _), Is.True);
        }

        // --- 가위 드롭 ---

        [Test]
        public void 드롭_자유로운_도둑은_가위를_내려놓을_수_있고_재획득_금지가_없다()
        {
            EquipmentItem scissors = _inventory.CreateGroundItem(EquipmentKind.Scissors);
            _inventory.TryPickUp(Actor(ThiefA, PlayerRole.Thief, atSeconds: 100f), scissors.ItemId, false);

            EquipmentDropResult drop = _inventory.TryDrop(Actor(ThiefA, PlayerRole.Thief, atSeconds: 100f), EquipmentKind.Scissors, true);

            Assert.That(drop.Allowed, Is.True);
            Assert.That(drop.DroppedItemId, Is.EqualTo(scissors.ItemId));
            // 재획득 금지는 자동 교환 드롭에만 걸린다 — 본인이 즉시 다시 주울 수 있다.
            Assert.That(_inventory.TryPickUp(Actor(ThiefA, PlayerRole.Thief, atSeconds: 100.1f), scissors.ItemId, false).Allowed, Is.True);
        }

        [Test]
        public void 드롭_일반_장비도_같은_입구로_내려놓는다()
        {
            EquipmentItem pan = _inventory.CreateGroundItem(EquipmentKind.FryingPan);
            _inventory.TryPickUp(Actor(Homeowner, PlayerRole.Homeowner), pan.ItemId, false);

            EquipmentDropResult drop = _inventory.TryDrop(Actor(Homeowner, PlayerRole.Homeowner), EquipmentKind.FryingPan, true);

            Assert.That(drop.Allowed, Is.True);
            Assert.That(drop.DroppedItemId, Is.EqualTo(pan.ItemId), "같은 인스턴스가 바닥으로 간다");
            Assert.That(_inventory.TryGetGroundItem(pan.ItemId, out _), Is.True);
            Assert.That(_inventory.Carries(Homeowner, EquipmentKind.FryingPan), Is.False);
        }

        [Test]
        public void 드롭_기본_무기와_전용_슬롯_케이블타이는_미보유로_거부된다()
        {
            // "기본 무기는 자발적으로 바닥에 내려놓거나 다른 플레이어에게 전달할 수 없으며"
            _inventory.GrantBasicWeapon(Homeowner, EquipmentKind.TaserGun);
            Assert.That(_inventory.TryDrop(Actor(Homeowner, PlayerRole.Homeowner), EquipmentKind.TaserGun, true).Reason,
                Is.EqualTo(EquipmentDropDenyReason.NotCarrying));

            // 케이블타이는 일반 칸에 없다 — 전용 슬롯의 드롭은 이 확장의 범위 밖.
            EquipmentItem tie = _inventory.CreateGroundItem(EquipmentKind.CableTie);
            _inventory.TryPickUp(Actor(Homeowner, PlayerRole.Homeowner), tie.ItemId, false);
            Assert.That(_inventory.TryDrop(Actor(Homeowner, PlayerRole.Homeowner), EquipmentKind.CableTie, true).Reason,
                Is.EqualTo(EquipmentDropDenyReason.NotCarrying));
            Assert.That(_inventory.CableTieCount(Homeowner), Is.EqualTo(1), "전용 슬롯 수량은 그대로");
        }

        [Test]
        public void 드롭_미보유_속박_기절_탑승_바닥없음은_각각_거부된다()
        {
            Assert.That(_inventory.TryDrop(Actor(ThiefA, PlayerRole.Thief), EquipmentKind.Scissors, true).Reason,
                Is.EqualTo(EquipmentDropDenyReason.NotCarrying));

            EquipmentItem scissors = _inventory.CreateGroundItem(EquipmentKind.Scissors);
            _inventory.TryPickUp(Actor(ThiefA, PlayerRole.Thief), scissors.ItemId, false);

            Assert.That(_inventory.TryDrop(Actor(ThiefA, PlayerRole.Thief, incapacitation: IncapacitationKind.KnockedOut), EquipmentKind.Scissors, true).Reason,
                Is.EqualTo(EquipmentDropDenyReason.ActorIncapacitated));

            _restraints.Restrain(ThiefA);
            Assert.That(_inventory.TryDrop(Actor(ThiefA, PlayerRole.Thief), EquipmentKind.Scissors, true).Reason,
                Is.EqualTo(EquipmentDropDenyReason.ActorRestrained));
            _restraints.Release(ThiefA);

            _carSeats.TryBoard(Actor(ThiefA, PlayerRole.Thief));
            Assert.That(_inventory.TryDrop(Actor(ThiefA, PlayerRole.Thief), EquipmentKind.Scissors, true).Reason,
                Is.EqualTo(EquipmentDropDenyReason.AboardCar), "차 안에서 바닥 드롭은 성립하지 않는다");
            _carSeats.Disembark(ThiefA);

            Assert.That(_inventory.TryDrop(Actor(ThiefA, PlayerRole.Thief), EquipmentKind.Scissors, false).Reason,
                Is.EqualTo(EquipmentDropDenyReason.NoValidGround));
            Assert.That(_inventory.Carries(ThiefA, EquipmentKind.Scissors), Is.True);
        }

        // --- 가위 전달 ---

        [Test]
        public void 가위전달_자유로운_도둑끼리_같은_인스턴스가_손을_옮긴다()
        {
            EquipmentItem scissors = _inventory.CreateGroundItem(EquipmentKind.Scissors);
            _inventory.TryPickUp(Actor(ThiefA, PlayerRole.Thief), scissors.ItemId, false);

            EquipmentTransferResult result = _inventory.TryTransferScissors(
                Actor(ThiefA, PlayerRole.Thief), Actor(ThiefB, PlayerRole.Thief));

            Assert.That(result.Allowed, Is.True);
            Assert.That(result.TransferredItemId, Is.EqualTo(scissors.ItemId));
            Assert.That(_inventory.Carries(ThiefA, EquipmentKind.Scissors), Is.False);
            Assert.That(_inventory.Carries(ThiefB, EquipmentKind.Scissors), Is.True);
        }

        [Test]
        public void 가위전달_받는_쪽_조건_위반은_각각_거부된다()
        {
            EquipmentItem scissors = _inventory.CreateGroundItem(EquipmentKind.Scissors);
            _inventory.TryPickUp(Actor(ThiefA, PlayerRole.Thief), scissors.ItemId, false);

            Assert.That(_inventory.TryTransferScissors(Actor(ThiefA, PlayerRole.Thief), Actor(ThiefA, PlayerRole.Thief)).Reason,
                Is.EqualTo(EquipmentTransferDenyReason.ReceiverIsSelf));
            Assert.That(_inventory.TryTransferScissors(Actor(ThiefA, PlayerRole.Thief), Actor(Homeowner, PlayerRole.Homeowner)).Reason,
                Is.EqualTo(EquipmentTransferDenyReason.ReceiverNotThief));
            Assert.That(_inventory.TryTransferScissors(Actor(ThiefA, PlayerRole.Thief), Actor(ThiefB, PlayerRole.Thief, incapacitation: IncapacitationKind.Asleep)).Reason,
                Is.EqualTo(EquipmentTransferDenyReason.ReceiverIncapacitated));

            _restraints.Restrain(ThiefB);
            Assert.That(_inventory.TryTransferScissors(Actor(ThiefA, PlayerRole.Thief), Actor(ThiefB, PlayerRole.Thief)).Reason,
                Is.EqualTo(EquipmentTransferDenyReason.ReceiverRestrained));
            _restraints.Release(ThiefB);

            Assert.That(_inventory.TryTransferScissors(Actor(ThiefA, PlayerRole.Thief, distance: MaxDist + 0.01f), Actor(ThiefB, PlayerRole.Thief)).Reason,
                Is.EqualTo(EquipmentTransferDenyReason.TooFar));
        }

        [Test]
        public void 가위전달_주는_쪽이_속박이면_거부된다()
        {
            EquipmentItem scissors = _inventory.CreateGroundItem(EquipmentKind.Scissors);
            _inventory.TryPickUp(Actor(ThiefA, PlayerRole.Thief), scissors.ItemId, false);
            _restraints.Restrain(ThiefA);

            // "속박된 본인은 가위를 사용할 수 없다" — 건네는 것도 불가.
            Assert.That(_inventory.TryTransferScissors(Actor(ThiefA, PlayerRole.Thief), Actor(ThiefB, PlayerRole.Thief)).Reason,
                Is.EqualTo(EquipmentTransferDenyReason.GiverRestrained));
        }

        [Test]
        public void 가위전달_받는_쪽_칸이_가득이면_거부된다()
        {
            EquipmentItem scissors = _inventory.CreateGroundItem(EquipmentKind.Scissors);
            _inventory.TryPickUp(Actor(ThiefA, PlayerRole.Thief), scissors.ItemId, false);
            _inventory.GrantBasicWeapon(ThiefB, EquipmentKind.TaserGun);
            EquipmentItem crowbar = _inventory.CreateGroundItem(EquipmentKind.Crowbar);
            _inventory.TryPickUp(Actor(ThiefB, PlayerRole.Thief), crowbar.ItemId, false);

            EquipmentTransferResult result = _inventory.TryTransferScissors(
                Actor(ThiefA, PlayerRole.Thief), Actor(ThiefB, PlayerRole.Thief));

            Assert.That(result.Reason, Is.EqualTo(EquipmentTransferDenyReason.ReceiverInventoryFull));
            Assert.That(_inventory.Carries(ThiefA, EquipmentKind.Scissors), Is.True);
        }

        // --- 소모 통보 ---

        [Test]
        public void 소모_빠루는_인스턴스가_사라지고_케이블타이는_수량이_준다()
        {
            EquipmentItem crowbar = _inventory.CreateGroundItem(EquipmentKind.Crowbar);
            _inventory.TryPickUp(Actor(ThiefA, PlayerRole.Thief), crowbar.ItemId, false);
            EquipmentItem tie = _inventory.CreateGroundItem(EquipmentKind.CableTie);
            _inventory.TryPickUp(Actor(Homeowner, PlayerRole.Homeowner), tie.ItemId, false);

            Assert.That(_inventory.TryConsume(ThiefA, EquipmentKind.Crowbar), Is.True);
            Assert.That(_inventory.Carries(ThiefA, EquipmentKind.Crowbar), Is.False);
            Assert.That(_inventory.TryConsume(ThiefA, EquipmentKind.Crowbar), Is.False, "미보유 소모는 거짓");

            Assert.That(_inventory.TryConsume(Homeowner, EquipmentKind.CableTie), Is.True);
            Assert.That(_inventory.CableTieCount(Homeowner), Is.Zero);
            Assert.That(_inventory.GetEquipmentFlags(Homeowner) & EquipmentFlags.CableTie, Is.EqualTo(EquipmentFlags.None));
            Assert.That(_inventory.TryConsume(Homeowner, EquipmentKind.CableTie), Is.False);
        }

        [Test]
        public void 소모_무소모_장비의_통보는_배선_오류로_던진다()
        {
            // "가위는 사용해도 소모되거나 내구도가 감소하지 않으며"
            Assert.Throws<ArgumentException>(() => _inventory.TryConsume(ThiefA, EquipmentKind.Scissors));
            Assert.Throws<ArgumentException>(() => _inventory.TryConsume(ThiefA, EquipmentKind.FryingPan));
        }

        // --- 이탈 ---

        [Test]
        public void 이탈_기본_무기를_제외한_소지_장비는_바닥에_떨어진다()
        {
            _inventory.GrantBasicWeapon(ThiefA, EquipmentKind.TranquilizerGun);
            EquipmentItem scissors = _inventory.CreateGroundItem(EquipmentKind.Scissors);
            _inventory.TryPickUp(Actor(ThiefA, PlayerRole.Thief), scissors.ItemId, false);

            var dropped = _inventory.RemoveActor(ThiefA);

            Assert.That(dropped.Count, Is.EqualTo(1), "기본 무기는 드롭 목록에 없다");
            Assert.That(dropped[0].ItemId, Is.EqualTo(scissors.ItemId), "같은 인스턴스가 바닥으로 간다");
            Assert.That(_inventory.Carries(ThiefA, EquipmentKind.Scissors), Is.False);
            Assert.That(_inventory.TryGetGroundItem(scissors.ItemId, out _), Is.True, "가위는 바닥에 남는다");
            Assert.That(_inventory.RemoveActor(ThiefA).Count, Is.Zero, "이미 비어 있으면 빈 목록");
        }

        [Test]
        public void 이탈_케이블타이는_보유_수량만큼_바닥_실물이_된다()
        {
            for (int i = 0; i < 3; i++)
            {
                EquipmentItem tie = _inventory.CreateGroundItem(EquipmentKind.CableTie);
                _inventory.TryPickUp(Actor(Homeowner, PlayerRole.Homeowner), tie.ItemId, false);
            }

            var dropped = _inventory.RemoveActor(Homeowner);

            Assert.That(dropped.Count, Is.EqualTo(3));
            Assert.That(_inventory.CableTieCount(Homeowner), Is.Zero);
            foreach (EquipmentItem tie in dropped)
            {
                Assert.That(tie.Kind, Is.EqualTo(EquipmentKind.CableTie));
                Assert.That(_inventory.TryGetGroundItem(tie.ItemId, out _), Is.True);
            }
        }

        [Test]
        public void 이탈_드롭된_장비는_재획득_금지_없이_바로_주울_수_있다()
        {
            EquipmentItem scissors = _inventory.CreateGroundItem(EquipmentKind.Scissors);
            _inventory.TryPickUp(Actor(ThiefA, PlayerRole.Thief), scissors.ItemId, false);
            _inventory.RemoveActor(ThiefA);

            EquipmentPickupResult result = _inventory.TryPickUp(Actor(ThiefB, PlayerRole.Thief), scissors.ItemId, false);

            Assert.That(result.Allowed, Is.True);
            Assert.That(_inventory.Carries(ThiefB, EquipmentKind.Scissors), Is.True);
        }

        [Test]
        public void 이탈_위치를_모르면_장비는_바닥_기록_없이_소멸한다()
        {
            // 이탈자 실물이 이미 사라져 놓을 자리가 없는 경우 — 실물 없는 바닥 기록은
            // "보이지 않는데 주울 수 있는" 유령 장비가 되므로 장부에도 남기지 않는다.
            _inventory.GrantBasicWeapon(ThiefA, EquipmentKind.TranquilizerGun);
            EquipmentItem scissors = _inventory.CreateGroundItem(EquipmentKind.Scissors);
            _inventory.TryPickUp(Actor(ThiefA, PlayerRole.Thief), scissors.ItemId, false);
            EquipmentItem tie = _inventory.CreateGroundItem(EquipmentKind.CableTie);
            _inventory.TryPickUp(Actor(Homeowner, PlayerRole.Homeowner), tie.ItemId, false);

            var removedThief = _inventory.RemoveActor(ThiefA, dropToGround: false);
            var removedOwner = _inventory.RemoveActor(Homeowner, dropToGround: false);

            Assert.That(removedThief.Count, Is.EqualTo(1), "기본 무기는 소멸 목록에도 없다");
            Assert.That(removedOwner.Count, Is.EqualTo(1));
            Assert.That(_inventory.Carries(ThiefA, EquipmentKind.Scissors), Is.False);
            Assert.That(_inventory.CableTieCount(Homeowner), Is.Zero);
            Assert.That(_inventory.TryGetGroundItem(scissors.ItemId, out _), Is.False, "바닥 기록이 없다");
            Assert.That(_inventory.TryGetGroundItem(removedOwner[0].ItemId, out _), Is.False);
        }

        // --- 설정 가드 ---

        [Test]
        public void 설정_default_우회는_생성자가_막는다()
        {
            Assert.Throws<ArgumentException>(() => new EquipmentInventory(
                _restraints, _moneyBag, _carSeats, default));
            Assert.Throws<ArgumentOutOfRangeException>(() => new EquipmentInventorySettings(1, Ban, MaxDist, 4));
        }
    }
}
