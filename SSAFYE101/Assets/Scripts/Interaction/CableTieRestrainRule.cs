using System;

namespace GetOut.Interaction
{
    // GAME_RULES 케이블타이 절의 속박 적용 홀드 규칙 — RestraintLedger의 쓰기 쪽.
    //
    // 가위 구조와 짝을 이루는 두 번째 "대상이 플레이어인" 기믹이다. 규칙 인스턴스가
    // 적용 대상(기절한 도둑) 한 명을 가리키고, 기절 여부는 IKnockoutSource로 주입받는다.
    // 완료가 확정되면 장부에 속박을 기록하고, 반환값 true가 곧 "보유 수량 1개 소모"
    // 통보다 — "케이블타이 적용을 완료하면 보유 수량 1개를 소모한다. ... 취소되거나
    // 거리·상태·소유권 등 Host 검증에 실패하면 아이템을 소모하지 않는다."
    //
    // 시야는 시작 조건으로 검사한다. 원문 케이블타이 절에도 시야 문장이 없지만
    // 구조와 같은 벽 관통 문제가 있어 같은 기준을 적용한다 — 원문 보완 제안은 팀 확인 대기.
    public sealed class CableTieRestrainRule : IHoldInteractionRule
    {
        private readonly RestraintLedger _ledger;
        private readonly IKnockoutSource _knockouts;
        private readonly int _targetActorId;
        private readonly CableTieSettings _settings;

        public float HoldSeconds => _settings.HoldSeconds;

        // 적용 대상 도둑의 ActorId. 어댑터는 예약용 HoldRequest.TargetId를 반드시 이 값으로
        // 만들어야 한다 (가위 구조와 동일 제약 — 예약 authority는 기믹별 분리).
        public int TargetActorId => _targetActorId;

        public CableTieRestrainRule(
            RestraintLedger ledger,
            IKnockoutSource knockouts,
            int targetActorId,
            CableTieSettings settings)
        {
            if (ledger == null)
            {
                throw new ArgumentNullException(nameof(ledger));
            }
            if (knockouts == null)
            {
                throw new ArgumentNullException(nameof(knockouts));
            }
            SettingsGuard.ThrowIfDefault(in settings, nameof(settings));
            _ledger = ledger;
            _knockouts = knockouts;
            _targetActorId = targetActorId;
            _settings = settings;
        }

        public HoldRuleVerdict CanBegin(in ActorSnapshot actor)
        {
            // 벽 너머 적용 방지 — 시야는 시작 조건에만 둔다 (구조·하수구와 동일 기준).
            if (!actor.HasLineOfSight)
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.NoLineOfSight);
            }
            // 나머지 시작 조건 = 지속 조건 전부 — 완료 재검증도 같은 판정을 지난다.
            return CanContinue(actor);
        }

        public HoldRuleVerdict CanContinue(in ActorSnapshot actor)
        {
            // 케이블타이는 집주인 전용 장비다 — 적용도 집주인만.
            if (actor.Role != PlayerRole.Homeowner)
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.WrongRole);
            }
            // "케이블타이에 묶인 도둑은 게임 종료까지 속박이 유지된다" — 재적용은 무의미하고
            // 소모만 낭비되므로 거부한다.
            if (_ledger.IsRestrained(_targetActorId))
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.TargetAlreadyRestrained);
            }
            // "대상의 체력 소진 기절이 끝나 적용 대상이 아니게 되면 상호작용을 취소한다" —
            // 매 틱 이 재검증을 지나므로 "기절 종료 시각 이내 완료"가 별도 시계 없이 성립한다.
            if (!_knockouts.IsKnockedOut(_targetActorId))
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.TargetNotKnockedOut);
            }
            // 케이블타이 미보유면 적용할 것이 없다 (보유 수량은 인벤토리 층 몫).
            if ((actor.Equipment & EquipmentFlags.CableTie) == 0)
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.MissingEquipment);
            }
            // "속박 적용 중 집주인이 공격받거나 유효 거리를 벗어나면 취소" (공통 검사 —
            //  피격·넉백 감지는 어댑터가 이벤트로 Cancel을 부른다)
            HoldDenyReason commonDeny = CommonHoldChecks.Check(in actor, _settings.MaxInteractDistance);
            if (commonDeny != HoldDenyReason.None)
            {
                return HoldRuleVerdict.Deny(commonDeny);
            }
            return HoldRuleVerdict.Allow();
        }

        // 3초 홀드 완료(속박 확정) 시 호출. 취소 경로에서는 절대 부르지 않는다.
        //
        // 완료 순간의 스냅샷으로 규칙 전체를 재검증하고 통과할 때만 장부에 기록한다 —
        // 구조 TryCompleteRescue와 같은 마지막 방어선. 반환값 true = 소모 통보,
        // false면 호출 측은 취소로 처리하고 케이블타이를 소모하지 않는다.
        public bool TryCompleteRestrain(in ActorSnapshot actor)
        {
            if (!CanContinue(in actor).Allowed)
            {
                return false;
            }
            // "케이블타이에 묶인 도둑은 게임 종료까지 속박이 유지된다" — 여기서부터
            // 가위 구조 규칙만이 이 기록을 풀 수 있다.
            return _ledger.Restrain(_targetActorId);
        }
    }
}
