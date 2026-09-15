using System;
using System.Collections.Generic;
using GetOut.Network;

namespace GetOut.Interaction.Network
{
    // 결과 표면 브리지 — NetworkServices 의 경기 결과 통로를 이쪽 계약으로 옮긴다.
    // NetworkServicesMatchBridge 와 같은 문법이고, 판단은 하나도 없다.
    public sealed class NetworkServicesResultSurface : IMatchResultSurface
    {
        private readonly NetworkServices _services;

        public NetworkServicesResultSurface(NetworkServices services)
        {
            _services = services ?? throw new ArgumentNullException(nameof(services));
        }

        public bool TryGetCurrentMatchId(out MatchId matchId) => _services.TryGetCurrentMatchId(out matchId);

        public bool TryGetParticipants(MatchId matchId, out IReadOnlyList<MatchParticipant> participants)
            => _services.TryGetParticipants(matchId, out participants);

        public bool TryRegisterPublisher(out IMatchResultPublisher publisher, out MatchResultRegisterRejected rejection)
            => _services.TryRegisterMatchResultPublisher(out publisher, out rejection);
    }
}
