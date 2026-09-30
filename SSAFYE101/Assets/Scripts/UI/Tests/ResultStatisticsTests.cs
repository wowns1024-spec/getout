using System;
using System.Collections.Generic;
using System.Reflection;
using GetOut.Core;
using GetOut.Network;
using GetOut.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Localization.Tables;

namespace GetOut.Tests
{
    public sealed class ResultStatisticsTests
    {
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
        private static readonly MatchId Match = MatchId.FromNetworkValue(1234);
        private static readonly PlayerId Owner = new PlayerId(1), Thief = new PlayerId(2);

        private static MatchRestraintStatistics Stats(int restrained = 2, int rescued = 3, bool atEnd = true, int applied = 7)
            => new MatchRestraintStatistics(applied, new[] { new MatchRestraintStatistics.ThiefEntry(Thief, restrained, rescued, atEnd) });

        private static MatchResultSnapshot Result(MatchRestraintStatistics statistics, bool selfThief = true, bool selfHost = true)
            => new MatchResultSnapshot(Match, MatchEndReason.PoliceArrived, true,
                new[] {
                    new MatchParticipant(Owner, "Owner", selfThief ? !selfHost : selfHost, !selfThief, FinalRole.Homeowner),
                    new MatchParticipant(Thief, "<b>{0}</b>", selfThief ? selfHost : !selfHost, selfThief, FinalRole.Thief)
                }, new[] { new ThiefOutcome(Thief, PersonalOutcome.Arrested) }, statistics);

        [Test]
        public void StatisticsSnapshotCopiesAndProtectsTheSourceList()
        {
            var entries = new List<MatchRestraintStatistics.ThiefEntry> { new MatchRestraintStatistics.ThiefEntry(Thief, 2, 3, true) };
            var stats = new MatchRestraintStatistics(7, entries);
            entries.Clear();
            Assert.AreEqual(1, stats.Thieves.Count);
            Assert.Throws<NotSupportedException>(() => ((IList<MatchRestraintStatistics.ThiefEntry>)stats.Thieves).Clear());
        }

        [Test]
        public void AbsentAndZeroStatisticsRemainDistinct()
        {
            Assert.IsNull(Result(null).RestraintStatistics);
            var zero = Result(Stats(0, 0, false, 0));
            Assert.IsNotNull(zero.RestraintStatistics);
            Assert.IsTrue(MatchResultCompleteness.IsComplete(zero, out _));
        }

        [TestCase(-1, 0)]
        [TestCase(256, 0)]
        [TestCase(0, -1)]
        [TestCase(0, 256)]
        public void InvalidCountsAreRejected(int restrained, int rescued)
            => Assert.IsFalse(MatchResultCompleteness.IsComplete(Result(Stats(restrained, rescued)), out _));

        [Test]
        public void MissingDuplicateAndForeignStatisticsAreRejected()
        {
            foreach (var entries in new[] {
                Array.Empty<MatchRestraintStatistics.ThiefEntry>(),
                new[] { new MatchRestraintStatistics.ThiefEntry(Owner, 0, 0, false) },
                new[] { new MatchRestraintStatistics.ThiefEntry(Thief, 0, 0, false), new MatchRestraintStatistics.ThiefEntry(Thief, 0, 0, false) }
            }) Assert.IsFalse(MatchResultCompleteness.IsComplete(Result(new MatchRestraintStatistics(0, entries)), out _));
            Assert.IsFalse(MatchResultCompleteness.IsComplete(Result(Stats(applied: -1)), out _));
            Assert.IsFalse(MatchResultCompleteness.IsComplete(Result(Stats(applied: 256)), out _));
        }

        [Test]
        public void ChangedStatisticsAreNotAnIdempotentRepublish()
        {
            var store = new MatchResultStore(); store.OnMatchBegan(Match); store.Settle(Result(Stats()));
            Assert.IsTrue(store.SettledEquals(Result(Stats())));
            foreach (var value in new[] { null, Stats(1), Stats(rescued: 4), Stats(atEnd: false), Stats(applied: 8) })
            {
                var changed = Result(value);
                Assert.IsFalse(store.EvaluatePublish(true, true, Match, changed, out var rejected, out _, out _));
                Assert.AreEqual(MatchResultRejected.AlreadySettled, rejected);
            }
            Assert.IsTrue(store.TryGetCurrent(true, Match, out var retained, out _));
            Assert.AreEqual(7, retained.RestraintStatistics.HomeownerRestrainCount);
            store.OnMatchBegan(MatchId.FromNetworkValue(5678));
            Assert.IsFalse(store.TryGetCurrent(true, MatchId.FromNetworkValue(5678), out _, out _));
        }

        // 실제 공급 매핑을 호출한다. 세션·Fusion 복제 자체의 실행 검증은 아니다.
        public static ResultScreenSnapshot Map(MatchResultSnapshot result, bool korean)
        {
            var host = new GameObject("ResultStatisticsSourceFixture"); host.SetActive(false);
            var services = host.AddComponent<NetworkServices>();
            using (var source = new NetworkResultScreenSource(services))
            {
                source.SetCopy(Resources.Load<StringTable>(korean ? ResultScreenTextKeys.KoTable : ResultScreenTextKeys.EnTable));
                var next = new ResultScreenSnapshot { IsShown = true, HasResult = true };
                typeof(NetworkResultScreenSource).GetMethod("Fill", Flags).Invoke(source, new object[] { next, result });
                UnityEngine.Object.DestroyImmediate(host);
                return next;
            }
        }

        [TestCase(true, true)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(false, false)]
        public void StatisticsFollowRoleIndependentlyOfHost(bool thief, bool host)
        {
            var mapped = Map(Result(Stats(), thief, host), true);
            Assert.IsTrue(mapped.HasStatistics);
            Assert.AreEqual(thief ? "2회" : "7회", mapped.RestraintCount);
            Assert.AreEqual(thief ? "3회" : null, mapped.RescueCount);
            Assert.AreEqual(thief ? "예" : null, mapped.RestrainedAtEnd);
            Assert.AreEqual(host, mapped.IsHost);
        }

        [Test]
        public void TranslationPreservesZeroAndSaturatedCounts()
        {
            var korean = Map(Result(Stats(255, 0, false)), true);
            var english = Map(Result(Stats(255, 0, false)), false);
            Assert.AreEqual("255회 이상", korean.RestraintCount);
            Assert.AreEqual("255+", english.RestraintCount);
            Assert.AreEqual("0회", korean.RescueCount);
            Assert.AreEqual("0", english.RescueCount);
            Assert.AreEqual("아니요", korean.RestrainedAtEnd);
            Assert.AreEqual("No", english.RestrainedAtEnd);
            Assert.IsFalse(Map(Result(null), true).HasStatistics);
        }
    }
}
