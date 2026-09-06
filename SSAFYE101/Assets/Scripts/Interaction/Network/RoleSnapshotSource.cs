using System;
using System.Collections.Generic;
using Fusion;
using GetOut.Network;

namespace GetOut.Interaction.Network
{
    // 역할 스냅샷 브리지 — NetworkServices가 씬 전환 직전에 떠둔 확정 역할을 읽는다.
    // 로비 백엔드는 로비 씬과 함께 사라지므로, 게임 씬에서 역할을 아는 곳은 이 스냅샷뿐이다.
    //
    // ActorId = PlayerId.Value = RawEncoded — 스냅샷 키(PlayerId)와 같은 값이라
    // PlayerRef.FromRaw 복원이 무손실이다(ActorIds 참조).
    //
    // 스냅샷은 Host에서만 값이 있다(Host 전용 스폰용). 판정 지점은 전부 StateAuthority 게이트
    // 뒤라 Host에서는 스냅샷이 먼저 답한다. 클라이언트는 전 피어가 읽는 경기 명부(Network 202,
    // 씬 로드 완료 후 채워짐)로 답한다 — 표시 판단(함정 은닉 뷰의 "내가 도둑인가")이 클라이언트
    // 에서도 성립해야 하기 때문이다. 스냅샷만 보면 도둑 클라이언트에게 활성 함정이 전부 보인다.
    // 거짓 반환 = 씬 전환 전·명부 밖·미확정 — 전부 "역할 없음 = 요청 무시"로 수렴한다.
    public sealed class RoleSnapshotSource : IActorRoleSource
    {
        private readonly NetworkServices _services;

        public RoleSnapshotSource(NetworkServices services)
        {
            _services = services ?? throw new ArgumentNullException(nameof(services));
        }

        public bool TryGetRole(int actorId, out PlayerRole role)
        {
            if (_services.TryResolveRole(PlayerRef.FromRaw(actorId), out FinalRole finalRole))
            {
                // Unassigned는 여기서 거짓으로 떨어진다 — 미확정 배우 요청 거부.
                return RoleMapping.TryToPlayerRole(finalRole, out role);
            }
            IReadOnlyList<MatchParticipant> participants = _services.MatchParticipants;
            for (int i = 0; i < participants.Count; i++)
            {
                if (participants[i].Id.Value == actorId)
                {
                    return RoleMapping.TryToPlayerRole(participants[i].Role, out role);
                }
            }
            role = default;
            return false;
        }
    }
}
