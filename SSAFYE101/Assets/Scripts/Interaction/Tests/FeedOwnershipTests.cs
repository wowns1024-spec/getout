using GetOut.Interaction;
using NUnit.Framework;

namespace GetOut.Interaction.Tests
{
    // 표면의 게시자 소유권 — 옛 릴레이의 늦은 정리가 새 릴레이의 값을 지우지 않는다.
    // 세 표면(십자선·함정 휠·무기)이 같은 규칙(FeedOwnership)을 쓰므로 무기 표면으로 규칙을 재고,
    // 나머지 둘은 배선만 확인한다.
    public sealed class FeedOwnershipTests
    {
        private const int Peer = -303;
        private readonly object _oldRelay = new object();
        private readonly object _newRelay = new object();

        // AimStateFeed 는 Vector3(UnityEngine) 를 물어 Unity 밖 러너에서는 못 세운다 — 십자선 검사만 따로 지운다.
        [SetUp]
        public void SetUp()
        {
            WeaponLoadoutFeed.ClearAll();
            TrapLoadoutFeed.ClearAll();
        }

        [TearDown]
        public void TearDown() => SetUp();

        private static WeaponLoadout Shown() => new WeaponLoadout(true, HandSlot.BasicWeapon,
            EquipmentSlotView.Of(new EquipmentItem(1, EquipmentKind.TaserGun, true), 3, WeaponSettings.Default), EquipmentSlotView.Empty);

        [Test]
        public void 남의_늦은_정리는_새_값을_안_지운다()
        {
            WeaponLoadoutFeed.Publish(Peer, Shown(), _oldRelay);
            WeaponLoadoutFeed.Publish(Peer, Shown(), _newRelay);   // 새 릴레이가 먼저 게시했다

            WeaponLoadoutFeed.Clear(Peer, _oldRelay);              // 옛 릴레이의 Despawned 가 뒤늦게 온다

            Assert.IsTrue(WeaponLoadoutFeed.Get(Peer).IsShown, "옛 게시자의 정리가 새 값을 지웠다");
        }

        [Test]
        public void 내_정리는_지운다()
        {
            WeaponLoadoutFeed.Publish(Peer, Shown(), _newRelay);

            WeaponLoadoutFeed.Clear(Peer, _newRelay);

            Assert.IsFalse(WeaponLoadoutFeed.Get(Peer).IsShown);
        }

        [Test]
        public void 정상_순서_옛_정리_뒤_새_게시도_새_값이_산다()
        {
            WeaponLoadoutFeed.Publish(Peer, Shown(), _oldRelay);
            WeaponLoadoutFeed.Clear(Peer, _oldRelay);
            Assert.IsFalse(WeaponLoadoutFeed.Get(Peer).IsShown);

            WeaponLoadoutFeed.Publish(Peer, Shown(), _newRelay);

            Assert.IsTrue(WeaponLoadoutFeed.Get(Peer).IsShown);
        }

        [Test]
        public void 소유자_없는_정리는_무조건_지운다()
        {
            // 옛 시그니처(게시자 없음) — 테스트·단독 검증이 그대로 돈다.
            WeaponLoadoutFeed.Publish(Peer, Shown(), _newRelay);

            WeaponLoadoutFeed.Clear(Peer);

            Assert.IsFalse(WeaponLoadoutFeed.Get(Peer).IsShown);
        }

        [Test]
        public void 소유자_없이_게시한_값은_누구의_정리로도_지워진다()
        {
            WeaponLoadoutFeed.Publish(Peer, Shown());

            WeaponLoadoutFeed.Clear(Peer, _oldRelay);

            Assert.IsFalse(WeaponLoadoutFeed.Get(Peer).IsShown);
        }

        [Test]
        public void 십자선과_함정_휠도_같은_규칙이다()
        {
            AimStateFeed.ClearAll();
            AimStateFeed.Publish(Peer, new AimState(true, false, false, default, AimWeaponTarget.None, 0f, 0, default), _newRelay);
            TrapLoadoutFeed.Publish(Peer, new TrapLoadout(true, null, TrapKind.None, 0, 28), _newRelay);

            AimStateFeed.Clear(Peer, _oldRelay);
            TrapLoadoutFeed.Clear(Peer, _oldRelay);
            Assert.IsTrue(AimStateFeed.Get(Peer).IsShown);
            Assert.IsTrue(TrapLoadoutFeed.Get(Peer).IsShown);

            AimStateFeed.Clear(Peer, _newRelay);
            TrapLoadoutFeed.Clear(Peer, _newRelay);
            Assert.IsFalse(AimStateFeed.Get(Peer).IsShown);
            Assert.IsFalse(TrapLoadoutFeed.Get(Peer).IsShown);
            AimStateFeed.ClearAll();
        }
    }
}
