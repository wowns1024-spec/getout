namespace GetOut.Interaction.Network
{
    // 경기 국면·시계 공급 계약 — 국면과 시계의 주인은 Network 파트(Host가 확정해 복제)이고
    // 이쪽은 읽어서 스폰 시점과 홀드 시간 창을 잡고, 조기 종료가 나면 알려준다.
    //
    // 이벤트가 아니라 조회다. 국면은 복제 값이라 늦게 붙은 관찰자도 현재 값을 읽으면
    // 되고, 이벤트면 씬 전환 직후의 첫 전이를 놓친다. 관찰자(NetworkMatchSpawner)가
    // 매 틱 읽고 전이를 스스로 찾는다.
    //
    // 실물 구현은 NetworkServices에 붙는 NetworkServicesMatchBridge이고 설치 컴포넌트
    // (MatchBridgeInstaller)가 컨텍스트에 꽂는다(역할 공급과 같은 문법). 미배선이면
    // 관찰자는 [테스트전용] 자체 시계로 국면을 흉내 내 단독 검증 씬을 살린다.
    public interface IMatchPhaseBridge
    {
        // 지금 국면. 모르면 Unknown — 관찰자는 아무 일도 시작하지 않는다.
        MatchStage CurrentStage { get; }

        // 본게임 경과 초(준비 60초 제외, 준비 중에는 음수). 시계가 아직 없으면 거짓.
        // 국면을 올리는 시계와 같은 값이라 "국면은 탈출인데 홀드는 거절"이 생기지 않는다.
        bool TryGetMatchElapsedSeconds(out float seconds);

        // 조기 종료 통보 — 탈출로 소진·전원 속박·전원 결과 확정은 이쪽 판정에서 나므로
        // 시간으로는 알 수 없다. 국면 주인은 이 통보로 종료 국면으로 옮긴다.
        // 이미 종료였으면 거짓(멱등).
        bool TryEndMatch();

        // 지금 경기의 번호 — Network 가 정한 복제용 int(MatchId.ToNetworkValue). 경기 백엔드가
        // 붙어 있을 때만 참이다. 백엔드가 없거나 놓였으면(씬 전환 뒤) 값을 갖고 있어도 거짓 —
        // 낡은 번호가 새 명부에 붙지 않게 하는 Network 쪽 약속이고, 이쪽은 명부가 설 때 한 번
        // 찍고 그때 없으면 보류로 들고 매 틱 다시 본다(NetworkMatchAuthority·MatchIdStamp).
        // 유효한 번호는 0 이 아니다 — 0 은 복제 기본값이자 「미설정」이다.
        bool TryGetCurrentMatchId(out int networkValue);
    }
}
