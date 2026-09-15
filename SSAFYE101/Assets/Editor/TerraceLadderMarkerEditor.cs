using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(TerraceLadderMarker))]
public class TerraceLadderMarkerEditor : Editor
{
    // Assets/Asset/Interaction/ItemAssets/FBX/ladder_1.fbx
    private const string LadderGuid = "d51a12261a3731643bc70d2b79f4e587";

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        TerraceLadderMarker marker = (TerraceLadderMarker)target;

        EditorGUILayout.Space();
        EditorGUILayout.HelpBox(
            "오브젝트를 사다리 밑동(바닥) 위치에 놓고, forward(파란 화살표)가 올라가는 방향(벽 쪽)을 향하게 회전한 뒤 버튼을 누르세요.",
            MessageType.Info);

        if (GUILayout.Button("Build Ladder + Climb Ramp"))
        {
            Build(marker);
        }
        if (GUILayout.Button("Remove"))
        {
            Remove(marker);
        }
    }

    private static void Build(TerraceLadderMarker marker)
    {
        Remove(marker); // 다시 눌러도 중복 안 생기게 먼저 정리

        Vector3 baseHeading = marker.transform.forward;
        baseHeading.y = 0f;
        if (baseHeading.sqrMagnitude < 1e-6f)
        {
            Debug.LogError("[TerraceLadderMarker] forward가 수평 성분이 없습니다 (완전히 위/아래를 보고 있음). 수평 방향으로 회전해주세요.");
            return;
        }
        baseHeading.Normalize();

        float slopeRad = marker.slopeAngleDegrees * Mathf.Deg2Rad;
        float run = marker.climbHeight / Mathf.Tan(slopeRad);
        float slant = marker.climbHeight / Mathf.Sin(slopeRad);

        Vector3 basePoint = marker.transform.position;
        Vector3 topPoint = basePoint + baseHeading * run + Vector3.up * marker.climbHeight;
        Vector3 rampCenter = (basePoint + topPoint) * 0.5f;

        Quaternion headingRotation = Quaternion.LookRotation(baseHeading, Vector3.up);
        // 로컬 X축(오른쪽) 기준으로 앞(Z)을 위로 들어 올려 경사를 만든다.
        Quaternion rampRotation = headingRotation * Quaternion.Euler(-marker.slopeAngleDegrees, 0f, 0f);

        // --- 경사 콜라이더 ---
        GameObject ramp = new GameObject(marker.gameObject.name + "_ClimbRamp");
        Undo.RegisterCreatedObjectUndo(ramp, "Build Terrace Ladder");
        ramp.transform.position = rampCenter;
        ramp.transform.rotation = rampRotation;

        BoxCollider box = ramp.AddComponent<BoxCollider>();
        box.center = Vector3.zero;
        box.size = new Vector3(marker.rampWidth, 0.3f, slant);

        // --- 사다리 모델 (시각) ---
        string path = AssetDatabase.GUIDToAssetPath(LadderGuid);
        GameObject ladderAsset = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (ladderAsset == null)
        {
            Debug.LogWarning("[TerraceLadderMarker] ladder_1.fbx를 찾을 수 없습니다 (guid: " + LadderGuid + "). 경사 콜라이더만 생성했습니다.");
        }
        else
        {
            GameObject ladder = (GameObject)PrefabUtility.InstantiatePrefab(ladderAsset);
            Undo.RegisterCreatedObjectUndo(ladder, "Build Terrace Ladder");
            ladder.name = marker.gameObject.name + "_LadderModel";
            ladder.transform.position = basePoint;
            ladder.transform.rotation = rampRotation;
            ladder.transform.localScale = Vector3.one * marker.ladderScale;
        }

        Debug.Log($"[TerraceLadderMarker] 완성: 바닥 {basePoint}, 꼭대기 {topPoint}, 경사 {marker.slopeAngleDegrees}도, 경사면 길이 {slant:F2}");
    }

    private static void Remove(TerraceLadderMarker marker)
    {
        GameObject ramp = GameObject.Find(marker.gameObject.name + "_ClimbRamp");
        if (ramp != null) Undo.DestroyObjectImmediate(ramp);

        GameObject ladder = GameObject.Find(marker.gameObject.name + "_LadderModel");
        if (ladder != null) Undo.DestroyObjectImmediate(ladder);
    }
}
