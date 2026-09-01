using System;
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
    // 조회는 Host에서만 값이 있다(스냅샷이 Host에서만 찍힌다). 어댑터의 역할 조회
    // 지점은 전부 StateAuthority 게이트 뒤라 클라이언트는 여기 도달하지 않는다.
    // 거짓 반환 = Host 아님·씬 전환 전·명부 밖 — 전부 "역할 없음 = 요청 무시"로 수렴한다.
    public sealed class RoleSnapshotSource : IActorRoleSource
    {
        private readonly NetworkServices _services;

        public RoleSnapshotSource(NetworkServices services)
        {
            _services = services ?? throw new ArgumentNullException(nameof(services));
        }

        public bool TryGetRole(int actorId, out PlayerRole role)
        {
            if (!_services.TryResolveRole(PlayerRef.FromRaw(actorId), out FinalRole finalRole))
            {
                role = default;
                return false;
            }
            // Unassigned는 여기서 거짓으로 떨어진다 — 미확정 배우 요청 거부.
            return RoleMapping.TryToPlayerRole(finalRole, out role);
        }
    }
}
