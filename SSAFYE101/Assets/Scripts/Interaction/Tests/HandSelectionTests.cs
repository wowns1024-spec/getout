using System;
using NUnit.Framework;
using GetOut.Core;

namespace GetOut.Interaction.Tests
{
    // 손 선택 규칙(숫자키 무기 칸·함정 휠·재고 변화 뒤 재검증·손 잠금)의 단위 검증 — 키 배정 A안(2026-09-06).
    public class HandSelectionTests
    {
        private const int Homeowner = 1;
        private const int Thief = 2;
        private const float MaxDist = 3f;

        // IIncapacitationSource 스텁 — 배우 하나의 상태만 흉내 낸다.
        private sealed class IncapacitationStub : IIncapacitationSource
        {
            public int ActorId;
            public IncapacitationKind Kind = IncapacitationKind.None;

            public bool TryGetIncapacitation(int actorId, out IncapacitationKind kind)
            {
                kind = actorId == ActorId ? Kind : IncapacitationKind.None;
                return kind != IncapacitationKind.None;
            }
        }

        private RestraintLedger _restraints;
        private MoneyBagLedger _moneyBag;
        private EquipmentInventory _inventory;
        private TrapInventory _traps;
        private IncapacitationStub _incapacitation;

        [SetUp]
        public void SetUp()
        {
            _restraints = new RestraintLedger();
            _moneyBag = new MoneyBagLedger(_restraints, new MoneyBagSettings(0.5f, MaxDist));
            var carSeats = new CarSeats(new CarEscapeSettings(2f, MaxDist, 4));
            _inventory = new EquipmentInventory(_restraints, _moneyBag, carSeats,
                new EquipmentInventorySettings(2, 0.5f, MaxDist, 4));
            _traps = new TrapInventory(28);
            _incapacitation = new IncapacitationStub { ActorId = Homeowner };
        }

        private static ActorSnapshot Actor(int id, PlayerRole role)
            => new ActorSnapshot(id, role, 1f, true, IncapacitationKind.None, 100f);

        private void PickUp(int actorId, PlayerRole role, EquipmentKind kind)
        {
            EquipmentItem item = _inventory.CreateGroundItem(kind);
            Assert.That(_inventory.TryPickUp(Actor(actorId, role), item.ItemId, false).Allowed, Is.True, $"{kind} 획득 전제");
        }

        private void CarryMoneyBag(int actorId, PlayerRole role)
        {
            Assert.That(_moneyBag.ReleaseFromSafe(), Is.True, "금고 개방 전제");
            Assert.That(_moneyBag.TryPickUp(Actor(actorId, role)).Allowed, Is.True, "돈보따리 획득 전제");
        }

        // --- 손 잠금 ---

        [Test]
        public void 손바꾸기_정상이면_허용()
        {
            Assert.That(HandSelection.CanChangeHand(_incapacitation, _restraints, Homeowner, out InputDenyReason reason), Is.True);
            Assert.That(reason, Is.EqualTo(InputDenyReason.None));
        }

        [Test]
        public void 손바꾸기_수면_행동불가_기절_중엔_ActorIncapacitated()
        {
            foreach (IncapacitationKind kind in new[] { IncapacitationKind.Asleep, IncapacitationKind.Disabled, IncapacitationKind.KnockedOut })
            {
                _incapacitation.Kind = kind;
                Assert.That(HandSelection.CanChangeHand(_incapacitation, _restraints, Homeowner, out InputDenyReason reason), Is.False, kind.ToString());
                Assert.That(reason, Is.EqualTo(InputDenyReason.ActorIncapacitated), kind.ToString());
            }
        }

        [Test]
        public void 손바꾸기_속박_중엔_ActorRestrained()
        {
            _restraints.Restrain(Thief);

            Assert.That(HandSelection.CanChangeHand(_incapacitation, _restraints, Thief, out InputDenyReason reason), Is.False);
            Assert.That(reason, Is.EqualTo(InputDenyReason.ActorRestrained));
            // 다른 배우의 상태는 내 손과 무관하다.
            Assert.That(HandSelection.CanChangeHand(_incapacitation, _restraints, Homeowner, out _), Is.True);
        }

        // --- 숫자키 ---

        [Test]
        public void 숫자1_기본무기_지급_전에는_EmptySlot()
        {
            bool ok = HandSelection.TrySelectSlot(_inventory, Homeowner, 1, out _, out InputDenyReason reason);

            Assert.That(ok, Is.False);
            Assert.That(reason, Is.EqualTo(InputDenyReason.EmptySlot));
        }

        [Test]
        public void 숫자1_기본무기가_있으면_BasicWeapon()
        {
            _inventory.GrantBasicWeapon(Homeowner, EquipmentKind.TranquilizerGun);

            bool ok = HandSelection.TrySelectSlot(_inventory, Homeowner, 1, out HandSlot slot, out InputDenyReason reason);

            Assert.That(ok, Is.True);
            Assert.That(slot, Is.EqualTo(HandSlot.BasicWeapon));
            Assert.That(reason, Is.EqualTo(InputDenyReason.None));
        }

        // 빈 자유 칸도 고를 수 있다 — 고르면 맨손이 되고, 그 맨손이 "이 칸은 비었다"는 대답이다
        // (사용자 결정 2026-09-18). 예전에는 EmptySlot 으로 거절해 손이 그대로였고, 화면에 아무 변화가
        // 없어 키가 안 먹는 것으로 읽혔다.
        [Test]
        public void 숫자2_자유칸이_비어도_고를_수_있다_맨손이_된다()
        {
            _inventory.GrantBasicWeapon(Thief, EquipmentKind.TaserGun);

            bool ok = HandSelection.TrySelectSlot(_inventory, Thief, 2, out HandSlot slot, out InputDenyReason reason);

            Assert.That(ok, Is.True);
            Assert.That(slot, Is.EqualTo(HandSlot.FreeSlot));
            Assert.That(reason, Is.EqualTo(InputDenyReason.None));
            Assert.That(_inventory.TryGetDroppableItem(Thief, out _), Is.False, "칸은 비어 있다");
        }

        [Test]
        public void 숫자2_자유칸의_도구도_손에_든다_다만_무기는_아니다()
        {
            _inventory.GrantBasicWeapon(Thief, EquipmentKind.TaserGun);
            PickUp(Thief, PlayerRole.Thief, EquipmentKind.Crowbar);

            Assert.That(HandSelection.TrySelectSlot(_inventory, Thief, 2, out HandSlot slot, out _), Is.True);
            Assert.That(slot, Is.EqualTo(HandSlot.FreeSlot));
            Assert.That(HandSelection.TryGetHeldWeapon(_inventory, Thief, HandSlot.FreeSlot, out _), Is.False);
        }

        // 자유 칸이 차 있어도 3·4는 예약이다 — "빈 자유 칸"과 구분해야 3번이 자유 칸으로 새는 회귀를 잡는다(변이 검사 2026-09-06).
        [Test]
        public void 숫자3_4_예약칸은_EmptySlot()
        {
            _inventory.GrantBasicWeapon(Homeowner, EquipmentKind.TranquilizerGun);
            PickUp(Homeowner, PlayerRole.Homeowner, EquipmentKind.FryingPan);
            Assert.That(HandSelection.TrySelectSlot(_inventory, Homeowner, 2, out _, out _), Is.True, "자유 칸은 찼다");

            Assert.That(HandSelection.TrySelectSlot(_inventory, Homeowner, 3, out _, out InputDenyReason r3), Is.False);
            Assert.That(HandSelection.TrySelectSlot(_inventory, Homeowner, 4, out _, out InputDenyReason r4), Is.False);
            Assert.That(r3, Is.EqualTo(InputDenyReason.EmptySlot));
            Assert.That(r4, Is.EqualTo(InputDenyReason.EmptySlot));
        }

        // --- 함정 휠 ---

        [Test]
        public void 함정_보유_0이면_NoTrapCarried_있으면_든다()
        {
            Assert.That(HandSelection.CanHoldTrap(_traps, _moneyBag, Homeowner, TrapKind.Lego, out InputDenyReason none), Is.False);
            Assert.That(none, Is.EqualTo(InputDenyReason.NoTrapCarried));
            Assert.That(HandSelection.CanHoldTrap(_traps, _moneyBag, Homeowner, TrapKind.None, out _), Is.False);

            _traps.Grant(Homeowner, TrapKind.Lego, 1);

            Assert.That(HandSelection.CanHoldTrap(_traps, _moneyBag, Homeowner, TrapKind.Lego, out InputDenyReason ok), Is.True);
            Assert.That(ok, Is.EqualTo(InputDenyReason.None));
            Assert.That(HandSelection.CanHoldTrap(_traps, _moneyBag, Homeowner, TrapKind.Banana, out _), Is.False);
            Assert.That(HandSelection.CanHoldTrap(_traps, _moneyBag, Thief, TrapKind.Lego, out _), Is.False);
        }

        // "돈보따리를 든 캐릭터는 … 일반 장비를 사용할 수 없다" — 함정 슬롯도 잠긴다(사용자 확정 2026-09-06).
        [Test]
        public void 함정_돈보따리_운반_중엔_CarryingMoneyBag()
        {
            _traps.Grant(Homeowner, TrapKind.Lego, 1);
            CarryMoneyBag(Homeowner, PlayerRole.Homeowner);

            Assert.That(HandSelection.CanHoldTrap(_traps, _moneyBag, Homeowner, TrapKind.Lego, out InputDenyReason reason), Is.False);
            Assert.That(reason, Is.EqualTo(InputDenyReason.CarryingMoneyBag));
        }

        // 보유 0이 운반보다 먼저다 — 함정 없는 도둑이 돈보따리를 들고 휠을 열어도 "운반 중"이 아니라 "함정 없음".
        [Test]
        public void 함정_보유_0이_운반보다_먼저_걸린다()
        {
            CarryMoneyBag(Thief, PlayerRole.Thief);

            Assert.That(HandSelection.CanHoldTrap(_traps, _moneyBag, Thief, TrapKind.Lego, out InputDenyReason reason), Is.False);
            Assert.That(reason, Is.EqualTo(InputDenyReason.NoTrapCarried));
        }

        // --- 재검증 ---

        // 자유 칸을 떨궈도 그 칸에 머문다 — 빈 칸도 고를 수 있게 된 결정(2026-09-18)의 나머지 반쪽이다.
        // 되돌리면 「2번을 눌렀는데 총이 그대로」가 다시 난다(사용자 지적 2026-09-19).
        [Test]
        public void 재검증_자유칸을_떨궈도_맨손으로_머문다()
        {
            _inventory.GrantBasicWeapon(Homeowner, EquipmentKind.TranquilizerGun);
            PickUp(Homeowner, PlayerRole.Homeowner, EquipmentKind.FryingPan);
            TrapKind kind = TrapKind.None;
            Assert.That(HandSelection.Revalidate(_inventory, _traps, _moneyBag, Homeowner, HandSlot.FreeSlot, ref kind),
                Is.EqualTo(HandSlot.FreeSlot));

            _inventory.TryDrop(Actor(Homeowner, PlayerRole.Homeowner), EquipmentKind.FryingPan, true);
            Assert.That(_inventory.TryGetDroppableItem(Homeowner, out _), Is.False, "드롭 전제");

            Assert.That(HandSelection.Revalidate(_inventory, _traps, _moneyBag, Homeowner, HandSlot.FreeSlot, ref kind),
                Is.EqualTo(HandSlot.FreeSlot));
            Assert.That(HandSelection.TryGetHeldItem(_inventory, Homeowner, HandSlot.FreeSlot, out _), Is.False,
                "그 칸에 머물지만 손에 든 것은 없다 — 맨손이 화면에 떠야 한다");
        }

        [Test]
        public void 재검증_든_종류가_떨어지면_다음_보유_종류로_넘어간다()
        {
            _traps.Grant(Homeowner, TrapKind.Lego, 1);
            _traps.Grant(Homeowner, TrapKind.Slime, 2);
            TrapKind kind = TrapKind.Lego;
            Assert.That(HandSelection.Revalidate(_inventory, _traps, _moneyBag, Homeowner, HandSlot.Trap, ref kind), Is.EqualTo(HandSlot.Trap));
            Assert.That(kind, Is.EqualTo(TrapKind.Lego));

            _traps.TryConsume(Homeowner, TrapKind.Lego);

            Assert.That(HandSelection.Revalidate(_inventory, _traps, _moneyBag, Homeowner, HandSlot.Trap, ref kind), Is.EqualTo(HandSlot.Trap));
            Assert.That(kind, Is.EqualTo(TrapKind.Slime));
        }

        [Test]
        public void 재검증_앞_순서_종류만_남아도_돌아서_찾는다()
        {
            _traps.Grant(Homeowner, TrapKind.Lego, 1);
            _traps.Grant(Homeowner, TrapKind.Slime, 1);
            TrapKind kind = TrapKind.Slime;
            _traps.TryConsume(Homeowner, TrapKind.Slime);

            Assert.That(HandSelection.Revalidate(_inventory, _traps, _moneyBag, Homeowner, HandSlot.Trap, ref kind), Is.EqualTo(HandSlot.Trap));
            Assert.That(kind, Is.EqualTo(TrapKind.Lego));
        }

        [Test]
        public void 재검증_함정이_다_떨어지면_기본무기로_돌아간다()
        {
            _traps.Grant(Homeowner, TrapKind.Banana, 1);
            TrapKind kind = TrapKind.Banana;
            _traps.TryConsume(Homeowner, TrapKind.Banana);

            Assert.That(HandSelection.Revalidate(_inventory, _traps, _moneyBag, Homeowner, HandSlot.Trap, ref kind), Is.EqualTo(HandSlot.BasicWeapon));
            Assert.That(kind, Is.EqualTo(TrapKind.None));
        }

        // 함정을 든 채 돈보따리를 주우면 손이 기본 무기로 돌아간다 — 함정 슬롯 잠금의 재검증 쪽.
        [Test]
        public void 재검증_돈보따리를_들면_함정_손이_기본무기로_돌아간다()
        {
            _traps.Grant(Homeowner, TrapKind.Lego, 4);
            TrapKind kind = TrapKind.Lego;
            Assert.That(HandSelection.Revalidate(_inventory, _traps, _moneyBag, Homeowner, HandSlot.Trap, ref kind), Is.EqualTo(HandSlot.Trap));

            CarryMoneyBag(Homeowner, PlayerRole.Homeowner);

            Assert.That(HandSelection.Revalidate(_inventory, _traps, _moneyBag, Homeowner, HandSlot.Trap, ref kind), Is.EqualTo(HandSlot.BasicWeapon));
            Assert.That(kind, Is.EqualTo(TrapKind.None));
            Assert.That(_traps.CountOf(Homeowner, TrapKind.Lego), Is.EqualTo(4), "재고는 그대로다 — 손만 돌아간다");
        }

        [Test]
        public void 재검증_기본무기_손은_늘_그대로다()
        {
            TrapKind kind = TrapKind.Lego;

            Assert.That(HandSelection.Revalidate(_inventory, _traps, _moneyBag, Homeowner, HandSlot.BasicWeapon, ref kind), Is.EqualTo(HandSlot.BasicWeapon));
            Assert.That(kind, Is.EqualTo(TrapKind.None));
        }

        // --- 든 무기 ---

        [Test]
        public void 든무기_기본칸은_기본무기_자유칸은_무기일_때만_함정은_없다()
        {
            _inventory.GrantBasicWeapon(Homeowner, EquipmentKind.TranquilizerGun);
            PickUp(Homeowner, PlayerRole.Homeowner, EquipmentKind.FryingPan);

            Assert.That(HandSelection.TryGetHeldWeapon(_inventory, Homeowner, HandSlot.BasicWeapon, out EquipmentItem basic), Is.True);
            Assert.That(basic.Kind, Is.EqualTo(EquipmentKind.TranquilizerGun));
            Assert.That(basic.IsBasicIssue, Is.True);
            Assert.That(HandSelection.TryGetHeldWeapon(_inventory, Homeowner, HandSlot.FreeSlot, out EquipmentItem pan), Is.True);
            Assert.That(pan.Kind, Is.EqualTo(EquipmentKind.FryingPan));
            Assert.That(HandSelection.TryGetHeldWeapon(_inventory, Homeowner, HandSlot.Trap, out _), Is.False);
        }

        [Test]
        public void 든무기_지급_전_기본칸은_무기가_없다()
        {
            Assert.That(HandSelection.TryGetHeldWeapon(_inventory, Homeowner, HandSlot.BasicWeapon, out _), Is.False);
        }

        [Test]
        public void null_장부는_거부한다()
        {
            Assert.Throws<ArgumentNullException>(() => HandSelection.CanChangeHand(null, _restraints, Homeowner, out _));
            Assert.Throws<ArgumentNullException>(() => HandSelection.CanChangeHand(_incapacitation, null, Homeowner, out _));
            Assert.Throws<ArgumentNullException>(() => HandSelection.TrySelectSlot(null, Homeowner, 1, out _, out _));
            Assert.Throws<ArgumentNullException>(() => HandSelection.CanHoldTrap(null, _moneyBag, Homeowner, TrapKind.Lego, out _));
            Assert.Throws<ArgumentNullException>(() => HandSelection.CanHoldTrap(_traps, null, Homeowner, TrapKind.Lego, out _));
            Assert.Throws<ArgumentNullException>(() => HandSelection.TryGetHeldWeapon(null, Homeowner, HandSlot.BasicWeapon, out _));
            TrapKind kind = TrapKind.None;
            Assert.Throws<ArgumentNullException>(() => HandSelection.Revalidate(null, _traps, _moneyBag, Homeowner, HandSlot.FreeSlot, ref kind));
            Assert.Throws<ArgumentNullException>(() => HandSelection.Revalidate(_inventory, null, _moneyBag, Homeowner, HandSlot.Trap, ref kind));
            Assert.Throws<ArgumentNullException>(() => HandSelection.Revalidate(_inventory, _traps, null, Homeowner, HandSlot.Trap, ref kind));
        }
    }
}
