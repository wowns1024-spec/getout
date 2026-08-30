using System;

namespace GetOut.Interaction
{
    // GAME_RULES 금고 해제 절의 조작 권한 규칙.
    //
    // 금고 진행도(SafeCrackingProgress)는 "무엇이 진행됐는가"만 알고 지금 누가 조작
    // 중인지는 모른다. 그 한 겹을 이 규칙이 맡는다 — "한 번에 한 명의 도둑만 금고를
    // 조작할 수 있다" / "여러 도둑이 동시에 금고 조작을 요청하면 Host가 먼저 승인한
    // 한 명에게 조작 권한을 예약한다. 예약이 취소되면 다른 도둑이 즉시 요청할 수 있다".
    //
    // 하수구 사용권·가위 구조 권한과 같은 선점 구조이지만 홀드 엔진을 쓰지 않는다.
    // 금고 조작은 N초를 채우는 홀드가 아니라 조작 모드이고, 걸리는 시간은 미니게임
    // 자체가 정하기 때문이다. 그래서 IHoldInteractionRule이 아니라 즉시형 판정 모양이다.
    //
    // 권한 해제와 진행도 초기화는 한 몸이다 — "미니게임에 실패하거나 조작을 중단하거나
    // 조작자가 바뀌어도 이미 완료한 단계는 유지하지만 진행 중이던 현재 단계의 진행도는
    // 초기화한다". 그래서 해제 경로를 여러 곳에 두지 않고 이 클래스 하나로 모은다.
    //
    // 시야는 원문 금고 절에 없다. 그대로 두면 유효 거리 안이기만 하면 얇은 벽 너머나
    // 아래층에서도 조작이 성립하므로 하수구·가위와 같은 기준(플레이어 충돌체 제외한
    // 환경 장애물, 시작 조건)으로 보완했다 — 원문 보완 제안은 팀 확인 대기.
    public sealed class SafeOperationRule : ISafeOperatorSource
    {
        private readonly SafeCrackingProgress _progress;
        private readonly RestraintLedger _restraints;
        private readonly SafeOperationSettings _settings;

        private bool _hasOperator;
        private int _operatorId;

        public SafeOperationRule(
            SafeCrackingProgress progress,
            RestraintLedger restraints,
            SafeOperationSettings settings)
        {
            if (progress == null)
            {
                throw new ArgumentNullException(nameof(progress));
            }
            if (restraints == null)
            {
                throw new ArgumentNullException(nameof(restraints));
            }
            // default 우회 방어 — 무엇이 초기화됨인지는 설정 struct가 답한다 (SettingsGuard)
            SettingsGuard.ThrowIfDefault(in settings, nameof(settings));
            _progress = progress;
            _restraints = restraints;
            _settings = settings;
        }

        // ISafeOperatorSource — 빠루 규칙이 이 값을 읽어 "권한자 본인인가"를 판정한다.
        public bool TryGetOperator(out int actorId)
        {
            actorId = _operatorId;
            return _hasOperator;
        }

        public bool HasOperator => _hasOperator;

        // 조작 시작 요청. 승인되면 그 자리에서 권한이 예약된다.
        //
        // "먼저 승인한 한 명"이란 Host가 요청을 처리하는 순서상 첫 번째이고, 두 번째
        // 요청은 그때 이미 예약된 상태를 만나 거부된다 (돈보따리 획득과 같은 구조).
        public SafeOperationResult TryBeginOperation(in ActorSnapshot actor)
        {
            // 유령 예약을 먼저 걷어낸다. 예약자가 조건을 잃었는지는 보통 TickOperator가
            // 잡지만, 그것은 어댑터가 예약자의 스냅샷을 계속 넣어줄 때만 돈다 — 예약자가
            // 연결이 끊기거나 쓰러져 어댑터가 틱을 멈추면 예약이 영원히 남아 금고가 한 판
            // 내내 잠긴다. 스스로 아는 사실(개방 여부·속박 장부)만으로 그 경우를 자가 회수한다.
            // 거리·상태이상은 스냅샷이 있어야 알 수 있으므로 여기서 판단하지 않는다.
            if (_hasOperator && (_progress.IsOpened || _restraints.IsRestrained(_operatorId)))
            {
                ReleaseInternal();
            }
            if (_hasOperator)
            {
                // 본인의 중복 요청과 남의 요청을 구분해 돌려준다 — UI 문구가 갈린다.
                return SafeOperationResult.Deny(_operatorId == actor.ActorId
                    ? SafeOperationDenyReason.AlreadyOperating
                    : SafeOperationDenyReason.AlreadyReserved);
            }
            SafeOperationDenyReason deny = CheckEligibility(in actor);
            if (deny != SafeOperationDenyReason.None)
            {
                return SafeOperationResult.Deny(deny);
            }
            // 벽 너머 조작 방지 — 시야는 시작 전용 공통 검사 (CommonBeginChecks).
            // 이 규칙만 홀드 계약 밖이라 사유를 금고 사유로 옮겨 적는다.
            if (CommonBeginChecks.CheckLineOfSight(in actor) != HoldDenyReason.None)
            {
                return SafeOperationResult.Deny(SafeOperationDenyReason.NoLineOfSight);
            }

            _hasOperator = true;
            _operatorId = actor.ActorId;
            return SafeOperationResult.Allow();
        }

        // 조작 중인 배우의 상태를 매 틱 재검사한다. 조건이 깨졌으면 권한을 해제하고
        // Cancelled와 그 사유를 돌려준다 — "조작자가 ... 유효 거리를 벗어나거나 마취총
        // 수면, 테이저건 행동 불가, 체력 소진 기절 중 하나가 발생하면 현재 단계 조작을
        // 취소하고 진행도를 초기화한다".
        //
        // 금고가 열린 경우만 Completed로 갈라 답한다. 그건 조작이 끊긴 것이 아니라
        // 성공적으로 끝난 것이고, 사유로 뭉개면 방금 금고를 연 도둑에게 취소 문구가 나간다.
        //
        // 조작자가 아닌 배우의 스냅샷이 들어오면 NotOperator이며 아무 일도 하지 않는다 —
        // 어댑터가 엉뚱한 배우로 매 틱을 돌려도 남의 조작을 끊지 않는다. 바깥 사건으로
        // 이미 해제된 뒤의 틱도 같은 값이라 "유지 중"과 구분된다.
        //
        // 피해·넉백은 여기서 잡지 못한다. 순간 사건이라 상태 스냅샷에 담기지 않으므로
        // 어댑터가 그 사건을 받아 ReleaseOperation을 부른다 (홀드 쪽과 같은 빈틈).
        public SafeOperationTickResult TickOperator(in ActorSnapshot actor, out SafeOperationDenyReason reason)
        {
            reason = SafeOperationDenyReason.None;
            if (!_hasOperator || _operatorId != actor.ActorId)
            {
                return SafeOperationTickResult.NotOperator;
            }
            if (_progress.IsOpened)
            {
                ReleaseInternal();
                return SafeOperationTickResult.Completed;
            }

            SafeOperationDenyReason deny = CheckEligibility(in actor);
            if (deny != SafeOperationDenyReason.None)
            {
                reason = deny;
                ReleaseInternal();
                return SafeOperationTickResult.Cancelled;
            }
            return SafeOperationTickResult.Operating;
        }

        // 조작 종료. 자발적 이탈(상호작용 키 해제·조작 모드 종료)과 바깥 사건(피해·넉백·
        // 연결 해제)이 같은 입구를 쓴다 — 원문이 두 경우에 같은 처리를 요구하기 때문이다.
        // 조작자가 아닌 배우의 요청은 무시한다(멱등).
        public bool ReleaseOperation(int actorId)
        {
            if (!_hasOperator || _operatorId != actorId)
            {
                return false;
            }
            ReleaseInternal();
            return true;
        }

        // 시작과 지속에 공통으로 걸리는 조건. 원문이 두 경우를 같은 목록으로 적는다.
        // (시야만 시작 전용이라 여기 없다.)
        private SafeOperationDenyReason CheckEligibility(in ActorSnapshot actor)
        {
            // "집주인은 금고 미니게임을 조작하거나 금고를 직접 열 수 없다."
            if (actor.Role != PlayerRole.Thief)
            {
                return SafeOperationDenyReason.WrongRole;
            }
            // "금고가 한 번 열리면 다시 잠기지 않으며 해당 경기에서 미니게임을 다시
            //  수행하지 않는다" — 열린 금고에는 조작할 것이 없다.
            if (_progress.IsOpened)
            {
                return SafeOperationDenyReason.AlreadyOpened;
            }
            if (actor.DistanceToTarget > _settings.MaxInteractDistance)
            {
                return SafeOperationDenyReason.TooFar;
            }
            if (actor.IsIncapacitated)
            {
                return SafeOperationDenyReason.ActorIncapacitated;
            }
            // "속박된 도둑은 이동, 공격, 장비 사용, 상호작용을 할 수 없다."
            if (_restraints.IsRestrained(actor.ActorId))
            {
                return SafeOperationDenyReason.ActorRestrained;
            }
            return SafeOperationDenyReason.None;
        }

        private void ReleaseInternal()
        {
            _hasOperator = false;
            _operatorId = 0;
            // "이미 완료한 단계는 유지하지만 진행 중이던 현재 단계의 진행도는 초기화한다."
            // 열린 금고에는 진행 중인 단계가 없다 — 여기서 초기화하면 개방 게이지만
            // 0으로 되돌려 이미 열린 금고의 진행도가 0%로 보이게 된다.
            if (!_progress.IsOpened)
            {
                _progress.ResetTransientState();
            }
        }
    }
}
