using UnityEngine;
using UnityEngine.UI;
namespace GetOut.UI
{
    // 승인 컨트롤의 트랙·손잡이·테두리를 해상도 독립적인 UI 기하로 표현한다.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class SettingsShapeGraphic : MaskableGraphic
    {
        internal float Radius = 8;
        internal float Stroke;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); Rect r = rectTransform.rect; float rad = Mathf.Min(Radius, Mathf.Min(r.width, r.height) * .5f);
            if (r.width <= 0 || r.height <= 0) return;
            const int steps = 8; const int count = 36;
            Vector2 Point(int i, float inset)
            {
                int corner = i / (steps + 1); float angle = (corner * 90 + (i % (steps + 1)) * 90f / steps) * Mathf.Deg2Rad;
                float rr = Mathf.Max(0, rad - inset);
                float cx = corner == 0 || corner == 3 ? r.xMax - rad : r.xMin + rad;
                float cy = corner < 2 ? r.yMax - rad : r.yMin + rad;
                return new Vector2(cx + Mathf.Cos(angle) * rr, cy + Mathf.Sin(angle) * rr);
            }
            var v = UIVertex.simpleVert; v.color = color;
            if (Stroke <= 0)
            {
                v.position = r.center; vh.AddVert(v);
                for (int i=0;i<count;i++) { v.position=Point(i,0); vh.AddVert(v); }
                for (int i=0;i<count;i++) vh.AddTriangle(0,i+1,(i+1)%count+1);
            }
            else
            {
                for(int i=0;i<count;i++) { v.position=Point(i,0); vh.AddVert(v); v.position=Point(i,Stroke); vh.AddVert(v); }
                for(int i=0;i<count;i++) { int n=(i+1)%count*2; vh.AddTriangle(i*2,n,i*2+1); vh.AddTriangle(i*2+1,n,n+1); }
            }
        }
    }
}
