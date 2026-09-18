using GetOut.UI;
using NUnit.Framework;

namespace GetOut.Tests
{
    /// <summary>
    /// UI 효과음 선택 규칙 검사(S15P21E101-511).
    ///
    /// <para>
    /// <b>재는 것은 「어떤 사건이 어떤 소리가 되는가」다.</b> 소리 자체는 들어 봐야 알지만, 비활성 버튼을 눌렀을 때
    /// Click 이 나거나 취소 버튼에서 Back 이 아닌 소리가 나면 사용자는 UI 가 자기 입력을 잘못 읽었다고 느낀다.
    /// 그 매핑을 여기서 고정한다.
    /// </para>
    /// </summary>
    public sealed class UiSfxCueTests
    {
        [TestCase(false, false, false, UiSfxCue.Disabled)]
        [TestCase(false, true, false, UiSfxCue.Disabled)]
        [TestCase(false, false, true, UiSfxCue.Disabled)]
        [TestCase(true, false, false, UiSfxCue.Click)]
        [TestCase(true, true, false, UiSfxCue.Back)]
        [TestCase(true, false, true, UiSfxCue.None)]
        [TestCase(true, true, true, UiSfxCue.None)]
        public void Activate_MapsStateToCue(bool interactable, bool back, bool silent, UiSfxCue expected)
        {
            Assert.AreEqual(expected, UiSfxCues.ForActivate(interactable, back, silent));
        }

        [Test]
        public void Focus_OnlyInteractableTicks()
        {
            Assert.AreEqual(UiSfxCue.Hover, UiSfxCues.ForFocus(true));
            Assert.AreEqual(UiSfxCue.None, UiSfxCues.ForFocus(false));
        }

        [Test]
        public void ShouldPlay_NoneNeverPlays()
        {
            Assert.IsFalse(UiSfxCues.ShouldPlay(UiSfxCue.None, UiSfxCue.None, 0, 10));
        }

        [Test]
        public void ShouldPlay_SameCueWithinGuardIsDropped()
        {
            double last = 5.0;
            Assert.IsFalse(UiSfxCues.ShouldPlay(UiSfxCue.Click, UiSfxCue.Click, last, last + UiSfxCues.RepeatGuardSeconds * 0.5));
            Assert.IsTrue(UiSfxCues.ShouldPlay(UiSfxCue.Click, UiSfxCue.Click, last, last + UiSfxCues.RepeatGuardSeconds));
        }

        [Test]
        public void ShouldPlay_DifferentCueIgnoresGuard()
        {
            // 클릭 직후 모달이 열리며 Back 이 필요한 경우처럼, 다른 소리는 겹쳐도 각자 정보를 나른다.
            Assert.IsTrue(UiSfxCues.ShouldPlay(UiSfxCue.Back, UiSfxCue.Click, 5.0, 5.0));
        }
    }
}
