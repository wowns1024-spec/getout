using System.Collections.Generic;
using GetOut.Core;
using NUnit.Framework;

namespace GetOut.Network.Tests
{
    /// <summary>
    /// 결과를 <b>언제 내주고 언제 안 내주는가</b>를 고정한다.
    ///
    /// <para>
    /// 계약 완료 기준의 검증 아홉 중 여덟이 여기서 선다. 나머지 하나(실패 갈래가
    /// <c>NeverRegistered</c> 인가)는 국면과 시계를 보는 쪽의 판정이라 다피어로 본다.
    /// </para>
    ///
    /// <para>
    /// <b>이 클래스가 바깥 상태를 인자로 받는 덕분에 여기 올 수 있다.</b> 세션 여부와
    /// 현재 번호를 스스로 들고 있었다면 러너를 세워야 한 줄을 시험할 수 있다.
    /// </para>
    /// </summary>
    public sealed class MatchResultStoreTests
    {
        private static readonly MatchId MatchOne = MatchId.FromNetworkValue(11);
        private static readonly MatchId MatchTwo = MatchId.FromNetworkValue(22);

        private static readonly PlayerId Homeowner = new PlayerId(1);
        private static readonly PlayerId Thief = new PlayerId(2);

        private const bool HasSession = true;
        private const bool NoSession = false;
        private const bool HandleActive = true;
        private const bool HandleDead = false;

        /// <summary>완전성을 통과하는 스냅샷.</summary>
        private static MatchResultSnapshot Snapshot(
            MatchId matchId,
            bool homeownerWins = false,
            PersonalOutcome thiefOutcome = PersonalOutcome.Arrested,
            bool selfOnHomeowner = true)
            => new MatchResultSnapshot(
                matchId,
                MatchEndReason.PoliceArrived,
                homeownerWins,
                new List<MatchParticipant>
                {
                    new MatchParticipant(Homeowner, "집주인", true, selfOnHomeowner, FinalRole.Homeowner),
                    new MatchParticipant(Thief, "도둑", false, !selfOnHomeowner, FinalRole.Thief),
                },
                new[] { new ThiefOutcome(Thief, thiefOutcome) });

        /// <summary>완전성에 걸리는 스냅샷 — 도둑 결과가 미확정이다.</summary>
        private static MatchResultSnapshot Incomplete(MatchId matchId)
            => Snapshot(matchId, thiefOutcome: PersonalOutcome.Undetermined);

        /// <summary>경기가 하나 서 있고 결과가 확정된 상태.</summary>
        private static MatchResultStore Settled(MatchId matchId)
        {
            var store = new MatchResultStore();

            store.OnMatchBegan(matchId);
            store.Settle(Snapshot(matchId));

            return store;
        }

        // ────────────────────────────────────────────────────────────
        //  수명 — 계약 9절 표
        // ────────────────────────────────────────────────────────────

        /// <summary>
        /// <b>새 경기가 서도 저장은 남는다.</b> 비우면 그 경기의 결과가 확정되기 전까지
        /// 조회가 빈손이고, 그때는 「아직 안 나왔다」와 「지난 경기 것이다」를 구분할 수 없다.
        ///
        /// <para>
        /// <b>⚠️ 그래서 <c>SettledMatchId</c> 는 「지금 경기」가 아니다.</b> 이 줄이
        /// 그것을 고정한다 — 새 경기가 선 뒤에도 값이 <c>MatchOne</c> 이다.
        /// 제공 종료 알림에 실을 번호를 여기서 가져오면 이번 판이 한 번도 확정되지
        /// 않았을 때 지난 판의 번호가 나간다 (코드 리뷰 2026-09-14).
        /// </para>
        /// </summary>
        [Test]
        public void 새_경기가_서도_저장은_남는다()
        {
            var store = Settled(MatchOne);

            store.OnMatchBegan(MatchTwo);

            Assert.That(store.HasSettled, Is.True);
            Assert.That(store.SettledMatchId, Is.EqualTo(MatchOne));
        }

        /// <summary>제공 종료는 저장을 건드리지 않는다. 화면이 아직 떠 있을 수 있다.</summary>
        [Test]
        public void 제공을_닫아도_저장은_남는다()
        {
            var store = Settled(MatchOne);

            store.CloseProvision();

            Assert.That(store.HasSettled, Is.True);
            Assert.That(store.IsProvisionOpen, Is.False);
        }

        /// <summary>세션 종료는 저장까지 비운다. 돌아올 화면이 없다.</summary>
        [Test]
        public void 세션이_끝나면_저장까지_비운다()
        {
            var store = Settled(MatchOne);

            store.Clear();

            Assert.That(store.HasSettled, Is.False);
            Assert.That(store.IsProvisionOpen, Is.False);
        }

        /// <summary>
        /// <b>제공은 경기마다 다시 열린다.</b> 「한 번 닫히면 다시 안 열린다」는 같은 경기
        /// 안에서의 규칙이고, 다음 경기까지 닫아 두면 그 판의 결과를 아무도 못 받는다.
        /// </summary>
        [Test]
        public void 제공은_다음_경기에_다시_열린다()
        {
            var store = Settled(MatchOne);

            store.CloseProvision();
            store.OnMatchBegan(MatchTwo);

            Assert.That(store.IsProvisionOpen, Is.True);
        }

        // ────────────────────────────────────────────────────────────
        //  조회 우선순위
        // ────────────────────────────────────────────────────────────

        [Test]
        public void 세션이_없으면_NoSession이_가장_먼저_나온다()
        {
            var store = Settled(MatchOne);

            store.CloseProvision();

            var ok = store.TryGetCurrent(NoSession, MatchTwo, out _, out var reason);

            Assert.That(ok, Is.False);
            Assert.That(reason, Is.EqualTo(MatchResultUnavailableReason.NoSession),
                "세션 없음이 경기 변경·제공 종료보다 앞이다");
        }

        /// <summary>
        /// <b>조회가 실패해도 목록이 <c>null</c> 이 아니어야 한다.</b>
        ///
        /// <para>
        /// 구조체 기본값은 생성자를 안 지나므로 <c>default</c> 를 그대로 내보내면
        /// 목록이 <c>null</c> 이다. 실패한 조회의 값을 만지지 않는 것이 맞지만,
        /// 방어적으로 <c>Count</c> 를 읽거나 로그에 찍는 경로가 실제로 있고
        /// <b>조회 실패는 경기 중 내내 나오는 정상 흐름</b>이라 자주 지나간다.
        /// </para>
        /// </summary>
        [Test]
        public void 조회가_실패해도_스냅샷의_목록은_null이_아니다()
        {
            var store = new MatchResultStore();

            store.TryGetCurrent(NoSession, MatchOne, out var snapshot, out _);

            Assert.That(snapshot.Participants, Is.Not.Null);
            Assert.That(snapshot.ThiefOutcomes, Is.Not.Null);
            Assert.That(snapshot.ToString(), Is.Not.Empty, "ToString 도 Count 를 읽는다");
        }

        [Test]
        public void 확정이_없으면_NotSettledYet이다()
        {
            var store = new MatchResultStore();

            store.OnMatchBegan(MatchOne);

            var ok = store.TryGetCurrent(HasSession, MatchOne, out _, out var reason);

            Assert.That(ok, Is.False);
            Assert.That(reason, Is.EqualTo(MatchResultUnavailableReason.NotSettledYet));
        }

        /// <summary>
        /// <b>UX/UI 확인 사례 1</b> — 확정 캐시가 전혀 없고 제공이 닫혔으면
        /// <c>NotSettledYet</c> 이다.
        ///
        /// <para>
        /// <c>ResultClosed</c> 가 아니다. 그 사유는 「확정은 있는데 줄 구간이 아니다」라서,
        /// 나온 적 없는 결과를 「있었다」고 말하게 된다.
        /// </para>
        /// </summary>
        [Test]
        public void 확정이_없는_채_제공이_닫히면_NotSettledYet이다()
        {
            var store = new MatchResultStore();

            store.OnMatchBegan(MatchOne);
            store.CloseProvision();

            store.TryGetCurrent(HasSession, MatchOne, out _, out var reason);

            Assert.That(reason, Is.EqualTo(MatchResultUnavailableReason.NotSettledYet));
        }

        /// <summary>
        /// <b>UX/UI 확인 사례 2</b> — 확정 캐시가 없고 제공이 열려 있으며 마지막 게시가
        /// 불완전했으면 조회 사유가 <c>Incomplete</c> 다.
        ///
        /// <para>
        /// <b>이 갈래가 없으면 조회는 <c>Incomplete</c> 를 영영 안 낸다.</b> 확정이 없는
        /// 상태 둘 — 아직 아무도 안 올렸거나, 올렸는데 걸렸거나 — 이 한 사유로 뭉쳐서
        /// 화면이 「기다리면 나온다」와 「올라오는 것이 잘못됐다」를 구분할 수 없다.
        /// </para>
        /// </summary>
        [Test]
        public void 확정이_없고_마지막_게시가_불완전하면_Incomplete다()
        {
            var store = new MatchResultStore();

            store.OnMatchBegan(MatchOne);

            store.EvaluatePublish(
                HasSession, HandleActive, MatchOne, Incomplete(MatchOne),
                out var rejection, out _, out _);

            Assert.That(rejection, Is.EqualTo(MatchResultRejected.Incomplete));

            store.TryGetCurrent(HasSession, MatchOne, out _, out var reason);

            Assert.That(reason, Is.EqualTo(MatchResultUnavailableReason.Incomplete));
        }

        /// <summary>
        /// 그 뒤 제공이 닫히면 <c>NotSettledYet</c> 으로 돌아간다.
        /// <b>고칠 수 있는 구간이 아니라</b> 화면이 할 수 있는 일이 「기다린다」와 같아진다.
        /// </summary>
        [Test]
        public void 불완전_게시_뒤_제공이_닫히면_NotSettledYet이다()
        {
            var store = new MatchResultStore();

            store.OnMatchBegan(MatchOne);
            store.EvaluatePublish(
                HasSession, HandleActive, MatchOne, Incomplete(MatchOne), out _, out _, out _);

            store.CloseProvision();

            store.TryGetCurrent(HasSession, MatchOne, out _, out var reason);

            Assert.That(reason, Is.EqualTo(MatchResultUnavailableReason.NotSettledYet));
        }

        /// <summary>
        /// <b>UX/UI 확인 사례 3</b> — 지난 경기의 확정 캐시를 든 채 새 경기가 서면
        /// <c>MatchChanged</c> 다. <b>확정 캐시 부재 분기로 가지 않는다.</b>
        /// </summary>
        [Test]
        public void 지난_확정을_든_채_새_경기가_서면_MatchChanged다()
        {
            var store = Settled(MatchOne);

            store.OnMatchBegan(MatchTwo);

            store.TryGetCurrent(HasSession, MatchTwo, out _, out var reason);

            Assert.That(reason, Is.EqualTo(MatchResultUnavailableReason.MatchChanged));
        }

        /// <summary>새 경기가 서면 지난 판의 불완전 게시 기록도 사라진다.</summary>
        [Test]
        public void 새_경기가_서면_지난_불완전_기록이_사라진다()
        {
            var store = new MatchResultStore();

            store.OnMatchBegan(MatchOne);
            store.EvaluatePublish(
                HasSession, HandleActive, MatchOne, Incomplete(MatchOne), out _, out _, out _);

            store.OnMatchBegan(MatchTwo);

            store.TryGetCurrent(HasSession, MatchId.None, out _, out var reason);

            Assert.That(reason, Is.EqualTo(MatchResultUnavailableReason.NotSettledYet),
                "새 판이 시작하자마자 Incomplete 가 나오면 안 된다");
        }

        /// <summary>
        /// <b>MatchChanged 가 ResultClosed 보다 앞이다.</b> 새 경기가 선 뒤에도 제공이
        /// 닫혀 있을 수 있는데, 그때 <c>ResultClosed</c> 를 내면 화면은 「지난 경기 결과를
        /// 잠깐 못 주는 것」으로 읽는다 — 실제로는 그 결과가 이미 남의 경기 것이다.
        /// </summary>
        [Test]
        public void 경기가_바뀌면_제공_종료보다_먼저_MatchChanged다()
        {
            var store = Settled(MatchOne);

            store.CloseProvision();

            var ok = store.TryGetCurrent(HasSession, MatchTwo, out _, out var reason);

            Assert.That(ok, Is.False);
            Assert.That(reason, Is.EqualTo(MatchResultUnavailableReason.MatchChanged));
        }

        [Test]
        public void 제공이_닫히면_ResultClosed다()
        {
            var store = Settled(MatchOne);

            store.CloseProvision();

            var ok = store.TryGetCurrent(HasSession, MatchOne, out _, out var reason);

            Assert.That(ok, Is.False);
            Assert.That(reason, Is.EqualTo(MatchResultUnavailableReason.ResultClosed));
        }

        /// <summary>
        /// <b>검증 9</b> — 확정 뒤 원천이 사라지고 그 뒤 처음 조회하면 성공해야 한다.
        ///
        /// <para>
        /// 원천이 사라지면 현재 번호를 못 읽는다. 그것을 「다른 경기다」로 처리하면
        /// <b>이 캐시를 둔 이유인 바로 그 경우에 화면이 빈손이 된다.</b>
        /// </para>
        /// </summary>
        [Test]
        public void 번호를_못_읽어도_확정_결과는_나온다()
        {
            var store = Settled(MatchOne);

            var ok = store.TryGetCurrent(HasSession, MatchId.None, out var snapshot, out _);

            Assert.That(ok, Is.True, "번호를 못 읽는 것은 「다른 경기다」가 아니다");
            Assert.That(snapshot.MatchId, Is.EqualTo(MatchOne));
        }

        // ────────────────────────────────────────────────────────────
        //  게시 거절 우선순위
        // ────────────────────────────────────────────────────────────

        /// <summary>
        /// <b>검증 5</b> — 제공이 닫힌 뒤 같은 번호로 지연 게시가 오면
        /// <c>ProvisionClosed</c> 로 거절하고 결과를 게시하지 않는다.
        /// </summary>
        [Test]
        public void 제공이_닫힌_뒤_지연_게시는_ProvisionClosed다()
        {
            var store = new MatchResultStore();

            store.OnMatchBegan(MatchOne);
            store.CloseProvision();

            var ok = store.EvaluatePublish(
                HasSession, HandleActive, MatchOne, Snapshot(MatchOne),
                out var rejection, out var isNew, out _);

            Assert.That(ok, Is.False);
            Assert.That(rejection, Is.EqualTo(MatchResultRejected.ProvisionClosed));
            Assert.That(isNew, Is.False);
            Assert.That(store.HasSettled, Is.False, "거절된 게시는 저장에 닿지 않는다");
        }

        /// <summary>
        /// <b>ProvisionClosed 가 NotRegistered 보다 앞이다.</b> 제공이 닫히면 핸들도
        /// 무효가 되어 둘이 같이 성립하는데, 「NotRegistered 면 재등록」을 그대로 따르면
        /// <b>닫힌 구간에서 등록을 반복한다.</b>
        /// </summary>
        [Test]
        public void 닫힌_구간에서는_핸들이_죽어도_ProvisionClosed가_먼저다()
        {
            var store = new MatchResultStore();

            store.OnMatchBegan(MatchOne);
            store.CloseProvision();

            store.EvaluatePublish(
                HasSession, HandleDead, MatchOne, Snapshot(MatchOne),
                out var rejection, out _, out _);

            Assert.That(rejection, Is.EqualTo(MatchResultRejected.ProvisionClosed));
        }

        [Test]
        public void 번호가_현재_경기와_다르면_MatchIdMismatch다()
        {
            var store = new MatchResultStore();

            store.OnMatchBegan(MatchOne);

            store.EvaluatePublish(
                HasSession, HandleActive, MatchTwo, Snapshot(MatchOne),
                out var rejection, out _, out _);

            Assert.That(rejection, Is.EqualTo(MatchResultRejected.MatchIdMismatch));
        }

        /// <summary>
        /// <b>현재 번호를 못 읽으면 대조를 건너뛴다.</b> 결과 표시 중에 원천이 사라진 판의
        /// 지연 게시가 전부 <c>Mismatch</c> 가 되면, 늦게 도착한 정상 결과를 받을 길이 없다.
        /// </summary>
        [Test]
        public void 현재_번호를_못_읽으면_대조를_건너뛴다()
        {
            var store = new MatchResultStore();

            store.OnMatchBegan(MatchOne);

            var ok = store.EvaluatePublish(
                HasSession, HandleActive, MatchId.None, Snapshot(MatchOne),
                out var rejection, out var isNew, out _);

            Assert.That(ok, Is.True, rejection.ToString());
            Assert.That(isNew, Is.True);
        }

        [Test]
        public void 핸들이_무효면_NotRegistered다()
        {
            var store = new MatchResultStore();

            store.OnMatchBegan(MatchOne);

            store.EvaluatePublish(
                HasSession, HandleDead, MatchOne, Snapshot(MatchOne),
                out var rejection, out _, out _);

            Assert.That(rejection, Is.EqualTo(MatchResultRejected.NotRegistered));
        }

        [Test]
        public void 결과에_번호가_없으면_MatchIdNotSet이다()
        {
            var store = new MatchResultStore();

            store.OnMatchBegan(MatchOne);

            store.EvaluatePublish(
                HasSession, HandleActive, MatchId.None, Snapshot(MatchId.None),
                out var rejection, out _, out _);

            Assert.That(rejection, Is.EqualTo(MatchResultRejected.MatchIdNotSet));
        }

        /// <summary>
        /// <b>검증 6</b> — 같은 번호로 같은 내용을 다시 올리면 받아들이되
        /// <b>캐시도 알림도 건드리지 않는다.</b>
        /// </summary>
        [Test]
        public void 동일_내용_재게시는_받되_아무것도_안_바꾼다()
        {
            var store = Settled(MatchOne);

            var ok = store.EvaluatePublish(
                HasSession, HandleActive, MatchOne, Snapshot(MatchOne),
                out _, out var isNew, out _);

            Assert.That(ok, Is.True);
            Assert.That(isNew, Is.False, "isNewSettlement 가 false 여야 알림이 다시 안 나간다");
        }

        /// <summary>
        /// <b>IsSelf 는 동일성 비교에서 빠진다.</b> 피어마다 다른 값이라 넣으면
        /// <b>같은 내용도 보는 쪽에 따라 다르다고 판정된다</b> — 그러면 정상적인
        /// 재게시가 <c>AlreadySettled</c> 로 거절된다.
        /// </summary>
        [Test]
        public void 본인_표시가_달라도_동일_내용으로_본다()
        {
            var store = Settled(MatchOne);

            var otherPeerView = Snapshot(MatchOne, selfOnHomeowner: false);

            Assert.That(store.SettledEquals(otherPeerView), Is.True);
        }

        /// <summary>
        /// <b>검증 7</b> — 내용이 다른 재게시는 <c>AlreadySettled</c> 로 거절하고
        /// 최초 확정을 지킨다.
        /// </summary>
        [Test]
        public void 내용이_다른_재게시는_AlreadySettled고_캐시가_그대로다()
        {
            var store = Settled(MatchOne);

            var different = Snapshot(MatchOne, homeownerWins: true);

            var ok = store.EvaluatePublish(
                HasSession, HandleActive, MatchOne, different,
                out var rejection, out _, out _);

            Assert.That(ok, Is.False);
            Assert.That(rejection, Is.EqualTo(MatchResultRejected.AlreadySettled));

            store.TryGetCurrent(HasSession, MatchOne, out var kept, out _);

            Assert.That(kept.HomeownerWins, Is.False, "최초 확정이 남아야 한다");
        }

        /// <summary>
        /// <b>검증 8</b> — 확정이 있는데 불완전한 재게시가 오면 <c>Incomplete</c> 로
        /// 거절하되 <b>최초 캐시는 유지되고 결과 조회는 성공해야 한다.</b>
        ///
        /// <para>
        /// 「마지막 게시가 실패했다」가 멀쩡한 캐시를 조회 불가로 바꾸면 안 된다.
        /// </para>
        /// </summary>
        [Test]
        public void 불완전한_재게시는_거절하되_조회는_계속_성공한다()
        {
            var store = Settled(MatchOne);

            var ok = store.EvaluatePublish(
                HasSession, HandleActive, MatchOne, Incomplete(MatchOne),
                out var rejection, out _, out _);

            // Incomplete 여야 한다. 확정이 있어서 AlreadySettled 도 성립하지만,
            // 계약 8절 표가 완전성을 먼저 가르고 UX/UI 가 검증 8 에서 이 사유를 요청했다.
            Assert.That(ok, Is.False);
            Assert.That(rejection, Is.EqualTo(MatchResultRejected.Incomplete),
                "불완전한 데이터는 내용 비교보다 먼저 걸러야 한다");

            var readable = store.TryGetCurrent(HasSession, MatchOne, out var kept, out _);

            Assert.That(readable, Is.True, "거절이 멀쩡한 캐시를 조회 불가로 바꾸면 안 된다");
            Assert.That(kept.MatchId, Is.EqualTo(MatchOne));
        }

        /// <summary>확정이 없을 때는 불완전 게시가 <c>Incomplete</c> 로 걸린다.</summary>
        [Test]
        public void 확정이_없으면_불완전_게시는_Incomplete다()
        {
            var store = new MatchResultStore();

            store.OnMatchBegan(MatchOne);

            var ok = store.EvaluatePublish(
                HasSession, HandleActive, MatchOne, Incomplete(MatchOne),
                out var rejection, out _, out var detail);

            Assert.That(ok, Is.False);
            Assert.That(rejection, Is.EqualTo(MatchResultRejected.Incomplete));
            Assert.That(detail, Is.Not.Empty, "무엇이 모자랐는지가 로그에 남아야 한다");
        }

        // ────────────────────────────────────────────────────────────
        //  실패 상태 — 넷 중 무엇이 와도 비운다
        // ────────────────────────────────────────────────────────────

        /// <summary><b>검증 2</b> — 실패 판정 뒤 게시가 성공하면 실패가 풀린다.</summary>
        [Test]
        public void 게시가_성공하면_실패가_풀린다()
        {
            var store = new MatchResultStore();

            store.OnMatchBegan(MatchOne);
            store.SetFailure(MatchResultPublishFailure.NeverPublished(MatchOne));

            store.Settle(Snapshot(MatchOne));

            Assert.That(store.HasFailure, Is.False);
            Assert.That(store.TryGetFailure(HasSession, MatchOne, out _), Is.False);
        }

        /// <summary>
        /// <b>검증 3·4</b> — 제공이 닫히면 실패는 비워지고 다시 읽히지 않는다.
        /// 결과 화면을 보다가 로비로 돌아간 사람에게 지난 실패가 남으면 안 된다.
        /// </summary>
        [Test]
        public void 제공이_닫히면_실패가_비워진다()
        {
            var store = new MatchResultStore();

            store.OnMatchBegan(MatchOne);
            store.SetFailure(MatchResultPublishFailure.NeverRegistered(MatchOne));

            store.CloseProvision();

            Assert.That(store.HasFailure, Is.False);
            Assert.That(store.TryGetFailure(HasSession, MatchOne, out _), Is.False);
        }

        [Test]
        public void 새_경기가_서면_지난_실패가_사라진다()
        {
            var store = new MatchResultStore();

            store.OnMatchBegan(MatchOne);
            store.SetFailure(MatchResultPublishFailure.NeverRegistered(MatchOne));

            store.OnMatchBegan(MatchTwo);

            Assert.That(store.HasFailure, Is.False);
        }

        [Test]
        public void 세션이_끝나면_실패가_사라진다()
        {
            var store = new MatchResultStore();

            store.OnMatchBegan(MatchOne);
            store.SetFailure(MatchResultPublishFailure.NeverRegistered(MatchOne));

            store.Clear();

            Assert.That(store.HasFailure, Is.False);
        }

        /// <summary>
        /// <b>검증 1의 조회 쪽</b> — 실패가 서 있는 동안에는 늦게 붙은 화면도 읽을 수 있다.
        /// 알림은 순간이라 놓치면 끝이지만 조회는 그 구간 동안 계속 답한다.
        /// </summary>
        [Test]
        public void 실패가_서_있으면_나중에_조회해도_읽힌다()
        {
            var store = new MatchResultStore();

            store.OnMatchBegan(MatchOne);
            store.SetFailure(MatchResultPublishFailure.NeverRegistered(MatchOne));

            var ok = store.TryGetFailure(HasSession, MatchOne, out var failure);

            Assert.That(ok, Is.True);
            Assert.That(failure.Kind, Is.EqualTo(MatchResultPublishFailureKind.NeverRegistered));
            Assert.That(failure.MatchId, Is.EqualTo(MatchOne));
        }

        /// <summary>세션이 없으면 실패도 안 내준다.</summary>
        [Test]
        public void 세션이_없으면_실패를_안_내준다()
        {
            var store = new MatchResultStore();

            store.OnMatchBegan(MatchOne);
            store.SetFailure(MatchResultPublishFailure.NeverRegistered(MatchOne));

            Assert.That(store.TryGetFailure(NoSession, MatchOne, out _), Is.False);
        }

        // ────────────────────────────────────────────────────────────
        //  제공 구간의 경기 번호 (티켓 394)
        //
        //  닫힘 알림이 실을 번호다. 확정 캐시로 대신하면 이번 판이 한 번도
        //  확정되지 않았을 때 지난 판의 번호가 나간다 — UX/UI 가 잡은 결함이다.
        // ────────────────────────────────────────────────────────────

        /// <summary>
        /// ㉠ 지난 경기의 확정 캐시가 있어도 닫히는 것은 이번 경기다.
        ///
        /// <para><b>이 판이 없으면 결함이 그대로 돌아온다.</b> 확정 캐시가 MatchOne 을
        /// 들고 있고 이번 판(MatchTwo)이 미확정이라, <c>SettledMatchId</c> 로 물러나면
        /// 지난 판의 번호가 나간다.</para>
        /// </summary>
        [Test]
        public void 지난_확정이_있어도_닫히는_것은_이번_경기다()
        {
            var store = Settled(MatchOne);

            store.OnMatchBegan(MatchTwo);
            store.CloseProvision();

            Assert.That(store.ProvisionMatchId, Is.EqualTo(MatchTwo));
            Assert.That(store.SettledMatchId, Is.EqualTo(MatchOne), "저장은 그대로다");
        }

        /// <summary>
        /// ㉡ 첫 경기부터 미확정이어도 그 경기의 번호가 남는다.
        ///
        /// <para>확정이 한 번도 없으면 <c>SettledMatchId</c> 가 <c>None</c> 이라,
        /// 물러나는 구현에서는 <b>「번호 없음」이 나갔다.</b> 9/14 실측에서 실제로
        /// 세 번 그랬다.</para>
        /// </summary>
        [Test]
        public void 확정이_한_번도_없어도_그_경기_번호가_남는다()
        {
            var store = new MatchResultStore();

            store.OnMatchBegan(MatchOne);
            store.CloseProvision();

            Assert.That(store.ProvisionMatchId, Is.EqualTo(MatchOne));
            Assert.That(store.SettledMatchId, Is.EqualTo(MatchId.None));
        }

        /// <summary>
        /// 여는 순간에 번호가 없어도 처음 읽히는 순간에 걸린다.
        ///
        /// <para>번호는 경기 백엔드가 스폰될 때 찍혀 클라이언트에는 복제로 오므로,
        /// <b>제공이 열리는 프레임에 아직 없을 수 있다.</b></para>
        /// </summary>
        [Test]
        public void 번호가_늦게_와도_걸린다()
        {
            var store = new MatchResultStore();

            store.OnMatchBegan(MatchId.None);

            Assert.That(store.ProvisionMatchId, Is.EqualTo(MatchId.None));

            Assert.That(store.LatchProvisionMatchId(MatchOne), Is.True);
            Assert.That(store.ProvisionMatchId, Is.EqualTo(MatchOne));
        }

        /// <summary>
        /// 한 번 걸린 번호는 안 바뀐다.
        ///
        /// <para><b>나중에 다른 값이 보이면 그것은 다음 경기다.</b> 덮으면 닫힐 때
        /// 다음 경기의 번호가 나간다.</para>
        /// </summary>
        [Test]
        public void 걸린_번호는_안_바뀐다()
        {
            var store = new MatchResultStore();

            store.OnMatchBegan(MatchOne);

            Assert.That(store.LatchProvisionMatchId(MatchTwo), Is.False);
            Assert.That(store.ProvisionMatchId, Is.EqualTo(MatchOne));
        }

        /// <summary>닫힌 뒤에는 걸지 않는다. 이미 나간 알림과 어긋난다.</summary>
        [Test]
        public void 닫힌_뒤에는_번호를_안_건다()
        {
            var store = new MatchResultStore();

            store.OnMatchBegan(MatchId.None);
            store.CloseProvision();

            Assert.That(store.LatchProvisionMatchId(MatchOne), Is.False);
            Assert.That(store.ProvisionMatchId, Is.EqualTo(MatchId.None));
        }

        /// <summary>새 경기가 서면 지난 구간의 번호는 조건 없이 덮인다.</summary>
        [Test]
        public void 새_경기가_서면_구간_번호가_덮인다()
        {
            var store = new MatchResultStore();

            store.OnMatchBegan(MatchOne);
            store.CloseProvision();

            store.OnMatchBegan(MatchTwo);

            Assert.That(store.ProvisionMatchId, Is.EqualTo(MatchTwo));
        }

        /// <summary>세션이 끝나면 구간 번호도 사라진다.</summary>
        [Test]
        public void 세션이_끝나면_구간_번호가_사라진다()
        {
            var store = new MatchResultStore();

            store.OnMatchBegan(MatchOne);
            store.Clear();

            Assert.That(store.ProvisionMatchId, Is.EqualTo(MatchId.None));
        }

        // ────────────────────────────────────────────────────────────
        //  확정된 판을 실패로 덮지 않는다 — S15P21E101-410
        //
        //  앞 절의 「게시가 성공하면 실패가 풀린다」와 방향이 반대다.
        //  그쪽은 실패 → 성공이고 여기는 성공 → 실패다. 두 상태를 오가는
        //  검증인데 한 방향만 있어서 이 결함이 통합판까지 갔다.
        // ────────────────────────────────────────────────────────────

        /// <summary>
        /// <b>확정이 있으면 같은 경기의 실패를 세우지 않는다.</b>
        ///
        /// <para>
        /// 실전에서 이 순서가 나는 이유는 실패 시계가 국면 종료 전이에서 켜지기
        /// 때문이다 — 조립기 게시가 그 알림보다 먼저 오면 성공으로 멈춘 시계가
        /// 그 뒤에 다시 켜지고, 5초 뒤 확정 결과를 옆에 두고 실패가 나간다.
        /// </para>
        /// </summary>
        [Test]
        public void 확정이_있으면_같은_경기의_실패를_세우지_않는다()
        {
            var store = Settled(MatchOne);

            store.SetFailure(MatchResultPublishFailure.NeverPublished(MatchOne));

            Assert.That(store.HasFailure, Is.False);
            Assert.That(store.TryGetFailure(HasSession, MatchOne, out _), Is.False);
        }

        /// <summary>갈래가 달라도 막는다 — 막는 기준은 실패의 모양이 아니라 확정의 유무다.</summary>
        [Test]
        [TestCase(MatchResultPublishFailureKind.NeverRegistered)]
        [TestCase(MatchResultPublishFailureKind.NeverPublished)]
        [TestCase(MatchResultPublishFailureKind.RepeatedlyRejected)]
        public void 확정이_있으면_어느_갈래든_안_세운다(MatchResultPublishFailureKind kind)
        {
            var store = Settled(MatchOne);

            store.SetFailure(FailureOf(kind, MatchOne));

            Assert.That(store.HasFailure, Is.False);
        }

        /// <summary>
        /// <b>지난 경기의 확정은 이번 판의 실패를 막지 않는다.</b>
        ///
        /// <para>
        /// 확정을 들고 있는 동안 다음 경기가 서고 그 판이 실패하는 것은 정상이다.
        /// 번호를 안 보고 막으면 그 실패가 영영 안 선다.
        /// </para>
        /// </summary>
        [Test]
        public void 다른_경기의_확정은_실패를_막지_않는다()
        {
            var store = Settled(MatchOne);

            store.OnMatchBegan(MatchTwo);
            store.SetFailure(MatchResultPublishFailure.NeverPublished(MatchTwo));

            Assert.That(store.HasFailure, Is.True);
            Assert.That(store.TryGetFailure(HasSession, MatchTwo, out var failure), Is.True);
            Assert.That(failure.MatchId, Is.EqualTo(MatchTwo));
        }

        /// <summary>확정이 없으면 지금처럼 선다 — 막느라 기능을 죽이지 않는다.</summary>
        [Test]
        public void 확정이_없으면_실패가_그대로_선다()
        {
            var store = new MatchResultStore();

            store.OnMatchBegan(MatchOne);
            store.SetFailure(MatchResultPublishFailure.NeverPublished(MatchOne));

            Assert.That(store.HasFailure, Is.True);
            Assert.That(store.TryGetFailure(HasSession, MatchOne, out _), Is.True);
        }

        /// <summary>
        /// <b>확정 뒤에 막힌 실패는 조회로도 안 나온다.</b>
        /// 세우지 않은 것과 세웠다가 비운 것은 다르다 — 앞쪽이어야 한다.
        /// </summary>
        [Test]
        public void 확정_뒤에_막힌_실패는_조회로도_안_나온다()
        {
            var store = Settled(MatchOne);

            store.SetFailure(MatchResultPublishFailure.NeverPublished(MatchOne));

            Assert.That(store.HasFailure, Is.False);
            Assert.That(store.TryGetFailure(HasSession, MatchOne, out _), Is.False);
        }

        /// <summary>
        /// <b>막았으면 <c>false</c> 를 돌려준다 — 부르는 쪽이 알림을 가르는 값이다.</b>
        ///
        /// <para>
        /// 이 반환값이 없으면 저장소만 막히고 구독자에게는 거짓 실패가 그대로 간다.
        /// 사람 눈에 보이는 증상은 저장 상태가 아니라 알림 쪽이라,
        /// <b>막는 판정과 알리는 판정이 같은 값이어야 한다</b> (S15P21E101-410).
        /// </para>
        /// </summary>
        [Test]
        public void 막았으면_false_를_돌려준다()
        {
            var store = Settled(MatchOne);

            var stored = store.SetFailure(MatchResultPublishFailure.NeverPublished(MatchOne));

            Assert.That(stored, Is.False, "막혔으면 부르는 쪽이 알림을 안 내야 한다");
        }

        /// <summary>안 막았으면 <c>true</c> 다. 그때는 알림이 나가야 한다.</summary>
        [Test]
        public void 세웠으면_true_를_돌려준다()
        {
            var store = new MatchResultStore();

            store.OnMatchBegan(MatchOne);

            var stored = store.SetFailure(MatchResultPublishFailure.NeverPublished(MatchOne));

            Assert.That(stored, Is.True);
        }

        /// <summary>지난 경기 확정이 남아 있어도 이번 판 실패는 세우고 <c>true</c> 다.</summary>
        [Test]
        public void 다른_경기면_세우고_true_를_돌려준다()
        {
            var store = Settled(MatchOne);

            store.OnMatchBegan(MatchTwo);

            var stored = store.SetFailure(MatchResultPublishFailure.NeverPublished(MatchTwo));

            Assert.That(stored, Is.True);
        }

        private static MatchResultPublishFailure FailureOf(
            MatchResultPublishFailureKind kind,
            MatchId matchId)
        {
            switch (kind)
            {
                case MatchResultPublishFailureKind.NeverRegistered:
                    return MatchResultPublishFailure.NeverRegistered(matchId);

                case MatchResultPublishFailureKind.NeverPublished:
                    return MatchResultPublishFailure.NeverPublished(matchId);

                default:
                    return MatchResultPublishFailure.RepeatedlyRejected(
                        matchId, MatchResultRejected.MatchIdMismatch, 3);
            }
        }

        // ────────────────────────────────────────────────────────────
        //  게시가 받아들여지면 확정이 있다 — S15P21E101-410 의 불변
        //
        //  이 불변이 깨지면 「거절 기록이 없는 RepeatedlyRejected」가 만들어진다.
        //  거절 기록이 없어지는 것은 게시가 받아들여졌을 때뿐이고,
        //  그때 확정이 있으면 실패 시계의 가드 둘이 먼저 막기 때문이다.
        //
        //  ★ 절반씩 나눠 고정한다.
        //     여기            받아들이는 자리 — 「받아들여졌으면 확정이 있다」
        //     실패 시계 쪽     판정하는 자리 — 「사유를 못 믿으면 아무것도 안 내보낸다」
        //                    MatchResultFailureWatchTests 를 보라
        //
        //  ⚠️ 2026-09-16 전에는 여기에 「NetworkServices 쪽 판정은 MonoBehaviour 라
        //     값으로 못 만든다」고 적혀 있었다. 그 믿음 때문에 차단 분기가 검사 밖에
        //     남았고, UX/UI 가 리뷰에서 그것을 짚었다. 판정을 MatchResultFailureWatch
        //     로 떼어 내 지금은 값으로 만들 수 있다 — 같은 결론을 다시 내리지 말 것.
        // ────────────────────────────────────────────────────────────

        /// <summary>
        /// <b>새 확정이 아닌데 받아들여졌다면, 확정이 이미 있다.</b>
        ///
        /// <para>
        /// 받아들이는 경로는 둘뿐이다 — 동일 내용 재게시(<c>isNewSettlement</c> 거짓)와
        /// 새 확정(참). 앞쪽은 <c>_hasSettled</c> 를 조건에 달고 있어서
        /// <b>확정 없이 그 경로로 들어갈 수 없다.</b>
        /// </para>
        /// </summary>
        [Test]
        public void 새_확정이_아닌데_받아들여졌으면_확정이_이미_있다()
        {
            var store = Settled(MatchOne);

            var ok = store.EvaluatePublish(
                HasSession, HandleActive, MatchOne, Snapshot(MatchOne),
                out _, out var isNew, out _);

            Assert.That(ok, Is.True);
            Assert.That(isNew, Is.False);
            Assert.That(store.HasSettled, Is.True, "확정 없이 이 경로로 들어올 수 없다");
            Assert.That(store.SettledMatchId, Is.EqualTo(MatchOne));
        }

        /// <summary>
        /// <b>확정이 없으면 받아들여진 게시는 반드시 새 확정이다.</b>
        ///
        /// <para>
        /// 이 줄이 불변의 나머지 절반을 고정한다 — 부르는 쪽은
        /// <c>isNewSettlement</c> 가 참이면 <c>Settle</c> 을 부르므로, 어느 경로로든
        /// 받아들여진 뒤에는 그 경기의 확정이 선다.
        /// </para>
        /// </summary>
        [Test]
        public void 확정이_없으면_받아들여진_게시는_반드시_새_확정이다()
        {
            var store = new MatchResultStore();

            store.OnMatchBegan(MatchOne);

            var ok = store.EvaluatePublish(
                HasSession, HandleActive, MatchOne, Snapshot(MatchOne),
                out _, out var isNew, out _);

            Assert.That(ok, Is.True);
            Assert.That(isNew, Is.True, "확정이 없으면 동일 재게시 경로로는 못 들어온다");
        }

        /// <summary>
        /// <b>지난 경기의 확정은 이번 판의 게시를 동일 재게시로 만들지 않는다.</b>
        /// 번호가 다르면 <c>isNewSettlement</c> 가 참이어야 한다.
        /// </summary>
        [Test]
        public void 지난_확정이_남아_있어도_새_경기_게시는_새_확정이다()
        {
            var store = Settled(MatchOne);

            store.OnMatchBegan(MatchTwo);

            var ok = store.EvaluatePublish(
                HasSession, HandleActive, MatchTwo, Snapshot(MatchTwo),
                out _, out var isNew, out _);

            Assert.That(ok, Is.True);
            Assert.That(isNew, Is.True);
        }
    }
}
