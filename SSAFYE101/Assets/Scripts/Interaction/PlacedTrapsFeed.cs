using System.Collections.Generic;

namespace GetOut.Interaction
{
    // 씬의 설치된 함정 목록을 UI 가 읽는 자리 — 아홉 번째 표면. 씬 핸들 키(피어 격리)는 다른 표면과 같다.
    //
    // 발행자는 실물 함정 어댑터 각각이다(Spawned 등록 → Render 갱신 → Despawned 제거). 목록은 매 프레임 새로
    // 만들지 않고 항목이 바뀔 때만 다시 만든다 — UI 는 Get 으로 읽기만 한다. 은닉된 함정(도둑 피어의 준비된 미발동)은
    // 발행자가 아예 넣지 않는다.
    public static class PlacedTrapsFeed
    {
        private static readonly PlacedTrapView[] NoTraps = new PlacedTrapView[0];
        private static readonly Dictionary<int, Dictionary<int, PlacedTrapView>> Scenes =
            new Dictionary<int, Dictionary<int, PlacedTrapView>>();
        private static readonly Dictionary<int, List<PlacedTrapView>> Lists = new Dictionary<int, List<PlacedTrapView>>();
        private static readonly HashSet<int> Dirty = new HashSet<int>();

        public static IReadOnlyList<PlacedTrapView> Get(int sceneHandle)
        {
            if (!Scenes.TryGetValue(sceneHandle, out Dictionary<int, PlacedTrapView> traps) || traps.Count == 0)
            {
                return NoTraps;
            }
            if (!Lists.TryGetValue(sceneHandle, out List<PlacedTrapView> list))
            {
                list = new List<PlacedTrapView>(traps.Count);
                Lists[sceneHandle] = list;
                Dirty.Add(sceneHandle);
            }
            if (Dirty.Remove(sceneHandle))
            {
                list.Clear();
                foreach (PlacedTrapView view in traps.Values)
                {
                    list.Add(view);
                }
            }
            return list;
        }

        public static bool TryGet(int sceneHandle, int placementId, out PlacedTrapView view)
        {
            if (Scenes.TryGetValue(sceneHandle, out Dictionary<int, PlacedTrapView> traps) && traps.TryGetValue(placementId, out view))
            {
                return true;
            }
            view = default;
            return false;
        }

        // 실물 어댑터가 매 프레임 부른다(값이 바뀌지 않아도 싸다 — 사전 갱신 하나).
        public static void Set(int sceneHandle, in PlacedTrapView view)
        {
            if (!Scenes.TryGetValue(sceneHandle, out Dictionary<int, PlacedTrapView> traps))
            {
                traps = new Dictionary<int, PlacedTrapView>();
                Scenes[sceneHandle] = traps;
            }
            traps[view.PlacementId] = view;
            Dirty.Add(sceneHandle);
        }

        // 실물이 사라지거나(회수·소모) 은닉으로 빠질 때.
        public static void Remove(int sceneHandle, int placementId)
        {
            if (Scenes.TryGetValue(sceneHandle, out Dictionary<int, PlacedTrapView> traps) && traps.Remove(placementId))
            {
                Dirty.Add(sceneHandle);
            }
        }

        public static void ClearScene(int sceneHandle)
        {
            Scenes.Remove(sceneHandle);
            Lists.Remove(sceneHandle);
            Dirty.Remove(sceneHandle);
        }

        // 테스트·검증 리셋.
        public static void ClearAll()
        {
            Scenes.Clear();
            Lists.Clear();
            Dirty.Clear();
        }
    }
}
