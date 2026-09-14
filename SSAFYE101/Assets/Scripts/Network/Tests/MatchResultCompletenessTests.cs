using System.Collections.Generic;
using GetOut.Core;
using NUnit.Framework;

namespace GetOut.Network.Tests
{
    /// <summary>
    /// <b>무엇을 확정으로 받아들이는가</b>를 고정한다.
    ///
    /// <para>
    /// 이 판정이 느슨하면 <b>미완성 결과가 화면에 확정으로 뜬다</b> — 도둑 하나의
    /// 결과가 빠진 채로, 또는 역할이 안 정해진 사람이 섞인 채로. 예외도 로그도 없이
    /// 그냥 틀린 화면이 된다.
    /// </para>
    ///
    /// <para>
    /// 계약 7절의 여덟 중 일곱을 여기서 본다. 「명부와 결과가 같은 경기에서 나왔다」는
    /// 스냅샷 안에 증거가 없어 게시 경로가 번호로 대조한다.
    /// </para>
    /// </summary>
    public sealed class MatchResultCompletenessTests
    {
        private static readonly MatchId Match = MatchId.FromNetworkValue(7);

        private static readonly PlayerId Homeowner = new PlayerId(1);
        private static readonly PlayerId ThiefA = new PlayerId(2);
        private static readonly PlayerId ThiefB = new PlayerId(3);
        private static readonly PlayerId Outsider = new PlayerId(99);

        /// <summary>
        /// 통과하는 최소 구성. <b>각 테스트는 여기서 한 가지만 망가뜨린다</b> —
        /// 그래야 그 하나가 원인이라고 말할 수 있다.
        /// </summary>
        private static MatchResultSnapshot Valid()
            => new MatchResultSnapshot(
                Match,
                MatchEndReason.PoliceArrived,
                homeownerWins: false,
                Roster(),
                new[]
                {
                    new ThiefOutcome(ThiefA, PersonalOutcome.Escaped),
                    new ThiefOutcome(ThiefB, PersonalOutcome.Arrested),
                });

        private static List<MatchParticipant> Roster(
            bool selfOnHomeowner = true,
            FinalRole thiefBRole = FinalRole.Thief)
            => new List<MatchParticipant>
            {
                new MatchParticipant(Homeowner, "집주인", isHost: true, isSelf: selfOnHomeowner, FinalRole.Homeowner),
                new MatchParticipant(ThiefA, "도둑A", isHost: false, isSelf: false, FinalRole.Thief),
                new MatchParticipant(ThiefB, "도둑B", isHost: false, isSelf: false, thiefBRole),
            };

        [Test]
        public void 정상_구성은_통과한다()
        {
            Assert.That(MatchResultCompleteness.IsComplete(Valid(), out var detail), Is.True, detail);
            Assert.That(detail, Is.Empty);
        }

        /// <summary>⑦ — 아직 안 끝난 경기의 결과를 받으면 결과 화면이 경기 도중에 뜬다.</summary>
        [Test]
        public void 종료사유가_None이면_거절한다()
        {
            var snapshot = new MatchResultSnapshot(
                Match, MatchEndReason.None, false, Roster(),
                new[] { new ThiefOutcome(ThiefA, PersonalOutcome.Escaped),
                        new ThiefOutcome(ThiefB, PersonalOutcome.Arrested) });

            Assert.That(MatchResultCompleteness.IsComplete(snapshot, out _), Is.False);
        }

        /// <summary>① — 명부가 없으면 이름도 역할도 못 그린다.</summary>
        [Test]
        public void 명부가_비어_있으면_거절한다()
        {
            var snapshot = new MatchResultSnapshot(
                Match, MatchEndReason.PoliceArrived, false,
                new List<MatchParticipant>(), new List<ThiefOutcome>());

            Assert.That(MatchResultCompleteness.IsComplete(snapshot, out _), Is.False);
        }

        /// <summary>
        /// ② — <c>IsSelf</c> 가 없으면 「내 결과」를 강조할 대상이 없다.
        /// 복제된 명부를 그대로 쓰면 이 값이 전원 Host 를 가리켜 <b>모두가 Host 를
        /// 자기로 본다</b> — 그 사고를 여기서 막는다.
        /// </summary>
        [Test]
        public void 본인_표시가_없으면_거절한다()
        {
            var snapshot = new MatchResultSnapshot(
                Match, MatchEndReason.PoliceArrived, false,
                Roster(selfOnHomeowner: false),
                new[] { new ThiefOutcome(ThiefA, PersonalOutcome.Escaped),
                        new ThiefOutcome(ThiefB, PersonalOutcome.Arrested) });

            Assert.That(MatchResultCompleteness.IsComplete(snapshot, out _), Is.False);
        }

        /// <summary>② — 방장이 둘이면 나가기 확인창이 두 사람에게 다르게 뜬다.</summary>
        [Test]
        public void 방장이_둘이면_거절한다()
        {
            var roster = new List<MatchParticipant>
            {
                new MatchParticipant(Homeowner, "집주인", true, true, FinalRole.Homeowner),
                new MatchParticipant(ThiefA, "도둑A", true, false, FinalRole.Thief),
            };

            var snapshot = new MatchResultSnapshot(
                Match, MatchEndReason.PoliceArrived, false, roster,
                new[] { new ThiefOutcome(ThiefA, PersonalOutcome.Escaped) });

            Assert.That(MatchResultCompleteness.IsComplete(snapshot, out _), Is.False);
        }

        /// <summary>
        /// <b>계약 7절 ⑧이다 — 구현 중에 찾아 계약에 더한 조건</b>(2026-09-14).
        /// 역할이 확정되지 않은 사람이 있으면 「모든 도둑」을
        /// 셀 수가 없다 — 도둑이 아닌 쪽으로 밀면 결과가 빠진 채 통과하고, 도둑 쪽으로
        /// 밀면 없는 결과를 요구한다.
        /// </summary>
        [Test]
        public void 역할_미상이_있으면_거절한다()
        {
            var snapshot = new MatchResultSnapshot(
                Match, MatchEndReason.PoliceArrived, false,
                Roster(thiefBRole: FinalRole.Unassigned),
                new[] { new ThiefOutcome(ThiefA, PersonalOutcome.Escaped) });

            Assert.That(MatchResultCompleteness.IsComplete(snapshot, out var detail), Is.False);
            Assert.That(detail, Does.Contain("역할"));
        }

        /// <summary>③ — 한 명이 빠지면 그 사람만 결과 화면에서 사라진다.</summary>
        [Test]
        public void 도둑_결과가_누락되면_거절한다()
        {
            var snapshot = new MatchResultSnapshot(
                Match, MatchEndReason.PoliceArrived, false, Roster(),
                new[] { new ThiefOutcome(ThiefA, PersonalOutcome.Escaped) });

            Assert.That(MatchResultCompleteness.IsComplete(snapshot, out var detail), Is.False);
            Assert.That(detail, Does.Contain(ThiefB.ToString()),
                "누가 빠졌는지를 적어야 고칠 수 있다. 개수만으로는 못 찾는다");
        }

        /// <summary>③ — 같은 사람이 두 줄이면 화면에 두 번 뜨고 둘이 다를 수도 있다.</summary>
        [Test]
        public void 도둑_결과가_중복되면_거절한다()
        {
            var snapshot = new MatchResultSnapshot(
                Match, MatchEndReason.PoliceArrived, false, Roster(),
                new[]
                {
                    new ThiefOutcome(ThiefA, PersonalOutcome.Escaped),
                    new ThiefOutcome(ThiefA, PersonalOutcome.Arrested),
                    new ThiefOutcome(ThiefB, PersonalOutcome.Arrested),
                });

            Assert.That(MatchResultCompleteness.IsComplete(snapshot, out _), Is.False);
        }

        /// <summary>④ — 집주인에게 도둑 결과가 붙으면 승패 표시가 어긋난다.</summary>
        [Test]
        public void 집주인이_결과에_있으면_거절한다()
        {
            var snapshot = new MatchResultSnapshot(
                Match, MatchEndReason.PoliceArrived, false, Roster(),
                new[]
                {
                    new ThiefOutcome(ThiefA, PersonalOutcome.Escaped),
                    new ThiefOutcome(ThiefB, PersonalOutcome.Arrested),
                    new ThiefOutcome(Homeowner, PersonalOutcome.Arrested),
                });

            Assert.That(MatchResultCompleteness.IsComplete(snapshot, out _), Is.False);
        }

        /// <summary>④ — 명부에 없는 사람의 결과는 이름을 붙일 곳이 없다.</summary>
        [Test]
        public void 명부_밖_ID가_있으면_거절한다()
        {
            var snapshot = new MatchResultSnapshot(
                Match, MatchEndReason.PoliceArrived, false, Roster(),
                new[]
                {
                    new ThiefOutcome(ThiefA, PersonalOutcome.Escaped),
                    new ThiefOutcome(ThiefB, PersonalOutcome.Arrested),
                    new ThiefOutcome(Outsider, PersonalOutcome.Escaped),
                });

            Assert.That(MatchResultCompleteness.IsComplete(snapshot, out _), Is.False);
        }

        /// <summary>
        /// ⑤ — <c>Undetermined</c> 는 「아직 맵에 남아 있다」는 뜻이지 결과가 아니다.
        /// 이것을 확정으로 올리면 <b>미확정을 확정으로 그린다.</b>
        /// </summary>
        [Test]
        public void 미확정_결과가_있으면_거절한다()
        {
            var snapshot = new MatchResultSnapshot(
                Match, MatchEndReason.PoliceArrived, false, Roster(),
                new[]
                {
                    new ThiefOutcome(ThiefA, PersonalOutcome.Escaped),
                    new ThiefOutcome(ThiefB, PersonalOutcome.Undetermined),
                });

            Assert.That(MatchResultCompleteness.IsComplete(snapshot, out _), Is.False);
        }

        /// <summary>
        /// 도둑이 없는 경기도 형식상 통과한다. <b>일부러 확인한다</b> —
        /// 집주인 혼자인 판이 「결과 없음」으로 거절되면 그 판은 결과 화면이 영영 안 뜬다.
        /// </summary>
        [Test]
        public void 도둑이_없는_명부도_통과한다()
        {
            var roster = new List<MatchParticipant>
            {
                new MatchParticipant(Homeowner, "집주인", true, true, FinalRole.Homeowner),
            };

            var snapshot = new MatchResultSnapshot(
                Match, MatchEndReason.PoliceArrived, homeownerWins: true,
                roster, new List<ThiefOutcome>());

            Assert.That(MatchResultCompleteness.IsComplete(snapshot, out var detail), Is.True, detail);
        }
    }
}
