using System;

namespace GetOut.Interaction
{
    // GAME_RULES 금고 절의 빠루 사용 홀드 규칙.
    //
    // 금고 진행도(SafeCrackingProgress)에 이미 있는 SkipCurrentStage를 부를 자격을
    // 판정하는 것이 전부다. 단계 배정은 원문이 "어떤 장비가 어느 단계를 생략하는지는
    // 설정으로 분리하고 기획 티켓에서 확정한다"로 위임해뒀고, 확정된 방침은 임의 단계
    // 생략이다 — 단계가 순차라 "임의" = 지금 막혀 있는 그 단계이므로 대상을 따로 고르지
    // 않는다. MVP에는 락픽이 없어 "서로 다른 단계에 연결" 조항은 아직 걸리지 않는다.
    //
    // 시야는 여기서 검사하지 않는다 — 조작 권한을 얻는 자리인 금고 조작 규칙(후속)이
    // 시작 조건으로 가질 몫이기 때문이다. 다만 그 규칙이 아직 없으므로 지금은 아무것도
    // 그 전제를 강제하지 않는다: 조작 권한 규칙이 시야를 걸지 않으면 유효 거리만으로는
    // 얇은 벽 너머·아래층에서도 생략이 성립한다. 그 규칙의 요구사항으로 넘긴다.
    // 선점 예약과 시간 전이는 IHoldAuthority/HoldInteractionTracker 몫이다.
    public sealed class CrowbarUseRule : IHoldInteractionRule
    {
        private readonly SafeCrackingProgress _progress;
        private readonly ISafeOperatorSource _operators;
        private readonly RestraintLedger _restraints;
        private readonly CrowbarSettings _settings;

        public float HoldSeconds => _settings.HoldSeconds;

        public CrowbarUseRule(
            SafeCrackingProgress progress,
            ISafeOperatorSource operators,
            RestraintLedger restraints,
            CrowbarSettings settings)
        {
            if (progress == null)
            {
                throw new ArgumentNullException(nameof(progress));
            }
            if (operators == null)
            {
                throw new ArgumentNullException(nameof(operators));
            }
            if (restraints == null)
            {
                throw new ArgumentNullException(nameof(restraints));
            }
            // default 우회 방어 — 무엇이 초기화됨인지는 설정 struct가 답한다 (SettingsGuard)
            SettingsGuard.ThrowIfDefault(in settings, nameof(settings));
            _progress = progress;
            _operators = operators;
            _restraints = restraints;
            _settings = settings;
        }

        // 시작 조건 = 지속 조건 전부. 완료 재검증(TryCompleteUse)도 같은 판정을 지난다.
        public HoldRuleVerdict CanBegin(in ActorSnapshot actor) => CanContinue(actor);

        public HoldRuleVerdict CanContinue(in ActorSnapshot actor)
        {
            // "빠루와 락픽은 도둑 전용 장비다. 집주인은 줍거나 옮기거나 사용할 수 없다."
            if (actor.Role != PlayerRole.Thief)
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.WrongRole);
            }
            // "이미 완료되거나 다른 장비로 생략된 단계에는 빠루와 락픽을 사용할 수 없으며
            //  아이템도 소모하지 않는다" — 금고가 열렸으면 남은 단계가 없다.
            // 개별 단계의 재사용은 상태로 막힌다: 단계는 순차라 지나간 단계로 돌아오지 않는다.
            if (_progress.IsOpened)
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.SafeAlreadyOpened);
            }
            // "현재 금고 조작 권한을 가진 도둑만 빠루와 락픽을 사용할 수 있다."
            // 권한은 홀드 도중에도 넘어갈 수 있으므로(취소 시 다른 도둑이 즉시 요청 가능)
            // 지속 조건이다 — 권한을 잃은 채 완주해도 완료 재검증에서 걸린다.
            if (!_operators.TryGetOperator(out int operatorId) || operatorId != actor.ActorId)
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.NotSafeOperator);
            }
            // 빠루는 자발적 드롭·전달·자동 교환이 가능하므로 홀드 도중 손을 떠날 수 있다.
            if ((actor.Equipment & EquipmentFlags.Crowbar) == 0)
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.MissingEquipment);
            }
            // "속박된 도둑은 이동, 공격, 장비 사용, 상호작용을 할 수 없다" — 속박은 상태이상과
            // 다른 축이라 공통 검사가 잡지 못한다. 조작 권한을 쥔 채 묶이는 경우가 실제로
            // 있다: 금고 앞에서 기절해 케이블타이에 묶이면 기절이 끝나 상태이상은 풀려도
            // 속박은 남고, 권한 예약은 아무도 회수해주지 않는다.
            if (_restraints.IsRestrained(actor.ActorId))
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.ActorRestrained);
            }
            // 거리·상태이상은 홀드형 공통 검사 (CommonHoldChecks — 경계 해석도 그쪽 한 곳)
            HoldDenyReason commonDeny = CommonHoldChecks.Check(in actor, _settings.MaxInteractDistance);
            if (commonDeny != HoldDenyReason.None)
            {
                return HoldRuleVerdict.Deny(commonDeny);
            }
            return HoldRuleVerdict.Allow();
        }

        // 홀드 완료(사용 확정) 시 호출. 취소 경로에서는 절대 부르지 않는다.
        //
        // 완료 순간의 스냅샷으로 규칙 전체를 재검증하고, 통과할 때만 단계를 생략한다.
        // 반환값 true가 곧 "보유 수량 1개 소모" 통보다 — "빠루와 락픽은 Host가 지정된
        // 금고 단계의 생략 성공을 확정한 뒤 보유 수량 하나를 소모한다" / "빠루·락픽
        // 사용이 취소되거나 거리·상태·소유권 등 Host 검증에 실패하면 아이템을 소모하지
        // 않는다". false면 호출 측은 취소로 처리하고 빠루를 소모하지 않는다.
        //
        // 사용음("쾅") 재생과 소음 전파는 연출이라 여기 없다 — "사용 애니메이션은 판정과
        // 분리된 연출로 재생한다".
        public bool TryCompleteUse(in ActorSnapshot actor)
        {
            if (!CanContinue(in actor).Allowed)
            {
                return false;
            }
            _progress.SkipCurrentStage();
            return true;
        }
    }
}
