using UnityEngine;

namespace GetOut.UI
{
    /// <summary>9월 12일 확정된 로비의 균등 분할을 본게임 표시·포인터 판정에서도 그대로 사용한다.</summary>
    public static class HomeownerTrapRadialLayout
    {
        public const float InnerRadius = LobbyRadialLayout.InnerRadius;
        public static void GetAngles(int count, int anchorIndex, int index, out float center, out float span)
        {
            if (count < 1) { center = 90; span = 0; return; }
            int anchor = ((anchorIndex % count) + count) % count;
            int normalizedIndex = ((index % count) + count) % count;
            // 과거 Figma 비대칭 수치를 복제하지 않고 사용자가 확인한 공용 기하를 재사용한다.
            LobbyRadialLayout.GetAngles(count, anchor, normalizedIndex, out center, out span);
        }
        public static int HitTest(Vector2 point, int count, int anchorIndex)
        {
            if (count < 2 || point.sqrMagnitude < InnerRadius * InnerRadius ||
                float.IsNaN(point.x) || float.IsNaN(point.y) || float.IsInfinity(point.x) || float.IsInfinity(point.y)) return -1;
            float angle = Mathf.Atan2(point.y, point.x) * Mathf.Rad2Deg;
            for (int i = 0; i < count; i++)
            {
                GetAngles(count, anchorIndex, i, out float center, out float span);
                // 경계는 반열린 구간으로 나눠 두 후보를 동시에 반환하지 않는다.
                float delta = Mathf.DeltaAngle(center, angle);
                if (delta >= -span / 2 && delta < span / 2) return i;
            }
            return -1;
        }
    }
}
