using UnityEngine;
using UnityEngine.UI;

namespace GetOut.UI
{
    /// <summary>투명한 중앙을 덧칠하지 않는 공통 버튼 형태의 라운드 포커스 테두리.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class InGameMenuFrameGraphic : MaskableGraphic
    {
        public float Thickness = 2;
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear(); Rect r = rectTransform.rect;
            const int steps = 8; const float radius = 12;
            for (int corner = 0; corner < 4; corner++)
            {
                var center = new Vector2(corner < 2 ? r.xMax - radius : r.xMin + radius,
                    corner == 0 || corner == 3 ? r.yMax - radius : r.yMin + radius);
                for (int j = 0; j <= steps; j++)
                {
                    float angle = (90 - corner * 90 - j * 90f / steps) * Mathf.Deg2Rad;
                    var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    mesh.AddVert(center + direction * radius, color, Vector2.zero);
                    mesh.AddVert(center + direction * (radius - Thickness), color, Vector2.zero);
                }
            }
            int pairs = 4 * (steps + 1);
            for (int p = 0; p < pairs; p++)
            {
                int current = p * 2, next = ((p + 1) % pairs) * 2;
                mesh.AddTriangle(current, next, current + 1); mesh.AddTriangle(current + 1, next, next + 1);
            }
        }
    }
}
