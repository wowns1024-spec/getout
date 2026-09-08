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
        // TODO: Acquire(7, "A") → IsUiFocused(7) true
        SetUp();
        InputFocus.Acquire(7, "A");

        Assert.AreEqual(true, InputFocus.IsUiFocused(7));
    }

    [Test]
    public void 요청자_둘_중_하나_해제해도_유지된다()
    {
        // TODO: Acquire A, Acquire B, Release B → 여전히 true   ← E의 모달 겹침
        SetUp();
        InputFocus.Acquire(1, "A");
        InputFocus.Acquire(1, "B");
        InputFocus.Release(1, "B");

        Assert.AreEqual(true, InputFocus.IsUiFocused(1));
    }

    [Test]
    public void 전부_해제하면_풀린다()
    {
        // TODO: Acquire A, Acquire B, Release B, Release A → false
        SetUp();
        InputFocus.Acquire(1, "A");
        InputFocus.Acquire(1, "B");
        InputFocus.Release(1, "B");
        InputFocus.Release(1, "A");

        Assert.AreEqual(false, InputFocus.IsUiFocused(1));
    }

    [Test]
    public void 다른_씬은_서로_영향_없다()
    {
        // TODO: Acquire(7, A) → IsUiFocused(12) false   ← 멀티피어 격리
        SetUp();
        InputFocus.Acquire(7, "A");

        Assert.AreEqual(false, InputFocus.IsUiFocused(12));
    }

    [Test]
    public void 없는_요청자_해제는_무해하다()
    {
        // TODO: Release(7, "X") — 예외 없이 지나가고 false
        SetUp();
        InputFocus.Release(7, "X");

        Assert.AreEqual(false, InputFocus.IsUiFocused(7));
    }

    [Test]
    public void 이벤트는_전이_시에만_발화한다()
    {
        // TODO: int count = 0; InputFocus.Changed += (h, f) => count++;
        //       Acquire A, Acquire B → count == 1
        //       Release B, Release A → count == 2
        SetUp();
        int count = 0;
        InputFocus.Changed += (h, f) => count++;

        InputFocus.Acquire(1, "A");
        InputFocus.Acquire(1, "B");
        Assert.AreEqual(1, count);          // 두 번째 요청자는 조용

        InputFocus.Release(1, "B");
        InputFocus.Release(1, "A");
        Assert.AreEqual(2, count);          // 완전히 빌 때만 한 번 더

    }
}