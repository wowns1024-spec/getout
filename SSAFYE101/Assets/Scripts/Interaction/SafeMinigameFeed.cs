using System.Collections.Generic;

namespace GetOut.Interaction
{
    // 금고 미니게임 화면을 UI가 읽는 자리. 정적·씬 핸들 키인 이유는 AimStateFeed와 같다.
    //
    // 조작 권한자가 아니거나 발행이 없으면 Hidden이다 — UI는 그때 화면을 감춘다. 금고가 여럿이어도
    // 한 배우는 한 번에 하나만 조작하므로 씬당 하나로 충분하다.
    public static class SafeMinigameFeed
    {
        private static readonly Dictionary<int, SafeMinigameState> States =
            new Dictionary<int, SafeMinigameState>();

        public static SafeMinigameState Get(int sceneHandle) =>
            States.TryGetValue(sceneHandle, out SafeMinigameState state) ? state : SafeMinigameState.Hidden;

        public static void Publish(int sceneHandle, in SafeMinigameState state)
        {
            States[sceneHandle] = state;
        }

        public static void Clear(int sceneHandle)
        {
            States.Remove(sceneHandle);
        }

        public static void ClearAll()
        {
            States.Clear();
        }
    }
}
