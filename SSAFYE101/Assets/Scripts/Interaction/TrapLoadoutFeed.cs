using System.Collections.Generic;

namespace GetOut.Interaction
{
    // 함정 휠을 UI가 읽는 자리. 정적·씬 핸들 키인 이유는 AimStateFeed와 같다.
    //
    // 발행이 없으면 Hidden이다 — 목록이 비어 있고 IsShown이 거짓이라 UI는 휠을 감춘다.
    public static class TrapLoadoutFeed
    {
        private static readonly Dictionary<int, TrapLoadout> Loadouts = new Dictionary<int, TrapLoadout>();

        public static TrapLoadout Get(int sceneHandle) =>
            Loadouts.TryGetValue(sceneHandle, out TrapLoadout loadout) ? loadout : TrapLoadout.Hidden;

        public static void Publish(int sceneHandle, in TrapLoadout loadout)
        {
            Loadouts[sceneHandle] = loadout;
        }

        public static void Clear(int sceneHandle)
        {
            Loadouts.Remove(sceneHandle);
        }

        public static void ClearAll()
        {
            Loadouts.Clear();
        }
    }
}
