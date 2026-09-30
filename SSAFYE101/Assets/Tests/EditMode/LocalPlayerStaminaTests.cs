using System;
using System.Text.RegularExpressions;
using GetOut.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// S15P21E101-476 — LocalPlayerStamina 계약 테스트. LocalPlayerHealthTests 와 같은 갈래로 두고,
/// MR !550 리뷰에서 비어 있던 자리(Clear 소유권 · Cleared 발화 조건 · 구독자 예외 격리)를 채운다.
public class LocalPlayerStaminaTests
{
    [SetUp] public void SetUp() => LocalPlayerStamina.ResetForTests();

    [Test]
    public void Clear_이전게시자는_새값을_지우지_못한다()
    {
        // 재스폰 경로 — 새 아바타 Spawned 가 옛 아바타 OnDestroy 보다 먼저 도는 경우
        var oldAvatar = new object();
        var newAvatar = new object();
        const int scene = 1;

        LocalPlayerStamina.Publish(scene, oldAvatar, 100f, 100f);
        LocalPlayerStamina.Publish(scene, newAvatar, 60f, 100f);   // 새 아바타가 소유권 가져감
        LocalPlayerStamina.Clear(scene, oldAvatar);                // 뒤늦게 도착한 이전 정리

        Assert.IsTrue(LocalPlayerStamina.TryGet(scene, out var cur, out _));
        Assert.AreEqual(60f, cur);
    }

    [Test]
    public void Clear_중복호출_두번째는_무해()
    {
        // PlayerMovementController 는 Despawned 와 OnDestroy 양쪽에서 Clear 를 부른다
        var avatar = new object();
        const int scene = 1;

        LocalPlayerStamina.Publish(scene, avatar, 100f, 100f);
        LocalPlayerStamina.Clear(scene, avatar);
        LocalPlayerStamina.Clear(scene, avatar);

        Assert.IsFalse(LocalPlayerStamina.TryGet(scene, out _, out _));
    }

    [Test]
    public void Clear_다른씬키_영향없음()
    {
        // 멀티피어 — 씬 핸들로 격리된다
        var a = new object();
        var b = new object();

        LocalPlayerStamina.Publish(1, a, 100f, 100f);
        LocalPlayerStamina.Publish(2, b, 40f, 100f);
        LocalPlayerStamina.Clear(1, a);

        Assert.IsFalse(LocalPlayerStamina.TryGet(1, out _, out _));
        Assert.IsTrue(LocalPlayerStamina.TryGet(2, out var cur, out _));
        Assert.AreEqual(40f, cur);
    }

    [Test]
    public void Publish_새게시자_소유권_이전()
    {
        var oldAvatar = new object();
        var newAvatar = new object();
        const int scene = 1;

        LocalPlayerStamina.Publish(scene, oldAvatar, 100f, 100f);
        LocalPlayerStamina.Publish(scene, newAvatar, 60f, 100f);
        LocalPlayerStamina.Clear(scene, newAvatar);   // 새 게시자는 지울 수 있어야

        Assert.IsFalse(LocalPlayerStamina.TryGet(scene, out _, out _));
    }

    [Test]
    public void TryGet_미게시_false()
    {
        // 게시자가 없으면 UI 는 막대를 숨긴다 — 0 으로 그리지 않는다
        Assert.IsFalse(LocalPlayerStamina.TryGet(999, out var cur, out var max));
        Assert.AreEqual(0f, cur);
        Assert.AreEqual(0f, max);
    }

    [Test]
    public void TryGet_게시값과_최대치를_그대로_돌려준다()
    {
        LocalPlayerStamina.Publish(3, new object(), 12.5f, 100f);

        Assert.IsTrue(LocalPlayerStamina.TryGet(3, out var cur, out var max));
        Assert.AreEqual(12.5f, cur);
        Assert.AreEqual(100f, max);
    }

    [Test]
    public void Changed_게시한_씬핸들과_값을_그대로_전달()
    {
        int gotScene = 0; float gotCur = 0f, gotMax = 0f;
        LocalPlayerStamina.Changed += (s, c, m) => { gotScene = s; gotCur = c; gotMax = m; };

        LocalPlayerStamina.Publish(7, new object(), 42f, 100f);

        Assert.AreEqual(7, gotScene);
        Assert.AreEqual(42f, gotCur);
        Assert.AreEqual(100f, gotMax);
    }

    [Test]
    public void Cleared_제거에_성공했을_때만_발화()
    {
        // 소유권 없는 Clear 는 값도 이벤트도 남기지 않는다 — UI 막대가 잘못 숨겨지면 안 된다
        var oldAvatar = new object();
        var newAvatar = new object();
        const int scene = 1;
        int clearedCount = 0;
        LocalPlayerStamina.Cleared += _ => clearedCount++;

        LocalPlayerStamina.Publish(scene, oldAvatar, 100f, 100f);
        LocalPlayerStamina.Publish(scene, newAvatar, 60f, 100f);

        LocalPlayerStamina.Clear(scene, oldAvatar);
        Assert.AreEqual(0, clearedCount, "소유권 없는 Clear 가 Cleared 를 냈다");

        LocalPlayerStamina.Clear(scene, newAvatar);
        Assert.AreEqual(1, clearedCount);
    }

    [Test]
    public void Cleared_미게시_씬키는_발화하지_않는다()
    {
        int clearedCount = 0;
        LocalPlayerStamina.Cleared += _ => clearedCount++;

        LocalPlayerStamina.Clear(999, new object());

        Assert.AreEqual(0, clearedCount);
    }

    [Test]
    public void Publish_구독자_예외는_게시자로_번지지_않는다()
    {
        // 예외가 Render 루프로 번지면 뒤따르는 변경 감지가 통째로 끊긴다
        LogAssert.Expect(LogType.Exception, new Regex("게시 구독자 예외"));
        LocalPlayerStamina.Changed += (s, c, m) => throw new InvalidOperationException("게시 구독자 예외");

        Assert.DoesNotThrow(() => LocalPlayerStamina.Publish(1, new object(), 50f, 100f));

        Assert.IsTrue(LocalPlayerStamina.TryGet(1, out var cur, out _));
        Assert.AreEqual(50f, cur, "예외와 무관하게 값은 먼저 들어가 있어야 한다");
    }

    [Test]
    public void Clear_구독자_예외가_나도_제거는_남는다()
    {
        // Clear 는 제거를 먼저 한다 — 정리는 실제로 성공한 것이어야 한다
        var avatar = new object();
        LocalPlayerStamina.Publish(1, avatar, 50f, 100f);

        LogAssert.Expect(LogType.Exception, new Regex("정리 구독자 예외"));
        LocalPlayerStamina.Cleared += s => throw new InvalidOperationException("정리 구독자 예외");

        Assert.DoesNotThrow(() => LocalPlayerStamina.Clear(1, avatar));

        Assert.IsFalse(LocalPlayerStamina.TryGet(1, out _, out _));
    }
}
