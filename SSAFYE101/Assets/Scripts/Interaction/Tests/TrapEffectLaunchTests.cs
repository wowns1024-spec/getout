using System;
using GetOut.Core;
using NUnit.Framework;

namespace GetOut.Interaction.Tests
{
    // 발사 축(바운스 패드) — 값이 그대로 실리고, 없으면 쏘지 않으며, 음수는 생성자가 막는다.
    public sealed class TrapEffectLaunchTests
    {
        private static TrapEffect Plain() =>
            new TrapEffect(alertsOnTrigger: true, moveSpeedMultiplier: 1f, effectSeconds: 0f,
                incapacitationOnTrigger: IncapacitationKind.None, damage: 0f, dropsMoneyBag: true, consumedOnTrigger: false);

        [Test]
        public void 발사_값이_없으면_쏘지_않는다()
        {
            TrapEffect effect = Plain();
            Assert.IsFalse(effect.Launches);
            Assert.AreEqual(0f, effect.LaunchUpwardSpeed);
            Assert.AreEqual(0f, effect.LaunchStunSeconds);
        }

        [Test]
        public void 발사_값은_그대로_실린다()
        {
            // 발동 틱에는 행동 불가가 없어야 한다 — 있으면 Player 가 "행동 불가 중 발사"로 버린다.
            TrapEffect effect = new TrapEffect(alertsOnTrigger: true, moveSpeedMultiplier: 1f, effectSeconds: 0f,
                incapacitationOnTrigger: IncapacitationKind.None, damage: 0f, dropsMoneyBag: true, consumedOnTrigger: false,
                launchUpwardSpeed: 12f, launchStunDelaySeconds: 1.22f, launchStunSeconds: 1f);

            Assert.IsTrue(effect.Launches);
            Assert.AreEqual(12f, effect.LaunchUpwardSpeed);
            Assert.AreEqual(1.22f, effect.LaunchStunDelaySeconds, 1e-6f);
            Assert.AreEqual(1f, effect.LaunchStunSeconds);
            Assert.AreEqual(IncapacitationKind.None, effect.IncapacitationOnTrigger);
        }

        [Test]
        public void 음수_발사_값은_막는다()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new TrapEffect(true, 1f, 0f, IncapacitationKind.None, 0f, true, false,
                launchUpwardSpeed: -1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TrapEffect(true, 1f, 0f, IncapacitationKind.None, 0f, true, false,
                launchUpwardSpeed: 12f, launchStunSeconds: -1f));
        }
    }
}
