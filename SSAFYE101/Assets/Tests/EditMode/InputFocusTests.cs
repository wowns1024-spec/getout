// Tests/EditMode/InputFocusTests.cs
using GetOut.Core;
using NUnit.Framework;

public class InputFocusTests
{
    // static 상태라 테스트끼리 오염됨 — 매 테스트 전 초기화 필요
    // TODO: InputFocus에 public static void ResetForTests() 추가 — requesters.Clear(), Changed = null
    [SetUp] public void SetUp() => InputFocus.ResetForTests();

    [Test]
    public void 요청자_하나면_포커스된다()
    {
        InputFocus.Acquire(7, "A");

        Assert.AreEqual(true, InputFocus.IsUiFocused(7));
    }

    [Test]
    public void 요청자_둘_중_하나_해제해도_유지된다()
    {
        InputFocus.Acquire(1, "A");
        InputFocus.Acquire(1, "B");
        InputFocus.Release(1, "B");

        Assert.AreEqual(true, InputFocus.IsUiFocused(1));
    }

    [Test]
    public void 전부_해제하면_풀린다()
    {
        InputFocus.Acquire(1, "A");
        InputFocus.Acquire(1, "B");
        InputFocus.Release(1, "B");
        InputFocus.Release(1, "A");

        Assert.AreEqual(false, InputFocus.IsUiFocused(1));
    }

    [Test]
    public void 다른_씬은_서로_영향_없다()
    {

        InputFocus.Acquire(7, "A");

        Assert.AreEqual(false, InputFocus.IsUiFocused(12));
    }

    [Test]
    public void 없는_요청자_해제는_무해하다()
    {
        InputFocus.Release(7, "X");

        Assert.AreEqual(false, InputFocus.IsUiFocused(7));
    }

    [Test]
    public void 이벤트는_전이_시에만_발화한다()
    {
        int count = 0;
        InputFocus.Changed += (h, f) => count++;

        InputFocus.Acquire(1, "A");
        InputFocus.Acquire(1, "B");
        Assert.AreEqual(1, count);          // 두 번째 요청자는 조용

        InputFocus.Release(1, "B");
        InputFocus.Release(1, "A");
        Assert.AreEqual(2, count);          // 완전히 빌 때만 한 번 더

    }
    [Test]
    public void 금고Panel과_휠Overlay가_겹치면_Panel이_이긴다()
    {
        var 금고 = new object(); var 휠 = new object();
        InputFocus.Acquire(1, 금고, InputFocusKind.Panel);
        InputFocus.Acquire(1, 휠, InputFocusKind.Overlay);

        Assert.IsTrue(InputFocus.TryGetKind(1, out var kind));
        Assert.AreEqual(InputFocusKind.Panel, kind);   // 금고 조작 중엔 휠을 무시한다 (J3 09-16)
    }

    [Test]
    public void 같은요청자가_Panel에서_Overlay로_다시잡아도_등급은_낮아지지않는다()
    {
        var ui = new object();
        InputFocus.Acquire(1, ui, InputFocusKind.Panel);
        InputFocus.Acquire(1, ui, InputFocusKind.Overlay);   // 실수로 약하게 다시 잡음

        Assert.IsTrue(InputFocus.TryGetKind(1, out var kind));
        Assert.AreEqual(InputFocusKind.Panel, kind);   // 낮추려면 Release 후 Acquire
    }
}