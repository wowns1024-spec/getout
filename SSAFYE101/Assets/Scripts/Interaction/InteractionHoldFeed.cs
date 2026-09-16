using System.Collections.Generic;

namespace GetOut.Interaction
{
    // 내가 붙들고 있는 홀드의 진행을 UI 가 읽는 자리 — 아홉 번째 표면.
    //
    // 최신값만 둔다. 결과(완료·취소·거절)는 사건이라 여기 없다 — 취소·거절은 이미
    // InteractionDenialFeed 로 가고, 완료는 홀드가 끝나면 이 값이 Hidden 으로 돌아가는 것으로 보인다.
    // (함정은 결과까지 TrapWorkFeed 가 따로 낸다.)
    //
    // 게시자 소유권(Clear 는 마지막 게시자만)은 다른 표면과 같다(FeedOwnership) — 아바타가 교체되는
    // 순간 옛 릴레이의 Despawned 가 새 릴레이의 값을 지우는 것을 막는다.
    public static class InteractionHoldFeed
    {
        private static readonly Dictionary<int, InteractionHold> Holds = new Dictionary<int, InteractionHold>();
        private static readonly Dictionary<int, object> Publishers = new Dictionary<int, object>();

        public static InteractionHold Get(int sceneHandle) =>
            Holds.TryGetValue(sceneHandle, out InteractionHold hold) ? hold : InteractionHold.Hidden;

        public static void Publish(int sceneHandle, in InteractionHold hold) => Publish(sceneHandle, in hold, null);

        public static void Publish(int sceneHandle, in InteractionHold hold, object publisher)
        {
            Holds[sceneHandle] = hold;
            FeedOwnership.Record(Publishers, sceneHandle, publisher);
        }

        public static void Clear(int sceneHandle) => Clear(sceneHandle, null);

        public static void Clear(int sceneHandle, object publisher)
        {
            if (!FeedOwnership.MayClear(Publishers, sceneHandle, publisher))
            {
                return;
            }
            Holds.Remove(sceneHandle);
            Publishers.Remove(sceneHandle);
        }

        // 테스트·검증 리셋.
        public static void ClearAll()
        {
            Holds.Clear();
            Publishers.Clear();
        }
    }
}
