using System;

namespace GetOut.Interaction
{
    // GAME_RULES 케이블타이 절의 속박 적용 홀드 규칙 — RestraintLedger의 쓰기 쪽.
    //
    // 가위 구조와 짝을 이루는 두 번째 "대상이 플레이어인" 기믹이다. 규칙 인스턴스가
    // 적용 대상(기절한 도둑) 한 명을 가리키고, 기절 상태는 IKnockoutSource로 주입받는다.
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

        // targetRole: "케이블타이는 ... 기절 중인 도둑에게만 적용할 수 있다" — 대상 역할은
        // 경기 중 불변이라 매 틱이 아니라 생성 시점에 검증한다. 집주인 대상 인스턴스를
        // 만들려는 시도는 어댑터 배선 실수이므로 즉시 던진다 (이 규칙이 장부의 유일한
        // 쓰기 입구라, 잘못 들어가면 속박 체계 전체로 번진다).
        public CableTieRestrainRule(
            RestraintLedger ledger,
            IKnockoutSource knockouts,
            int targetActorId,
            PlayerRole targetRole,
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
            if (targetRole != PlayerRole.Thief)
            {
                throw new ArgumentException("케이블타이는 도둑에게만 적용할 수 있다 — 대상 역할 배선 오류.", nameof(targetRole));
            }
            SettingsGuard.ThrowIfDefault(in settings, nameof(settings));
            _ledger = ledger;
            _knockouts = knockouts;
            _targetActorId = targetActorId;
            _settings = settings;
        }

        public HoldRuleVerdict CanBegin(in ActorSnapshot actor)
        {
            // 벽 너머 적용 방지 — 시야는 시작 전용 공통 검사 (CommonBeginChecks)
            HoldDenyReason sightDeny = CommonBeginChecks.CheckLineOfSight(in actor);
            if (sightDeny != HoldDenyReason.None)
            {
                return HoldRuleVerdict.Deny(sightDeny);
            }
            // "대상의 체력 소진 기절 시간이 3초 미만 남았다면 케이블타이 적용을 시작할 수 없다"
            // — 시작해도 완주가 불가능한 홀드를 아예 열지 않는다. 정확히 3초 남음은 허용
            // (미만만 금지). 기절 자체가 아니면 아래 CanContinue가 거부한다.
            if (_knockouts.TryGetKnockoutRemaining(_targetActorId, out float remainingSeconds)
                && remainingSeconds < _settings.HoldSeconds)
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.TargetKnockoutTooShort);
            }
            // 나머지 시작 조건 = 지속 조건 전부 — 완료 재검증도 같은 판정을 지난다.
            return CanContinue(actor);
        }

        public HoldRuleVerdict CanContinue(in ActorSnapshot actor)
        {
            // "케이블타이는 집주인만 사용할 수 있으며" — 적용도 집주인만.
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
            // 매 틱 이 재검증을 지난다. 완료 경계("완료 시각이 기절 종료 시각과 같거나
            // 빠르면 성공")의 시각 기록은 Host(공급자) 몫이고 규칙은 결과만 본다.
            if (!_knockouts.TryGetKnockoutRemaining(_targetActorId, out _))
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.TargetNotKnockedOut);
            }
            // 케이블타이 미보유면 적용할 것이 없다. 보유 "수량"은 인벤토리 층 몫 — 같은 틱에
            // 두 대상을 동시 완주하는 이중 소모는 어댑터가 막는다 (한 배우당 홀드 하나).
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
            // 가위 구조 규칙만이 이 기록을 풀 수 있다. 적용자를 넘겨 속박 성공 횟수가 귀속된다.
            return _ledger.Restrain(_targetActorId, actor.ActorId);
        }
    }
}
