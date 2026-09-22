using System.Collections.Generic;

namespace GetOut.Interaction.Tests
{
    // ITrapSiteSource 테스트 스텁 — 실측(표면 분류·겹침·관통)은 맵·물리 층 몫.
    // 함정 단위·시나리오 테스트가 공유한다 (파일마다 복제하지 않는다).
    //
    // 잠금은 실제 공급자가 할 일을 축소해 흉내 낸다: 잠긴 배우는 조준(SetSite)이 어디로
    // 바뀌든 잠글 때의 "자리"를 계속 답하고, 그 자리의 사실만 SetLockedFacts로 갱신된다.
    internal sealed class TrapSiteSourceStub : ITrapSiteSource
    {
        private readonly Dictionary<int, TrapPlacementSite> _aimedByActor = new Dictionary<int, TrapPlacementSite>();
        private readonly Dictionary<int, TrapPlacementSite> _lockedByActor = new Dictionary<int, TrapPlacementSite>();

        // 아무것도 걸리지 않는 정상 지점. 개별 테스트는 필요한 축만 바꿔 넣는다.
        public static TrapPlacementSite ValidSite(
            TrapSurfaceKind surface = TrapSurfaceKind.Floor,
            bool inBlockedZone = false,
            float distanceToNearestTrapBoundary = float.MaxValue,
            float distanceToNearestOtherPlayer = float.MaxValue,
            bool detectionObstructed = false,
            int parentObjectId = 0,
            bool hasSpaceBelow = true) =>
            new TrapPlacementSite(
                surface,
                inBlockedZone,
                distanceToNearestTrapBoundary,
                distanceToNearestOtherPlayer,
                detectionObstructed,
                parentObjectId,
                hasSpaceBelow);

        public bool IsLocked(int actorId) => _lockedByActor.ContainsKey(actorId);

        // 조준을 옮긴다. 잠긴 배우에게는 보이지 않는다.
        public void SetSite(int actorId, TrapPlacementSite site)
        {
            _aimedByActor[actorId] = site;
        }

        public void ClearSite(int actorId)
        {
            _aimedByActor.Remove(actorId);
        }

        // 잠긴 자리의 사실만 갱신한다 — 자리는 그대로, 사정만 달라지는 경우.
        public void SetLockedFacts(int actorId, TrapPlacementSite site)
        {
            _lockedByActor[actorId] = site;
        }

        public bool TryGetPlacementSite(int actorId, out TrapPlacementSite site)
        {
            if (_lockedByActor.TryGetValue(actorId, out site))
            {
                return true;
            }
            return _aimedByActor.TryGetValue(actorId, out site);
        }

        public bool TryLockSite(int actorId)
        {
            if (!_aimedByActor.TryGetValue(actorId, out TrapPlacementSite site))
            {
                return false;
            }
            _lockedByActor[actorId] = site;
            return true;
        }

        public void ReleaseSite(int actorId)
        {
            _lockedByActor.Remove(actorId);
        }
    }
}
