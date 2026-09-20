using UnityEngine;
using UnityEngine.UI;

namespace GetOut.UI
{
    /// <summary>반투명 배경 안쪽을 중복 합성하지 않는 12px 모서리·1px 외곽선.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SpectatorBarGraphic : MaskableGraphic
    {
        private const int CornerSteps = 8;
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect bounds = rectTransform.rect;
            // 낮은 불투명도의 외곽 확장으로 그림자를 부드럽게 감쇠한다.
            for (int i = 3; i >= 1; i--)
            {
                var shadow = new Rect(bounds.xMin - i, bounds.yMin - i - 2, bounds.width + i * 2, bounds.height + i * 2);
                Fill(mesh, shadow, 12 + i, new Color(0, 0, 0, .025f));
            }
            Fill(mesh, bounds, 12, LobbyUiTokens.WithAlpha(LobbyUiTokens.InkNavy, .78f));
            var inner = new Rect(bounds.xMin + 1, bounds.yMin + 1, bounds.width - 2, bounds.height - 2);
            int start = mesh.currentVertCount;
            const int count = 4 * (CornerSteps + 1);
            for (int p = 0; p < count; p++)
            {
                Add(mesh, Point(bounds, 12, p), LobbyUiTokens.WithAlpha(LobbyUiTokens.WarmIvory, .16f));
                Add(mesh, Point(inner, 11, p), LobbyUiTokens.WithAlpha(LobbyUiTokens.WarmIvory, .16f));
            }
            for (int p = 0; p < count; p++)
            {
                int a = start + p * 2, b = start + ((p + 1) % count) * 2;
                mesh.AddTriangle(a, b, a + 1); mesh.AddTriangle(a + 1, b, b + 1);
            }
        }
        private static void Fill(VertexHelper mesh, Rect bounds, float radius, Color tint)
        {
            int start = mesh.currentVertCount; Add(mesh, bounds.center, tint);
            const int count = 4 * (CornerSteps + 1);
            for (int p = 0; p < count; p++) Add(mesh, Point(bounds, radius, p), tint);
            for (int p = 0; p < count; p++) mesh.AddTriangle(start, start + p + 1, start + ((p + 1) % count) + 1);
        }
        private static Vector2 Point(Rect bounds, float radius, int index)
        {
            int corner = index / (CornerSteps + 1), step = index % (CornerSteps + 1);
            float angle = (corner * 90 + step * 90f / CornerSteps) * Mathf.Deg2Rad;
            var center = new Vector2(corner == 0 || corner == 3 ? bounds.xMax - radius : bounds.xMin + radius,
                corner < 2 ? bounds.yMax - radius : bounds.yMin + radius);
            return center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }
        private static void Add(VertexHelper mesh, Vector2 point, Color tint)
        { var vertex = UIVertex.simpleVert; vertex.position = point; vertex.color = tint; mesh.AddVert(vertex); }
    }
}
