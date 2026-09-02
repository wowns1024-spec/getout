namespace GetOut.Interaction.Network
{
    // 경기 국면 공급 계약 — 국면의 주인은 Network 파트(Host가 확정해 복제)이고 이쪽은
    // 읽어서 스폰 시점을 잡고, 조기 종료가 나면 알려준다.
    //
    // 이벤트가 아니라 조회다. 국면은 복제 값이라 늦게 붙은 관찰자도 현재 값을 읽으면
    // 되고, 이벤트면 씬 전환 직후의 첫 전이를 놓친다. 관찰자(NetworkMatchSpawner)가
    // 매 틱 읽고 전이를 스스로 찾는다.
    //
    // 실물 구현은 NetworkServices의 국면 조회에 붙는 설치 컴포넌트가 채운다
    // (RoleSourceInstaller와 같은 문법). 미배선이면 관찰자는 [테스트전용] 자체 시계로
    // 국면을 흉내 내 단독 검증 씬을 살린다.
    public interface IMatchPhaseBridge
    {
        // 지금 국면. 모르면 Unknown — 관찰자는 아무 일도 시작하지 않는다.
        MatchStage CurrentStage { get; }

        // 조기 종료 통보 — 탈출로 소진·전원 속박·전원 결과 확정은 이쪽 판정에서 나므로
        // 시간으로는 알 수 없다. 국면 주인은 이 통보로 종료 국면으로 옮긴다.
        // 이미 종료였으면 거짓(멱등).
        bool TryEndMatch();
    }
}
