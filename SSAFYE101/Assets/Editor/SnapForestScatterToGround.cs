using UnityEditor;
using UnityEngine;

public static class SnapForestScatterToGround
{
    [MenuItem("Tools/Snap Forest Scatter To Ground")]
    private static void Snap()
    {
        GameObject group = GameObject.Find("Forest_Scatter");
        if (group == null)
        {
            Debug.LogError("Forest_Scatter 오브젝트를 씬에서 찾을 수 없습니다.");
            return;
        }

        int snapped = 0;
        int missed = 0;

        foreach (Transform child in group.transform)
        {
            Vector3 pos = child.position;
            Vector3 rayOrigin = new Vector3(pos.x, pos.y + 500f, pos.z);

            RaycastHit[] hits = Physics.RaycastAll(rayOrigin, Vector3.down, 4000f);
            RaycastHit? terrainHit = null;
            float bestY = float.NegativeInfinity;

            foreach (RaycastHit h in hits)
            {
                if (h.collider is TerrainCollider)
                {
                    // pick the highest terrain surface hit under this point (in case tiles overlap)
                    if (h.point.y > bestY)
                    {
                        bestY = h.point.y;
                        terrainHit = h;
                    }
                }
            }

            if (terrainHit.HasValue)
            {
                child.position = new Vector3(pos.x, terrainHit.Value.point.y, pos.z);
                snapped++;
            }
            else
            {
                missed++;
                Debug.LogWarning($"터레인 콜라이더를 못 찾음: {child.name} at ({pos.x:F1}, {pos.z:F1})", child);
            }
        }

        EditorUtility.SetDirty(group);
        Debug.Log($"Forest_Scatter 스냅 완료: {snapped}개 성공 (터레인 콜라이더 기준), {missed}개 실패");
    }
}
