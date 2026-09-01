using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// 평면(두께 0) 형태의 floor 프리팹을 같은 가로/세로 크기를 유지한 채
// 얇은 축 방향으로 두께를 만들어 큐브(상자) 형태로 확장하는 툴.
// 원본 메쉬의 윗면 UV는 그대로 보존하므로 텍스처/색상은 그대로 유지된다.
public class FloorPlaneToBoxConverter : EditorWindow
{
    [MenuItem("Tools/Floor Tools/Convert Plane Floors To Boxes")]
    static void Open()
    {
        var win = GetWindow<FloorPlaneToBoxConverter>("Floor -> Box");
        win.minSize = new Vector2(420, 300);
    }

    Object[] floorPrefabs = new Object[0];
    float thickness = 0.15f;
    const string SourceFolder = "Assets/Asset/BackgroundProp/ithappy/Furniture_Casual/Prefabs/floor";
    const string OutputMeshFolder = "Assets/Asset/BackgroundProp/ithappy/Furniture_Casual/Meshes/floor/GeneratedBoxes";
    const string OutputPrefabFolder = "Assets/Asset/BackgroundProp/ithappy/Furniture_Casual/Prefabs/floor/GeneratedBoxes";

    void OnGUI()
    {
        EditorGUILayout.HelpBox(
            "선택한 floor 프리팹들의 평면 메쉬를 복제해서 지정한 두께만큼 옆면/아랫면을 새로 만들어 " +
            "큐브(상자) 형태로 바꿉니다. 가로/세로 크기와 윗면 텍스처(UV)는 그대로 유지됩니다.",
            MessageType.Info);

        thickness = EditorGUILayout.FloatField("두께 (Thickness)", thickness);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("변환할 프리팹", EditorStyles.boldLabel);
        SerializedObject so = new SerializedObject(this);
        var prop = so.FindProperty("floorPrefabs");
        EditorGUILayout.PropertyField(prop, true);
        so.ApplyModifiedProperties();

        if (GUILayout.Button("floor_001 ~ floor_018 자동으로 채우기"))
        {
            var list = new List<Object>();
            for (int i = 1; i <= 18; i++)
            {
                string path = $"{SourceFolder}/floor_{i:D3}.prefab";
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (asset != null) list.Add(asset);
                else Debug.LogWarning($"못 찾음: {path}");
            }
            floorPrefabs = list.ToArray();
        }

        EditorGUILayout.Space();
        GUI.enabled = floorPrefabs != null && floorPrefabs.Length > 0;
        if (GUILayout.Button("변환 실행", GUILayout.Height(32)))
            ConvertAll();
        GUI.enabled = true;
    }

    void ConvertAll()
    {
        EnsureFolder(OutputMeshFolder);
        EnsureFolder(OutputPrefabFolder);

        int done = 0;
        foreach (var obj in floorPrefabs)
        {
            if (obj is GameObject prefab && ConvertOne(prefab))
                done++;
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"Floor -> Box 변환 완료: {done}/{floorPrefabs.Length}");
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parts = path.Split('/');
        string cur = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = cur + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(cur, parts[i]);
            cur = next;
        }
    }

    bool ConvertOne(GameObject sourcePrefab)
    {
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(sourcePrefab);
        var mf = instance.GetComponentInChildren<MeshFilter>();
        if (mf == null || mf.sharedMesh == null)
        {
            Debug.LogWarning($"{sourcePrefab.name}: MeshFilter/메쉬를 찾을 수 없음");
            DestroyImmediate(instance);
            return false;
        }

        Mesh sourceMesh = mf.sharedMesh;
        Vector3 size = sourceMesh.bounds.size;
        int thinAxis = 1; // 기본값 Y
        if (size.x <= size.y && size.x <= size.z) thinAxis = 0;
        else if (size.z <= size.x && size.z <= size.y) thinAxis = 2;
        else thinAxis = 1;

        Mesh box = ExtrudeToBox(sourceMesh, thinAxis, thickness);
        box.name = sourcePrefab.name + "_Box";

        string meshPath = AssetDatabase.GenerateUniqueAssetPath($"{OutputMeshFolder}/{box.name}.asset");
        AssetDatabase.CreateAsset(box, meshPath);

        mf.sharedMesh = box;
        var mc = instance.GetComponentInChildren<MeshCollider>();
        if (mc != null) mc.sharedMesh = box;

        string prefabPath = AssetDatabase.GenerateUniqueAssetPath($"{OutputPrefabFolder}/{sourcePrefab.name}_Box.prefab");
        PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
        DestroyImmediate(instance);

        Debug.Log($"생성됨: {prefabPath} (얇은 축: {"XYZ"[thinAxis]}, 두께: {thickness})");
        return true;
    }

    static Mesh ExtrudeToBox(Mesh source, int thinAxis, float thickness)
    {
        var verts = source.vertices;
        var uvs = source.uv;
        var tris = source.triangles;
        int n = verts.Length;

        Vector3 offset = Vector3.zero;
        offset[thinAxis] = thickness * 0.5f;

        var newVerts = new List<Vector3>(n * 2 + 64);
        var newUVs = new List<Vector2>(n * 2 + 64);
        var newTris = new List<int>(tris.Length * 2 + 256);

        int topStart = newVerts.Count;
        for (int i = 0; i < n; i++)
        {
            newVerts.Add(verts[i] + offset);
            newUVs.Add(uvs.Length == n ? uvs[i] : Vector2.zero);
        }
        for (int i = 0; i < tris.Length; i++) newTris.Add(topStart + tris[i]);

        int botStart = newVerts.Count;
        for (int i = 0; i < n; i++)
        {
            newVerts.Add(verts[i] - offset);
            newUVs.Add(uvs.Length == n ? uvs[i] : Vector2.zero);
        }
        for (int i = 0; i < tris.Length; i += 3)
        {
            newTris.Add(botStart + tris[i]);
            newTris.Add(botStart + tris[i + 2]);
            newTris.Add(botStart + tris[i + 1]);
        }

        var edgeCount = new Dictionary<(int, int), int>();
        void CountEdge(int a, int c)
        {
            var key = a < c ? (a, c) : (c, a);
            edgeCount[key] = edgeCount.TryGetValue(key, out var v) ? v + 1 : 1;
        }
        for (int i = 0; i < tris.Length; i += 3)
        {
            CountEdge(tris[i], tris[i + 1]);
            CountEdge(tris[i + 1], tris[i + 2]);
            CountEdge(tris[i + 2], tris[i]);
        }

        var boundary = new List<(int a, int b)>();
        for (int i = 0; i < tris.Length; i += 3)
        {
            int ia = tris[i], ib = tris[i + 1], ic = tris[i + 2];
            void Check(int a, int c)
            {
                var key = a < c ? (a, c) : (c, a);
                if (edgeCount[key] == 1) boundary.Add((a, c));
            }
            Check(ia, ib); Check(ib, ic); Check(ic, ia);
        }

        foreach (var (a, c) in boundary)
        {
            int i0 = topStart + a, i1 = topStart + c, i2 = botStart + c, i3 = botStart + a;
            int baseIdx = newVerts.Count;
            newVerts.Add(newVerts[i0]); newUVs.Add(new Vector2(0, 1));
            newVerts.Add(newVerts[i1]); newUVs.Add(new Vector2(1, 1));
            newVerts.Add(newVerts[i2]); newUVs.Add(new Vector2(1, 0));
            newVerts.Add(newVerts[i3]); newUVs.Add(new Vector2(0, 0));
            newTris.Add(baseIdx); newTris.Add(baseIdx + 1); newTris.Add(baseIdx + 2);
            newTris.Add(baseIdx); newTris.Add(baseIdx + 2); newTris.Add(baseIdx + 3);
        }

        var mesh = new Mesh();
        if (newVerts.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(newVerts);
        mesh.SetUVs(0, newUVs);
        mesh.SetTriangles(newTris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        mesh.RecalculateTangents();
        return mesh;
    }
}
