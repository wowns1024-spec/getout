using System;
using System.Collections.Generic;
using GetOut.Network;

namespace GetOut.Interaction.Network
{
    // ILobbyService 위의 역할 브리지.
    //
    // ActorId = PlayerId.Value 그대로 쓴다(자체 센티널 없음 — 합의 사항).
    // 역할은 세션 중 불변 전제라 조회 결과를 캐시하지 않아도 값이 흔들리지 않는다.
    public sealed class LobbyRoleSource : IActorRoleSource
    {
        private readonly ILobbyService _lobby;

        public LobbyRoleSource(ILobbyService lobby)
        {
            _lobby = lobby ?? throw new ArgumentNullException(nameof(lobby));
        }

        public bool TryGetRole(int actorId, out PlayerRole role)
        {
            IReadOnlyList<LobbyPlayerInfo> players = _lobby.Players;
            for (int i = 0; i < players.Count; i++)
            {
                if (players[i].Id.Value == actorId)
                {
                    // Unassigned는 여기서 거짓으로 떨어진다 — 미확정 배우 요청 거부.
                    return RoleMapping.TryToPlayerRole(players[i].FinalRole, out role);
                }
            }
            role = default;
            return false;
        }
    }
}
