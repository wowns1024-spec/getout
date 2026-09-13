using GetOut.Core;

namespace GetOut.Interaction
{
    // 거부 사유(왜 안 되나) → 취소 사유(왜 끊겼나) 변환. 홀드형 기믹 공통의 유일한 변환 지점.
    //
    // 네트워크 어댑터마다 이 변환을 복사하면 기믹별로 해석이 갈라지므로 코어에 둔다 —
    // Fusion 없이 단위 테스트가 가능한 것도 이 위치의 이유다.
    // 상태이상은 HoldDenyReason이 종류를 싣지 않으므로 스냅샷의 종류로 복원한다 —
    // 수면(좌석 유지)과 기절(강제 하차)을 구분해야 하는 소비자가 있기 때문 (자동차 승계).
    public static class HoldReasonMapping
    {
        public static HoldCancelReason ToCancelReason(HoldDenyReason reason, IncapacitationKind incapacitation)
        {
            switch (reason)
            {
                case HoldDenyReason.TooFar:
                    return HoldCancelReason.OutOfRange;
                case HoldDenyReason.ActorIncapacitated:
                    switch (incapacitation)
                    {
                        case IncapacitationKind.Asleep:
                            return HoldCancelReason.Sleep;
                        case IncapacitationKind.KnockedOut:
                            return HoldCancelReason.Stunned;
                        default:
                            return HoldCancelReason.Incapacitated;
                    }
                case HoldDenyReason.EscapeNotOpen:
                case HoldDenyReason.EscapeClosed:
                    // 진행 중 취소는 사실상 마감뿐이다 (개방 전에는 시작 자체가 거부되고
                    //  경과 시간은 되돌아가지 않는다) — "6분 시점 미완료 상호작용 즉시 취소".
                    return HoldCancelReason.EscapeClosed;
                case HoldDenyReason.NotAboard:
                case HoldDenyReason.NoDepartureAuthority:
                case HoldDenyReason.MissingEquipment:
                case HoldDenyReason.ActorRestrained:
                case HoldDenyReason.OutOfTraps:
                case HoldDenyReason.TrapSlotFull:
                case HoldDenyReason.NotTrapOwner:
                case HoldDenyReason.NotSafeOperator:
                case HoldDenyReason.CarryingMoneyBag:
                    // 대상은 멀쩡한데 배우의 자격이 사라진 경우 — TargetInvalid로 뭉개면
                    // "탑승 유지·재시도 가능"(GAME_RULES)과 반대 안내가 나간다.
                    return HoldCancelReason.EligibilityLost;
                case HoldDenyReason.TargetAlreadyUsed:
                case HoldDenyReason.TargetNotRestrained:
                case HoldDenyReason.TargetNotKnockedOut:
                case HoldDenyReason.TargetAlreadyRestrained:
                case HoldDenyReason.TargetKnockoutTooShort:
                case HoldDenyReason.NoPlacementSite:
                case HoldDenyReason.InvalidTrapSurface:
                case HoldDenyReason.NoSpaceBelowTrap:
                case HoldDenyReason.TrapZoneBlocked:
                case HoldDenyReason.TrapTooClose:
                case HoldDenyReason.PlayerTooClose:
                case HoldDenyReason.TrapDetectionObstructed:
                case HoldDenyReason.TrapOverhangsSurface:
                case HoldDenyReason.TrapWouldUndermineWall:
                case HoldDenyReason.TrapLimitReached:
                case HoldDenyReason.SafeAlreadyOpened:
                default:
                    // 대상 쪽 사정으로 무의미해진 홀드 — "대상이 더 이상 유효하지 않음"
                    return HoldCancelReason.TargetInvalid;
            }
        }
    }
}
