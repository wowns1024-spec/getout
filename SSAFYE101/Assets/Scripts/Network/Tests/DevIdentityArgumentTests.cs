using NUnit.Framework;

namespace GetOut.Network.Tests
{
    /// <summary>
    /// 개발용 신원 이름을 실행 인자에서 읽는 규칙 테스트.
    ///
    /// <para>
    /// 이 규칙이 로컬 다피어 검증의 기준이다 — 창마다 다른 이름을 줄 수 있어야
    /// 「누가 누구인지」를 로그에서 가를 수 있다. Steam 신원은 기계당 하나라
    /// 이 경로가 없으면 한 기계의 창 셋이 전부 같은 이름이 된다.
    /// </para>
    /// </summary>
    public class DevIdentityArgumentTests
    {
        private const string Flag = DevIdentitySource.NameArgument;

        // --- 성공 경로 ---

        [Test]
        public void 깃발_다음_값을_읽는다()
        {
            Assert.IsTrue(DevIdentitySource.TryReadName(new[] { Flag, "집주인" }, out string name));
            Assert.AreEqual("집주인", name);
        }

        [Test]
        public void 앞에_다른_인자가_있어도_찾는다()
        {
            Assert.IsTrue(DevIdentitySource.TryReadName(
                new[] { "GetOut.exe", "-logFile", "win1.log", Flag, "도둑A" }, out string name));
            Assert.AreEqual("도둑A", name);
        }

        [Test]
        public void 먼저_나온_것이_이긴다()
        {
            Assert.IsTrue(DevIdentitySource.TryReadName(
                new[] { Flag, "집주인", Flag, "도둑A" }, out string name));
            Assert.AreEqual("집주인", name);
        }

        // --- 없는 것으로 치는 경우 ---

        [Test]
        public void 깃발이_없으면_없다()
        {
            Assert.IsFalse(DevIdentitySource.TryReadName(new[] { "GetOut.exe", "-logFile", "a.log" }, out string name));
            Assert.IsNull(name);
        }

        [Test]
        public void 깃발이_마지막이면_없다()
        {
            Assert.IsFalse(DevIdentitySource.TryReadName(new[] { "GetOut.exe", Flag }, out string name));
            Assert.IsNull(name);
        }

        [Test]
        public void 값이_비어_있으면_없다()
        {
            Assert.IsFalse(DevIdentitySource.TryReadName(new[] { Flag, "" }, out _));
            Assert.IsFalse(DevIdentitySource.TryReadName(new[] { Flag, "   " }, out _));
        }

        [Test]
        public void 값이_없는_배열이면_없다()
        {
            Assert.IsFalse(DevIdentitySource.TryReadName(null, out string name));
            Assert.IsNull(name);
            Assert.IsFalse(DevIdentitySource.TryReadName(new string[0], out _));
        }

        /// <summary>
        /// ★ <c>-identityName -logFile win1.log</c> 처럼 값을 빠뜨리면 다음 깃발이
        /// 이름이 되어 버린다. 이름이 <c>-logFile</c> 인 플레이어가 로비에 서는 것보다
        /// 「인자를 못 읽었다」로 보는 쪽이 낫다.
        /// </summary>
        [Test]
        public void 값_자리에_다음_깃발이_오면_없다()
        {
            Assert.IsFalse(DevIdentitySource.TryReadName(
                new[] { Flag, "-logFile", "win1.log" }, out string name));
            Assert.IsNull(name);
        }

        /// <summary>
        /// 못 쓸 값을 만나면 거기서 멈춘다 — 뒤에 쓸 만한 값이 또 있어도 보지 않는다.
        /// <b>「먼저 나온 것이 이긴다」의 반대편</b>이라 같이 고정해 둔다.
        /// </summary>
        [Test]
        public void 앞이_못_쓸_값이면_뒤를_보지_않는다()
        {
            Assert.IsFalse(DevIdentitySource.TryReadName(
                new[] { Flag, "", Flag, "도둑A" }, out string name));
            Assert.IsNull(name);
        }
    }
}
