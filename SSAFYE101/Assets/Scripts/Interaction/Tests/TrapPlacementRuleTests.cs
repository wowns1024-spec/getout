using NUnit.Framework;
using GetOut.Core;

namespace GetOut.Interaction.Tests
{
    // GAME_RULES 함정 운용 절의 설치 조건 단위 검증.
    public class TrapPlacementRuleTests
    {
        private const int Homeowner = 9;
        private const float MaxDist = 3f;
        private const float MinPlayerDistance = 1f;
        private const float MinTrapSpacing = 0.5f;
        private const int MaxCarried = 4;
        private const int MaxActive = 6;

        private TrapPlacementLedger _placements;
        private TrapInventory _inventory;
        private TrapSiteSourceStub _sites;
        private MoneyBagLedger _moneyBag;
        private TrapPlacementRule _rule;

        internal static TrapPlacementSettings Settings() =>
            new TrapPlacementSettings(2f, 1f, MaxDist, MinPlayerDistance, MinTrapSpacing);

        // 레고 함정 정의 — 모든 유효 표면, 감지 반경은 [테스트전용] 초기값.
        internal static TrapDefinition LegoDefinition(TrapSurfaceKind allowedSurfaces = TrapSurfaceKind.All) =>
            new TrapDefinition(
                TrapKind.Lego,
                detectionRadius: 0.75f,
                allowedSurfaces: allowedSurfaces,
                armingSeconds: 1f,
                onTrigger: new TrapEffect(
                    alertsOnTrigger: true,
                    moveSpeedMultiplier: 0.7f,
                    effectSeconds: 3f,
                    incapacitationOnTrigger: IncapacitationKind.None,
                    damage: 0f,
                    dropsMoneyBag: true,
                    consumedOnTrigger: true));

        internal static ActorSnapshot Owner(
            float distance = 1f,
            IncapacitationKind incapacitation = IncapacitationKind.None,
            PlayerRole role = PlayerRole.Homeowner) =>
            new ActorSnapshot(Homeowner, role, distance, true, incapacitation, 100f);

        [SetUp]
        public void SetUp()
        {
            _placements = new TrapPlacementLedger(MaxActive);
            _inventory = new TrapInventory(MaxCarried);
            // "준비 시간에 집주인에게 레고 함정 4개를 지급한다"
            _inventory.Grant(Homeowner, TrapKind.Lego, 4);
            _sites = new TrapSiteSourceStub();
            _sites.SetSite(Homeowner, TrapSiteSourceStub.ValidSite());
            _moneyBag = new MoneyBagLedger(new RestraintLedger(), new MoneyBagSettings(0.5f, MaxDist));
            _rule = NewRule();
        }

        private TrapPlacementRule NewRule(TrapSurfaceKind allowedSurfaces = TrapSurfaceKind.All) =>
            new TrapPlacementRule(_placements, _inventory, _sites, _moneyBag, LegoDefinition(allowedSurfaces), Settings());

        [Test]
        public void HoldSeconds_MatchesSettings()
        {
            // "레고 함정 설치는 유효한 위치에서 정확히 2초 동안 상호작용을 완료해야 한다"
            Assert.AreEqual(2f, _rule.HoldSeconds);
        }

        [Test]
        public void Constructor_DefaultSettingsOrDefinition_Throws()
        {
            Assert.Throws<System.ArgumentException>(
                () => new TrapPlacementRule(_placements, _inventory, _sites, _moneyBag, LegoDefinition(), default));
            Assert.Throws<System.ArgumentException>(
                () => new TrapPlacementRule(_placements, _inventory, _sites, _moneyBag, default, Settings()));
        }

        [Test]
        public void Constructor_NullDependencies_Throw()
        {
            Assert.Throws<System.ArgumentNullException>(
                () => new TrapPlacementRule(null, _inventory, _sites, _moneyBag, LegoDefinition(), Settings()));
            Assert.Throws<System.ArgumentNullException>(
                () => new TrapPlacementRule(_placements, null, _sites, _moneyBag, LegoDefinition(), Settings()));
            Assert.Throws<System.ArgumentNullException>(
                () => new TrapPlacementRule(_placements, _inventory, null, _moneyBag, LegoDefinition(), Settings()));
            Assert.Throws<System.ArgumentNullException>(
                () => new TrapPlacementRule(_placements, _inventory, _sites, null, LegoDefinition(), Settings()));
        }

        [Test]
        public void CanBegin_ValidSite_Allows()
        {
            Assert.IsTrue(_rule.CanBegin(Owner()).Allowed);
        }

        // "도둑은 추가 함정을 줍거나 옮기거나 사용할 수 없다"
        [Test]
        public void CanBegin_Thief_DeniesWrongRole()
        {
            HoldRuleVerdict verdict = _rule.CanBegin(Owner(role: PlayerRole.Thief));
            Assert.IsFalse(verdict.Allowed);
            Assert.AreEqual(HoldDenyReason.WrongRole, verdict.Reason);
        }

        // "돈보따리를 든 캐릭터는 … 일반 장비를 사용할 수 없다" — 함정 슬롯도 잠긴다(사용자 확정 2026-09-06).
        // 시작·지속·완료 모두 같은 판정이라 진행 중 주워도 끊기고, 완료 재검증에서도 소모되지 않는다.
        [Test]
        public void CarryingMoneyBag_DeniesBeginAndCompletion_WithoutConsuming()
        {
            Assert.IsTrue(_moneyBag.ReleaseFromSafe());
            Assert.IsTrue(_moneyBag.TryPickUp(Owner()).Allowed, "돈보따리 획득 전제");

            HoldRuleVerdict verdict = _rule.CanBegin(Owner());
            Assert.IsFalse(verdict.Allowed);
            Assert.AreEqual(HoldDenyReason.CarryingMoneyBag, verdict.Reason);
            Assert.AreEqual(HoldDenyReason.CarryingMoneyBag, _rule.CanContinue(Owner()).Reason);

            Assert.IsFalse(_rule.TryCompletePlacement(Owner(), out int placementId));
            Assert.AreEqual(0, placementId);
            Assert.AreEqual(4, _inventory.CountOf(Homeowner, TrapKind.Lego));
            Assert.AreEqual(0, _placements.Count);
        }

        [Test]
        public void CanBegin_NoSite_DeniesNoPlacementSite()
        {
            _sites.ClearSite(Homeowner);
            Assert.AreEqual(HoldDenyReason.NoPlacementSite, _rule.CanBegin(Owner()).Reason);
        }

        // "플레이어가 손에 들고 운반할 수 있는 작은 물체에는 함정을 설치할 수 없다" —
        // 분류를 밝히지 않은 표면(None)은 자동으로 설치 불가가 된다.
        [Test]
        public void CanBegin_UnclassifiedSurface_DeniesInvalidSurface()
        {
            _sites.SetSite(Homeowner, TrapSiteSourceStub.ValidSite(surface: TrapSurfaceKind.None));
            Assert.AreEqual(HoldDenyReason.InvalidTrapSurface, _rule.CanBegin(Owner()).Reason);
        }

        // 바닥이 꺼지는 종류는 떨어질 곳이 있어야 한다. 요구하는지는 정의가, 만족하는지는
        // 지점이 답한다 — 규칙에 "붕괴면 아래를 본다" 같은 종류별 조건문이 없다.
        [Test]
        public void CanBegin_RequiresSpaceBelow_DeniesWhenNothingUnderneath()
        {
            TrapDefinition collapse = new TrapDefinition(
                TrapKind.Collapse, 0.6f, TrapSurfaceKind.Floor, 1f,
                LegoDefinition().OnTrigger, default, requiresSpaceBelow: true);
            // SetUp 이 레고 4개로 소지 한도를 채우므로 전용 재고를 쓴다 — 안 그러면
            // 표면 검사에 닿기 전에 OutOfTraps 로 걸린다.
            var inventory = new TrapInventory(MaxCarried);
            inventory.Grant(Homeowner, TrapKind.Collapse, 1);
            var rule = new TrapPlacementRule(_placements, inventory, _sites, _moneyBag, collapse, Settings());

            // 최하층·야외 — 떨어질 곳이 없다
            _sites.SetSite(Homeowner, TrapSiteSourceStub.ValidSite(hasSpaceBelow: false));
            Assert.AreEqual(HoldDenyReason.NoSpaceBelowTrap, rule.CanBegin(Owner()).Reason);

            // 아래층이 있으면 통과한다
            _sites.SetSite(Homeowner, TrapSiteSourceStub.ValidSite(hasSpaceBelow: true));
            Assert.AreEqual(HoldDenyReason.None, rule.CanBegin(Owner()).Reason);
        }

        // 요구하지 않는 종류는 아래가 비어 있어도 상관없다 — 레고는 최하층에도 깔린다.
        [Test]
        public void CanBegin_NoSpaceBelowRequirement_IgnoresWhatIsUnderneath()
        {
            _sites.SetSite(Homeowner, TrapSiteSourceStub.ValidSite(hasSpaceBelow: false));
            Assert.AreEqual(HoldDenyReason.None, _rule.CanBegin(Owner()).Reason);
        }

        // 천장만 쓰는 첫 종류(밀가루 포대). 표면 축이 데이터라 바닥 전용과 같은 코어로
        // 정반대 제약이 성립한다 — 새 표면을 쓴다고 규칙에 분기가 생기지 않는다.
        [Test]
        public void CanBegin_CeilingOnlyKind_RejectsFloorAndAcceptsCeiling()
        {
            TrapPlacementRule ceilingOnly = NewRule(allowedSurfaces: TrapSurfaceKind.Ceiling);

            _sites.SetSite(Homeowner, TrapSiteSourceStub.ValidSite(surface: TrapSurfaceKind.Floor));
            Assert.AreEqual(HoldDenyReason.InvalidTrapSurface, ceilingOnly.CanBegin(Owner()).Reason);

            _sites.SetSite(Homeowner, TrapSiteSourceStub.ValidSite(surface: TrapSurfaceKind.Ceiling));
            Assert.IsTrue(ceilingOnly.CanBegin(Owner()).Allowed);

            // 천장 종류는 아래에 떨어질 공간을 요구하지 않는다 — 그것은 바닥이 꺼지는
            // 종류의 조건이지 "위에서 떨어지는" 종류의 조건이 아니다.
            _sites.SetSite(Homeowner, TrapSiteSourceStub.ValidSite(surface: TrapSurfaceKind.Ceiling, hasSpaceBelow: false));
            Assert.IsTrue(ceilingOnly.CanBegin(Owner()).Allowed);
        }

        // 허용 표면은 정의 데이터에서 온다 — 코어를 고치지 않고 종류별로 갈린다.
        [Test]
        public void CanBegin_SurfaceOutsideDefinition_DeniesInvalidSurface()
        {
            TrapPlacementRule floorOnly = NewRule(allowedSurfaces: TrapSurfaceKind.Floor);
            _sites.SetSite(Homeowner, TrapSiteSourceStub.ValidSite(surface: TrapSurfaceKind.Wall));
            Assert.AreEqual(HoldDenyReason.InvalidTrapSurface, floorOnly.CanBegin(Owner()).Reason);

            // 같은 규칙 객체가 바닥 지점은 그대로 허용한다.
            _sites.SetSite(Homeowner, TrapSiteSourceStub.ValidSite(surface: TrapSurfaceKind.Floor));
            Assert.IsTrue(floorOnly.CanBegin(Owner()).Allowed);
        }

        // 레고는 "모든 유효 표면에 설치할 수 있다" — 벽·천장도 포함
        [Test]
        public void CanBegin_LegoOnCeiling_Allows()
        {
            _sites.SetSite(Homeowner, TrapSiteSourceStub.ValidSite(surface: TrapSurfaceKind.Ceiling));
            Assert.IsTrue(_rule.CanBegin(Owner()).Allowed);
        }

        [Test]
        public void CanBegin_BlockedZone_DeniesZoneBlocked()
        {
            _sites.SetSite(Homeowner, TrapSiteSourceStub.ValidSite(inBlockedZone: true));
            Assert.AreEqual(HoldDenyReason.TrapZoneBlocked, _rule.CanBegin(Owner()).Reason);
        }

        [Test]
        public void CanBegin_DetectionThroughGeometry_DeniesObstructed()
        {
            _sites.SetSite(Homeowner, TrapSiteSourceStub.ValidSite(detectionObstructed: true));
            Assert.AreEqual(HoldDenyReason.TrapDetectionObstructed, _rule.CanBegin(Owner()).Reason);
        }

        // "서로 다른 함정의 트리거 경계 사이에는 최소 0.5m 간격을 둔다" — 정확히 0.5m는 허용
        [Test]
        public void CanBegin_TrapSpacingBoundary()
        {
            _sites.SetSite(Homeowner, TrapSiteSourceStub.ValidSite(distanceToNearestTrapBoundary: MinTrapSpacing));
            Assert.IsTrue(_rule.CanBegin(Owner()).Allowed);

            _sites.SetSite(Homeowner, TrapSiteSourceStub.ValidSite(distanceToNearestTrapBoundary: MinTrapSpacing - 0.01f));
            Assert.AreEqual(HoldDenyReason.TrapTooClose, _rule.CanBegin(Owner()).Reason);
        }

        // "다른 플레이어와 1m 이내이거나 ... 설치할 수 없다" — 이내라서 경계값도 거부
        [Test]
        public void CanBegin_PlayerDistanceBoundary()
        {
            _sites.SetSite(Homeowner, TrapSiteSourceStub.ValidSite(distanceToNearestOtherPlayer: MinPlayerDistance));
            Assert.AreEqual(HoldDenyReason.PlayerTooClose, _rule.CanBegin(Owner()).Reason);

            _sites.SetSite(Homeowner, TrapSiteSourceStub.ValidSite(distanceToNearestOtherPlayer: MinPlayerDistance + 0.01f));
            Assert.IsTrue(_rule.CanBegin(Owner()).Allowed);
        }

        // 충돌 영역 겹침은 거리 0으로 들어온다
        [Test]
        public void CanBegin_OverlappingPlayer_DeniesPlayerTooClose()
        {
            _sites.SetSite(Homeowner, TrapSiteSourceStub.ValidSite(distanceToNearestOtherPlayer: 0f));
            Assert.AreEqual(HoldDenyReason.PlayerTooClose, _rule.CanBegin(Owner()).Reason);
        }

        [Test]
        public void CanBegin_NoTrapsCarried_DeniesOutOfTraps()
        {
            for (int i = 0; i < 4; i++)
            {
                Assert.IsTrue(_inventory.TryConsume(Homeowner, TrapKind.Lego));
            }
            Assert.AreEqual(HoldDenyReason.OutOfTraps, _rule.CanBegin(Owner()).Reason);
        }

        // "맵 동시 설치 한도는 6개로 시작한다"
        [Test]
        public void CanBegin_PlacementLimitReached_DeniesLimit()
        {
            for (int i = 0; i < MaxActive; i++)
            {
                Assert.AreNotEqual(0, _placements.Place(Homeowner, TrapKind.Lego, 0));
            }
            Assert.AreEqual(HoldDenyReason.TrapLimitReached, _rule.CanBegin(Owner()).Reason);
        }

        [Test]
        public void CanContinue_OutOfRange_DeniesTooFar()
        {
            Assert.AreEqual(HoldDenyReason.TooFar, _rule.CanContinue(Owner(distance: MaxDist + 0.01f)).Reason);
            Assert.IsTrue(_rule.CanContinue(Owner(distance: MaxDist)).Allowed);
        }

        [Test]
        public void CanContinue_Incapacitated_Denies()
        {
            Assert.AreEqual(
                HoldDenyReason.ActorIncapacitated,
                _rule.CanContinue(Owner(incapacitation: IncapacitationKind.Asleep)).Reason);
        }

        [Test]
        public void TryCompletePlacement_Valid_ConsumesOneAndRecords()
        {
            Assert.IsTrue(_rule.TryCompletePlacement(Owner(), out int placementId));
            Assert.AreNotEqual(0, placementId);
            Assert.AreEqual(3, _inventory.CountOf(Homeowner, TrapKind.Lego));
            Assert.AreEqual(1, _placements.Count);

            Assert.IsTrue(_placements.TryGet(placementId, out TrapPlacement placement));
            Assert.AreEqual(Homeowner, placement.OwnerId);
            Assert.AreEqual(TrapKind.Lego, placement.Kind);
            // "설치가 완료된 함정은 1초 동안 작동 준비 상태를 거친 뒤 활성화된다"
            Assert.AreEqual(TrapPlacementState.Arming, placement.State);
        }

        // "유효하지 않으면 설치를 취소하고 함정 수량을 소모하지 않는다" — 완료 시점 재검증
        [Test]
        public void TryCompletePlacement_SiteInvalidatedAtCompletion_DoesNotConsume()
        {
            // 홀드 도중 다른 플레이어가 설치 지점으로 걸어 들어온 상황
            _sites.SetSite(Homeowner, TrapSiteSourceStub.ValidSite(distanceToNearestOtherPlayer: 0.5f));

            Assert.IsFalse(_rule.TryCompletePlacement(Owner(), out int placementId));
            Assert.AreEqual(0, placementId);
            Assert.AreEqual(4, _inventory.CountOf(Homeowner, TrapKind.Lego));
            Assert.AreEqual(0, _placements.Count);
        }

        [Test]
        public void TryCompletePlacement_OutOfRangeAtCompletion_DoesNotConsume()
        {
            Assert.IsFalse(_rule.TryCompletePlacement(Owner(distance: MaxDist + 1f), out _));
            Assert.AreEqual(4, _inventory.CountOf(Homeowner, TrapKind.Lego));
            Assert.AreEqual(0, _placements.Count);
        }

        // 미리보기 파티 — 클라이언트가 장부 없이 돌리는 정적 JudgeSite는 규칙 인스턴스의 지점 판정과 같은 답을 낸다
        // ("설치 미리보기와 Host의 최종 검증은 동일한 판정 로직을 사용한다").
        [Test]
        public void JudgeSite_Static_MatchesInstanceVerdict()
        {
            TrapPlacementSite[] sites =
            {
                TrapSiteSourceStub.ValidSite(),
                TrapSiteSourceStub.ValidSite(surface: TrapSurfaceKind.None),
                TrapSiteSourceStub.ValidSite(inBlockedZone: true),
                TrapSiteSourceStub.ValidSite(detectionObstructed: true),
                TrapSiteSourceStub.ValidSite(distanceToNearestTrapBoundary: MinTrapSpacing - 0.01f),
                TrapSiteSourceStub.ValidSite(distanceToNearestTrapBoundary: MinTrapSpacing),
                TrapSiteSourceStub.ValidSite(distanceToNearestOtherPlayer: MinPlayerDistance),
                TrapSiteSourceStub.ValidSite(distanceToNearestOtherPlayer: MinPlayerDistance + 0.01f),
            };
            ActorSnapshot[] actors = { Owner(), Owner(distance: MaxDist + 0.01f), Owner(incapacitation: IncapacitationKind.Asleep) };
            foreach (TrapPlacementSite site in sites)
            {
                foreach (ActorSnapshot actor in actors)
                {
                    _sites.SetSite(Homeowner, site);
                    HoldRuleVerdict expected = _rule.CanContinue(in actor);
                    HoldRuleVerdict preview = TrapPlacementRule.JudgeSite(LegoDefinition(), Settings(), in actor, in site);
                    Assert.AreEqual(expected.Allowed, preview.Allowed);
                    Assert.AreEqual(expected.Reason, preview.Reason);
                }
            }
        }

        // 정적 판정은 배우 쪽 조건(역할·재고·운반·한도)을 모른다 — 지점 사유만 답한다.
        [Test]
        public void JudgeSite_Static_IgnoresActorSideConditions()
        {
            TrapPlacementSite site = TrapSiteSourceStub.ValidSite();
            Assert.IsTrue(TrapPlacementRule.JudgeSite(LegoDefinition(), Settings(), Owner(role: PlayerRole.Thief), in site).Allowed);
            Assert.AreEqual(HoldDenyReason.InvalidTrapSurface,
                TrapPlacementRule.JudgeSite(LegoDefinition(TrapSurfaceKind.Wall), Settings(), Owner(), in site).Reason);
        }

        // 종속 설치 — "문이나 움직일 수 있는 가구에 설치한 함정은 해당 오브젝트에 종속된다"
        [Test]
        public void TryCompletePlacement_OnParentObject_RecordsParent()
        {
            _sites.SetSite(Homeowner, TrapSiteSourceStub.ValidSite(surface: TrapSurfaceKind.Door, parentObjectId: 42));

            Assert.IsTrue(_rule.TryCompletePlacement(Owner(), out int placementId));
            Assert.IsTrue(_placements.TryGet(placementId, out TrapPlacement placement));
            Assert.AreEqual(42, placement.ParentObjectId);
        }
    }
}
