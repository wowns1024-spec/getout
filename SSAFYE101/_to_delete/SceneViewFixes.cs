using UnityEditor;
using UnityEngine;

// Scene 뷰 줌인 시 지형/오브젝트가 잘리는 문제(Near Clip Plane 클리핑)를
// 메뉴 클릭 한 번으로 고치기 위한 에디터 유틸리티.
public static class SceneViewFixes
{
    [MenuItem("Tools/Level Design/Fix Scene View Clipping (Enable Dynamic Clipping)")]
    public static void EnableDynamicClipping()
    {
        var sv = SceneView.lastActiveSceneView;
        if (sv == null)
        {
            Debug.LogWarning("활성화된 Scene 뷰가 없습니다. Scene 탭을 한 번 클릭한 뒤 다시 시도해주세요.");
            return;
        }

        sv.cameraSettings.dynamicClip = true;
        // 혹시 몰라 근평면도 살짝 더 낮춰서 여유를 둡니다.
        if (sv.cameraSettings.nearClip > 0.02f)
        {
            sv.cameraSettings.nearClip = 0.01f;
        }
        sv.Repaint();

        Debug.Log("Scene 뷰 Dynamic Clipping을 켰습니다. 이제 확대해도 잘리지 않아야 합니다.");
    }
}
