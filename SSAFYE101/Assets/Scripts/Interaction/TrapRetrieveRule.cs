using System;

namespace GetOut.Interaction
{
    // GAME_RULES 함정 운용 절의 회수 홀드 규칙 — 설치 장부에서 재고로 되돌리는 쪽.
    //
    // "발동하지 않은 레고 함정은 정확히 1초 동안 회수 상호작용을 완료하면 인벤토리로
    //  돌아온다."
    //
    // 규칙 인스턴스가 회수 대상 함정 하나를 가리킨다 (가위 구조·케이블타이와 같은 구조 —
    // 예약 authority는 대상별로 갈린다).
    public sealed class TrapRetrieveRule : IHoldInteractionRule
    {
        private readonly TrapPlacementLedger _placements;
        private readonly TrapInventory _inventory;
        private readonly int _placementId;
        private readonly TrapPlacementSettings _settings;

        public float HoldSeconds => _settings.RetrieveHoldSeconds;

        // 회수 대상 함정의 설치 기록 id. 어댑터는 예약용 HoldRequest.TargetId를 이 값으로 만든다.
        //
        // ⚠️ 이 값은 장부가 1부터 매기는 촘촘한 번호라 배우 ID·오브젝트 ID와 같은 int 공간에서
        // 정면으로 겹친다. 따라서 회수 예약에 쓰는 IHoldAuthority 인스턴스는 다른 기믹과
        // **반드시 분리**해야 한다 — 공유하면 설치 기록 9번을 회수하는 홀드가 배우 9번을
        // 대상으로 하는 케이블타이·구조 홀드를 막는다 (LocalHoldAuthority는 TargetId만으로
        // 예약을 건다). 가위 구조 규칙에 적어둔 제약과 같은 이유다.
        public int TargetPlacementId => _placementId;

        public TrapRetrieveRule(
            TrapPlacementLedger placements,
            TrapInventory inventory,
            int placementId,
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
            if (placementId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(placementId), "회수 대상 설치 기록이 지정되지 않았다.");
            }
            SettingsGuard.ThrowIfDefault(in settings, nameof(settings));
            _placements = placements;
            _inventory = inventory;
            _placementId = placementId;
            _settings = settings;
        }

        public HoldRuleVerdict CanBegin(in ActorSnapshot actor)
        {
            // 벽 너머 회수 방지 — 설치는 조준한 지점에만 후보가 생겨 시야가 자연히 성립하지만,
            // 회수는 지점 공급자가 없어 유효 거리만으로는 벽 반대편·아래층에서도 성립한다.
            // 시야는 시작 전용 공통 검사 (CommonBeginChecks — 기준 해석도 그쪽 한 곳)
            HoldDenyReason sightDeny = CommonBeginChecks.CheckLineOfSight(in actor);
            if (sightDeny != HoldDenyReason.None)
            {
                return HoldRuleVerdict.Deny(sightDeny);
            }
            return CanContinue(actor);
        }

        public HoldRuleVerdict CanContinue(in ActorSnapshot actor)
        {
            // 장부에서 사라진 함정 = 이미 발동해 소모됐거나, 부모 오브젝트와 함께 소멸했다.
            // "회수 상호작용 중 부모 오브젝트가 파괴되거나 유효 맵 경계 밖으로 나가면
            //  회수를 취소하고 함정도 함께 소멸시킨다. 함정은 인벤토리로 반환하지 않는다"
            // — 소멸시키는 것은 맵 층이고, 규칙은 사라진 사실을 보고 취소로 답한다.
            if (!_placements.TryGet(_placementId, out TrapPlacement placement))
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.TargetAlreadyUsed);
            }
            // "도둑은 추가 함정을 줍거나 옮기거나 사용할 수 없다" — MVP에서 도둑 해체도 없다.
            if (actor.Role != PlayerRole.Homeowner)
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.WrongRole);
            }
            // "다른 플레이어가 부모 오브젝트를 움직여도 함정의 설치자와 소유권은 원래
            //  집주인으로 유지하며 Host가 권한과 상태를 관리한다."
            if (placement.OwnerId != actor.ActorId)
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.NotTrapOwner);
            }
            // 슬롯이 가득 차 있으면 돌려받을 자리가 없다. 원문에 회수 실패 문장은 없지만
            // "함정 소지 한도는 4개"를 넘기지 않으려면 시작 자체를 막는 편이 맞다 —
            // 완료 시점에 실패시키면 홀드 1초를 쓰고도 아무 일이 없다.
            if (_inventory.IsFull(actor.ActorId))
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.TrapSlotFull);
            }
            // "움직이는 부모 오브젝트에 붙은 함정을 회수할 때에도 집주인은 1초 동안 유효
            //  거리 안에 있어야 한다. 부모의 움직임으로 유효 거리를 벗어나면 회수를
            //  취소하고 진행도를 초기화한다." (거리·상태이상 공통 검사)
            HoldDenyReason commonDeny = CommonHoldChecks.Check(in actor, _settings.MaxInteractDistance);
            if (commonDeny != HoldDenyReason.None)
            {
                return HoldRuleVerdict.Deny(commonDeny);
            }
            return HoldRuleVerdict.Allow();
        }

        // 1초 홀드 완료 시 호출. 취소 경로에서는 절대 부르지 않는다.
        // 완료 순간 재검증을 통과할 때만 장부에서 지우고 재고로 정확히 1개를 돌려준다.
        public bool TryCompleteRetrieve(in ActorSnapshot actor)
        {
            if (!CanContinue(in actor).Allowed)
            {
                return false;
            }
            if (!_placements.TryGet(_placementId, out TrapPlacement placement))
            {
                return false;
            }
            if (!_inventory.TryStore(actor.ActorId, placement.Kind))
            {
                return false;
            }
            if (!_placements.Remove(_placementId))
            {
                // 장부에서 지우지 못했으면 맵에는 함정이 남아 있다 — 방금 넣은 재고를 되돌려
                // 맵에 하나, 손에 하나인 유령 함정을 만들지 않는다.
                _inventory.TryConsume(actor.ActorId, placement.Kind);
                return false;
            }
            return true;
        }
    }
}
