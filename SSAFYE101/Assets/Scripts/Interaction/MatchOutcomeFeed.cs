using System.Collections.Generic;

namespace GetOut.Interaction
{
    // 경기 중 내 개인 결과를 UI 가 읽는 자리. 정적·씬 핸들 키인 이유는 AimStateFeed·SafeMinigameFeed 와 같다 —
    // UI 는 아바타도 어댑터도 잡지 않고 이 어셈블리만 참조한다. 멀티 피어 에디터 검증에서는 피어가 한 프로세스라
    // 씬 핸들이 피어를 가른다.
    //
    // 발행자는 종료 판정 어댑터(NetworkMatchAuthority) 하나이고 씬에 하나뿐이라 소유권 다툼(FeedOwnership)이 없다.
    // 발행이 없으면 Hidden — 명부가 오기 전이다.
    public static class MatchOutcomeFeed
    {
        private static readonly Dictionary<int, MatchOutcomeState> States =
            new Dictionary<int, MatchOutcomeState>();

        public static MatchOutcomeState Get(int sceneHandle) =>
            States.TryGetValue(sceneHandle, out MatchOutcomeState state) ? state : MatchOutcomeState.Hidden;

        public static void Publish(int sceneHandle, in MatchOutcomeState state)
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
