using System;

namespace GetOut.Interaction
{
    // GAME_RULES 자동차 탈출 절의 출발 홀드 규칙. 기믹 규칙 3호.
    //
    // 좌석 상태는 CarSeats가 들고 있고 이 규칙은 그 상태를 읽어 판정만 한다.
    // 선점 예약과 시간 전이는 IHoldAuthority/HoldInteractionTracker가 이미 처리하므로
    // 여기는 자동차만의 조건 — 탑승 여부, 조수석(출발 권한), 한 판 1회 — 만 담는다.
    public sealed class CarDepartureRule : IHoldInteractionRule
    {
        private readonly CarSeats _seats;
        private readonly CarEscapeSettings _settings;

        public float HoldSeconds => _settings.HoldSeconds;

        public CarDepartureRule(CarSeats seats, CarEscapeSettings settings)
        {
            if (seats == null)
            {
                throw new ArgumentNullException(nameof(seats));
            }
            // struct는 default 생성으로 Settings 생성자 검증을 우회할 수 있다.
            // 정상 생성이면 홀드 시간 > 0이 보장되므로 이 한 가지로 default를 잡는다.
            if (settings.HoldSeconds <= 0f)
            {
                throw new ArgumentException("초기화되지 않은 설정(default)이다. 생성자로 만든 설정을 넘겨야 한다.", nameof(settings));
            }
            _seats = seats;
            _settings = settings;
        }

        public HoldRuleVerdict CanBegin(in ActorSnapshot actor)
        {
            // "운전은 NPC가 담당한다" — 역할 검사는 탑승 시점에 이미 걸리지만,
            // 규칙 객체 단독으로도 판정이 성립하도록 여기서도 확인한다.
            if (actor.Role != PlayerRole.Thief)
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.WrongRole);
            }
            return CanContinue(actor);
        }

        public HoldRuleVerdict CanContinue(in ActorSnapshot actor)
        {
            // "자동차는 한 판에 한 번만 출발할 수 있고"
            if (_seats.HasDeparted)
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.TargetAlreadyUsed);
            }
            // 홀드 도중 하차하거나 기절로 강제 하차하면 그 시점에 취소된다.
            if (!_seats.IsAboard(actor.ActorId))
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.NotAboard);
            }
            // "첫 번째 탑승자이자 조수석 탑승자만 지정된 상호작용 키를 정확히 2초 동안 눌러
            //  출발시킬 수 있다." 승계로 권한을 잃은 경우도 이 검사에서 걸린다.
            if (!_seats.TryGetFrontPassenger(out int frontPassenger) || frontPassenger != actor.ActorId)
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.NoDepartureAuthority);
            }
            // "유효 거리를 벗어나거나" → 취소
            if (actor.DistanceToTarget > _settings.MaxInteractDistance)
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.TooFar);
            }
            // "피해, 넉백, 마취총 수면, 테이저건 행동 불가, 체력 소진 기절 중 하나가 발생하면
            //  출발을 취소한다. 탑승 상태는 유지하며 다시 시도할 수 있다."
            // 여기서는 취소만 하고 좌석은 건드리지 않는다 — 강제 하차 여부는 CarSeats가 결정한다.
            if (actor.IsIncapacitated)
            {
                return HoldRuleVerdict.Deny(HoldDenyReason.ActorIncapacitated);
            }
            return HoldRuleVerdict.Allow();
        }

        // 2초 홀드 완료(출발 확정) 시 호출. 취소 경로에서는 절대 부르지 않는다.
        // 반환값이 자동차 탈출 결과에 포함되는 탑승자 목록이다.
        public System.Collections.Generic.IReadOnlyList<int> MarkDeparted() => _seats.MarkDeparted();
    }
}
