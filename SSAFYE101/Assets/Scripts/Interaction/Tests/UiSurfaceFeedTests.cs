using GetOut.Core;
using NUnit.Framework;

namespace GetOut.Interaction.Tests
{
    // UI가 읽고 부르는 정적 표면들. 이 검사가 지키는 것은 값이 아니라 <b>피어가 안 섞인다</b>는 성질이다 —
    // 멀티 피어 에디터 검증에서 피어들이 한 프로세스라 정적 표면을 공유하는데, 씬 핸들 키가 그것을 가른다.
    // 키를 빼거나 마지막 발행이 이기게 바꾸면 여기서 걸린다.
    public sealed class UiSurfaceFeedTests
    {
        private const int PeerA = 101;
        private const int PeerB = 202;

        [SetUp]
        public void Reset()
        {
            AimStateFeed.ClearAll();
            TrapPreviewFeed.ClearAll();
            SafeMinigameFeed.ClearAll();
            MatchOutcomeFeed.ClearAll();
            ActorStatusFeed.ClearAll();
            InteractionInputRequests.ClearSubscribers();
        }

        [Test]
        public void 내_상태도_피어별로_갈리고_속박은_따로_실린다()
        {
            // 개인 상태 표시(B4a) — Disabled 하나로 오는 속박과 테이저를 IsRestrained 로 가른다. 발행 전은 IsReady 거짓.
            Assert.That(ActorStatusFeed.Get(PeerA).IsReady, Is.False);
            ActorStatusFeed.Publish(PeerA, new ActorStatusState(true, IncapacitationKind.Disabled, false, 0f, true));
            ActorStatusFeed.Publish(PeerB, new ActorStatusState(true, IncapacitationKind.KnockedOut, true, 12.5f, false));

            ActorStatusState a = ActorStatusFeed.Get(PeerA);
            Assert.That(a.IsReady, Is.True);
            Assert.That(a.Kind, Is.EqualTo(IncapacitationKind.Disabled));
            Assert.That(a.IsRestrained, Is.True, "속박은 종류가 아니라 장부 사실로 온다");
            ActorStatusState b = ActorStatusFeed.Get(PeerB);
            Assert.That(b.IsRestrained, Is.False, "다른 피어의 값이 새면 안 된다");
            Assert.That(b.HasRemaining, Is.True);
            Assert.That(b.RemainingSeconds, Is.EqualTo(12.5f));
        }

        [Test]
        public void 내_상태_정리는_게시자가_같을_때만_지운다()
        {
            object oldRelay = new object(), newRelay = new object();
            ActorStatusFeed.Publish(PeerA, new ActorStatusState(true, IncapacitationKind.None, false, 0f, false), newRelay);
            ActorStatusFeed.Clear(PeerA, oldRelay);   // 옛 아바타의 늦은 정리
            Assert.That(ActorStatusFeed.Get(PeerA).IsReady, Is.True, "새 게시자의 값을 옛 정리가 지우면 안 된다");
            ActorStatusFeed.Clear(PeerA, newRelay);
            Assert.That(ActorStatusFeed.Get(PeerA).IsReady, Is.False);
        }

        [Test]
        public void 발행이_없으면_감춘_상태다()
        {
            Assert.That(AimStateFeed.Get(PeerA).IsShown, Is.False);
            Assert.That(TrapPreviewFeed.Get(PeerA).IsShown, Is.False);
            Assert.That(SafeMinigameFeed.Get(PeerA).IsShown, Is.False);
            Assert.That(MatchOutcomeFeed.Get(PeerA).IsRosterReady, Is.False);
            Assert.That(MatchOutcomeFeed.Get(PeerA).IsSettled, Is.False);
        }

        [Test]
        public void 개인_결과도_피어별로_갈린다()
        {
            // 관전 진입이 읽는 값 — 한 피어의 탈출이 다른 피어의 화면을 관전으로 바꾸면 안 된다.
            MatchOutcomeFeed.Publish(PeerA, new MatchOutcomeState(true, true, PersonalOutcome.Escaped, MatchEndReason.None, false));
            MatchOutcomeFeed.Publish(PeerB, new MatchOutcomeState(true, true, PersonalOutcome.Undetermined, MatchEndReason.None, false));

            Assert.That(MatchOutcomeFeed.Get(PeerA).IsSettled, Is.True);
            Assert.That(MatchOutcomeFeed.Get(PeerA).IsEnded, Is.False);
            Assert.That(MatchOutcomeFeed.Get(PeerB).IsSettled, Is.False, "다른 피어의 결과가 새면 안 된다");

            MatchOutcomeFeed.Clear(PeerA);
            Assert.That(MatchOutcomeFeed.Get(PeerA).IsRosterReady, Is.False);
            Assert.That(MatchOutcomeFeed.Get(PeerB).IsRosterReady, Is.True);
        }

        [Test]
        public void 집주인은_명부가_와도_개인_결과가_없다()
        {
            MatchOutcomeFeed.Publish(PeerA, new MatchOutcomeState(true, false, PersonalOutcome.Undetermined, MatchEndReason.PoliceArrived, true));

            MatchOutcomeState state = MatchOutcomeFeed.Get(PeerA);
            Assert.That(state.IsThief, Is.False);
            Assert.That(state.IsSettled, Is.False, "명부 밖(집주인)은 확정 결과가 아니다");
            Assert.That(state.IsEnded, Is.True);
            Assert.That(state.HomeownerWon, Is.True);
        }

        [Test]
        public void 십자선은_피어별로_갈린다()
        {
            AimStateFeed.Publish(PeerA, new AimState(true, true, false, default, AimWeaponTarget.None, 0f, 0, default));
            Assert.That(AimStateFeed.Get(PeerA).IsShown, Is.True);
            Assert.That(AimStateFeed.Get(PeerB).IsShown, Is.False, "다른 피어의 값이 새면 안 된다");
        }

        [Test]
        public void 한_피어를_지워도_다른_피어는_남는다()
        {
            AimStateFeed.Publish(PeerA, new AimState(true, false, false, default, AimWeaponTarget.None, 0f, 0, default));
            AimStateFeed.Publish(PeerB, new AimState(true, false, false, default, AimWeaponTarget.None, 0f, 0, default));
            AimStateFeed.Clear(PeerA);
            Assert.That(AimStateFeed.Get(PeerA).IsShown, Is.False);
            Assert.That(AimStateFeed.Get(PeerB).IsShown, Is.True);
        }

        [Test]
        public void 미리보기와_금고도_피어별로_갈린다()
        {
            TrapPreviewFeed.Publish(PeerA, new TrapPlacementPreview(
                true, true, false, HoldDenyReason.None, TrapKind.Lego, default, default, 0.5f));
            SafeMinigameFeed.Publish(PeerA, new SafeMinigameState(
                true, SafeStage.Dial, 7, null, 0, 0, 0f, 0.5f, 0.08f, 0, 0f, 0));

            Assert.That(TrapPreviewFeed.Get(PeerA).IsShown, Is.True);
            Assert.That(TrapPreviewFeed.Get(PeerB).IsShown, Is.False);
            Assert.That(SafeMinigameFeed.Get(PeerA).IsShown, Is.True);
            Assert.That(SafeMinigameFeed.Get(PeerB).IsShown, Is.False);
        }

        [Test]
        public void 입력_요청은_씬_핸들과_함께_간다()
        {
            int seenScene = 0;
            TrapKind seenKind = TrapKind.None;
            string seenGuess = null;
            InteractionInputRequests.HoldTrapRequested += (scene, kind) => { seenScene = scene; seenKind = kind; };
            InteractionInputRequests.SafeDialGuessRequested += (_, guess) => seenGuess = guess;

            InteractionInputRequests.RequestHoldTrap(PeerB, TrapKind.Slime);
            InteractionInputRequests.RequestSafeDialGuess(PeerB, "1234");

            Assert.That(seenScene, Is.EqualTo(PeerB));
            Assert.That(seenKind, Is.EqualTo(TrapKind.Slime));
            Assert.That(seenGuess, Is.EqualTo("1234"));
        }

        [Test]
        public void 구독자가_없어도_요청은_조용히_버려진다()
        {
            // 아바타가 아직 안 섰거나 이미 내려간 구간 — 예외로 만들지 않는다.
            Assert.DoesNotThrow(() => InteractionInputRequests.RequestHoldTrap(PeerA, TrapKind.Lego));
            Assert.DoesNotThrow(() => InteractionInputRequests.RequestSafeDialGuess(PeerA, "1234"));
        }
    
        [Test]
        public void 금고_이탈_요청도_자기_씬만_받는다()
        {
            // Esc·닫기 버튼의 통로. 우클릭과 같은 곳으로 들어가므로 경로가 늘지 않는다.
            int seen = -1;
            InteractionInputRequests.ReleaseSafeOperationRequested += handle => seen = handle;

            InteractionInputRequests.RequestReleaseSafeOperation(PeerB);

            Assert.AreEqual(PeerB, seen);
        }

        [Test]
        public void 구독_정리가_금고_이탈_통로도_끊는다()
        {
            int calls = 0;
            InteractionInputRequests.ReleaseSafeOperationRequested += _ => calls++;

            InteractionInputRequests.ClearSubscribers();
            InteractionInputRequests.RequestReleaseSafeOperation(PeerA);

            Assert.AreEqual(0, calls);
        }

        [Test]
        public void 금고_화면은_1단계_입력_형식을_싣는다()
        {
            // UI 가 자릿수·풀을 상수로 추정하지 않게 — 설정값이 그대로 흘러야 한다.
            SafeMinigameFeed.Publish(PeerA, new SafeMinigameState(
                true, SafeStage.Dial, 7, null, 0, 0, 0f, 0.5f, 0.08f, 0, 0f, 0,
                dialDigitCount: 4, dialPoolMin: 1, dialPoolMax: 9));

            SafeMinigameState shown = SafeMinigameFeed.Get(PeerA);
            Assert.AreEqual(4, shown.DialDigitCount);
            Assert.AreEqual(1, shown.DialPoolMin);
            Assert.AreEqual(9, shown.DialPoolMax);
        }

        [Test]
        public void 형식을_모르는_옛_생성자와_감춘_상태는_형식이_0이다()
        {
            // 옛 시그니처는 그대로 컴파일되고, 형식은 "미발행"(0)으로 읽힌다.
            SafeMinigameFeed.Publish(PeerA, new SafeMinigameState(
                true, SafeStage.Dial, 7, null, 0, 0, 0f, 0.5f, 0.08f, 0, 0f, 0));

            Assert.AreEqual(0, SafeMinigameFeed.Get(PeerA).DialDigitCount);
            Assert.AreEqual(0, SafeMinigameFeed.Get(PeerB).DialDigitCount, "감춘 상태도 0");
            Assert.AreEqual(0, SafeMinigameState.Hidden.DialPoolMax);
        }
}
}
