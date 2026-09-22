using System;
using GetOut.Interaction;
using NUnit.Framework;

namespace GetOut.Interaction.Tests
{
    // 일곱 번째 표면. 다른 여섯과 같은 성질(피어가 안 섞인다 · 발행 전에도 안전하다)에 더해
    // "탄약 개념이 없는 장비가 숫자로 새지 않는다"와 "잔탄은 장부의 인스턴스 값이다"를 고정한다.
    public sealed class WeaponLoadoutFeedTests
    {
        private const int PeerA = -101;
        private const int PeerB = -202;

        [SetUp]
        public void SetUp() => WeaponLoadoutFeed.ClearAll();

        [TearDown]
        public void TearDown() => WeaponLoadoutFeed.ClearAll();

        private static EquipmentSlotView Slot(EquipmentKind kind, int itemId, bool basic, int remaining) =>
            EquipmentSlotView.Of(new EquipmentItem(itemId, kind, basic), remaining, WeaponSettings.Default);

        private static WeaponLoadout Loadout(HandSlot held, EquipmentKind freeKind = EquipmentKind.FryingPan, int freeId = 2) =>
            new WeaponLoadout(true, held,
                Slot(EquipmentKind.TranquilizerGun, 1, true, 6),
                freeId == 0 ? EquipmentSlotView.Empty : Slot(freeKind, freeId, false, 3));

        // --- 표면의 성질 ---

        [Test]
        public void 최대_탄약은_설정값이_아니라_장부의_용량이다()
        {
            // 명부가 서면 마취총 용량은 도둑 수 × 3 으로 덮인다 — HUD 의 최대도 그 값이어야 한다(3/3·12/12).
            var ledger = new WeaponAmmoLedger(WeaponSettings.Default) { TranquilizerAmmoOverride = 12 };
            var tranq = new EquipmentItem(1, EquipmentKind.TranquilizerGun, true);
            EquipmentSlotView view = EquipmentSlotView.Of(in tranq, ledger.Remaining(in tranq), ledger.Capacity(tranq.Kind));
            Assert.AreEqual(12, view.Ammo);
            Assert.AreEqual(12, view.MaxAmmo);
            // 설정값 입구는 그대로 6 — 장부 없는 자리의 기본값.
            Assert.AreEqual(6, EquipmentSlotView.Of(in tranq, 6, WeaponSettings.Default).MaxAmmo);
            // 근접은 최대를 넘겨도 0.
            var pan = new EquipmentItem(2, EquipmentKind.FryingPan, false);
            Assert.AreEqual(0, EquipmentSlotView.Of(in pan, 0, 99).MaxAmmo);
        }

        [Test]
        public void 발행_전에는_감춰진다()
        {
            WeaponLoadout loadout = WeaponLoadoutFeed.Get(PeerA);

            Assert.IsFalse(loadout.IsShown);
            Assert.IsFalse(loadout.BasicWeapon.HasItem);
            Assert.IsFalse(loadout.FreeSlot.HasItem);
            Assert.IsFalse(loadout.TryGetHeld(out _));
        }

        [Test]
        public void 피어가_안_섞인다()
        {
            WeaponLoadoutFeed.Publish(PeerA, Loadout(HandSlot.BasicWeapon));
            WeaponLoadoutFeed.Publish(PeerB, Loadout(HandSlot.FreeSlot, EquipmentKind.BaseballBat, 9));

            Assert.AreEqual(HandSlot.BasicWeapon, WeaponLoadoutFeed.Get(PeerA).Held);
            Assert.AreEqual(HandSlot.FreeSlot, WeaponLoadoutFeed.Get(PeerB).Held);
            Assert.AreEqual(9, WeaponLoadoutFeed.Get(PeerB).FreeSlot.ItemId);
            Assert.AreEqual(2, WeaponLoadoutFeed.Get(PeerA).FreeSlot.ItemId);
        }

        [Test]
        public void 한_피어를_지워도_다른_피어는_남는다()
        {
            WeaponLoadoutFeed.Publish(PeerA, Loadout(HandSlot.BasicWeapon));
            WeaponLoadoutFeed.Publish(PeerB, Loadout(HandSlot.BasicWeapon));

            WeaponLoadoutFeed.Clear(PeerA);

            Assert.IsFalse(WeaponLoadoutFeed.Get(PeerA).IsShown);
            Assert.IsTrue(WeaponLoadoutFeed.Get(PeerB).IsShown);
        }

        [Test]
        public void 마지막_발행이_그_피어의_값이다()
        {
            WeaponLoadoutFeed.Publish(PeerA, Loadout(HandSlot.BasicWeapon));
            WeaponLoadoutFeed.Publish(PeerA, Loadout(HandSlot.FreeSlot));

            Assert.AreEqual(HandSlot.FreeSlot, WeaponLoadoutFeed.Get(PeerA).Held);
        }

        [Test]
        public void 전부_지우면_아무_피어도_안_남는다()
        {
            WeaponLoadoutFeed.Publish(PeerA, Loadout(HandSlot.BasicWeapon));
            WeaponLoadoutFeed.Publish(PeerB, Loadout(HandSlot.BasicWeapon));

            WeaponLoadoutFeed.ClearAll();

            Assert.IsFalse(WeaponLoadoutFeed.Get(PeerA).IsShown);
            Assert.IsFalse(WeaponLoadoutFeed.Get(PeerB).IsShown);
        }

        // --- 칸 값의 뜻 ---

        [Test]
        public void 탄약_개념은_원거리에만_있다_모든_종류()
        {
            // 종류가 늘어도 이 정합이 깨지지 않게 enum 전체를 돈다.
            foreach (EquipmentKind kind in Enum.GetValues(typeof(EquipmentKind)))
            {
                EquipmentSlotView view = Slot(kind, 7, false, 1);

                Assert.IsTrue(view.HasItem, kind.ToString());
                Assert.AreEqual(WeaponUseRule.IsRanged(kind), view.UsesAmmo, kind.ToString());
            }
        }

        [Test]
        public void 근접_무기는_장부의_무한대가_새지_않는다()
        {
            // 장부는 근접에 int.MaxValue 를 답한다 — 화면에는 "숫자 없음"으로 가야 한다.
            EquipmentSlotView pan = Slot(EquipmentKind.FryingPan, 3, false, int.MaxValue);

            Assert.IsFalse(pan.UsesAmmo);
            Assert.AreEqual(0, pan.Ammo);
            Assert.AreEqual(0, pan.MaxAmmo);
            Assert.IsFalse(pan.IsOutOfAmmo);
        }

        [Test]
        public void 도구도_탄약이_없다()
        {
            EquipmentSlotView crowbar = Slot(EquipmentKind.Crowbar, 4, false, int.MaxValue);

            Assert.IsTrue(crowbar.HasItem);
            Assert.IsFalse(crowbar.UsesAmmo);
            Assert.IsFalse(crowbar.IsOutOfAmmo);
        }

        [Test]
        public void 원거리의_최대_탄은_설정_종류_기본값이다()
        {
            Assert.AreEqual(6, Slot(EquipmentKind.TranquilizerGun, 1, true, 6).MaxAmmo);
            Assert.AreEqual(5, Slot(EquipmentKind.TaserGun, 1, true, 5).MaxAmmo);   // 2026-09-21: 3 → 5
        }

        [Test]
        public void 빈_칸은_HasItem_거짓_ItemId_0()
        {
            EquipmentSlotView empty = EquipmentSlotView.Of(default, 0, WeaponSettings.Default);

            Assert.IsFalse(empty.HasItem);
            Assert.AreEqual(0, empty.ItemId);
            Assert.IsFalse(empty.UsesAmmo);
        }

        [Test]
        public void 탄약_0은_소진이지_무기_없음이_아니다()
        {
            EquipmentSlotView empty = Slot(EquipmentKind.TaserGun, 1, true, 0);

            Assert.IsTrue(empty.HasItem);
            Assert.IsTrue(empty.UsesAmmo);
            Assert.AreEqual(0, empty.Ammo);
            Assert.IsTrue(empty.IsOutOfAmmo);
        }

        // --- 장부와 이어진다 ---

        [Test]
        public void 장부에서_한_발_쓰면_하나_준다_인스턴스별로()
        {
            var ledger = new WeaponAmmoLedger(WeaponSettings.Default);
            var mine = new EquipmentItem(1, EquipmentKind.TranquilizerGun, true);
            var picked = new EquipmentItem(5, EquipmentKind.TranquilizerGun, false);

            Assert.IsTrue(ledger.TryConsume(in mine));
            EquipmentSlotView mineView = EquipmentSlotView.Of(in mine, ledger.Remaining(in mine), WeaponSettings.Default);
            EquipmentSlotView pickedView = EquipmentSlotView.Of(in picked, ledger.Remaining(in picked), WeaponSettings.Default);

            Assert.AreEqual(5, mineView.Ammo);
            Assert.AreEqual(6, pickedView.Ammo);   // 다른 실물은 안 줄어든다
            Assert.IsFalse(mineView.IsOutOfAmmo);
        }

        [Test]
        public void 다_쓰면_소진이고_더_못_쓴다()
        {
            var ledger = new WeaponAmmoLedger(WeaponSettings.Default);
            var taser = new EquipmentItem(1, EquipmentKind.TaserGun, true);
            for (int i = 0; i < WeaponSettings.Default.TaserAmmo; i++)
            {
                Assert.IsTrue(ledger.TryConsume(in taser));
            }

            Assert.IsFalse(ledger.TryConsume(in taser));
            EquipmentSlotView view = EquipmentSlotView.Of(in taser, ledger.Remaining(in taser), WeaponSettings.Default);

            Assert.IsTrue(view.IsOutOfAmmo);
            Assert.IsTrue(view.HasItem);
        }

        // --- 손 ---

        [Test]
        public void 든_칸은_손이_가리킨다()
        {
            Assert.IsTrue(Loadout(HandSlot.BasicWeapon).TryGetHeld(out EquipmentSlotView basic));
            Assert.AreEqual(EquipmentKind.TranquilizerGun, basic.Kind);

            Assert.IsTrue(Loadout(HandSlot.FreeSlot).TryGetHeld(out EquipmentSlotView free));
            Assert.AreEqual(EquipmentKind.FryingPan, free.Kind);

            Assert.IsFalse(Loadout(HandSlot.Trap).TryGetHeld(out _));
        }

        [Test]
        public void 자유_칸이_비었으면_그_손은_성립하지_않는다()
        {
            // Host 의 손 재검증이 이런 손을 기본 무기로 되돌리지만, 표면은 그 사이 한 프레임도 거짓말하지 않는다.
            Assert.IsFalse(Loadout(HandSlot.FreeSlot, freeId: 0).TryGetHeld(out _));
        }
    }
}
