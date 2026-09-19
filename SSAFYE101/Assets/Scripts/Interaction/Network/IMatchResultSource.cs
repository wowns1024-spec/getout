using GetOut.Core;

namespace GetOut.Interaction.Network
{
    // 결과 조립이 읽는 Interaction 쪽 원천 — 종료 판정 어댑터(NetworkMatchAuthority)가 복제해 둔 값이다.
    // 전부 복제 값이라 Host·Client 어디서 읽어도 같다. 조립은 각 피어가 로컬로 한다.
    //
    // 인터페이스로 뗀 이유는 조립 규칙(MatchResultAssembler)을 Fusion 없이 시험하기 위해서다 —
    // 어댑터는 NetworkBehaviour 라 테스트에서 세울 수 없다.
    public interface IMatchResultSource
    {
        // 명부에 찍힌 경기 번호(복제용 int). 거짓 = 아직 안 찍혔다.
        bool TryGetMatchId(out int networkValue);

        // 종료 사유. None 이면 아직 끝나지 않았다 — 조립하지 않는다.
        MatchEndReason EndReason { get; }

        // 집주인이 이겼는가. 판정은 코어가 했고 여기는 나르기만 한다.
        bool HomeownerWon { get; }

        // 도둑 명부 — 색인 순서가 코어 명부 순서다. 결과 목록도 이 순서로 만든다.
        int ThiefCount { get; }
        bool TryGetThiefActorId(int index, out int actorId);
        bool TryGetOutcome(int actorId, out PersonalOutcome outcome);
    }
}
