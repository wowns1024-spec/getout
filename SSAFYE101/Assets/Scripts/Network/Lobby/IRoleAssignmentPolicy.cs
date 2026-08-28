using System.Collections.Generic;

namespace GetOut.Network
{
    /// <summary>한 사람에게 확정된 역할.</summary>
    public readonly struct RoleAssignment
    {
        public PlayerId PlayerId { get; }

        public FinalRole Role { get; }

        /// <summary>
        /// 희망대로 받지 못하고 무작위로 정해진 경우 true.
        /// UI 가 "무작위로 배정되었습니다" 안내를 띄우는 근거다.
        /// </summary>
        public bool WasRandomlyAssigned { get; }

        public RoleAssignment(PlayerId playerId, FinalRole role, bool wasRandomlyAssigned)
        {
            PlayerId = playerId;
            Role = role;
            WasRandomlyAssigned = wasRandomlyAssigned;
        }
    }

    /// <summary>
    /// 희망 역할에서 최종 역할을 정하는 규칙.
    ///
    /// 인터페이스로 분리한 이유는 GAME_RULES 56행이 요구하기 때문이다.
    ///   "역할 충돌 처리는 교체 가능한 로비 정책으로 분리한다. 현재는 집주인 희망자 중
    ///    무작위 배정이지만, 추후 충돌 시 경기 시작을 차단하는 정책으로 바꿀 수 있어야 한다."
    ///
    /// 그래서 배분 로직을 로비 구현체 안에 박아 넣지 않는다.
    ///
    /// Host 만 이 계산을 한 번 수행하고 결과를 모든 클라이언트에 전달한다.
    /// 클라이언트가 각자 뽑으면 서로 다른 결과가 나온다.
    /// </summary>
    public interface IRoleAssignmentPolicy
    {
        /// <summary>
        /// 최종 역할을 정한다. 입력 목록을 바꾸지 않고 결과만 돌려준다.
        /// 반환 순서는 입력 순서와 같다.
        /// </summary>
        IReadOnlyList<RoleAssignment> Assign(IReadOnlyList<LobbyPlayerState> players);
    }
}
