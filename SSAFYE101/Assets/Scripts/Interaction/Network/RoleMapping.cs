using GetOut.Network;

namespace GetOut.Interaction.Network
{
    // FinalRole(로비 확정 역할) → PlayerRole(판정용 역할) 매핑.
    //
    // Unassigned는 옮길 수 없다 — 역할 미확정 배우의 상호작용 요청은 거부한다.
    // PlayerRole에 Unassigned 자리를 만들지 않는 이유: 판정 코어의 모든 역할 분기가
    // 두 값 전제로 서 있고, 미확정은 판정에 들어오기 전에 걸러야 할 사건이다.
    public static class RoleMapping
    {
        public static bool TryToPlayerRole(FinalRole finalRole, out PlayerRole role)
        {
            switch (finalRole)
            {
                case FinalRole.Homeowner:
                    role = PlayerRole.Homeowner;
                    return true;
                case FinalRole.Thief:
                    role = PlayerRole.Thief;
                    return true;
                default:
                    role = default;
                    return false;
            }
        }
    }
}
