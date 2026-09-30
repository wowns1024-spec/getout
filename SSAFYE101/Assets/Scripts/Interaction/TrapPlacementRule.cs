using System;

namespace GetOut.Interaction
{
    // GAME_RULES 함정 운용 절의 설치 홀드 규칙 — 설치 장부의 쓰기 쪽.
    //
    // "레고 함정 설치는 유효한 위치에서 정확히 2초 동안 상호작용을 완료해야 한다."
    //
    // 종류별 조건(허용 표면·감지 범위)은 전부 TrapDefinition에서 읽는다. 그래서 함정이
    // 늘어도 이 규칙에는 종류별 분기가 생기지 않는다 — "함정별 허용 표면을 오브젝트
    // 이름이나 개별 조건문으로 하드코딩하지 않는다."
    //
    // 설치 지점의 사실은 매 틱 달라지므로(집주인이 움직이고 부모 가구가 회전한다)
    // 판정할 때마다 ITrapSiteSource에 다시 묻는다. 설치 미리보기도 같은 정의·같은 판정을
    // 써야 한다 — "설치 미리보기와 Host의 최종 검증은 동일한 판정 로직을 사용한다."
    //
    // 어댑터 계약: 홀드 시작은 TryBeginPlacement, 취소는 AbandonPlacement, 완료는
    // TryCompletePlacement로 들어온다. 이 셋이 지점 좌표의 잠금·해제까지 함께 처리하므로,
    // 어댑터가 잠금을 직접 다룰 일은 없다.
    public sealed class TrapPlacementRule : IHoldInteractionRule
    {
        private readonly TrapPlacementLedger _placements;
        private readonly TrapInventory _inventory;
        private readonly ITrapSiteSource _sites;
        private readonly MoneyBagLedger _moneyBag;
        private readonly TrapDefinition _definition;
        private readonly TrapPlacementSettings _settings;

        public float HoldSeconds => _settings.PlaceHoldSeconds;

        public TrapKind Kind => _definition.Kind;

        public TrapPlacementRule(
            TrapPlacementLedger placements,
            TrapInventory inventory,
            ITrapSiteSource sites,
            MoneyBagLedger moneyBag,
            TrapDefinition definition,
            TrapPlacementSettings settings)
        {
            if (placements == null)
            {
                throw new ArgumentNullException(nameof(placements));
            }
            if (inventory == null)
            {
                throw new ArgumentNullException(nameof(inventory));
            }
            if (sites == null)
            {
                throw new ArgumentNullException(nameof(sites));
            }
            if (moneyBag == null)
            {
                throw new ArgumentNullException(nameof(moneyBag));
            }
            SettingsGuard.ThrowIfDefault(in definition, nameof(definition));
            SettingsGuard.ThrowIfDefault(in settings, nameof(settings));
            _placements = placements;
            _inventory = inventory;
            _sites = sites;
            _moneyBag = moneyBag;
            _definition = definition;
            _settings = settings;
        }

        // 설치는 시작 조건과 지속 조건이 같다. 원문이 완료 시점에 같은 항목을 다시 검사하도록
        // 요구하므로("Host는 2초 설치 완료 시점에 설치 표면, 금지 영역, 다른 함정과의 겹침,
        // 주변 플레이어 거리를 다시 검증한다") 갈래를 나누지 않는 편이 검증 누락을 막는다.
        // "맵에서 획득하는 추가 함정은 집주인 전용 장비다. 도둑은 추가 함정을 줍거나 옮기거나
        // 사용할 수 없다." — 판정과 UI 표시(휠을 띄울 자격)가 같은 문장을 봐야 해서 여기 한 곳에 둔다.
        public static bool CanUseTraps(PlayerRole role) => role == PlayerRole.Homeowner;

        public HoldRuleVerdict CanBegin(in ActorSnapshot actor) => CanContinue(actor);

        public HoldRuleVerdict CanContinue(in ActorSnapshot actor)
        {
            HoldRuleVerdict actorVerdict = JudgeActor(in actor);
            if (!actorVerdict.Allowed)
            {
                return actorVerdict;
            }
            if (!_sites.TryGetPlacementSite(actor.ActorId, out TrapPlacementSite site))
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.NoPlacementSite);
            }
            return JudgeSite(in actor, in site);
        }

        // 홀드를 여는 유일한 입구. 판정을 통과하면 설치 좌표를 잠근다 — 이후 조준이
        // 흔들려도 완료 재검증과 실제 설치는 지금 이 자리를 본다.
        public HoldRuleVerdict TryBeginPlacement(in ActorSnapshot actor)
        {
            HoldRuleVerdict verdict = CanBegin(in actor);
            if (!verdict.Allowed)
            {
                return verdict;
            }
            if (!_sites.TryLockSite(actor.ActorId))
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.NoPlacementSite);
            }
            return HoldRuleVerdict.Allow();
        }

        // 취소 경로(우클릭·거리 이탈·피격 등)에서 호출해 잠금을 푼다.
        // 완료 경로는 TryCompletePlacement가 스스로 푼다.
        public void AbandonPlacement(in ActorSnapshot actor)
        {
            _sites.ReleaseSite(actor.ActorId);
        }

        // 2초 홀드 완료 시 호출. 취소 경로에서는 절대 부르지 않는다.
        //
        // "Host는 2초 설치 완료 시점에 설치 표면, 금지 영역, 다른 함정과의 겹침, 주변
        //  플레이어 거리를 다시 검증한다. 유효하지 않으면 설치를 취소하고 함정 수량을
        //  소모하지 않는다." — 반환값 false가 곧 취소이자 미소모다.
        public bool TryCompletePlacement(in ActorSnapshot actor, out int placementId)
        {
            placementId = 0;
            try
            {
                if (!JudgeActor(in actor).Allowed)
                {
                    return false;
                }
                // 지점은 여기서 딱 한 번만 읽는다. 검증한 지점과 실제로 기록하는 지점이
                // 다른 측정에서 오면, 문에 붙였다고 판정해 놓고 고정 지형에 기록하는
                // 어긋남이 생긴다 (부모 종속이 끊긴 함정은 문을 따라가지도, 함께
                // 사라지지도 않는다).
                if (!_sites.TryGetPlacementSite(actor.ActorId, out TrapPlacementSite site))
                {
                    return false;
                }
                if (!JudgeSite(in actor, in site).Allowed)
                {
                    return false;
                }
                // 수량을 먼저 뺀다 — 장부 등록이 실패해도 방금 비운 자리로 반드시 되돌릴 수 있다.
                if (!_inventory.TryConsume(actor.ActorId, _definition.Kind))
                {
                    return false;
                }
                placementId = _placements.Place(actor.ActorId, _definition.Kind, site.ParentObjectId);
                if (placementId == 0)
                {
                    _inventory.TryStore(actor.ActorId, _definition.Kind);
                    return false;
                }
                return true;
            }
            finally
            {
                // 성공이든 실패든 홀드는 여기서 끝난다 — 잠금이 남으면 다음 설치가
                // 낡은 좌표를 가리킨다.
                _sites.ReleaseSite(actor.ActorId);
            }
        }

        // 배우 쪽 조건 — 지점을 읽기 전에 답할 수 있는 것들.
        private HoldRuleVerdict JudgeActor(in ActorSnapshot actor)
        {
            if (!CanUseTraps(actor.Role))
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.WrongRole);
            }
            // "돈보따리를 든 캐릭터는 … 무기로 공격하거나 일반 장비를 사용할 수 없다"(131행) — 함정 슬롯도 같이
            // 잠근다(사용자 확정 2026-09-06). 진행 중 획득하면 매 틱 재검증이 여기서 끊는다(EligibilityLost).
            if (_moneyBag.CarrierId == actor.ActorId)
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.CarryingMoneyBag);
            }
            // 보유 수량 0이면 놓을 것이 없다. 소모는 완료 확정 시점에만 일어난다.
            if (_inventory.CountOf(actor.ActorId, _definition.Kind) <= 0)
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.OutOfTraps);
            }
            // "맵 동시 설치 한도는 6개로 시작한다" — 준비 상태의 함정도 자리를 차지한다.
            if (_placements.IsFull)
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.TrapLimitReached);
            }
            return HoldRuleVerdict.Allow();
        }

        // 지점 쪽 조건 — 한 번 읽은 지점 하나에 대해 전부 판정한다.
        private HoldRuleVerdict JudgeSite(in ActorSnapshot actor, in TrapPlacementSite site) =>
            JudgeSite(in _definition, in _settings, in actor, in site);

        // 지점 판정의 순수 형태 — 클라이언트 미리보기(초록/빨강 고스트)가 Host 장부 없이 같은 판정을 돌리는
        // 입구다: "설치 미리보기와 Host의 최종 검증은 동일한 판정 로직을 사용한다." 배우 쪽 조건(역할·재고·
        // 운반·한도)은 장부가 필요해 여기 없다 — 미리보기가 초록인데 Host가 그 사유로 거부할 수는 있어도,
        // 지점 사유로 색과 판정이 갈리는 일은 없다.
        public static HoldRuleVerdict JudgeSite(
            in TrapDefinition definition, in TrapPlacementSettings settings, in ActorSnapshot actor, in TrapPlacementSite site)
        {
            // 분류가 없는 표면(운반 가능한 작은 물체 등)은 여기서 함께 걸린다.
            if (!definition.Allows(site.Surface))
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.InvalidTrapSurface);
            }
            // 바닥이 꺼지는 종류는 떨어질 곳이 있어야 한다. 요구하는지는 정의가, 만족하는지는
            // 지점이 답하므로 여기에 종류별 조건문이 생기지 않는다.
            if (definition.RequiresSpaceBelow && !site.HasSpaceBelow)
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.NoSpaceBelowTrap);
            }
            // 면을 없애는 종류는 그 면이 벽을 받치고 있으면 안 된다 — 받치던 바닥이 사라지면
            // 벽이 허공에 뜨고 그 아래로 지나갈 수 있다. 요구하는지는 정의가, 그런 면인지는
            // 지점이 답하므로 여기에도 종류별 조건문이 생기지 않는다.
            // 벽 밑이 뚫리는 자리도 허락한다(사용자 결정 2026-09-28) — 4×4 구멍은 복도·문틈에서 벽 밑을 반드시 지나서, 막으면 문틈과
            // 가장자리에 아예 못 깔렸다. 벽이 공중에 뜨는 것은 감수한다. 측정값(SurfaceCarriesWall)은 로그·발자국 방향 선택에만 쓴다.
            // "하수구의 사용 위치에는 함정을 직접 겹쳐 설치할 수 없는 최소 설치 금지 영역을 둔다."
            if (site.IsInBlockedZone)
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.TrapZoneBlocked);
            }
            // "부착 대상 표면과 맞닿는 부분을 제외한 함정 감지 범위가 벽, 바닥, 천장 등
            //  통과할 수 없는 고정 지형을 관통하면 설치할 수 없다."
            if (site.DetectionIntersectsBlockingGeometry)
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.TrapDetectionObstructed);
            }
            // 부착면이 함정 발자국을 끝까지 받쳐야 한다 — 가장자리에 걸치면 몸체 일부가
            // 면 밖 허공에 뜬다. 위 검사와 방향만 반대다("있어야 할 곳에 지형이 없다").
            if (!site.SurfaceSupportsFootprint)
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.TrapOverhangsSurface);
            }
            // "서로 다른 함정의 트리거 경계 사이에는 최소 0.5m 간격을 둔다" —
            // 정확히 최소 간격은 간격을 둔 것이므로 허용하고, 미만만 거부한다.
            if (site.DistanceToNearestTrapBoundary < settings.MinTrapSpacing)
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.TrapTooClose);
            }
            // "다른 플레이어와 1m 이내이거나 플레이어의 충돌 영역과 겹치는 위치에는 함정을
            //  설치할 수 없다" — 이쪽은 이내라서 경계값도 거부다. 함정 간격과 경계 해석이
            //  반대인 것은 원문 문장이 다르기 때문이다.
            if (site.DistanceToNearestOtherPlayer <= settings.MinPlayerDistance)
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.PlayerTooClose);
            }
            // 설치 지점까지의 거리와 설치자의 상태이상 (공통 검사)
            HoldDenyReason commonDeny = CommonHoldChecks.Check(in actor, settings.MaxInteractDistance);
            if (commonDeny != HoldDenyReason.None)
            {
                return HoldRuleVerdict.Deny(commonDeny);
            }
            return HoldRuleVerdict.Allow();
        }
    }
}
