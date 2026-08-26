using System;

namespace GetOut.Interaction
{
    // GAME_RULES 하수구 탈출 절을 옮긴 첫 기믹 규칙.
    // 선점 예약(동시 요청 1명)과 취소 시 예약 해제는 IHoldAuthority/Tracker가 이미 처리하므로
    // 여기는 하수구만의 조건 — 도둑만, 거리+시야, 한 판에 한 번 — 만 담는다.
    public sealed class SewerEscapeRule : IHoldInteractionRule
    {
        private readonly SewerEscapeSettings _settings;
        private readonly EscapeTimeWindow _window;

        // "하수구는 한 판에 한 번, 도둑 한 명만 사용할 수 있다."
        // 사용 확정은 Host 판정 사항이므로(GAME_RULES 198행) 탈출 완료 시 MarkUsed()로 확정한다.
        public bool IsUsed { get; private set; }

        public float HoldSeconds => _settings.HoldSeconds;

        public SewerEscapeRule(SewerEscapeSettings settings, EscapeTimeWindow window)
        {
            // struct는 default 생성으로 Settings 생성자 검증을 우회할 수 있다.
            // 정상 생성이면 홀드 시간 > 0이 보장되므로 이 한 가지로 default를 잡는다.
            if (settings.HoldSeconds <= 0f)
            {
                throw new ArgumentException("초기화되지 않은 설정(default)이다. 생성자로 만든 설정을 넘겨야 한다.", nameof(settings));
            }
            // 창도 같은 default 우회를 막는다. 정상 생성이면 마감 > 개방 ≥ 0이 보장된다.
            if (window.ClosesAtSeconds <= window.OpensAtSeconds)
            {
                throw new ArgumentException("초기화되지 않은 시간 창(default)이다. 생성자로 만든 창을 넘겨야 한다.", nameof(window));
            }
            _settings = settings;
            _window = window;
        }

        public HoldRuleVerdict CanBegin(in ActorSnapshot actor)
        {
            if (IsUsed)
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.TargetAlreadyUsed);
            }
            // "도둑이 하수구에서 ... 누르면 탈출한다" — 집주인은 사용 불가
            if (actor.Role != PlayerRole.Thief)
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.WrongRole);
            }
            // "몸으로 막더라도 유효 거리와 ... 시야 조건을 만족하면 시작할 수 있다"
            if (!actor.HasLineOfSight)
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.NoLineOfSight);
            }
            return CanContinue(actor);
        }

        public HoldRuleVerdict CanContinue(in ActorSnapshot actor)
        {
            if (IsUsed)
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.TargetAlreadyUsed);
            }
            // "본게임 5분부터 사용 가능" / "완료 시각이 6분과 같거나 빠를 때만 성공" —
            // 시작·지속·완료 재검증이 전부 이 판정을 지나므로 마감을 넘긴 홀드는 다음 판정에서 취소된다.
            HoldDenyReason windowDeny = _window.JudgeAt(actor.MatchElapsedSeconds);
            if (windowDeny != HoldDenyReason.None)
            {
                return HoldRuleVerdict.Deny(windowDeny);
            }
            // "유효 거리를 벗어나거나" → 취소
            if (actor.DistanceToTarget > _settings.MaxInteractDistance)
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.TooFar);
            }
            // "피해, 넉백, 마취총 수면, 테이저건 행동 불가, 체력 소진 기절" → 취소
            if (actor.IsIncapacitated)
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.ActorIncapacitated);
            }
            return HoldRuleVerdict.Allow();
        }

        // 2초 홀드 완료(탈출 확정) 시 호출. "예약자의 상호작용이 취소되면 하수구를 소모하지 않고"
        // — 취소 경로에서는 절대 부르지 않는다.
        public void MarkUsed()
        {
            IsUsed = true;
        }
    }
}
