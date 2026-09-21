using System.Collections.Generic;

namespace GetOut.Interaction
{
    // 금고가 처음 조작되는 순간(발견)을 UI가 읽는 자리. 정적·씬 핸들 키인 이유는 SafeMinigameFeed와 같다.
    //
    // 발견 판정은 금고 어댑터(NetworkSafeAuthority)가 [Networked] 로 복제한 뒤, 각 피어의 Render 가
    // 0→발견 전이를 스스로 감지해 여기로 흘린다. "다른 도둑에게만"이라 발견자 본인 피어는 발행하지
    // 않으므로, 알림 소스(ThiefEquipmentSource)는 로컬 액터를 몰라도 이 자리만 폴링하면 된다.
    //
    // 금고가 여럿이어도 발행은 마지막 발견을 덮어쓰고 개정 번호(Revision)만 올린다 — 소스는 번호가
    // 바뀌는 것으로 "새 발견이 있었다"를 가른다. 배너는 한 줄이라 마지막 것만 보이면 충분하다.
    public readonly struct SafeDiscoveryState
    {
        // 0 = 아직 발견 없음. 발견이 생길 때마다 1씩 는다.
        public readonly int Revision;

        // 발견자(조작을 처음 시작한 도둑)의 액터 ID. 지금은 진단·후속(발견자 이름 표기)용이고
        // 배너 표시 자체에는 쓰지 않는다 — 본인 제외는 이미 어댑터가 발행 단계에서 걸렀다.
        public readonly int DiscovererActorId;

        public SafeDiscoveryState(int revision, int discovererActorId)
        {
            Revision = revision;
            DiscovererActorId = discovererActorId;
        }
    }

    public static class SafeDiscoveryFeed
    {
        private static readonly Dictionary<int, SafeDiscoveryState> States =
            new Dictionary<int, SafeDiscoveryState>();

        public static SafeDiscoveryState Get(int sceneHandle) =>
            States.TryGetValue(sceneHandle, out SafeDiscoveryState state) ? state : default;

        public static void Publish(int sceneHandle, int discovererActorId)
        {
            int revision = States.TryGetValue(sceneHandle, out SafeDiscoveryState prev) ? prev.Revision : 0;
            States[sceneHandle] = new SafeDiscoveryState(revision + 1, discovererActorId);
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
