using GetOut.Core;
using NUnit.Framework;

public class LocalPlayerHealthTests
{
    [SetUp] public void SetUp() => LocalPlayerHealth.ResetForTests();

    [Test]
    public void Clear_이전게시자는_새값을_지우지_못한다()
    {
        var oldAvatar = new object();
        var newAvatar = new object();
        const int scene = 1;

        LocalPlayerHealth.Publish(scene, oldAvatar, 100f, 100f);
        LocalPlayerHealth.Publish(scene, newAvatar, 80f, 100f); // 새 아바타가 소유권 가져감
        LocalPlayerHealth.Clear(scene, oldAvatar);                 // 뒤늦게 도착한 이전 정리

        Assert.IsTrue(LocalPlayerHealth.TryGet(scene, out var cur, out _));
        Assert.AreEqual(80f, cur);

    }
    [Test]
    public void Clear_중복호출_두번째는_무해()
    {
        var avater = new object();
        const int scene = 1;

        LocalPlayerHealth.Publish(scene, avater, 100f, 100f);
        LocalPlayerHealth.Clear(scene, avater);
        LocalPlayerHealth.Clear(scene, avater);

        Assert.IsFalse(LocalPlayerHealth.TryGet(scene, out _, out _));
    }
    [Test]
    public void Clear_다른씬키_영향없음()
    {
        var a = new object();
        var b = new object();

        LocalPlayerHealth.Publish(1, a, 100f, 100f);
        LocalPlayerHealth.Publish(2, b, 50f, 100f);
        LocalPlayerHealth.Clear(1, a);

        Assert.IsFalse(LocalPlayerHealth.TryGet(1, out _, out _));
        Assert.IsTrue(LocalPlayerHealth.TryGet(2, out var cur, out _));
        Assert.AreEqual(50f, cur);
    }
    [Test]
    public void Publish_새게시자_소유권_이전()
    {
        var oldAvatar = new object();
        var newAvatar = new object();
        const int scene = 1;

        LocalPlayerHealth.Publish(scene, oldAvatar, 100f, 100f);
        LocalPlayerHealth.Publish(scene, newAvatar, 80f, 100f);
        LocalPlayerHealth.Clear(scene, newAvatar);   // 새 게시자는 지울 수 있어야

        Assert.IsFalse(LocalPlayerHealth.TryGet(scene, out _, out _));
    }
    [Test]
    public void TryGet_미게시_false()
    {
        Assert.IsFalse(LocalPlayerHealth.TryGet(999, out var cur, out var max));
        Assert.AreEqual(0f, cur);
        Assert.AreEqual(0f, max);
    }
    [Test]
    public void Changed_게시한_씬핸들과_값을_그대로_전달()
    {
        int gotScene = 0; float gotCur = 0f, gotMax = 0f;
        LocalPlayerHealth.Changed += (s, c, m) => { gotScene = s; gotCur = c; gotMax = m; };

        LocalPlayerHealth.Publish(7, new object(), 42f, 100f);

        Assert.AreEqual(7, gotScene);
        Assert.AreEqual(42f, gotCur);
        Assert.AreEqual(100f, gotMax);
    }
}
