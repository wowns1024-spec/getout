using NUnit.Framework;

namespace GetOut.Interaction.Tests
{
    // 경기 번호 도장 — 명부가 선 순간의 번호만 그 명부에 붙는다는 규칙의 단위 검증.
    // 막아야 할 둘: 옛 명부에 새 번호가 붙는 것(표 불일치), 새 명부에 옛 번호가 붙는 것(재초기화가 도장을 지움).
    public class MatchIdStampTests
    {
        private const int MatchA = 11;
        private const int MatchB = 12;

        private MatchIdStamp _stamp;

        [SetUp]
        public void SetUp()
        {
            _stamp = new MatchIdStamp();
        }

        [Test]
        public void 처음에는_미설정이고_보류도_없다()
        {
            Assert.IsFalse(_stamp.IsSet);
            Assert.IsFalse(_stamp.IsPending);
            Assert.AreEqual(MatchIdStamp.NotSet, _stamp.Value);
        }

        [Test]
        public void 명부가_서면_보류가_열린다()
        {
            _stamp.BeginRoster();
            Assert.IsTrue(_stamp.IsPending);
            Assert.IsFalse(_stamp.IsSet);
        }

        [Test]
        public void 지금_명부의_표로_오면_찍히고_보류가_닫힌다()
        {
            int tag = _stamp.BeginRoster();
            Assert.IsTrue(_stamp.TryStamp(tag, MatchA));
            Assert.AreEqual(MatchA, _stamp.Value);
            Assert.IsTrue(_stamp.IsSet);
            Assert.IsFalse(_stamp.IsPending);
        }

        [Test]
        public void 보류가_없으면_찍지_않는다()
        {
            Assert.IsFalse(_stamp.TryStamp(0, MatchA));
            Assert.IsFalse(_stamp.IsSet);
        }

        [Test]
        public void 미설정_값은_찍지_않고_보류가_남는다()
        {
            int tag = _stamp.BeginRoster();
            Assert.IsFalse(_stamp.TryStamp(tag, MatchIdStamp.NotSet));
            Assert.IsFalse(_stamp.IsSet);
            Assert.IsTrue(_stamp.IsPending);
        }

        // 막아야 할 경우 A — A 명부가 번호를 기다리는 사이 초기화가 다시 돌았다. A 의 표로 온 번호는 버린다.
        [Test]
        public void 낡은_표로_온_번호는_버리고_새_표로_온_번호만_찍는다()
        {
            int oldTag = _stamp.BeginRoster();
            int newTag = _stamp.BeginRoster();
            Assert.AreNotEqual(oldTag, newTag);
            Assert.IsFalse(_stamp.TryStamp(oldTag, MatchA));
            Assert.IsFalse(_stamp.IsSet);
            Assert.IsTrue(_stamp.IsPending, "낡은 표는 보류를 닫지 않는다 — 새 표의 번호를 아직 기다린다");
            Assert.IsTrue(_stamp.TryStamp(newTag, MatchB));
            Assert.AreEqual(MatchB, _stamp.Value);
        }

        // 막아야 할 경우 B 의 이쪽 몫 — 새 명부가 서면 옛 도장이 남아 있지 않다.
        [Test]
        public void 명부가_다시_서면_옛_도장을_지운다()
        {
            int tag = _stamp.BeginRoster();
            _stamp.TryStamp(tag, MatchA);
            _stamp.BeginRoster();
            Assert.IsFalse(_stamp.IsSet);
            Assert.AreEqual(MatchIdStamp.NotSet, _stamp.Value);
            Assert.IsTrue(_stamp.IsPending);
        }

        [Test]
        public void 한_번_찍히면_같은_표로_다른_값이_와도_최초_도장이_남는다()
        {
            int tag = _stamp.BeginRoster();
            Assert.IsTrue(_stamp.TryStamp(tag, MatchA));
            Assert.IsFalse(_stamp.TryStamp(tag, MatchB));
            Assert.AreEqual(MatchA, _stamp.Value);
        }

        [Test]
        public void 취소하면_보류가_닫히고_찍힌_값은_남는다()
        {
            int tag = _stamp.BeginRoster();
            _stamp.TryStamp(tag, MatchA);
            _stamp.Cancel();
            Assert.IsFalse(_stamp.IsPending);
            Assert.AreEqual(MatchA, _stamp.Value);
        }

        // 취소하는 때 — 씬이 바뀌거나 경기가 끝났다. 그 뒤에 온 번호는 그 명부의 것이 아니다.
        [Test]
        public void 번호_없이_취소되면_그_뒤에_온_번호를_붙이지_않는다()
        {
            int tag = _stamp.BeginRoster();
            _stamp.Cancel();
            Assert.IsFalse(_stamp.TryStamp(tag, MatchA));
            Assert.IsFalse(_stamp.IsSet);
            Assert.IsFalse(_stamp.IsPending);
        }

        [Test]
        public void 취소_뒤에_명부가_다시_서면_새_보류로_찍힌다()
        {
            _stamp.BeginRoster();
            _stamp.Cancel();
            int tag = _stamp.BeginRoster();
            Assert.IsTrue(_stamp.TryStamp(tag, MatchB));
            Assert.AreEqual(MatchB, _stamp.Value);
        }
    }
}
