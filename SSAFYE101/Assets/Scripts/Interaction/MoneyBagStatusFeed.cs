using System.Collections.Generic;

namespace GetOut.Interaction
{
    // 돈보따리 상태를 UI 가 읽는 자리. 정적·씬 핸들 키·매 프레임 폴링 — ActorStatusFeed 와 같은 문법.
    // 발행자는 입력 권한자 아바타의 릴레이(InteractionInputRelay) 하나이고, 아바타가 내려가면 지운다.
    // 게시자 소유권(FeedOwnership)을 따진다 — 아바타가 다시 스폰될 때 옛 것의 정리가 새 것의 발행을 지우지 않게.
    public static class MoneyBagStatusFeed
    {
        private static readonly Dictionary<int, MoneyBagStatusState> States = new Dictionary<int, MoneyBagStatusState>();
        private static readonly Dictionary<int, object> Publishers = new Dictionary<int, object>();

        public static MoneyBagStatusState Get(int sceneHandle) =>
            States.TryGetValue(sceneHandle, out MoneyBagStatusState state) ? state : MoneyBagStatusState.Hidden;

        public static void Publish(int sceneHandle, in MoneyBagStatusState state, object publisher = null)
        {
            States[sceneHandle] = state;
            FeedOwnership.Record(Publishers, sceneHandle, publisher);
        }

        public static void Clear(int sceneHandle, object publisher = null)
        {
            if (!FeedOwnership.MayClear(Publishers, sceneHandle, publisher))
            {
                return;
            }
            States.Remove(sceneHandle);
            Publishers.Remove(sceneHandle);
        }

        public static void ClearAll()
        {
            States.Clear();
            Publishers.Clear();
        }
    }
}
