using System.Collections.Generic;
using GetOut.Core;
using NUnit.Framework;

namespace GetOut.Network.Tests
{
    /// <summary>
    /// 실패 시계의 <b>판정</b>을 고정한다.
    ///
    /// <para>
    /// <b>왜 이 파일이 생겼나.</b> 이 판정이 <c>NetworkServices</c> 안에 있을 때는
    /// 그 분기에 도달하려면 Fusion 세션과 조립기가 다 돌아야 했다 — 그래서
    /// 거짓 사유 차단 분기를 단위 테스트가 한 번도 안 지났고, 「단위 테스트가
    /// 세운다」고 적은 MR 본문이 틀렸다. UX/UI 가 리뷰에서 그것을 짚었다
    /// (2026-09-16, S15P21E101-410).
    /// </para>
    ///
    /// <para>
    /// <b>시각을 인자로 받는 덕분에 여기 올 수 있다.</b> 시계가 <c>Time</c> 을
    /// 직접 읽었다면 유예 5초를 만들 방법이 없다.
    /// </para>
    /// </summary>
    public sealed class MatchResultFailureWatchTests
    {
        private static readonly MatchId MatchOne = MatchId.FromNetworkValue(11);
        private static readonly MatchId MatchTwo = MatchId.FromNetworkValue(22);

        private static readonly PlayerId Homeowner = new PlayerId(1);
        private static readonly PlayerId Thief = new PlayerId(2);

        private const double Grace = MatchResultFailureWatch.DefaultGraceSeconds;
        private const bool HasSession = true;

        private static MatchResultSnapshot Snapshot(MatchId matchId)
            => new MatchResultSnapshot(
                matchId,
                MatchEndReason.PoliceArrived,
                false,
                new List<MatchParticipant>
                {
                    new MatchParticipant(Homeowner, "집주인", true, true, FinalRole.Homeowner),
                    new MatchParticipant(Thief, "도둑", false, false, FinalRole.Thief),
                },
                new[] { new ThiefOutcome(Thief, PersonalOutcome.Arrested) });

        /// <summary>경기가 하나 서 있고 제공이 열린 저장소.</summary>
        private static MatchResultStore OpenStore(MatchId matchId)
        {
            var store = new MatchResultStore();
            store.OnMatchBegan(matchId);
            return store;
        }

        // ──────────────────────────────────────────────────────────────────
        // ★ UX/UI 가 요구한 둘 (2026-09-16 리뷰)
        // ──────────────────────────────────────────────────────────────────

        /// <summary>
        /// ★ <b>거절 기록이 없는데 반복 거절이 만들어지면 아무것도 안 나간다.</b>
        ///
        /// <para>
        /// 저장·조회·알림 셋을 한 번에 본다. 셋 중 하나만 새도 화면에는
        /// 「사유 = Incomplete」라는 거짓말이 뜬다 — <c>MatchResultRejected</c> 의
        /// 첫 멤버가 <c>Incomplete = 0</c> 이라 <c>default</c> 와 같기 때문이다.
        /// </para>
        /// </summary>
        [Test]
        public void 거절_기록이_없는_반복거절은_저장도_조회도_알림도_없다()
        {
            var store = OpenStore(MatchOne);
            var watch = new MatchResultFailureWatch(store);

            // 이상 상태를 만든다 — 등록했고, 시도했고, 그 시도가 받아들여졌다.
            // 그러면 거절 기록이 없는 채로 시도 횟수만 남는다.
            watch.NoteRegistered();
            watch.NotePublishResult(true, default);

            watch.Begin(MatchOne, 0d);

            var outcome = watch.Tick(Grace, out var failure);

            Assert.That(outcome, Is.EqualTo(MatchResultFailureWatchOutcome.BlockedUntrustedReason),
                "사유를 못 믿으면 아무것도 내보내지 않는다");

            Assert.That(store.HasFailure, Is.False, "저장이 안 돼야 한다");

            Assert.That(store.TryGetFailure(HasSession, MatchOne, out _), Is.False,
                "조회로도 안 나와야 한다");

            Assert.That(failure.Kind, Is.EqualTo(MatchResultPublishFailureKind.RepeatedlyRejected),
                "값 자체는 만들어진다 — 막는 것은 내보내는 쪽이다");
        }

        /// <summary>
        /// ★ <b>진짜 거절 기록이 있으면 정상 실패가 그대로 나간다.</b>
        ///
        /// <para>
        /// 위 테스트와 짝이다. 차단이 과하면 이쪽이 깨진다 — <b>실제 사유가
        /// <c>Incomplete</c> 인 거절</b>을 골라서, 값이 같아도 갈리는 것을 본다.
        /// </para>
        /// </summary>
        [Test]
        public void 거절_기록이_있으면_정상_실패가_그대로_나간다()
        {
            var store = OpenStore(MatchOne);
            var watch = new MatchResultFailureWatch(store);

            watch.NoteRegistered();
            watch.NotePublishResult(false, MatchResultRejected.Incomplete);

            watch.Begin(MatchOne, 0d);

            var outcome = watch.Tick(Grace, out var failure);

            Assert.That(outcome, Is.EqualTo(MatchResultFailureWatchOutcome.Raised), "알려야 한다");

            Assert.That(store.HasFailure, Is.True, "저장돼야 한다");
            Assert.That(store.TryGetFailure(HasSession, MatchOne, out var read), Is.True,
                "조회로 나와야 한다");

            Assert.That(read.Kind, Is.EqualTo(MatchResultPublishFailureKind.RepeatedlyRejected));
            Assert.That(read.LastRejection, Is.EqualTo(MatchResultRejected.Incomplete));
            Assert.That(read.AttemptCount, Is.EqualTo(1));
            Assert.That(failure.LastRejection, Is.EqualTo(MatchResultRejected.Incomplete));
        }

        // ──────────────────────────────────────────────────────────────────
        // 유예와 한 번 판정
        // ──────────────────────────────────────────────────────────────────

        [Test]
        public void 유예_전에는_판정하지_않는다()
        {
            var store = OpenStore(MatchOne);
            var watch = new MatchResultFailureWatch(store);

            watch.Begin(MatchOne, 0d);

            Assert.That(watch.Tick(Grace - 0.001d, out _),
                Is.EqualTo(MatchResultFailureWatchOutcome.None));
            Assert.That(store.HasFailure, Is.False);
            Assert.That(watch.IsActive, Is.True, "아직 돌고 있어야 한다");
        }

        /// <summary>
        /// 유예를 다르게 주면 그 시간에 판정한다. <b>진단 문구도 그 값을 써야 한다.</b>
        ///
        /// <para>
        /// 이 인자가 안 먹으면 로그가 「5초를 기다렸습니다」라고 거짓말을 하고,
        /// 로그를 보고 시간을 재는 사람이 차이를 잘못 센다.
        /// </para>
        /// </summary>
        [Test]
        public void 유예를_다르게_주면_그_시간에_판정한다()
        {
            var store = OpenStore(MatchOne);
            var watch = new MatchResultFailureWatch(store, 2d);

            Assert.That(watch.GraceSeconds, Is.EqualTo(2d), "진단 문구가 읽는 값이다");

            watch.Begin(MatchOne, 0d);

            Assert.That(watch.Tick(1.9d, out _), Is.EqualTo(MatchResultFailureWatchOutcome.None));
            Assert.That(watch.Tick(2d, out _), Is.EqualTo(MatchResultFailureWatchOutcome.Raised));
        }

        /// <summary>
        /// 한 번만 판정한다. <b>안 그러면 매 프레임 같은 실패를 알린다.</b>
        /// </summary>
        [Test]
        public void 한_번_판정하면_다시_판정하지_않는다()
        {
            var store = OpenStore(MatchOne);
            var watch = new MatchResultFailureWatch(store);

            watch.Begin(MatchOne, 0d);

            Assert.That(watch.Tick(Grace, out _), Is.EqualTo(MatchResultFailureWatchOutcome.Raised));
            Assert.That(watch.Tick(Grace + 10d, out _), Is.EqualTo(MatchResultFailureWatchOutcome.None));
        }

        // ──────────────────────────────────────────────────────────────────
        // 켜는 쪽 가드 넷
        // ──────────────────────────────────────────────────────────────────

        /// <summary>
        /// ★ 이 경기의 결과가 이미 확정돼 있으면 시계를 안 켠다 (S15P21E101-410).
        /// <b>「성공했으면 시계가 그때 멈췄다」를 전제로 두면 안 된다</b> — 게시가
        /// 국면 종료 알림보다 먼저 오면 이 자리가 성공 뒤에 돈다.
        /// </summary>
        [Test]
        public void 이_경기가_이미_확정됐으면_시계를_안_켠다()
        {
            var store = OpenStore(MatchOne);
            store.Settle(Snapshot(MatchOne));

            var watch = new MatchResultFailureWatch(store);

            watch.Begin(MatchOne, 0d);

            Assert.That(watch.IsActive, Is.False);
            Assert.That(watch.Tick(Grace, out _), Is.EqualTo(MatchResultFailureWatchOutcome.None));
        }

        /// <summary>다른 경기의 확정은 이 경기의 시계를 막지 않는다.</summary>
        [Test]
        public void 다른_경기의_확정은_시계를_막지_않는다()
        {
            var store = OpenStore(MatchOne);
            store.Settle(Snapshot(MatchOne));
            store.OnMatchBegan(MatchTwo);

            var watch = new MatchResultFailureWatch(store);

            watch.Begin(MatchTwo, 0d);

            Assert.That(watch.IsActive, Is.True);
        }

        [Test]
        public void 제공이_닫혔으면_시계를_안_켠다()
        {
            var store = OpenStore(MatchOne);
            store.CloseProvision();

            var watch = new MatchResultFailureWatch(store);

            watch.Begin(MatchOne, 0d);

            Assert.That(watch.IsActive, Is.False);
        }

        [Test]
        public void 번호가_없으면_시계를_안_켠다()
        {
            var store = OpenStore(MatchOne);
            var watch = new MatchResultFailureWatch(store);

            watch.Begin(MatchId.None, 0d);

            Assert.That(watch.IsActive, Is.False);
        }

        /// <summary>
        /// 이미 돌고 있으면 되감지 않는다. <b>국면 알림이 같은 값으로 두 번 오면
        /// 시계가 되감겨 실패가 영영 안 난다.</b>
        /// </summary>
        [Test]
        public void 이미_켜져_있으면_되감지_않는다()
        {
            var store = OpenStore(MatchOne);
            var watch = new MatchResultFailureWatch(store);

            watch.Begin(MatchOne, 0d);
            watch.Begin(MatchOne, Grace - 1d);

            Assert.That(watch.Tick(Grace, out _), Is.EqualTo(MatchResultFailureWatchOutcome.Raised),
                "첫 시작 시각으로 재야 한다");
        }

        // ──────────────────────────────────────────────────────────────────
        // 멈추는 쪽 · 세우는 쪽
        // ──────────────────────────────────────────────────────────────────

        [Test]
        public void 늦은_성공이_오면_시계가_멈춘다()
        {
            var store = OpenStore(MatchOne);
            var watch = new MatchResultFailureWatch(store);

            watch.NoteRegistered();
            watch.Begin(MatchOne, 0d);

            watch.NotePublishResult(true, default);

            Assert.That(watch.IsActive, Is.False);
            Assert.That(watch.Tick(Grace, out _), Is.EqualTo(MatchResultFailureWatchOutcome.None));
        }

        /// <summary>
        /// ★ 켜는 쪽을 지나왔더라도 <b>세우는 쪽이 마지막으로 막는다.</b>
        /// 막았으면 알리지도 않는다 — 안 그러면 저장소만 깨끗하고 화면에 거짓 실패가 뜬다.
        /// </summary>
        [Test]
        public void 판정_직전에_확정이_서면_저장소가_막고_알리지_않는다()
        {
            var store = OpenStore(MatchOne);
            var watch = new MatchResultFailureWatch(store);

            watch.Begin(MatchOne, 0d);

            // 시계가 도는 사이에 결과가 올라왔다.
            store.Settle(Snapshot(MatchOne));

            Assert.That(watch.Tick(Grace, out _),
                Is.EqualTo(MatchResultFailureWatchOutcome.BlockedBySettled));
            Assert.That(store.HasFailure, Is.False);
        }

        // ──────────────────────────────────────────────────────────────────
        // 실패의 모양 — 어디까지 갔다가 멈췄나
        // ──────────────────────────────────────────────────────────────────

        [Test]
        public void 등록이_없었으면_NeverRegistered()
        {
            var store = OpenStore(MatchOne);
            var watch = new MatchResultFailureWatch(store);

            watch.Begin(MatchOne, 0d);
            watch.Tick(Grace, out var failure);

            Assert.That(failure.Kind, Is.EqualTo(MatchResultPublishFailureKind.NeverRegistered));
        }

        [Test]
        public void 등록만_하고_시도가_없었으면_NeverPublished()
        {
            var store = OpenStore(MatchOne);
            var watch = new MatchResultFailureWatch(store);

            watch.NoteRegistered();
            watch.Begin(MatchOne, 0d);
            watch.Tick(Grace, out var failure);

            Assert.That(failure.Kind, Is.EqualTo(MatchResultPublishFailureKind.NeverPublished));
        }

        /// <summary>
        /// 이 판의 것이 아닌 호출은 시도로 안 센다. <b>세면 지난 경기 핸들이 남기고
        /// 간 호출이 새 판의 진단에 섞여, 하지 않은 재시도를 찾게 만든다.</b>
        /// </summary>
        [Test]
        public void 남의_판_거절은_시도로_세지_않는다()
        {
            var store = OpenStore(MatchOne);
            var watch = new MatchResultFailureWatch(store);

            watch.NoteRegistered();
            watch.NotePublishResult(false, MatchResultRejected.MatchIdMismatch);
            watch.NotePublishResult(false, MatchResultRejected.NotRegistered);

            watch.Begin(MatchOne, 0d);
            watch.Tick(Grace, out var failure);

            Assert.That(failure.Kind, Is.EqualTo(MatchResultPublishFailureKind.NeverPublished),
                "둘 다 안 셌으므로 시도가 0 이다");
            Assert.That(watch.PublishAttempts, Is.EqualTo(0));
        }

        [Test]
        public void 새_경기가_서면_지난_판의_추적이_비워진다()
        {
            var store = OpenStore(MatchOne);
            var watch = new MatchResultFailureWatch(store);

            watch.NoteRegistered();
            watch.NotePublishResult(false, MatchResultRejected.Incomplete);

            store.OnMatchBegan(MatchTwo);
            watch.ResetForNewMatch();

            watch.Begin(MatchTwo, 0d);
            watch.Tick(Grace, out var failure);

            Assert.That(failure.Kind, Is.EqualTo(MatchResultPublishFailureKind.NeverRegistered),
                "지난 판의 등록·시도·거절이 남으면 안 된다");
            Assert.That(watch.HasLastRejection, Is.False);
        }
    }
}
