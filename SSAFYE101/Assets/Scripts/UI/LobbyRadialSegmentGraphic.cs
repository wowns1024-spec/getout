using UnityEngine;
using UnityEngine.UI;

namespace GetOut.UI
{
    /// <summary>
    /// 함정 선택 휠의 부채꼴 하나를 그린다. Sprite를 늘이지 않고 현재 슬롯 수에 맞춰
    /// 동일한 링 구조를 유지하기 위해 런타임 메시를 사용한다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LobbyRadialSegmentGraphic : MaskableGraphic
    {
        private const int MinimumArcSteps = 6;
        private const float DegreesPerStep = 6f;

        private float _startAngle;
        private float _endAngle;
        private float _innerRadius;
        private float _outerRadius;

        public void Configure(float startAngle, float endAngle, float innerRadius, float outerRadius, Color fill)
        {
            _startAngle = startAngle;
            _endAngle = endAngle;
            _innerRadius = Mathf.Max(0f, innerRadius);
            _outerRadius = Mathf.Max(_innerRadius, outerRadius);
            color = fill;
            raycastTarget = false;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vertexHelper)
        {
            vertexHelper.Clear();

            float sweep = Mathf.Abs(_endAngle - _startAngle);
            int steps = Mathf.Max(MinimumArcSteps, Mathf.CeilToInt(sweep / DegreesPerStep));

            for (int index = 0; index <= steps; index++)
            {
                float t = index / (float)steps;
                float radians = Mathf.Lerp(_startAngle, _endAngle, t) * Mathf.Deg2Rad;
                Vector2 direction = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));

                vertexHelper.AddVert(direction * _innerRadius, color, Vector2.zero);
                vertexHelper.AddVert(direction * _outerRadius, color, Vector2.one);
            }

            for (int index = 0; index < steps; index++)
            {
                int vertex = index * 2;
                vertexHelper.AddTriangle(vertex, vertex + 1, vertex + 3);
                vertexHelper.AddTriangle(vertex, vertex + 3, vertex + 2);
            }
        }
    }
}
