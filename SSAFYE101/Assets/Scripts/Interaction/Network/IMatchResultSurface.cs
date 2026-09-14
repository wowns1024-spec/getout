using System.Collections.Generic;
using GetOut.Network;

namespace GetOut.Interaction.Network
{
    // 결과 조립이 부르는 Network 쪽 표면 — NetworkServices 의 넷을 그대로 옮긴 창이다.
    // 실물은 NetworkServicesResultSurface. 인터페이스인 이유는 IMatchResultSource 와 같다.
    public interface IMatchResultSurface
    {
        // 지금 경기의 번호. 경기 백엔드가 붙어 있을 때만 참.
        bool TryGetCurrentMatchId(out MatchId matchId);

        // 그 번호의 명부. 번호가 현재 경기의 것이 아니면 거짓.
        bool TryGetParticipants(MatchId matchId, out IReadOnlyList<MatchParticipant> participants);

        // 게시 통로 등록. 거절은 사유와 함께 거짓.
        bool TryRegisterPublisher(out IMatchResultPublisher publisher, out MatchResultRegisterRejected rejection);
    }
}
