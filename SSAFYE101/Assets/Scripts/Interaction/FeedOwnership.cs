using System.Collections.Generic;

namespace GetOut.Interaction
{
    // 정적 표면(AimStateFeed·TrapLoadoutFeed·WeaponLoadoutFeed)의 게시자 소유권 — 한 규칙을 세 곳이 나눠 쓴다.
    //
    // 문제: 같은 씬 핸들에 옛 게시자의 정리(Despawned)가 새 게시자의 게시보다 늦게 오면 새 값이 지워진다.
    // 규칙: 게시는 마지막 게시자를 기록하고, 정리는 기록된 게시자와 같을 때만 통과한다(ReferenceEquals).
    // 게시자를 안 넘긴 쪽(null)은 소유권을 안 다투는 것으로 본다 — 옛 시그니처를 그대로 쓰는 테스트·단독 검증이
    // 깨지지 않게, 소유자 없는 정리는 무조건 지우고 소유자 있는 정리도 기록이 없으면(null) 지운다.
    public static class FeedOwnership
    {
        public static void Record(Dictionary<int, object> publishers, int sceneHandle, object publisher)
        {
            if (publisher == null)
            {
                publishers.Remove(sceneHandle);
                return;
            }
            publishers[sceneHandle] = publisher;
        }

        public static bool MayClear(Dictionary<int, object> publishers, int sceneHandle, object publisher)
        {
            if (publisher == null || !publishers.TryGetValue(sceneHandle, out object owner) || owner == null)
            {
                return true;
            }
            return ReferenceEquals(owner, publisher);
        }
    }
}
