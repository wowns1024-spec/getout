using System.Collections.Generic;

namespace GetOut.Interaction
{
    // 내 아바타의 십자선 상태를 UI가 읽는 자리.
    //
    // 정적인 이유는 InteractionDenialFeed와 같다 — UI가 아바타 프리팹의 네트워크 컴포넌트(Fusion 의존)를
    // 직접 잡지 않게 하려는 것이다. UI는 이 어셈블리만 참조하면 된다. 애초에 UI에는 아바타 참조가
    // 없다(Core의 LocalAvatarCamera도 준비 여부만 알린다).
    //
    // <b>씬 핸들이 키인 이유.</b> 멀티 피어 에디터 검증에서는 피어들이 한 프로세스라 정적 표면을 공유한다 —
    // 키가 없으면 마지막에 발행한 피어의 값이 남는다. Core의 LocalAvatarCamera·InputFocus가 같은 이유로
    // sceneHandle을 키로 쓰고, 발행하는 쪽(릴레이)과 읽는 쪽(UI)이 그 값을 이미 들고 있다.
    //
    // 통지가 아니라 <b>최신값</b>인 이유: 십자선은 매 프레임 그려지는 상태지 사건이 아니다. 이벤트로 흘리면
    // 구독자가 마지막 값을 따로 들고 있어야 하고, 프레임을 건너뛰면 낡은 색이 남는다.
    //
    // 발행이 없거나 내 아바타가 없으면 Hidden이다(IsShown 거짓) — UI는 그때 십자선을 감춘다.
    // 게시자 소유권(Clear 는 마지막 게시자만)은 FeedOwnership 참조.
    public static class AimStateFeed
    {
        private static readonly Dictionary<int, AimState> States = new Dictionary<int, AimState>();
        private static readonly Dictionary<int, object> Publishers = new Dictionary<int, object>();

        public static AimState Get(int sceneHandle) =>
            States.TryGetValue(sceneHandle, out AimState state) ? state : AimState.Hidden;

        public static void Publish(int sceneHandle, in AimState state) => Publish(sceneHandle, in state, null);

        // 입력 권한자 피어의 릴레이가 매 프레임 부른다. publisher 는 그 릴레이 자신이다.
        public static void Publish(int sceneHandle, in AimState state, object publisher)
        {
            States[sceneHandle] = state;
            FeedOwnership.Record(Publishers, sceneHandle, publisher);
        }

        public static void Clear(int sceneHandle) => Clear(sceneHandle, null);

        // 아바타가 내려가거나 씬이 바뀌면 십자선도 내린다 — 안 지우면 죽은 값이 화면에 남는다.
        // 마지막 게시자와 같을 때만 지운다 — 옛 릴레이의 늦은 정리가 새 값을 지우지 않게.
        public static void Clear(int sceneHandle, object publisher)
        {
            if (!FeedOwnership.MayClear(Publishers, sceneHandle, publisher))
            {
                return;
            }
            States.Remove(sceneHandle);
            Publishers.Remove(sceneHandle);
        }

        // 테스트·검증 리셋. 정적이라 안 지우면 다음 판까지 살아남는다.
        public static void ClearAll()
        {
            States.Clear();
            Publishers.Clear();
        }
    }
}
