using System.Collections.Generic;

namespace GetOut.Network
{
    /// <summary>
    /// 누가 어느 스폰 지점에 설지 정한다. 씬도 Fusion 도 모르는 순수 함수다.
    ///
    /// <para>
    /// <b>왜 따로 뺐나.</b> 이 계산을 손으로 짚다가 회귀를 만들었다 (2026-09-01).
    /// <c>MonoBehaviour</c> 배열에 묶여 있으면 표를 그려 확인하는 것 말고 할 수 있는 게 없고,
    /// 표를 그려 확인하는 것이 바로 그 회귀를 만든 방법이다.
    /// 역할 목록만 받게 하면 그 표가 그대로 테스트가 된다.
    /// </para>
    ///
    /// <see cref="LobbyRules"/> 와 같은 성격이다 — 상태를 들고 있지 않다.
    /// </summary>
    public static class SpawnAssignment
    {
        /// <summary>
        /// 자리마다 지점 번호를 준다. 빈 자리와 지점이 없을 때는 <c>-1</c>.
        ///
        /// <para>
        /// <b>번호를 세지 않고 실제로 차지한다.</b> 역할별로 번호를 세면
        /// 자기 역할 자리가 없을 때 서로 다른 역할이 같은 공용 자리로 내려온다 —
        /// 집주인의 "역할 내 0번" 과 도둑의 "역할 내 0번" 이 공용 0번에서 만난다.
        /// </para>
        ///
        /// <code>
        /// 지점 5개를 전부 Any 로 두면 (예전 방식)
        ///   집주인 → 공용0    도둑A → 공용0(겹침)    도둑B → 공용1 ...    공용4가 빈다
        /// </code>
        ///
        /// <para>
        /// 앞자리부터 차례로 빈 지점을 하나씩 준다. 뒤에 오는 사람이 앞사람의 배정을
        /// 바꾸지 않으므로, 한 자리만 알고 싶어도 전부 계산해도 결과가 같다.
        /// </para>
        /// </summary>
        /// <param name="pointRoles">
        /// 지점의 역할. <b>순서가 이미 정해져 있어야 한다.</b>
        /// 같은 입력에 같은 순서가 보장되지 않으면 배정이 실행마다 달라진다.
        /// </param>
        /// <param name="occupants">자리별 사람의 역할. <c>null</c> 이면 빈 자리다.</param>
        public static int[] Assign(
            IReadOnlyList<SpawnRole> pointRoles,
            IReadOnlyList<FinalRole?> occupants)
        {
            var slotCount = occupants?.Count ?? 0;
            var result = new int[slotCount];

            for (var i = 0; i < slotCount; i++) { result[i] = -1; }

            var pointCount = pointRoles?.Count ?? 0;

            if (pointCount == 0) { return result; }

            var taken = new bool[pointCount];

            for (var slot = 0; slot < slotCount; slot++)
            {
                var occupant = occupants[slot];

                if (occupant.HasValue == false) { continue; }

                result[slot] = Claim(pointRoles, taken, ToSpawnRole(occupant.Value), slot);
            }

            return result;
        }

        /// <summary>
        /// 아직 비어 있는 지점 하나를 차지한다.
        /// 자기 역할 자리를 먼저 보고, 없거나 다 찼으면 공용으로 내려온다.
        /// </summary>
        /// <remarks>
        /// <para>
        /// <b>그다음은 역할을 안 가리고 빈 지점을 찾는다.</b> 마지막 되돌아가기가 이미
        /// 역할을 무시하고 번호만 보므로, 여기서 역할을 지켜봤자 남는 것은 겹침뿐이다.
        /// </para>
        ///
        /// <code>
        /// 지점을 Homeowner 2 + Thief 3 으로 놓고 5명(집주인 1 + 도둑 4)이 들어오면
        ///   네 번째 도둑이 Thief 도 Any 도 못 찾는다
        ///   빈 지점 찾기가 없으면  4 % 5 = 4 → 세 번째 도둑 위에 겹친다
        ///                          그 사이 두 번째 Homeowner 지점이 비어 있다
        /// </code>
        ///
        /// <para>
        /// 그것도 없으면 자리 번호로 되돌아가 앞에서부터 다시 쓴다.
        /// <b>겹치지만 죽지는 않는다</b> — 겹친 것은 눈에 보이고, 아무 데도 못 서는 것보다 낫다.
        /// </para>
        /// </remarks>
        private static int Claim(
            IReadOnlyList<SpawnRole> pointRoles, bool[] taken, SpawnRole role, int slot)
        {
            if (role != SpawnRole.Any)
            {
                var own = FindFree(pointRoles, taken, role);

                if (own >= 0)
                {
                    taken[own] = true;

                    return own;
                }
            }

            var shared = FindFree(pointRoles, taken, SpawnRole.Any);

            if (shared >= 0)
            {
                taken[shared] = true;

                return shared;
            }

            var free = FindFirstFree(taken);

            if (free >= 0)
            {
                taken[free] = true;

                return free;
            }

            return slot % pointRoles.Count;
        }

        /// <summary>역할을 안 가리고 아직 안 찬 첫 번째. 하나도 없으면 -1.</summary>
        private static int FindFirstFree(bool[] taken)
        {
            for (var i = 0; i < taken.Length; i++)
            {
                if (taken[i] == false) { return i; }
            }

            return -1;
        }

        /// <summary>그 역할의 지점 중 아직 안 찬 첫 번째. 하나도 없으면 -1.</summary>
        private static int FindFree(IReadOnlyList<SpawnRole> pointRoles, bool[] taken, SpawnRole role)
        {
            for (var i = 0; i < pointRoles.Count; i++)
            {
                if (taken[i]) { continue; }
                if (pointRoles[i] != role) { continue; }

                return i;
            }

            return -1;
        }

        /// <summary>
        /// 스폰 지점의 정렬 기준.
        /// <b>서로 다른 지점에는 절대 0 을 돌려주지 않는다.</b>
        ///
        /// <para>
        /// <c>Array.Sort</c> 는 불안정 정렬이고 <c>FindObjectsByType</c> 은 순서를 보장하지
        /// 않는다. 0 을 돌려주는 짝이 하나라도 있으면 같은 지점들이 스폰마다 다른 순서로
        /// 정렬될 수 있고, <see cref="Assign"/> 이 스폰마다 다시 계산하므로
        /// 배열이 달라지면 배정끼리 어긋나 두 사람이 같은 자리에 선다.
        /// </para>
        ///
        /// <para>
        /// <c>order</c> 기본값이 0 이고 부모가 다르면 이름이 같을 수 있어 실제로 닿는다
        /// (<c>SpawnPoints/Homeowner/Point</c> 와 <c>SpawnPoints/Thief/Point</c>).
        /// 인스턴스 ID 는 오브젝트가 사는 동안 안정적이라 재계산이 필요로 하는 범위와
        /// 정확히 맞는다 (2026-09-01 MR !93 리뷰 지적).
        /// </para>
        /// </summary>
        public static int ComparePoints(
            int leftOrder, string leftName, int leftInstanceId,
            int rightOrder, string rightName, int rightInstanceId)
        {
            var byOrder = leftOrder.CompareTo(rightOrder);

            if (byOrder != 0) { return byOrder; }

            var byName = string.CompareOrdinal(leftName, rightName);

            if (byName != 0) { return byName; }

            return leftInstanceId.CompareTo(rightInstanceId);
        }

        /// <summary>확정 역할을 자리 역할로 옮긴다. 모르는 값은 <see cref="SpawnRole.Any"/>.</summary>
        /// <remarks>
        /// <see cref="FinalRole.Unassigned"/> 도 여기로 온다. 로비에서는 아직 역할이 없어
        /// 전원이 공용 자리를 자리 순서대로 나눠 쓴다.
        /// </remarks>
        public static SpawnRole ToSpawnRole(FinalRole role)
        {
            switch (role)
            {
                case FinalRole.Homeowner:
                    return SpawnRole.Homeowner;

                case FinalRole.Thief:
                    return SpawnRole.Thief;

                default:
                    return SpawnRole.Any;
            }
        }
    }
}
