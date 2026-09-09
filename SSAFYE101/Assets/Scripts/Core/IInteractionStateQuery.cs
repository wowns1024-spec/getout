namespace GetOut.Core
{
    // Interaction → Player 방향의 조회 계약 — IIncapacitationQuery(Player → Interaction)의 반대 방향.
    // Player 어셈블리는 Interaction을 참조하지 않으므로, 아바타에 붙은 Interaction 컴포넌트(InteractionInputRelay)가 이 인터페이스로
    // 답하고 Player는 자기 아바타에서 GetComponent<IInteractionStateQuery>()로 읽는다. 값은 복제 상태라 모든 피어에서 읽힌다(한 틱 지연).
    public interface IInteractionStateQuery
    {
        // 이 아바타의 배우가 지금 금고를 조작 중인가(조작 권한자). 금고 2·3단계 입력이 스페이스바(점프 키)라 Player가 조작 중
        // 점프를 무시하는 데 쓴다(사용자 확정 2026-09-07). 조작이 끝나거나 취소되면 거짓으로 돌아온다.
        bool IsOperatingSafe { get; }

        // 이 아바타가 지금 손에 든 것. 맨손이면 None이다.
        // Player가 손 소켓에 붙일 모델을 고르는 데 쓴다 — HeldItemKind 주석 참조.
        // 복제 상태라 모든 피어에서 읽힌다(한 틱 지연). 확정은 Host.
        HeldItemKind HeldItem { get; }
    }
}
