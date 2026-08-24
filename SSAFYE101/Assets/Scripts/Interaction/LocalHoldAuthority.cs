using System.Collections.Generic;

namespace GetOut.Interaction
{
    // IHoldAuthority의 오프라인 로컬 구현.
    // 대상 하나당 한 명만 예약을 갖는 선점 규칙만 구현하고, 거리·상태 검증은
    // 상위(추후 Player/Network 어댑터)가 취소 사유를 공급하는 방식으로 분리한다.
    public sealed class LocalHoldAuthority : IHoldAuthority
    {
        private readonly Dictionary<int, int> _reservedActorByTarget = new Dictionary<int, int>();

        public bool TryBeginHold(HoldRequest request)
        {
            if (_reservedActorByTarget.TryGetValue(request.TargetId, out int reservedActor))
            {
                // 같은 actor의 재요청은 성공으로 처리해 재시도(하수구 취소 후 재시도)를 멱등하게 만든다.
                return reservedActor == request.ActorId;
            }

            _reservedActorByTarget.Add(request.TargetId, request.ActorId);
            return true;
        }

        public bool ValidateCompletion(HoldRequest request)
        {
            return _reservedActorByTarget.TryGetValue(request.TargetId, out int reservedActor)
                && reservedActor == request.ActorId;
        }

        public void ReleaseHold(HoldRequest request)
        {
            if (_reservedActorByTarget.TryGetValue(request.TargetId, out int reservedActor)
                && reservedActor == request.ActorId)
            {
                _reservedActorByTarget.Remove(request.TargetId);
            }
        }
    }
}
