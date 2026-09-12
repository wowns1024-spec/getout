using UnityEngine;
using UnityEngine.UI;

namespace GetOut.UI
{
    /// <summary>
    /// 함정 선택 휠의 부채꼴 하나를 그린다. Sprite를 늘이지 않고 현재 슬롯 수에 맞춰
    /// 동일한 링 구조를 유지하기 위해 런타임 메시를 사용한다.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class LobbyRadialSegmentGraphic : MaskableGraphic
    {
        private const int MinimumArcSteps = 6;
        private const float DegreesPerStep = 6f;

        private float _startAngle;
        private float _endAngle;
        private float _innerRadius;
        private float _outerRadius;
        private bool _outlineOnly;
        private bool _dashedSides;

        public void Configure(float startAngle, float endAngle, float innerRadius, float outerRadius, Color fill,
            bool outlineOnly = false, bool dashedSides = false)
        {
            _startAngle = startAngle;
            _endAngle = endAngle;
            _innerRadius = Mathf.Max(0f, innerRadius);
            _outerRadius = Mathf.Max(_innerRadius, outerRadius);
            _outlineOnly = outlineOnly;
            _dashedSides = dashedSides;
            color = fill;
            raycastTarget = false;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vertexHelper)
        {
            vertexHelper.Clear();
            if (_outlineOnly)
            {
                AddArc(vertexHelper, _innerRadius, _innerRadius + 2);
                AddArc(vertexHelper, _outerRadius - 2, _outerRadius);
                AddSide(vertexHelper, _startAngle);
                AddSide(vertexHelper, _endAngle);
            }
            else AddArc(vertexHelper, _innerRadius, _outerRadius);
        }

        private void AddArc(VertexHelper vertexHelper, float inner, float outer)
        {
            int first = vertexHelper.currentVertCount;
            float sweep = Mathf.Abs(_endAngle - _startAngle);
            int steps = Mathf.Max(MinimumArcSteps, Mathf.CeilToInt(sweep / DegreesPerStep));

            for (int index = 0; index <= steps; index++)
            {
                float t = index / (float)steps;
                float radians = Mathf.Lerp(_startAngle, _endAngle, t) * Mathf.Deg2Rad;
                Vector2 direction = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));

                vertexHelper.AddVert(direction * inner, color, Vector2.zero);
                vertexHelper.AddVert(direction * outer, color, Vector2.one);
            }

            for (int index = 0; index < steps; index++)
            {
                int vertex = first + index * 2;
                vertexHelper.AddTriangle(vertex, vertex + 1, vertex + 3);
                vertexHelper.AddTriangle(vertex, vertex + 3, vertex + 2);
            }
        }

        private void AddSide(VertexHelper helper, float angle)
        {
            Vector2 direction = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            Vector2 normal = new Vector2(-direction.y, direction.x);
            float step = _dashedSides ? 12f : _outerRadius - _innerRadius;
            for (float radius = _innerRadius; radius < _outerRadius; radius += step)
            {
                float end = Mathf.Min(_outerRadius, radius + (_dashedSides ? 7f : step));
                int first = helper.currentVertCount;
                helper.AddVert(direction * radius - normal, color, Vector2.zero);
                helper.AddVert(direction * end - normal, color, Vector2.zero);
                helper.AddVert(direction * end + normal, color, Vector2.zero);
                helper.AddVert(direction * radius + normal, color, Vector2.zero);
                helper.AddTriangle(first, first + 1, first + 2);
                helper.AddTriangle(first, first + 2, first + 3);
            }
        }
    }

    /// <summary>목록 길이에 따른 균등 분할을 표시와 입력에서 공유한다. G를 놓기 전까지 기준 슬롯은 고정한다.</summary>
    public static class LobbyRadialLayout
    {
        public const float InnerRadius = 126f;

        public static void GetAngles(int count, int anchorIndex, int index, out float center, out float span)
        {
            count = Mathf.Max(1, count);
            int offset = (index - anchorIndex + count) % count;
            // 선택 여부와 무관하게 같은 면적을 배정한다. 3종이면 모두 120도다.
            span = 360f / count;
            center = 90f - offset * span;
        }

        public static int HitTest(Vector2 point, int count, int anchorIndex)
        {
            if (count < 2 || point.magnitude < InnerRadius) return -1;
            float angle = Mathf.Atan2(point.y, point.x) * Mathf.Rad2Deg;
            for (int index = 0; index < count; index++)
            {
                GetAngles(count, anchorIndex, index, out float center, out float span);
                if (Mathf.Abs(Mathf.DeltaAngle(center, angle)) <= span * 0.5f) return index;
            }
            return -1;
        }
    }
}
