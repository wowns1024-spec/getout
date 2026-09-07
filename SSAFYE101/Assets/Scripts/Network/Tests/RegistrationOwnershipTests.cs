using System;
using NUnit.Framework;

namespace GetOut.Network.Tests
{
    /// <summary>
    /// 등록 해제 소유자 판정 (S15P21E101-227).
    ///
    /// <para>
    /// <b>이 판정을 <c>NetworkServices</c> 안에 두면 표를 그릴 수 없다.</b>
    /// 세울 수는 있다 — EditMode 의 <c>AddComponent</c> 는 <c>Awake</c> 를 부르지
    /// 않으므로 공개 메서드는 부를 수 있다. 못 하는 것은 <b>private 필드를 보는 것</b>이라,
    /// 갈래마다 상태를 넣고 답을 읽는 표가 안 만들어진다.
    /// 훅이 둘(경기 시작 검사·관전 대상 술어)이라 판정을 함수로 모았고, 그래서
    /// 여기서 표를 그릴 수 있다.
    /// </para>
    ///
    /// <para>
    /// <b>제일 중요한 것은 「메서드 그룹」 항목이다.</b> 참조 비교로 짜면 그 하나만
    /// 실패하고, 실패가 조용하다 — 예외도 경고도 없이 해제가 안 된다.
    /// </para>
    /// </summary>
    public sealed class RegistrationOwnershipTests
    {
        private string Blocked() => "막힘";

        private string AlsoBlocked() => "다른 사유";

        private bool Spectatable(PlayerId id) => true;

        [Test]
        public void 같은_델리게이트면_해제해도_된다()
        {
            Func<string> check = Blocked;

            Assert.That(RegistrationOwnership.CanRelease(check, check), Is.True);
        }

        [Test]
        public void 메서드_그룹으로_다시_넘겨도_같은_것으로_본다()
        {
            // 등록 지점과 해제 지점이 다르면 델리게이트 객체가 서로 다르다.
            // 참조로 비교하면 여기서 거짓이 되고, 해제가 영원히 안 된다.
            Func<string> registered = Blocked;
            Func<string> candidate = Blocked;

            Assert.That(ReferenceEquals(registered, candidate), Is.False,
                "전제가 깨졌다 — 두 델리게이트가 같은 객체면 이 검사는 아무것도 증명하지 않는다.");
            Assert.That(RegistrationOwnership.CanRelease(registered, candidate), Is.True);
        }

        [Test]
        public void 다른_메서드면_해제할_수_없다()
        {
            Func<string> registered = Blocked;
            Func<string> other = AlsoBlocked;

            Assert.That(RegistrationOwnership.CanRelease(registered, other), Is.False);
        }

        [Test]
        public void 같은_메서드라도_대상이_다르면_해제할_수_없다()
        {
            var mine = new RegistrationOwnershipTests();
            var theirs = new RegistrationOwnershipTests();

            Func<string> registered = mine.Blocked;
            Func<string> candidate = theirs.Blocked;

            Assert.That(RegistrationOwnership.CanRelease(registered, candidate), Is.False);
        }

        [Test]
        public void null_후보로는_해제할_수_없다()
        {
            Func<string> registered = Blocked;

            Assert.That(RegistrationOwnership.CanRelease(registered, null), Is.False);
        }

        [Test]
        public void 등록된_것이_없으면_해제할_것도_없다()
        {
            Func<string> candidate = Blocked;

            Assert.That(RegistrationOwnership.CanRelease(null, candidate), Is.False);
        }

        [Test]
        public void 둘_다_null_이면_거짓이다()
        {
            // 「비어 있음」을 해제 성공으로 보면 알림이 헛나간다.
            Assert.That(RegistrationOwnership.CanRelease<Func<string>>(null, null), Is.False);
        }

        [Test]
        public void 델리게이트_모양이_달라도_같은_규약이다()
        {
            // 관전 술어는 Func<PlayerId, bool> 이다. 판정은 형태를 안 본다.
            Func<PlayerId, bool> registered = Spectatable;
            Func<PlayerId, bool> candidate = Spectatable;

            Assert.That(RegistrationOwnership.CanRelease(registered, candidate), Is.True);
            Assert.That(RegistrationOwnership.CanRelease(registered, null), Is.False);
        }

        [Test]
        public void 람다는_모양이_같아도_다른_것이다()
        {
            // 람다를 등록하면 해제할 방법이 없다. 그것이 맞는 답이다 —
            // 같은 코드로 만든 람다도 서로 다른 것으로 봐야 남의 것을 안 지운다.
            Func<string> registered = () => "막힘";
            Func<string> candidate = () => "막힘";

            Assert.That(RegistrationOwnership.CanRelease(registered, candidate), Is.False);
        }
    }
}
