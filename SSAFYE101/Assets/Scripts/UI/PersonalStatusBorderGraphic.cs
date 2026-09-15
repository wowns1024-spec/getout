using UnityEngine;
using UnityEngine.UI;

namespace GetOut.UI
{
    /// <summary>패널 안쪽을 덧칠하지 않는 1px/8px 라운드 테두리.</summary>
    internal sealed class PersonalStatusBorderGraphic : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear(); Rect r = rectTransform.rect;
            const int steps = 8;
            for (int corner = 0; corner < 4; corner++)
            {
                float cx = corner < 2 ? r.xMax - 8 : r.xMin + 8;
                float cy = corner == 0 || corner == 3 ? r.yMax - 8 : r.yMin + 8;
                for (int j = 0; j <= steps; j++)
                {
                    float angle = (90 - corner * 90 - j * 90f / steps) * Mathf.Deg2Rad;
                    Vector2 direction = new(Mathf.Cos(angle), Mathf.Sin(angle));
                    mesh.AddVert(new Vector2(cx, cy) + direction * 8, color, Vector2.zero);
                    mesh.AddVert(new Vector2(cx, cy) + direction * 7, color, Vector2.zero);
                }
            }
            int pairs = 4 * (steps + 1);
            for (int p = 0; p < pairs; p++)
            {
                int next = ((p + 1) % pairs) * 2, current = p * 2;
                mesh.AddTriangle(current, next, current + 1); mesh.AddTriangle(current + 1, next, next + 1);
            }
        }
    }
}
