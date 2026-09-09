namespace GetOut.Interaction
{
    // 내 아바타의 십자선 상태를 UI가 읽는 자리.
    //
    // 정적인 이유는 InteractionDenialFeed와 같다 — 로컬 플레이어는 프로세스당 하나이고, UI가 아바타
    // 프리팹의 네트워크 컴포넌트(Fusion 의존)를 직접 잡지 않게 하려는 것이다. UI는 이 어셈블리만
    // 참조하면 된다.
    //
    // 통지가 아니라 <b>최신값</b>인 이유: 십자선은 매 프레임 그려지는 상태지 사건이 아니다. 이벤트로
    // 흘리면 구독자가 마지막 값을 따로 들고 있어야 하고, 프레임을 건너뛰면 낡은 색이 남는다.
    //
    // 아무도 발행하지 않았거나 내 아바타가 없으면 Hidden이다(IsShown 거짓) — UI는 그때 십자선을 감춘다.
    // 멀티 피어 에디터 검증에서는 피어들이 한 프로세스라 마지막에 발행한 피어의 값이 남는다. 그 검증은
    // 릴레이의 Aim을 직접 읽으므로(하네스) 여기에 기대지 않는다.
    public static class AimStateFeed
    {
        public static AimState Current { get; private set; } = AimState.Hidden;

        // 입력 권한자 피어의 릴레이가 매 프레임 부른다.
        public static void Publish(in AimState state)
        {
            Current = state;
        }

        // 아바타가 사라지거나 씬이 바뀌면 십자선도 내린다 — 안 지우면 죽은 값이 화면에 남는다.
        public static void Clear()
        {
            Current = AimState.Hidden;
        }
    }
}
