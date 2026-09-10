using NUnit.Framework;
using GetOut.Core;

namespace GetOut.Interaction.Tests
{
    // Rule + Ledger + Inventory + Tracker + Authority를 함께 돌리는 조합 시나리오.
    // GAME_RULES 함정 운용 절의 흐름(2초 설치 → 재고 소모 → 1초 회수 → 반환)을 재현한다.
    public class TrapScenarioTests
    {
        private const int Homeowner = 9;
        private const int SiteTargetId = 100; // 설치 홀드의 예약 대상 = 설치 지점

        private TrapPlacementLedger _placements;
        private TrapInventory _inventory;
        private TrapSiteSourceStub _sites;
        private MoneyBagLedger _moneyBag;
        private LocalHoldAuthority _authority;

        [SetUp]
        public void SetUp()
        {
            _placements = new TrapPlacementLedger(6);
            _inventory = new TrapInventory(4);
            // "준비 시간에 집주인에게 레고 함정 4개를 지급한다"
            _inventory.Grant(Homeowner, TrapKind.Lego, 4);
            _sites = new TrapSiteSourceStub();
            _sites.SetSite(Homeowner, TrapSiteSourceStub.ValidSite());
            _moneyBag = new MoneyBagLedger(new RestraintLedger(), new MoneyBagSettings(0.5f, 3f));
            _authority = new LocalHoldAuthority();
        }

        private TrapPlacementRule PlacementRule(TrapSurfaceKind allowedSurfaces = TrapSurfaceKind.All) =>
            new TrapPlacementRule(
                _placements, _inventory, _sites, _moneyBag,
                TrapPlacementRuleTests.LegoDefinition(allowedSurfaces), TrapPlacementRuleTests.Settings());

        private TrapRetrieveRule RetrieveRule(int placementId) =>
            new TrapRetrieveRule(_placements, _inventory, placementId, TrapPlacementRuleTests.Settings());

        private static ActorSnapshot Owner(float distance = 1f) =>
            new ActorSnapshot(Homeowner, PlayerRole.Homeowner, distance, hasLineOfSight: true, IncapacitationKind.None, 100f);

        // 어댑터가 하게 될 시작 절차: 규칙 판정 통과 후에만 트래커 시작.
        private static bool TryStartHold(
            HoldInteractionTracker tracker, IHoldInteractionRule rule, int targetId, in ActorSnapshot actor)
        {
            if (!rule.CanBegin(actor).Allowed)
            {
                return false;
            }
            return tracker.TryStart(new HoldRequest(actor.ActorId, targetId), rule.HoldSeconds);
        }

        // 설치 → 회수 → 재설치. "본게임 중 함정 획득과 기존 함정 재배치를 허용한다"
        [Test]
        public void PlaceRetrievePlace_RoundTrip()
        {
            TrapPlacementRule place = PlacementRule();
            Assert.That(place.TryCompletePlacement(Owner(), out int firstId), Is.True);
            Assert.That(_inventory.CountOf(Homeowner, TrapKind.Lego), Is.EqualTo(3));

            Assert.That(RetrieveRule(firstId).TryCompleteRetrieve(Owner()), Is.True);
            Assert.That(_inventory.CountOf(Homeowner, TrapKind.Lego), Is.EqualTo(4));
            Assert.That(_placements.Count, Is.EqualTo(0));

            Assert.That(place.TryCompletePlacement(Owner(), out int secondId), Is.True);
            Assert.That(secondId, Is.Not.EqualTo(firstId));
            Assert.That(_inventory.CountOf(Homeowner, TrapKind.Lego), Is.EqualTo(3));
            Assert.That(_placements.Count, Is.EqualTo(1));
        }

        // 4개를 전부 깔면 더 놓을 것이 없다 — 수량과 설치 장부가 같이 움직인다
        [Test]
        public void PlacingAllCarriedTraps_EmptiesInventory()
        {
            TrapPlacementRule place = PlacementRule();
            for (int i = 0; i < 4; i++)
            {
                Assert.That(place.TryCompletePlacement(Owner(), out _), Is.True);
            }
            Assert.That(_inventory.CountOf(Homeowner, TrapKind.Lego), Is.EqualTo(0));
            Assert.That(_placements.Count, Is.EqualTo(4));
            Assert.That(place.CanBegin(Owner()).Reason, Is.EqualTo(HoldDenyReason.OutOfTraps));
        }

        // "정확히 2초 동안 상호작용을 완료해야 한다" — 커밋은 완료 상태를 본 뒤에만
        [Test]
        public void PlacementThroughTracker_CompletesAtTwoSeconds()
        {
            TrapPlacementRule place = PlacementRule();
            var tracker = new HoldInteractionTracker(_authority);

            Assert.That(TryStartHold(tracker, place, SiteTargetId, Owner()), Is.True);
            tracker.Tick(1.9f);
            Assert.That(tracker.State, Is.EqualTo(HoldState.Holding));

            Assert.That(tracker.Tick(0.1f), Is.EqualTo(HoldState.Completed));

            Assert.That(place.TryCompletePlacement(Owner(), out int placementId), Is.True);
            Assert.That(placementId, Is.Not.EqualTo(0));
            Assert.That(_inventory.CountOf(Homeowner, TrapKind.Lego), Is.EqualTo(3));
        }

        // 홀드 도중 다른 플레이어가 설치 지점으로 들어오면 취소되고 아무것도 소모되지 않는다
        [Test]
        public void PlacementCancelledMidHold_ConsumesNothing()
        {
            TrapPlacementRule place = PlacementRule();
            var tracker = new HoldInteractionTracker(_authority);

            Assert.That(TryStartHold(tracker, place, SiteTargetId, Owner()), Is.True);
            tracker.Tick(1f);

            _sites.SetSite(Homeowner, TrapSiteSourceStub.ValidSite(distanceToNearestOtherPlayer: 0.4f));

            HoldRuleVerdict verdict = place.CanContinue(Owner());
            Assert.That(verdict.Reason, Is.EqualTo(HoldDenyReason.PlayerTooClose));
            tracker.Cancel(HoldReasonMapping.ToCancelReason(verdict.Reason, IncapacitationKind.None));

            Assert.That(tracker.LastCancelReason, Is.EqualTo(HoldCancelReason.TargetInvalid));
            Assert.That(_inventory.CountOf(Homeowner, TrapKind.Lego), Is.EqualTo(4));
            Assert.That(_placements.Count, Is.EqualTo(0));
        }

        // 완료 시점 재검증 — 홀드는 2초를 채웠지만 그 순간 지점이 무효라 미소모
        [Test]
        public void PlacementCompletedButSiteInvalid_ConsumesNothing()
        {
            TrapPlacementRule place = PlacementRule();
            var tracker = new HoldInteractionTracker(_authority);

            Assert.That(TryStartHold(tracker, place, SiteTargetId, Owner()), Is.True);
            Assert.That(tracker.Tick(2f), Is.EqualTo(HoldState.Completed));

            // "Host는 2초 설치 완료 시점에 ... 다시 검증한다. 유효하지 않으면 설치를
            //  취소하고 함정 수량을 소모하지 않는다."
            _sites.SetSite(Homeowner, TrapSiteSourceStub.ValidSite(inBlockedZone: true));

            Assert.That(place.TryCompletePlacement(Owner(), out int placementId), Is.False);
            Assert.That(placementId, Is.EqualTo(0));
            Assert.That(_inventory.CountOf(Homeowner, TrapKind.Lego), Is.EqualTo(4));
            Assert.That(_placements.Count, Is.EqualTo(0));
        }

        // 회수 도중 함정이 부모와 함께 소멸하면 취소된다 — "인벤토리로 반환하지 않는다"
        [Test]
        public void RetrieveCancelledByDestroyedParent_ReturnsNothing()
        {
            TrapPlacementRule place = PlacementRule();
            Assert.That(place.TryCompletePlacement(Owner(), out int placementId), Is.True);

            TrapRetrieveRule retrieve = RetrieveRule(placementId);
            var tracker = new HoldInteractionTracker(_authority);

            Assert.That(TryStartHold(tracker, retrieve, placementId, Owner()), Is.True);
            tracker.Tick(0.5f);

            _placements.Remove(placementId); // 부모 오브젝트 파괴로 함정도 소멸

            HoldRuleVerdict verdict = retrieve.CanContinue(Owner());
            Assert.That(verdict.Reason, Is.EqualTo(HoldDenyReason.TargetAlreadyUsed));
            tracker.Cancel(HoldReasonMapping.ToCancelReason(verdict.Reason, IncapacitationKind.None));

            Assert.That(tracker.State, Is.EqualTo(HoldState.Canceled));
            Assert.That(_inventory.CountOf(Homeowner, TrapKind.Lego), Is.EqualTo(3));
        }

        // 회수는 1초 — "정확히 1초 동안 회수 상호작용을 완료하면 인벤토리로 돌아온다"
        [Test]
        public void RetrieveThroughTracker_CompletesAtOneSecond()
        {
            TrapPlacementRule place = PlacementRule();
            Assert.That(place.TryCompletePlacement(Owner(), out int placementId), Is.True);

            TrapRetrieveRule retrieve = RetrieveRule(placementId);
            var tracker = new HoldInteractionTracker(_authority);

            Assert.That(TryStartHold(tracker, retrieve, placementId, Owner()), Is.True);
            tracker.Tick(0.9f);
            Assert.That(tracker.State, Is.EqualTo(HoldState.Holding));
            Assert.That(tracker.Tick(0.1f), Is.EqualTo(HoldState.Completed));

            Assert.That(retrieve.TryCompleteRetrieve(Owner()), Is.True);
            Assert.That(_inventory.CountOf(Homeowner, TrapKind.Lego), Is.EqualTo(4));
            Assert.That(_placements.Count, Is.EqualTo(0));
        }

        // 같은 지점을 두 집주인이 다툴 일은 없지만, 예약은 대상 단위로 걸린다 —
        // 회수 대상(설치 기록)이 다르면 서로 막지 않는다.
        [Test]
        public void RetrieveReservation_IsPerPlacement()
        {
            TrapPlacementRule place = PlacementRule();
            Assert.That(place.TryCompletePlacement(Owner(), out int firstId), Is.True);
            Assert.That(place.TryCompletePlacement(Owner(), out int secondId), Is.True);

            var first = new HoldInteractionTracker(_authority);
            var second = new HoldInteractionTracker(_authority);

            Assert.That(TryStartHold(first, RetrieveRule(firstId), firstId, Owner()), Is.True);
            Assert.That(TryStartHold(second, RetrieveRule(secondId), secondId, Owner()), Is.True);
        }

        // 좌표 잠금: 홀드 도중 조준을 옮겨도 함정은 시작한 자리에 깔린다.
        // 잠그지 않으면 2초가 끝나는 순간 쳐다보던 곳에 설치된다.
        [Test]
        public void PlacementLocksSite_ReaimDoesNotMoveTrap()
        {
            // 문(부모 42)을 조준한 채 시작
            _sites.SetSite(Homeowner, TrapSiteSourceStub.ValidSite(surface: TrapSurfaceKind.Door, parentObjectId: 42));
            TrapPlacementRule place = PlacementRule();
            Assert.That(place.TryBeginPlacement(Owner()).Allowed, Is.True);

            // 홀드 도중 바닥으로 조준을 옮김
            _sites.SetSite(Homeowner, TrapSiteSourceStub.ValidSite(surface: TrapSurfaceKind.Floor, parentObjectId: 0));

            Assert.That(place.TryCompletePlacement(Owner(), out int placementId), Is.True);
            Assert.That(_placements.TryGet(placementId, out TrapPlacement placement), Is.True);
            // 문에 붙은 채로 기록돼야 문을 따라 움직이고 문과 함께 사라진다
            Assert.That(placement.ParentObjectId, Is.EqualTo(42));
        }

        // 잠기는 것은 자리이지 판정이 아니다 — 잠긴 자리의 사정이 나빠지면 취소된다
        [Test]
        public void LockedSite_FactsStillUpdate_AndCancel()
        {
            TrapPlacementRule place = PlacementRule();
            Assert.That(place.TryBeginPlacement(Owner()).Allowed, Is.True);

            // 자리는 그대로인데 도둑이 그 옆으로 뛰어듦
            _sites.SetLockedFacts(Homeowner, TrapSiteSourceStub.ValidSite(distanceToNearestOtherPlayer: 0.4f));

            Assert.That(place.CanContinue(Owner()).Reason, Is.EqualTo(HoldDenyReason.PlayerTooClose));
            Assert.That(place.TryCompletePlacement(Owner(), out _), Is.False);
            Assert.That(_inventory.CountOf(Homeowner, TrapKind.Lego), Is.EqualTo(4));
        }

        // 완료·취소 어느 쪽으로 끝나든 잠금은 풀린다 — 남으면 다음 설치가 낡은 자리를 가리킨다
        [Test]
        public void PlacementLock_ReleasedOnCompletionAndAbandon()
        {
            TrapPlacementRule place = PlacementRule();

            Assert.That(place.TryBeginPlacement(Owner()).Allowed, Is.True);
            Assert.That(_sites.IsLocked(Homeowner), Is.True);
            Assert.That(place.TryCompletePlacement(Owner(), out _), Is.True);
            Assert.That(_sites.IsLocked(Homeowner), Is.False);

            Assert.That(place.TryBeginPlacement(Owner()).Allowed, Is.True);
            Assert.That(_sites.IsLocked(Homeowner), Is.True);
            place.AbandonPlacement(Owner());
            Assert.That(_sites.IsLocked(Homeowner), Is.False);
        }

        // 완료 재검증이 실패해도 잠금은 풀린다 (미소모와 별개)
        [Test]
        public void PlacementLock_ReleasedWhenCompletionRejected()
        {
            TrapPlacementRule place = PlacementRule();
            Assert.That(place.TryBeginPlacement(Owner()).Allowed, Is.True);
            _sites.SetLockedFacts(Homeowner, TrapSiteSourceStub.ValidSite(inBlockedZone: true));

            Assert.That(place.TryCompletePlacement(Owner(), out _), Is.False);
            Assert.That(_sites.IsLocked(Homeowner), Is.False);
            Assert.That(_inventory.CountOf(Homeowner, TrapKind.Lego), Is.EqualTo(4));
        }

        [Test]
        public void TryBeginPlacement_NoSite_DeniesAndLocksNothing()
        {
            _sites.ClearSite(Homeowner);
            TrapPlacementRule place = PlacementRule();

            Assert.That(place.TryBeginPlacement(Owner()).Reason, Is.EqualTo(HoldDenyReason.NoPlacementSite));
            Assert.That(_sites.IsLocked(Homeowner), Is.False);
        }

        // 함정 종류가 늘어도 판정 코어는 그대로다 — 정의 데이터만 갈아 끼운다
        [Test]
        public void SwappingDefinitionChangesPlacementWithoutTouchingRule()
        {
            _sites.SetSite(Homeowner, TrapSiteSourceStub.ValidSite(surface: TrapSurfaceKind.Ceiling));

            // 모든 유효 표면을 받는 정의 — 천장 설치가 통과한다
            Assert.That(PlacementRule().CanBegin(Owner()).Allowed, Is.True);

            // 바닥·계단만 받는 정의 — 같은 규칙 클래스, 같은 지점, 결과만 달라진다
            TrapPlacementRule floorOnly = PlacementRule(TrapSurfaceKind.Floor | TrapSurfaceKind.Stairs);
            Assert.That(floorOnly.CanBegin(Owner()).Reason, Is.EqualTo(HoldDenyReason.InvalidTrapSurface));
        }
    }
}
