using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GetOut.Network.Tests
{
    /// <summary>
    /// 관전 대상 판정 규칙 테스트.
    ///
    /// <para>
    /// <b>여기서 닫는 것은 「모르면 거짓」이다.</b> 술어가 무엇을 판정하는지는
    /// Interaction 의 몫이고, 이 파일은 <b>술어를 부르기 전후로 Network 가 지키는
    /// 약속</b>만 본다 — 명부에 없을 때 · 술어가 없을 때 · 술어가 던질 때.
    /// </para>
    ///
    /// <para>
    /// <b>이 판정을 <c>NetworkServices</c> 안에 두면 표를 그릴 수 없다.</b>
    /// 세울 수는 있다 — EditMode 의 <c>AddComponent</c> 는 <c>Awake</c> 를 부르지
    /// 않으므로 공개 메서드는 부를 수 있다. 못 하는 것은 <b>private 필드를 보는 것</b>이라,
    /// 갈래마다 상태를 넣고 답을 읽는 표가 안 만들어진다.
    /// 세 경우 다 <b>예외 없이 조용히 참을 돌려주면</b> 관전할 수 없는 사람을
    /// 관전 대상으로 고르게 된다.
    /// </para>
    /// </summary>
    public sealed class SpectatorTargetRulesTests
    {
        private static MatchParticipant Person(int id)
            => new MatchParticipant(
                new PlayerId(id),
                $"Player {id}",
                isHost: false,
                isSelf: false,
                FinalRole.Thief);

        private static IReadOnlyList<MatchParticipant> Roster(params int[] ids)
        {
            var list = new MatchParticipant[ids.Length];
            for (var i = 0; i < ids.Length; i++) { list[i] = Person(ids[i]); }
            return list;
        }

        /// <summary>언제나 참을 내는 술어. 「Network 가 먼저 거른다」를 보이는 데 쓴다.</summary>
        private static readonly Func<PlayerId, bool> AlwaysTrue = _ => true;

        // ─── 1. 명부 ──────────────────────────────────────────────────

        /// <summary>
        /// <b>명부에 없으면 술어를 부르기도 전에 거짓이다.</b> 술어가 참을 내도 그렇다 —
        /// 공개 표면의 약속이 술어 구현과 무관해야 한다는 것이 UI 요청이었다.
        /// </summary>
        [Test]
        public void 명부에_없는_사람은_술어가_참이어도_거짓이다()
        {
            var called = false;
            Func<PlayerId, bool> check = _ => { called = true; return true; };

            var result = SpectatorTargetRules.CanSpectate(Roster(2, 3), check, new PlayerId(9));

            Assert.IsFalse(result);
            Assert.IsFalse(called, "명부에 없으면 술어를 부르지 않아야 한다");
        }

        /// <summary>
        /// <b>명부가 비어 있는 구간은 전부 거짓이다.</b> 로비와 씬 로드 이전이 그렇다.
        /// 그때는 관전할 대상 자체가 없으므로 맞는 답이다.
        /// </summary>
        [Test]
        public void 빈_명부는_전부_거짓이다()
        {
            var result = SpectatorTargetRules.CanSpectate(Array.Empty<MatchParticipant>(), AlwaysTrue, new PlayerId(2));

            Assert.IsFalse(result);
        }

        /// <summary><c>null</c> 명부도 빈 명부와 같다. 던지지 않는다.</summary>
        [Test]
        public void null_명부는_던지지_않고_거짓이다()
        {
            Assert.DoesNotThrow(() => SpectatorTargetRules.CanSpectate(null, AlwaysTrue, new PlayerId(2)));
            Assert.IsFalse(SpectatorTargetRules.CanSpectate(null, AlwaysTrue, new PlayerId(2)));
        }

        /// <summary>
        /// <b>이름·역할이 달라도 식별자만 맞으면 명부에 있는 것이다.</b>
        /// <c>MatchParticipant</c> 는 값 전체로 같은지를 보는 구조라
        /// <c>Contains</c> 를 그대로 쓰면 이 경우를 놓친다.
        /// </summary>
        [Test]
        public void 식별자만_맞으면_명부에_있는_것이다()
        {
            var roster = new[]
            {
                new MatchParticipant(
                    new PlayerId(2), "다른 이름", isHost: false, isSelf: false, FinalRole.Homeowner),
            };

            var result = SpectatorTargetRules.CanSpectate(roster, AlwaysTrue, new PlayerId(2));

            Assert.IsTrue(result);
        }

        // ─── 2. 술어 등록 ─────────────────────────────────────────────

        /// <summary>
        /// <b>술어가 등록되지 않았으면 거짓이다.</b> 등록은 게임 씬의 Interaction
        /// 컴포넌트가 하는데, 그보다 UI 가 먼저 물을 수 있다.
        /// </summary>
        [Test]
        public void 술어가_없으면_거짓이다()
        {
            var result = SpectatorTargetRules.CanSpectate(Roster(2), check: null, id: new PlayerId(2));

            Assert.IsFalse(result);
        }

        // ─── 3. 술어 호출 ─────────────────────────────────────────────

        /// <summary>명부에 있고 술어가 참이면 참이다. 이 경로만 참을 낸다.</summary>
        [Test]
        public void 명부에_있고_술어가_참이면_참이다()
        {
            var result = SpectatorTargetRules.CanSpectate(Roster(2, 3), AlwaysTrue, new PlayerId(3));

            Assert.IsTrue(result);
        }

        /// <summary>술어가 거짓이면 거짓이다. 탈출·속박·이탈이 여기서 걸린다.</summary>
        [Test]
        public void 술어가_거짓이면_거짓이다()
        {
            var result = SpectatorTargetRules.CanSpectate(Roster(2), _ => false, new PlayerId(2));

            Assert.IsFalse(result);
        }

        /// <summary><b>물어본 식별자가 그대로 술어에 넘어간다.</b> 바꿔 넘기면 남의 상태를 본다.</summary>
        [Test]
        public void 물어본_식별자가_그대로_술어에_넘어간다()
        {
            PlayerId seen = default;
            SpectatorTargetRules.CanSpectate(Roster(2, 7), id => { seen = id; return true; }, new PlayerId(7));

            Assert.AreEqual(new PlayerId(7), seen);
        }

        // ─── 4. 술어 예외 ─────────────────────────────────────────────

        /// <summary>
        /// <b>술어가 던지면 거짓이고 예외는 밖으로 안 나간다.</b> 안 막으면 UI 의
        /// 필터 루프가 통째로 끊겨 관전 화면이 멈춘다.
        /// </summary>
        [Test]
        public void 술어가_던지면_거짓이고_예외가_밖으로_안_나간다()
        {
            Func<PlayerId, bool> thrower = _ => throw new InvalidOperationException("판정 실패");

            var result = false;
            Assert.DoesNotThrow(() => result = SpectatorTargetRules.CanSpectate(Roster(2), thrower, new PlayerId(2)));
            Assert.IsFalse(result);
        }

        /// <summary>
        /// <b>던진 예외를 부르는 쪽에 넘긴다.</b> 안 넘기면 관전 대상이 조용히
        /// 사라지고 로그에 아무것도 안 남는다.
        /// </summary>
        [Test]
        public void 던진_예외를_부르는_쪽에_넘긴다()
        {
            var expected = new InvalidOperationException("판정 실패");
            Exception captured = null;

            SpectatorTargetRules.CanSpectate(Roster(2), _ => throw expected, new PlayerId(2), e => captured = e);

            Assert.AreSame(expected, captured);
        }

        /// <summary>알림 인자가 없어도 던지지 않는다. 로그를 원하지 않는 호출자도 있다.</summary>
        [Test]
        public void 예외_알림이_없어도_던지지_않는다()
        {
            Func<PlayerId, bool> thrower = _ => throw new InvalidOperationException("판정 실패");

            Assert.DoesNotThrow(
                () => SpectatorTargetRules.CanSpectate(Roster(2), thrower, new PlayerId(2), onCheckThrew: null));
        }
    }
}
