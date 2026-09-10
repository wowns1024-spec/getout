namespace GetOut.Interaction.Network
{
    // 배우의 확정 역할 공급 계약 — 어댑터 스냅샷 구성이 읽는다.
    // 실물은 역할을 쥔 쪽(로비 상태)의 서비스를 감싼 브리지(LobbyRoleSource).
    // 거짓 반환 = 역할 미확정 또는 명부에 없음 — 상호작용 요청 거부로 이어진다.
    public interface IActorRoleSource
    {
        bool TryGetRole(int actorId, out PlayerRole role);
    }
}
