using System;
using System.Collections.Generic;

namespace GetOut.Interaction
{
    // GAME_RULES 자동차 탈출 절의 출발 홀드 규칙. 기믹 규칙 3호.
    //
    // 좌석 상태는 CarSeats가 들고 있고 이 규칙은 그 상태를 읽어 판정만 한다.
    // 설정도 CarSeats의 것을 그대로 읽는다 — 탑승 거리와 출발 거리가 서로 다른
    // 값으로 어긋나는 사고를 생성자 단계에서 원천 차단하기 위해서다.
    // 선점 예약과 시간 전이는 IHoldAuthority/HoldInteractionTracker가 이미 처리하므로
    // 여기는 자동차만의 조건 — 탑승 여부, 조수석(출발 권한), 한 판 1회 — 만 담는다.
    public sealed class CarDepartureRule : IHoldInteractionRule
    {
        private readonly CarSeats _seats;
        private readonly EscapeTimeWindow _window;

        public float HoldSeconds => _seats.Settings.HoldSeconds;

        public CarDepartureRule(CarSeats seats, EscapeTimeWindow window)
        {
            if (seats == null)
            {
                throw new ArgumentNullException(nameof(seats));
            }
            // struct는 default 생성으로 검증을 우회할 수 있다. 정상 생성이면 마감 > 개방 ≥ 0.
            if (window.ClosesAtSeconds <= window.OpensAtSeconds)
            {
                throw new ArgumentException("초기화되지 않은 시간 창(default)이다. 생성자로 만든 창을 넘겨야 한다.", nameof(window));
            }
            _seats = seats; // 설정 유효성은 CarSeats 생성자가 이미 보장한다
            _window = window;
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
            // "5분이 되면 자동차 탈출이 활성화" / "완료 시각이 6분과 같거나 빠를 때만 성공" —
            // 탑승은 창 밖에서도 가능하지만(탈출이 아니므로) 출발은 창 안에서만 된다.
            // TryMarkDeparted가 CanContinue를 재실행하므로 완료 시각 검증도 여기 한 곳이다.
            HoldDenyReason windowDeny = _window.JudgeAt(actor.MatchElapsedSeconds);
            if (windowDeny != HoldDenyReason.None)
            {
                return HoldRuleVerdict.Deny(windowDeny);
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
            if (actor.DistanceToTarget > _seats.Settings.MaxInteractDistance)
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
        //
        // GAME_RULES "줍기, 떨어뜨리기, 이동, 함정 반응, 탈출 판정은 Host가 소유권과
        // 상태를 검증하고 한 번만 적용한다" — 완료 순간의 스냅샷으로 규칙 전체를
        // 재검증하고, 통과할 때만 출발을 확정한다. 홀드 도중 승계·하차·거리 이탈이
        // 취소 처리에서 새어 나갔더라도 여기서 걸려 유령 출발이 되지 않는다.
        // false면 호출 측은 출발 대신 취소로 처리한다.
        public bool TryMarkDeparted(in ActorSnapshot actor, out IReadOnlyList<int> departedOccupants)
        {
            if (!CanContinue(in actor).Allowed)
            {
                departedOccupants = Array.Empty<int>();
                return false;
            }
            // 결과 목록에 포함되는 탑승자는 이 시점의 좌석 그대로다.
            return _seats.TryMarkDeparted(actor.ActorId, out departedOccupants);
        }
    }
}
