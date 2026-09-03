using System;

namespace GetOut.Interaction
{
    // GAME_RULES 케이블타이·가위 절의 구조(救助) 홀드 규칙.
    //
    // 첫 "대상이 플레이어인" 기믹이다 — 홀드 대상이 오브젝트가 아니라 속박된 도둑이라,
    // 규칙 인스턴스가 구조 대상 한 명을 가리킨다 (어댑터가 대상마다 하나씩 만든다).
    // 속박 상태는 RestraintLedger가 들고 있고 이 규칙은 장부를 읽어 판정만 한다 —
    // 케이블타이 적용 규칙(후속)이 같은 장부에 쓴다.
    // 선점 예약(대상별 1명·취소 시 즉시 재예약)과 시간 전이는 IHoldAuthority/Tracker 몫.
    //
    // 시야는 시작 조건으로 검사한다. GAME_RULES 구조 절에는 시야 문장이 없지만
    // 그대로 두면 벽 너머 3m에서 구조가 성립하므로, 하수구와 같은 기준(플레이어
    // 충돌체 제외한 환경 장애물, 시작 시에만)을 적용한다 — 원문 보완 제안은 팀 확인 대기.
    public sealed class ScissorsRescueRule : IHoldInteractionRule
    {
        private readonly RestraintLedger _ledger;
        private readonly int _targetActorId;
        private readonly ScissorsRescueSettings _settings;

        public float HoldSeconds => _settings.HoldSeconds;

        // 구조 대상 도둑의 ActorId. 어댑터는 예약용 HoldRequest.TargetId를 반드시 이 값으로
        // 만들어야 한다 — 규칙과 예약이 서로 다른 대상을 가리키면 엉뚱한 도둑이 풀린다.
        // 주의: 오브젝트 기믹의 TargetId(NetworkObject.Id.Raw)와 같은 int 공간을 쓰므로,
        // 예약 authority 인스턴스는 기믹(대상 종류)별로 분리해야 충돌하지 않는다.
        public int TargetActorId => _targetActorId;

        public ScissorsRescueRule(RestraintLedger ledger, int targetActorId, ScissorsRescueSettings settings)
        {
            if (ledger == null)
            {
                throw new ArgumentNullException(nameof(ledger));
            }
            SettingsGuard.ThrowIfDefault(in settings, nameof(settings));
            _ledger = ledger;
            _targetActorId = targetActorId;
            _settings = settings;
        }

        public HoldRuleVerdict CanBegin(in ActorSnapshot actor)
        {
            // 벽 너머 구조 방지 — 시야는 시작 전용 공통 검사 (CommonBeginChecks)
            HoldDenyReason sightDeny = CommonBeginChecks.CheckLineOfSight(in actor);
            if (sightDeny != HoldDenyReason.None)
            {
                return HoldRuleVerdict.Deny(sightDeny);
            }
            // 나머지 시작 조건 = 지속 조건 전부. 역할 검사까지 CanContinue에 있어
            // 완료 재검증(TryCompleteRescue)도 같은 판정을 지난다.
            return CanContinue(actor);
        }

        public HoldRuleVerdict CanContinue(in ActorSnapshot actor)
        {
            // "집주인은 가위를 줍거나 옮기거나 사용할 수 없다" — 구조는 도둑 전용.
            // 역할은 홀드 중 바뀔 일이 없지만, 완료 재검증이 이 판정을 재사용하므로 여기 둔다.
            if (actor.Role != PlayerRole.Thief)
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.WrongRole);
            }
            // 대상이 속박 상태가 아니면 구조할 것이 없다 (이미 풀렸거나 애초에 안 묶임).
            if (!_ledger.IsRestrained(_targetActorId))
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.TargetNotRestrained);
            }
            // "가위가 없는 도둑은 속박 해제 상호작용을 시작할 수 없다" — 진행 중에도 재검증한다.
            // 가위는 자발적 드롭·전달이 가능하므로 홀드 도중 손을 떠날 수 있다.
            if ((actor.Equipment & EquipmentFlags.Scissors) == 0)
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.MissingEquipment);
            }
            // "속박된 본인은 가위를 사용할 수 없다" + "혼자 속박을 풀거나 탈출할 수 없다" —
            // 요청자 자신이 묶여 있으면(자기 구조 포함) 거부.
            if (_ledger.IsRestrained(actor.ActorId))
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.ActorRestrained);
            }
            // "구조 중 구조자가 유효 거리를 벗어나거나 공격·넉백·상태이상을 받으면 취소" (공통 검사)
            HoldDenyReason commonDeny = CommonHoldChecks.Check(in actor, _settings.MaxInteractDistance);
            if (commonDeny != HoldDenyReason.None)
            {
                return HoldRuleVerdict.Deny(commonDeny);
            }
            return HoldRuleVerdict.Allow();
        }

        // 3초 홀드 완료(구조 확정) 시 호출. 취소 경로에서는 절대 부르지 않는다.
        //
        // 완료 순간의 스냅샷으로 규칙 전체를 재검증하고 통과할 때만 속박을 푼다 —
        // 자동차 TryMarkDeparted와 같은 마지막 방어선. false면 호출 측은 취소로 처리한다.
        // "가위는 사용해도 소모되거나 내구도가 감소하지 않으며" — 소모 통보는 없다.
        public bool TryCompleteRescue(in ActorSnapshot actor)
        {
            if (!CanContinue(in actor).Allowed)
            {
                return false;
            }
            // "구조 상호작용을 완료하면 케이블타이가 풀리고 묶였던 도둑이 다시 행동할 수 있다"
            // 구조자를 넘겨 구조 성공 횟수가 귀속된다.
            return _ledger.Release(_targetActorId, actor.ActorId);
        }
    }
}
