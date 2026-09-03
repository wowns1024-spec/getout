using NUnit.Framework;

namespace GetOut.Network.Tests
{
    /// <summary>
    /// 스냅샷이 <b>찢어진 조합을 담을 수 없다</b>는 것을 확인한다.
    ///
    /// <para>
    /// 이 타입이 있는 이유가 「국면은 침입인데 시계는 없음」을 UI 가 못 보게 하는 것인데,
    /// 정작 그 조합을 담을 수 있으면 타입이 문제를 옮겨 나르기만 한다.
    /// </para>
    /// </summary>
    public sealed class MatchPhaseSnapshotTests
    {
        // 시계가 없는데 남은 시간이 있는 스냅샷을 만들려는 값이다.
        // 생성자가 눌러 주므로 밖으로 나오지 못한다.
        private const float SomeRemaining = 42f;

        [Test]
        public void 시계가_없으면_남은시간이_0이_된다()
        {
            var snapshot = new MatchPhaseSnapshot(
                MatchPhase.Intrusion, hasClock: false, remainingSeconds: SomeRemaining);

            Assert.That(snapshot.RemainingSeconds, Is.EqualTo(0f));
            Assert.That(snapshot.HasClock, Is.False);
        }

        /// <summary>시계가 있으면 넘긴 값을 그대로 들고 있어야 한다. 위 규칙이 과하게 눌러선 안 된다.</summary>
        [Test]
        public void 시계가_있으면_남은시간을_그대로_담는다()
        {
            var snapshot = new MatchPhaseSnapshot(
                MatchPhase.Escape, hasClock: true, remainingSeconds: SomeRemaining);

            Assert.That(snapshot.RemainingSeconds, Is.EqualTo(SomeRemaining));
            Assert.That(snapshot.HasClock, Is.True);
        }

        /// <summary>국면은 시계 유무와 무관하게 그대로 들고 있어야 한다.</summary>
        [Test]
        public void 국면은_시계_유무와_무관하게_유지된다()
        {
            foreach (MatchPhase phase in System.Enum.GetValues(typeof(MatchPhase)))
            {
                Assert.That(
                    new MatchPhaseSnapshot(phase, hasClock: false, remainingSeconds: 0f).Phase,
                    Is.EqualTo(phase));

                Assert.That(
                    new MatchPhaseSnapshot(phase, hasClock: true, remainingSeconds: 1f).Phase,
                    Is.EqualTo(phase));
            }
        }

        /// <summary>
        /// 기본값 스냅샷은 <b>준비 · 시계 없음 · 0</b> 이어야 한다.
        ///
        /// <para>
        /// <c>default</c> 가 나오는 자리가 실제로 있다 — 백엔드가 아직 없을 때
        /// <c>NetworkServices.CurrentMatchSnapshot</c> 이 같은 값을 낸다.
        /// 여기서 <c>HasClock</c> 이 true 로 나오면 UI 가 「0초 남음」을 그린다.
        /// </para>
        /// </summary>
        [Test]
        public void 기본값은_준비_시계없음_0이다()
        {
            var snapshot = default(MatchPhaseSnapshot);

            Assert.That(snapshot.Phase, Is.EqualTo(MatchPhase.Preparation));
            Assert.That(snapshot.HasClock, Is.False);
            Assert.That(snapshot.RemainingSeconds, Is.EqualTo(0f));
        }
        /// <summary>
        /// <c>NotReady</c> 와 <c>default</c> 가 같은 값이어야 한다.
        ///
        /// <para>
        /// 둘이 갈리면 「백엔드 없음」의 답이 다시 두 개가 된다 —
        /// 손으로 만든 <c>NotReady</c> 와 구조체 0 초기화가 서로 다른 값을 낸다.
        /// <c>MatchPhase.Preparation</c> 이 0 이 아니게 되는 날 이 테스트가 잡는다.
        /// </para>
        /// </summary>
        [Test]
        public void NotReady_는_기본값과_같다()
        {
            var notReady = MatchPhaseSnapshot.NotReady;

            Assert.That(notReady.Phase, Is.EqualTo(MatchPhase.Preparation));
            Assert.That(notReady.HasClock, Is.False);
            Assert.That(notReady.RemainingSeconds, Is.EqualTo(0f));

            var fallback = default(MatchPhaseSnapshot);

            Assert.That(notReady.Phase, Is.EqualTo(fallback.Phase));
            Assert.That(notReady.HasClock, Is.EqualTo(fallback.HasClock));
            Assert.That(notReady.RemainingSeconds, Is.EqualTo(fallback.RemainingSeconds));
        }
    }
}
