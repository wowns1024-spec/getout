using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // <b>설치 금지 구역 링</b>(사용자 제안 2026-09-28 "금고 3m 도 금고 빛나는 거마냥 표시"). 집주인이 함정을 손에 든 동안만
    // 금고·하수구·자동차 둘레(콜라이더 경계 + TrapExclusionMargin)를 바닥에 반투명 링으로 그린다. 규칙(TrapSiteProbe 의
    // 금지 구역 판정)과 같은 모양 — 콜라이더 표면에서 여유 거리 안쪽이 금지라 모서리는 둥글다. 손에서 내려놓으면 감춘다.
    // 함정을 든 사람만 미리보기 피드가 켜지므로 도둑에게는 절대 보이지 않는다.
    public sealed class TrapExclusionZoneRingView : MonoBehaviour
    {
        private const int CornerSegments = 8;
        private const float FloorLift = 0.04f;
        private const float LineWidth = 0.05f;
        private static readonly Color RingColor = new Color(1f, 0.72f, 0.2f, 0.55f);   // 집주인 호박색 계열

        private NetworkRunner _runner;
        private LineRenderer _line;
        private bool _shown;

        public static void Attach(NetworkBehaviour owner, float margin)
        {
            if (owner == null || owner.GetComponent<TrapExclusionZoneRingView>() != null)
            {
                return;
            }
            TrapExclusionZoneRingView view = owner.gameObject.AddComponent<TrapExclusionZoneRingView>();
            view._runner = owner.Runner;
            view.Build(margin);
        }

        private void Build(float margin)
        {
            Bounds bounds = default;
            bool any = false;
            foreach (Collider c in GetComponentsInChildren<Collider>(true))
            {
                if (c == null || c.isTrigger)
                {
                    continue;
                }
                if (!any) { bounds = c.bounds; any = true; }
                else { bounds.Encapsulate(c.bounds); }
            }
            if (!any)
            {
                bounds = new Bounds(transform.position, Vector3.one);
            }
            var go = new GameObject("ExclusionRing");
            go.transform.SetParent(transform, false);
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            _line = go.AddComponent<LineRenderer>();
            _line.useWorldSpace = true;
            _line.loop = true;
            _line.widthMultiplier = LineWidth;
            _line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _line.receiveShadows = false;
            Shader shader = Resources.Load<Shader>("UI/TrapPreview");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            }
            if (shader != null)
            {
                var material = new Material(shader);
                if (material.HasProperty("_Color")) material.SetColor("_Color", RingColor);
                if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", RingColor);
                if (material.HasProperty("_DepthTest")) material.SetFloat("_DepthTest", 4);   // 벽 뒤로는 안 보인다
                _line.sharedMaterial = material;
            }
            _line.startColor = RingColor;
            _line.endColor = RingColor;
            _line.SetPositions(RoundedRect(bounds, margin).ToArray());
            _line.positionCount = 4 * (CornerSegments + 1);
            _line.enabled = false;
        }

        // 경계 상자를 margin 만큼 부풀린 둥근 네모 — 규칙이 "콜라이더 표면에서 margin 안쪽"이라 모서리는 반지름 margin 의 호다.
        private static List<Vector3> RoundedRect(Bounds bounds, float margin)
        {
            var points = new List<Vector3>(4 * (CornerSegments + 1));
            float y = bounds.min.y + FloorLift;
            Vector2 min = new Vector2(bounds.min.x, bounds.min.z);
            Vector2 max = new Vector2(bounds.max.x, bounds.max.z);
            Vector2[] corners = { new Vector2(max.x, max.y), new Vector2(min.x, max.y), new Vector2(min.x, min.y), new Vector2(max.x, min.y) };
            for (int c = 0; c < 4; c++)
            {
                float start = 90f * c;
                for (int i = 0; i <= CornerSegments; i++)
                {
                    float a = (start + 90f * i / CornerSegments) * Mathf.Deg2Rad;
                    points.Add(new Vector3(corners[c].x + Mathf.Cos(a) * margin, y, corners[c].y + Mathf.Sin(a) * margin));
                }
            }
            return points;
        }

        private void LateUpdate()
        {
            if (_line == null)
            {
                return;
            }
            bool show = TrapPreviewFeed.Get(gameObject.scene.handle).IsShown;
            if (show && _runner != null && !_runner.GetVisible())
            {
                show = false;   // 멀티피어 에디터: 숨긴 러너의 링은 안 그린다
            }
            if (show != _shown)
            {
                _shown = show;
                _line.enabled = show;
            }
        }

        private void OnDestroy()
        {
            if (_line != null && _line.sharedMaterial != null)
            {
                Destroy(_line.sharedMaterial);
            }
        }
    }
}
