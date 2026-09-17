using System.Collections.Generic;
using GetOut.Interaction;
using GetOut.UI;
using NUnit.Framework;

namespace GetOut.Tests
{
    /// <summary>
    /// 금고 1단계(다이얼) 키패드의 규칙·입력·수명 검사.
    ///
    /// <para>
    /// <b>화면을 만들지 않는다.</b> 여기서 재는 것은 「Host 에 무엇이 나가는가」와
    /// 「무엇이 나가지 않는가」다 — Host 가 형식 불량과 틱당 1건 초과를 통지 없이 버리므로,
    /// 그 두 가지가 UI 에서 먼저 걸러지는지가 이 화면의 핵심 계약이다.
    /// </para>
    /// </summary>
    public sealed class SafeMinigameSourceTests
    {
        private const int Scene = 4242;

        private double _now;
        private SafeMinigameSource _source;
        private List<string> _sent;
        private int _released;

        [SetUp]
        public void SetUp()
        {
            _now = 100;
            _sent = new List<string>();
            _released = 0;
            SafeMinigameFeed.ClearAll();
            InteractionInputRequests.ClearSubscribers();
            InteractionDenialFeed.ClearSubscribers();
            InteractionInputRequests.SafeDialGuessRequested += OnGuess;
            InteractionInputRequests.ReleaseSafeOperationRequested += OnRelease;
            _source = new SafeMinigameSource(Scene, () => _now);
            _source.SetPresentationAllowed(true);
        }

        [TearDown]
        public void TearDown()
        {
            InteractionInputRequests.SafeDialGuessRequested -= OnGuess;
            InteractionInputRequests.ReleaseSafeOperationRequested -= OnRelease;
            _source.Dispose();
            SafeMinigameFeed.ClearAll();
            InteractionInputRequests.ClearSubscribers();
            InteractionDenialFeed.ClearSubscribers();
        }

        private void OnGuess(int scene, string guess) { if (scene == Scene) _sent.Add(guess); }
        private void OnRelease(int scene) { if (scene == Scene) _released++; }

        private void Publish(bool shown = true, SafeStage stage = SafeStage.Dial, int actor = 7,
            IReadOnlyList<SafeDialGuessRecord> records = null, int total = 0, int miss = 0, int beep = 0)
        {
            SafeMinigameFeed.Publish(Scene, new SafeMinigameState(
                shown, stage, actor, records, total, miss, 0, 0, 0, 0, 0, beep));
            _source.Refresh();
        }

        /// 형식을 아직 안 실은 상태. 옛 12인자 생성자가 셋을 0 으로 채운다.
        private static SafeMinigameState Hidden() => new SafeMinigameState(
            true, SafeStage.Dial, 7, null, 0, 0, 0, 0, 0, 0, 0, 0);

        /// 형식을 실은 상태.
        private static SafeMinigameState Published(int digitCount, int poolMin, int poolMax) =>
            new SafeMinigameState(true, SafeStage.Dial, 7, null, 0, 0, 0, 0, 0, 0, 0, 0,
                digitCount, poolMin, poolMax);

        private void Type(string digits)
        {
            foreach (char c in digits) _source.AppendDigit(c - '0');
        }

        // --- 형식 규칙 ---

        [Test]
        public void 네자리_1에서9_중복없음만_제출형식이다()
        {
            var format = SafeDialFormat.Fallback;
            Assert.IsTrue(format.IsSubmittable("3719"));
            Assert.IsFalse(format.IsSubmittable("371"), "세 자리는 안 된다");
            Assert.IsFalse(format.IsSubmittable("37199"), "다섯 자리는 안 된다");
            Assert.IsFalse(format.IsSubmittable("3701"), "0 은 풀에 없다");
            Assert.IsFalse(format.IsSubmittable("3719".Replace('1', '3')), "중복은 안 된다");
            Assert.IsFalse(format.IsSubmittable(null));
        }

        [Test]
        public void 형식은_피드값을_쓰고_미발행이면_폴백이다()
        {
            // 0 은 「발행되지 않았다」 — 옛 12인자 생성자와 Hidden 이 그렇다.
            Assert.AreEqual(SafeDialFormat.Fallback, SafeDialFormat.From(Hidden()),
                "미발행이면 폴백이다");

            var published = SafeDialFormat.From(Published(digitCount: 3, poolMin: 2, poolMax: 7));
            Assert.AreEqual(3, published.DigitCount);
            Assert.AreEqual(2, published.DigitMin);
            Assert.AreEqual(7, published.DigitMax);
            Assert.IsTrue(published.IsSubmittable("357"));
            Assert.IsFalse(published.IsSubmittable("3579"), "피드 자릿수를 넘으면 안 된다");
            Assert.IsFalse(published.IsSubmittable("135"), "1 은 새 풀 밖이다");
        }

        [Test]
        public void 표현할_수_없는_형식은_폴백으로_물러난다()
        {
            // 제출은 한 글자당 한 숫자다. 10 이상은 문자열로 실을 수 없다.
            Assert.AreEqual(SafeDialFormat.Fallback, SafeDialFormat.From(Published(4, 1, 12)),
                "풀 상한이 9 를 넘으면 문자열로 못 싣는다");
            // 자릿수가 풀보다 크면 중복 없는 제출 자체가 불가능하다 — 영영 못 누르는 버튼이 된다.
            Assert.AreEqual(SafeDialFormat.Fallback, SafeDialFormat.From(Published(5, 1, 3)),
                "자릿수가 풀 크기를 넘으면 제출이 불가능하다");
        }

        [Test]
        public void 다음_삑까지_남은_미스를_센다()
        {
            // 3회마다 1삑. 방금 삑이 난 직후에는 다시 3회 남는다.
            Assert.AreEqual(3, SafeDialRules.MissesUntilBeep(0));
            Assert.AreEqual(2, SafeDialRules.MissesUntilBeep(1));
            Assert.AreEqual(1, SafeDialRules.MissesUntilBeep(2));
            Assert.AreEqual(3, SafeDialRules.MissesUntilBeep(3));
        }

        // --- 입력 ---

        [Test]
        public void 이미_쓴_숫자는_다시_넣지_못한다()
        {
            Publish();
            Type("33");
            Assert.AreEqual("3", _source.CurrentSnapshot.Entry);
            Assert.AreNotEqual(0, _source.CurrentSnapshot.UsedDigits & (1 << 3));
        }

        [Test]
        public void 풀_밖의_숫자와_자리초과는_무시한다()
        {
            Publish();
            _source.AppendDigit(0);
            Assert.AreEqual(string.Empty, _source.CurrentSnapshot.Entry, "0 은 풀에 없다");
            Type("12345");
            Assert.AreEqual("1234", _source.CurrentSnapshot.Entry, "네 자리를 넘지 않는다");
        }

        [Test]
        public void 지우면_그_숫자를_다시_쓸_수_있다()
        {
            Publish();
            Type("37");
            _source.Backspace();
            Assert.AreEqual("3", _source.CurrentSnapshot.Entry);
            Type("7");
            Assert.AreEqual("37", _source.CurrentSnapshot.Entry, "지운 숫자는 다시 열린다");
        }

        // --- 제출 ---

        [Test]
        public void 네자리가_차야_제출이_나간다()
        {
            Publish();
            Type("371");
            Assert.IsFalse(_source.CurrentSnapshot.CanSubmit);
            Assert.IsFalse(_source.Submit());
            CollectionAssert.IsEmpty(_sent, "형식이 안 맞으면 보내지 않는다");

            Type("9");
            Assert.IsTrue(_source.CurrentSnapshot.CanSubmit);
            Assert.IsTrue(_source.Submit());
            CollectionAssert.AreEqual(new[] { "3719" }, _sent);
        }

        [Test]
        public void 제출하면_입력칸이_즉시_비워진다()
        {
            Publish();
            Type("3719");
            _source.Submit();
            Assert.AreEqual(string.Empty, _source.CurrentSnapshot.Entry);
            Assert.AreEqual(0, _source.CurrentSnapshot.UsedDigits);
        }

        [Test]
        public void 쿨다운_안에는_두번째_제출이_안_나간다()
        {
            Publish();
            Type("3719");
            _source.Submit();
            Type("1234");
            Assert.IsFalse(_source.CurrentSnapshot.CanSubmit, "틱당 1건 초과분은 조용히 버려지므로 UI 가 먼저 막는다");
            Assert.IsFalse(_source.Submit());
            Assert.AreEqual(1, _sent.Count);

            _now += 1;
            _source.Refresh();
            Assert.IsTrue(_source.CurrentSnapshot.CanSubmit);
        }

        [Test]
        public void 총_추측수가_오르면_쿨다운을_일찍_푼다()
        {
            Publish();
            Type("3719");
            _source.Submit();
            Publish(total: 1);                       // 반영이 확인됐다
            Type("1234");
            Assert.IsTrue(_source.CurrentSnapshot.CanSubmit);
            Assert.IsTrue(_source.Submit());
            Assert.AreEqual(2, _sent.Count);
        }

        // --- 입력 칸의 수명 ---

        [Test]
        public void 화면이_다시_열리면_입력칸을_버린다()
        {
            Publish();
            Type("371");
            Publish(shown: false);
            Publish();
            Assert.AreEqual(string.Empty, _source.CurrentSnapshot.Entry);
        }

        [Test]
        public void 조작자가_바뀌면_입력칸을_버린다()
        {
            Publish(actor: 7);
            Type("371");
            Publish(actor: 8);
            Assert.AreEqual(string.Empty, _source.CurrentSnapshot.Entry, "입력 칸은 내 피어의 것이다");
        }

        [Test]
        public void 단계가_넘어가면_입력칸을_버리고_키패드를_닫는다()
        {
            Publish();
            Type("371");
            Publish(stage: SafeStage.Lock);
            Assert.AreEqual(string.Empty, _source.CurrentSnapshot.Entry);
            Type("1234");
            Assert.AreEqual(string.Empty, _source.CurrentSnapshot.Entry, "1단계가 아니면 키패드가 죽는다");
        }

        [Test]
        public void 조작권한이_없으면_아무것도_입력되지_않는다()
        {
            Publish(shown: false);
            Type("3719");
            Assert.AreEqual(string.Empty, _source.CurrentSnapshot.Entry);
            Assert.IsFalse(_source.Submit());
            CollectionAssert.IsEmpty(_sent);
        }

        // --- 기록과 삑 ---

        [Test]
        public void 기록과_미스_표시가_피드를_그대로_따른다()
        {
            var records = new[]
            {
                new SafeDialGuessRecord("1234", 1, 2),
                new SafeDialGuessRecord("5678", 0, 1),
            };
            Publish(records: records, total: 34, miss: 4, beep: 1);
            var s = _source.CurrentSnapshot;
            Assert.AreEqual(2, s.Records.Count, "잘린 뒤의 줄 수를 그대로 쓴다");
            Assert.AreEqual(34, s.TotalGuessCount, "총계는 잘려도 누적된다");
            Assert.AreEqual(4, s.MissCount);
            Assert.AreEqual(2, s.MissesUntilBeep);
            Assert.AreEqual(1, s.BeepCount);
        }

        [Test]
        public void 삑이_오른_프레임에만_강조_신호를_낸다()
        {
            Publish(beep: 0);
            Assert.IsFalse(_source.CurrentSnapshot.BeepJustRaised);
            Publish(beep: 1);
            Assert.IsTrue(_source.CurrentSnapshot.BeepJustRaised);
            Publish(beep: 1);
            Assert.IsFalse(_source.CurrentSnapshot.BeepJustRaised, "같은 값이 이어지면 강조하지 않는다");
        }

        // --- 이탈과 거부 ---

        [Test]
        public void 이탈_요청이_한_번_나간다()
        {
            Publish();
            _source.RequestRelease();
            Assert.AreEqual(1, _released);
        }

        [Test]
        public void 거부_사유가_화면이_닫힌_채로도_뜬다()
        {
            Publish(shown: false);   // 시작 거부 시점에는 조작 권한이 없다
            InteractionDenialFeed.Publish(Scene, InteractionDenial.SafeOperation(SafeOperationDenyReason.AlreadyReserved));
            var s = _source.CurrentSnapshot;
            Assert.IsFalse(s.IsShown);
            Assert.AreEqual(SafeOperationDenyReason.AlreadyReserved, s.DenyReason);
            Assert.IsTrue(s.HasAnything, "패널이 닫혀 있어도 그릴 것이 있다");
        }

        [Test]
        public void 같은_사유가_연달아_와도_다시_띄운다()
        {
            InteractionDenialFeed.Publish(Scene, InteractionDenial.SafeOperation(SafeOperationDenyReason.TooFar));
            int first = _source.CurrentSnapshot.DenyRevision;
            InteractionDenialFeed.Publish(Scene, InteractionDenial.SafeOperation(SafeOperationDenyReason.TooFar));
            Assert.Greater(_source.CurrentSnapshot.DenyRevision, first);
        }

        [Test]
        public void 알릴_것이_없는_사유는_띄우지_않는다()
        {
            InteractionDenialFeed.Publish(Scene, InteractionDenial.SafeOperation(SafeOperationDenyReason.AlreadyOperating));
            Assert.AreEqual(SafeOperationDenyReason.None, _source.CurrentSnapshot.DenyReason,
                "내가 이미 조작 중일 때의 중복 요청은 알릴 것이 없다");
        }

        [Test]
        public void 거부는_시간이_지나면_사라진다()
        {
            InteractionDenialFeed.Publish(Scene, InteractionDenial.SafeOperation(SafeOperationDenyReason.TooFar));
            Assert.AreEqual(SafeOperationDenyReason.TooFar, _source.CurrentSnapshot.DenyReason);
            _now += 5;
            _source.Refresh();
            Assert.AreEqual(SafeOperationDenyReason.None, _source.CurrentSnapshot.DenyReason);
        }

        [Test]
        public void 다른_씬의_거부는_받지_않는다()
        {
            InteractionDenialFeed.Publish(Scene + 1, InteractionDenial.SafeOperation(SafeOperationDenyReason.TooFar));
            Assert.AreEqual(SafeOperationDenyReason.None, _source.CurrentSnapshot.DenyReason);
        }

        [Test]
        public void 금고가_아닌_거부는_무시한다()
        {
            InteractionDenialFeed.Publish(Scene, InteractionDenial.HoldBegin(HoldDenyReason.TargetBusy));
            Assert.AreEqual(SafeOperationDenyReason.None, _source.CurrentSnapshot.DenyReason);
        }

        [Test]
        public void 버린_뒤에는_피드도_거부도_받지_않는다()
        {
            Publish();
            _source.Dispose();
            InteractionDenialFeed.Publish(Scene, InteractionDenial.SafeOperation(SafeOperationDenyReason.TooFar));
            Assert.AreEqual(SafeOperationDenyReason.None, _source.CurrentSnapshot.DenyReason);
        }
    }
}
