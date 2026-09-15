using UnityEngine;

namespace GetOut.UI
{
    /// <summary>화면 밖 대상을 가장자리에 고정하지 않는다. CanvasScaler와 실제 카메라를 반영한다.</summary>
    public static class LobbyPlayerMarkerProjection
    {
        public static bool TryProject(RectTransform marker, Camera viewCamera, Vector3 headPosition,
            out Vector2 anchoredPosition)
        {
            anchoredPosition = default;
            if (marker == null || viewCamera == null || !viewCamera.isActiveAndEnabled ||
                !float.IsFinite(headPosition.x) || !float.IsFinite(headPosition.y) || !float.IsFinite(headPosition.z)) return false;
            Vector3 viewport = viewCamera.WorldToViewportPoint(headPosition);
            if (viewport.z < viewCamera.nearClipPlane || viewport.z > viewCamera.farClipPlane ||
                viewport.x < 0 || viewport.x > 1 || viewport.y < 0 || viewport.y > 1) return false;
            var parent = marker.parent as RectTransform;
            var canvas = marker.GetComponentInParent<Canvas>();
            if (parent == null || canvas == null) return false;
            Camera canvasCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,
                viewCamera.WorldToScreenPoint(headPosition), canvasCamera, out Vector2 local)) return false;
            // 마커 하단 중앙을 머리 위에 맞춘다. 부모 pivot과 Canvas 축척을 반영한다.
            Vector2 anchor = parent.rect.min + Vector2.Scale(parent.rect.size, marker.anchorMin);
            anchoredPosition = local - anchor;
            return true;
        }
    }
}
