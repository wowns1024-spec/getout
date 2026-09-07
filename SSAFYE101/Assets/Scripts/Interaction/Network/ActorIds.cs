using Fusion;

namespace GetOut.Interaction.Network
{
    // PlayerRef → ActorId 변환의 단일 지점. 계약: ActorId = PlayerId.Value = RawEncoded
    // (0 = 없음, 첫 플레이어 = 1) — 로비 명부·역할 조회가 이 값으로 배우를 찾는다.
    //
    // Fusion의 PlayerRef.PlayerId 프로퍼티는 이름과 달리 0-기반 인덱스다(첫 플레이어 = 0).
    // 그 값을 ActorId로 쓰면 명부와 1 차이로 조용히 어긋나 첫 플레이어의 조회가 실패한다 —
    // 변환은 반드시 이 헬퍼를 지난다.
    public static class ActorIds
    {
        public static int From(PlayerRef player) => player.RawEncoded;
    }
}
