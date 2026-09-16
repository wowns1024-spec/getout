using GetOut.UI;
using NUnit.Framework;

namespace GetOut.Tests
{
    public sealed class HudFeedbackLayoutTests
    {
        private const int Scene = -397916;
        private readonly object _first = new(), _second = new();

        [TearDown]
        public void Cleanup()
        {
            HudFeedbackLayout.Release(Scene, _first);
            HudFeedbackLayout.Release(Scene, _second);
            HudFeedbackLayout.Release(Scene - 1, _first);
        }

        [Test]
        public void CentralFeedbackRequiresEveryOwnerToRelease()
        {
            HudFeedbackLayout.SetCentralFeedback(Scene, _first, true);
            HudFeedbackLayout.SetCentralFeedback(Scene, _second, true);
            HudFeedbackLayout.Release(Scene, _first);
            Assert.That(HudFeedbackLayout.HasCentralFeedback(Scene), Is.True);
            HudFeedbackLayout.Release(Scene, _second);
            Assert.That(HudFeedbackLayout.HasCentralFeedback(Scene), Is.False);
        }

        [Test]
        public void NoticeUsesLowestVisibleBottomAndRestoresDefault()
        {
            HudFeedbackLayout.SetTopNotice(Scene, _first, -250);
            HudFeedbackLayout.SetTopNotice(Scene, _second, -290);
            Assert.That(HudFeedbackLayout.TrapNoticeTop(Scene), Is.EqualTo(-302));
            HudFeedbackLayout.Release(Scene, _second);
            Assert.That(HudFeedbackLayout.TrapNoticeTop(Scene), Is.EqualTo(-262));
            HudFeedbackLayout.Release(Scene, _first);
            Assert.That(HudFeedbackLayout.TrapNoticeTop(Scene), Is.EqualTo(-150));
        }

        [Test]
        public void SceneAndPresentationChannelsRemainIndependent()
        {
            HudFeedbackLayout.SetCentralFeedback(Scene, _first, true);
            HudFeedbackLayout.SetTopNotice(Scene - 1, _first, -250);
            Assert.That(HudFeedbackLayout.HasCentralFeedback(Scene - 1), Is.False);
            Assert.That(HudFeedbackLayout.TrapNoticeTop(Scene), Is.EqualTo(-150));
            HudFeedbackLayout.Release(Scene, _first);
            Assert.That(HudFeedbackLayout.TrapNoticeTop(Scene - 1), Is.EqualTo(-262));
        }

        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void InvalidNoticeGeometryReleasesPreviousArea(float value)
        {
            HudFeedbackLayout.SetTopNotice(Scene, _first, -250);
            HudFeedbackLayout.SetTopNotice(Scene, _first, value);
            Assert.That(HudFeedbackLayout.TrapNoticeTop(Scene), Is.EqualTo(-150));
        }
    }
}
