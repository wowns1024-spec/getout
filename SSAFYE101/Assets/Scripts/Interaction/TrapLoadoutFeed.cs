using System.Collections.Generic;

namespace GetOut.Interaction
{
    // 함정 휠을 UI가 읽는 자리. 정적·씬 핸들 키인 이유는 AimStateFeed와 같다.
    //
    // 발행이 없으면 Hidden이다 — 목록이 비어 있고 IsShown이 거짓이라 UI는 휠을 감춘다.
    // 게시자 소유권(Clear 는 마지막 게시자만)은 FeedOwnership 참조.
    public static class TrapLoadoutFeed
    {
        private static readonly Dictionary<int, TrapLoadout> Loadouts = new Dictionary<int, TrapLoadout>();
        private static readonly Dictionary<int, object> Publishers = new Dictionary<int, object>();

        public static TrapLoadout Get(int sceneHandle) =>
            Loadouts.TryGetValue(sceneHandle, out TrapLoadout loadout) ? loadout : TrapLoadout.Hidden;

        public static void Publish(int sceneHandle, in TrapLoadout loadout) => Publish(sceneHandle, in loadout, null);

        public static void Publish(int sceneHandle, in TrapLoadout loadout, object publisher)
        {
            Loadouts[sceneHandle] = loadout;
            FeedOwnership.Record(Publishers, sceneHandle, publisher);
        }

        public static void Clear(int sceneHandle) => Clear(sceneHandle, null);

        public static void Clear(int sceneHandle, object publisher)
        {
            if (!FeedOwnership.MayClear(Publishers, sceneHandle, publisher))
            {
                return;
            }
            Loadouts.Remove(sceneHandle);
            Publishers.Remove(sceneHandle);
        }

        public static void ClearAll()
        {
            Loadouts.Clear();
            Publishers.Clear();
        }
    }
}
