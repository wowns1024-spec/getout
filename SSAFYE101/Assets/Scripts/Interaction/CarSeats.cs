using System;
using System.Collections.Generic;
using GetOut.Core;

namespace GetOut.Interaction
{
    // 자동차 좌석 점유 상태.
    //
    // 탑승 순서를 그대로 보존하는 것이 이 클래스의 전부다. GAME_RULES의 두 문장이
    // 같은 순서를 가리키기 때문이다 — "첫 번째 탑승 도둑은 조수석에 배치하고 이후
    // 탑승자는 뒷좌석에 순서대로 배치한다", 그리고 조수석이 빠지면 "현재 탑승자 중
    // 가장 먼저 탑승했던 도둑"에게 조수석과 출발 권한이 넘어간다.
    // 목록 하나로 좌석 배치와 승계가 동시에 표현되므로 승계용 별도 상태를 두지 않는다.
    public sealed class CarSeats
    {
        private readonly List<int> _boardingOrder = new List<int>();
        private readonly CarEscapeSettings _settings;
        private int[] _departedOccupants = Array.Empty<int>();

        public CarSeats(CarEscapeSettings settings)
        {
            // default 우회 방어 — 무엇이 초기화됨인지는 설정 struct가 답한다 (SettingsGuard)
            SettingsGuard.ThrowIfDefault(in settings, nameof(settings));
            _settings = settings;
        }

        // 탑승 거리·정원과 출발 홀드 시간이 한 벌이어야 하므로 설정의 원천은 여기 하나다.
        // CarDepartureRule은 이 프로퍼티로 같은 값을 읽는다 (이중 보관 금지).
        public CarEscapeSettings Settings => _settings;

        // "자동차는 한 판에 한 번만 출발할 수 있고"
        public bool HasDeparted { get; private set; }

        // 출발 후에는 좌석 개념이 없다 — 아래 셋은 전부 "빈 차"로 답한다.
        // 확정 결과는 DepartedOccupants가 따로 들고 있다.
        public int OccupantCount => _boardingOrder.Count;

        // 탑승 순서 그대로. 0번이 조수석이다.
        public IReadOnlyList<int> Occupants => _boardingOrder;

        // 출발 순간 확정된 탑승자. 출발 전에는 비어 있다.
        public IReadOnlyList<int> DepartedOccupants => _departedOccupants;

        public bool IsAboard(int actorId) => _boardingOrder.Contains(actorId);

        // 조수석 탑승자 = 출발 권한자. 탑승자가 없으면 없음.
        public bool TryGetFrontPassenger(out int actorId)
        {
            if (_boardingOrder.Count == 0)
            {
                actorId = 0;
                return false;
            }
            actorId = _boardingOrder[0];
            return true;
        }

        // "탑승은 별도 대기시간 없이 상호작용 키를 한 번 눌러 요청한다.
        //  Host가 탑승 가능 상태를 승인하면 좌석을 즉시 점유한다."
        // 거리와 행동 불가 검사는 모든 상호작용에 공통으로 걸리는 조건이다.
        // (탑승은 즉시형이라 거부 enum이 달라 CommonHoldChecks를 직접 못 쓴다 —
        //  경계 해석이 바뀌면 CommonHoldChecks를 기준으로 여기도 함께 맞출 것.)
        public CarBoardingResult TryBoard(in ActorSnapshot actor)
        {
            if (HasDeparted)
            {
                return CarBoardingResult.Deny(CarBoardingDenyReason.AlreadyDeparted);
            }
            // "정원은 도둑 전원인 최대 4명" — 집주인은 탑승 대상이 아니다.
            if (actor.Role != PlayerRole.Thief)
            {
                return CarBoardingResult.Deny(CarBoardingDenyReason.WrongRole);
            }
            if (IsAboard(actor.ActorId))
            {
                return CarBoardingResult.Deny(CarBoardingDenyReason.AlreadyAboard);
            }
            if (actor.DistanceToTarget > _settings.MaxInteractDistance)
            {
                return CarBoardingResult.Deny(CarBoardingDenyReason.TooFar);
            }
            if (actor.IsIncapacitated)
            {
                return CarBoardingResult.Deny(CarBoardingDenyReason.ActorIncapacitated);
            }
            if (_boardingOrder.Count >= _settings.SeatCapacity)
            {
                return CarBoardingResult.Deny(CarBoardingDenyReason.SeatsFull);
            }

            _boardingOrder.Add(actor.ActorId);
            return CarBoardingResult.Allow(_boardingOrder.Count - 1);
        }

        // 강제 하차(기절·끈 밖·연결 해제)의 공통 처리 — 어느 쪽이든 좌석 점유를 즉시 해제한다.
        // 조수석이 빠지면 목록이 당겨지면서 다음 최선참이 자동으로 조수석이 된다.
        // 탑승하지 않은 도둑의 하차 요청과 출발 후의 요청은 무시한다 (멱등). 자발 하차는 TryDisembark.
        public bool Disembark(int actorId)
        {
            if (HasDeparted)
            {
                return false;
            }
            return _boardingOrder.Remove(actorId);
        }

        // 자발 하차(하차 키). "자동차가 출발하기 전에는 자유롭게 하차할 수 있다"(165행)지만 수면·행동 불가는
        // 상호작용을 막는다(362·386행) — 그동안은 좌석을 유지한 채 회복을 기다린다(ApplyIncapacitation의
        // "수면·테이저는 좌석 유지"와 같은 문장). 기절은 강제 하차가 따로 처리한다.
        public bool TryDisembark(in ActorSnapshot actor, out CarBoardingDenyReason reason)
        {
            if (HasDeparted)
            {
                reason = CarBoardingDenyReason.AlreadyDeparted;
                return false;
            }
            if (!IsAboard(actor.ActorId))
            {
                reason = CarBoardingDenyReason.NotAboard;
                return false;
            }
            if (actor.IsIncapacitated)
            {
                reason = CarBoardingDenyReason.ActorIncapacitated;
                return false;
            }
            _boardingOrder.Remove(actor.ActorId);
            reason = CarBoardingDenyReason.None;
            return true;
        }

        // 상태이상 발생 시의 좌석 처리.
        // "조수석 도둑이 자발적으로 하차하거나 체력 소진 기절로 강제 하차하면" 승계가 일어나고,
        // "마취총 수면이나 테이저건 행동 불가 상태인 동안에는 출발 권한을 이전하지 않는다".
        // 즉 기절만 하차이고 나머지 둘은 좌석을 유지한 채 회복을 기다린다.
        public bool ApplyIncapacitation(int actorId, IncapacitationKind kind)
        {
            if (kind != IncapacitationKind.KnockedOut)
            {
                return false;
            }
            return Disembark(actorId);
        }

        // "2초 상호작용 동안 다른 도둑도 추가로 탑승할 수 있으며
        //  출발 순간 탑승 중인 도둑만 자동차 탈출 결과에 포함한다."
        // 그래서 결과 확정은 출발이 확정되는 이 시점에만 일어난다.
        //
        // 출발자 검증을 여기서도 한다 — "조수석 탑승자만 출발시킬 수 있다"는 규칙의
        // 마지막 방어선. 홀드 도중 기절 하차·승계로 권한이 바뀌었는데 취소 처리가
        // 새는 경우(호출 측 관례 누락), 완주된 홀드가 여기서 거부돼 유령 출발이 막힌다.
        public bool TryMarkDeparted(int departingActorId, out IReadOnlyList<int> departedOccupants)
        {
            departedOccupants = Array.Empty<int>();
            // "자동차는 한 판에 한 번만 출발할 수 있고"
            if (HasDeparted)
            {
                return false;
            }
            if (!TryGetFrontPassenger(out int frontPassenger) || frontPassenger != departingActorId)
            {
                return false;
            }

            HasDeparted = true;
            _departedOccupants = _boardingOrder.ToArray(); // 그 순간의 탑승자로 동결
            _boardingOrder.Clear();                        // 떠난 차에는 좌석이 없다
            departedOccupants = _departedOccupants;
            return true;
        }
    }
}
