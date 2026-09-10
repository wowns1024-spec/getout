using GetOut.Core;
using NUnit.Framework;

public class LocalAvatarCameraTests
{
    [SetUp] public void SetUp() => LocalAvatarCamera.ResetForTests();

    [Test]
    public void 준비_등록하면_IsReady가_true다
()
    {
        LocalAvatarCamera.SetReady(7, true);

        Assert.AreEqual(true, LocalAvatarCamera.IsReady(7));
    }

    [Test]
    public void 해제하면_IsReady가_false다()
    {
        LocalAvatarCamera.SetReady(7, true);
        LocalAvatarCamera.SetReady(7, false);

        Assert.AreEqual(false, LocalAvatarCamera.IsReady(7));
    }
    [Test]
    public void 같은_상태_반복은_이벤트를_한_번만_발화한다()
    {
        int readyCount = 0, lostCount = 0;
        LocalAvatarCamera.Ready += _ => readyCount++;
        LocalAvatarCamera.Lost += _ => lostCount++;

        LocalAvatarCamera.SetReady(7, true);
        LocalAvatarCamera.SetReady(7, true);    //변화없음

        Assert.AreEqual(1, readyCount);

        LocalAvatarCamera.SetReady(7, false);
        LocalAvatarCamera.SetReady(7, false);

        Assert.AreEqual(1, lostCount);
    }

}
