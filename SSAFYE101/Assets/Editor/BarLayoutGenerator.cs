using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// 술집 스타일 레이아웃 생성기.
// Hierarchy에서 바닥(floor_box_2_Wine 등)을 선택한 상태로 Tools > Bar Layout Generator 실행.
public class BarLayoutGenerator : EditorWindow
{
    class PrefabEntry
    {
        public GameObject prefab;
        public bool selected;
        public Texture2D preview;
    }

    class Category
    {
        public string label;
        public string folder;
        public bool foldout = true;
        public List<PrefabEntry> entries = new List<PrefabEntry>();
    }

    static readonly string BasePath = "Assets/Asset/BackgroundProp/ithappy/Furniture_Casual/Prefabs";

    Category arcadeCategory = new Category { label = "게임기 후보 (entertainment)", folder = BasePath + "/entertainment" };
    Category electronicsCategory = new Category { label = "게임기 후보 (electronics)", folder = BasePath + "/electronics" };
    Category shopCategory = new Category { label = "카운터/진열 (shop)", folder = BasePath + "/shop" };
    Category seatCategory = new Category { label = "테이블/의자", folder = null };
    Category decoCategory = new Category { label = "장식/조명", folder = null };

    Transform floorRoot;
    float margin = 0.3f;
    float spacing = 0.25f;
    float extraYawDegrees = 0f;
    bool placeAlongAllWalls = true;
    bool placeCenterSeating = true;
    Vector2 scroll;

    [MenuItem("Tools/Bar Layout Generator")]
    static void Open()
    {
        var win = GetWindow<BarLayoutGenerator>("Bar Layout Generator");
        win.minSize = new Vector2(420, 500);
        win.RefreshFromSelection();
        win.ScanAll();
    }

    void OnSelectionChange()
    {
        if (floorRoot == null) RefreshFromSelection();
        Repaint();
    }

    void RefreshFromSelection()
    {
        if (Selection.activeTransform != null)
            floorRoot = Selection.activeTransform;
    }

    void ScanAll()
    {
        ScanFolder(arcadeCategory);
        ScanFolder(electronicsCategory);
        ScanFolder(shopCategory);

        seatCategory.entries = LoadSpecific(new[]
        {
            BasePath + "/kitchen_table", BasePath + "/coffee_table", BasePath + "/office_table",
            BasePath + "/kitchen_chair", BasePath + "/office_chair", BasePath + "/lounge_chair",
            BasePath + "/sofa"
        });

        decoCategory.entries = LoadSpecific(new[]
        {
            BasePath + "/lamp", BasePath + "/shelf", BasePath + "/picture", BasePath + "/flower"
        });
    }

    void ScanFolder(Category cat)
    {
        cat.entries.Clear();
        if (string.IsNullOrEmpty(cat.folder)) return;
        var guids = AssetDatabase.FindAssets("t:Prefab", new[] { cat.folder });
        foreach (var guid in guids)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null)
                cat.entries.Add(new PrefabEntry { prefab = prefab, selected = false });
        }
    }

    List<PrefabEntry> LoadSpecific(string[] folders)
    {
        var list = new List<PrefabEntry>();
        var guids = AssetDatabase.FindAssets("t:Prefab", folders);
        foreach (var guid in guids)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null)
                list.Add(new PrefabEntry { prefab = prefab, selected = false });
        }
        return list;
    }

    void OnGUI()
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("1. 바닥 오브젝트", EditorStyles.boldLabel);
        floorRoot = (Transform)EditorGUILayout.ObjectField("Floor Root", floorRoot, typeof(Transform), true);
        if (GUILayout.Button("현재 Hierarchy 선택으로 설정"))
            RefreshFromSelection();

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("2. 배치 파라미터", EditorStyles.boldLabel);
        margin = EditorGUILayout.Slider("벽 여백 (margin)", margin, 0f, 3f);
        spacing = EditorGUILayout.Slider("아이템 간격 (spacing)", spacing, 0f, 2f);
        extraYawDegrees = EditorGUILayout.Slider("정면 회전 보정 (도)", extraYawDegrees, -180f, 180f);
        placeAlongAllWalls = EditorGUILayout.Toggle("벽 4면에 게임기 배치", placeAlongAllWalls);
        placeCenterSeating = EditorGUILayout.Toggle("중앙에 테이블/의자 배치", placeCenterSeating);

        EditorGUILayout.Space();
        if (GUILayout.Button("프리팹 목록 새로고침")) ScanAll();

        scroll = EditorGUILayout.BeginScrollView(scroll);
        DrawCategory(arcadeCategory);
        DrawCategory(electronicsCategory);
        DrawCategory(shopCategory);
        DrawCategory(seatCategory);
        DrawCategory(decoCategory);
        EditorGUILayout.EndScrollView();

        EditorGUILayout.Space();
        GUI.enabled = floorRoot != null;
        if (GUILayout.Button("술집 레이아웃 생성", GUILayout.Height(36)))
            Generate();
        GUI.enabled = true;

        if (GUILayout.Button("이전에 생성한 항목 지우기 ([Bar] 접두어)"))
            ClearGenerated();
    }

    void DrawCategory(Category cat)
    {
        if (cat.entries.Count == 0) return;
        cat.foldout = EditorGUILayout.Foldout(cat.foldout, $"{cat.label} ({cat.entries.Count})", true);
        if (!cat.foldout) return;

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("전체 선택", GUILayout.Width(80)))
            foreach (var e in cat.entries) e.selected = true;
        if (GUILayout.Button("전체 해제", GUILayout.Width(80)))
            foreach (var e in cat.entries) e.selected = false;
        EditorGUILayout.EndHorizontal();

        int columns = 4;
        int i = 0;
        while (i < cat.entries.Count)
        {
            EditorGUILayout.BeginHorizontal();
            for (int c = 0; c < columns && i < cat.entries.Count; c++, i++)
            {
                var entry = cat.entries[i];
                EditorGUILayout.BeginVertical(GUILayout.Width(90));
                if (entry.preview == null)
                    entry.preview = AssetPreview.GetAssetPreview(entry.prefab);
                var tex = entry.preview != null ? entry.preview : AssetPreview.GetMiniThumbnail(entry.prefab);
                if (tex != null)
                    GUILayout.Label(tex, GUILayout.Width(80), GUILayout.Height(80));
                entry.selected = EditorGUILayout.ToggleLeft(entry.prefab.name, entry.selected, GUILayout.Width(90));
                EditorGUILayout.EndVertical();
            }
            EditorGUILayout.EndHorizontal();
        }
    }

    // ---------- 생성 로직 ----------

    void Generate()
    {
        if (floorRoot == null) { Debug.LogWarning("Floor Root가 지정되지 않았습니다."); return; }

        var bounds = GetWorldBounds(floorRoot);
        if (bounds.size == Vector3.zero) { Debug.LogWarning("바닥의 Renderer를 찾을 수 없습니다."); return; }

        float topY = bounds.max.y;
        float minX = bounds.min.x + margin, maxX = bounds.max.x - margin;
        float minZ = bounds.min.z + margin, maxZ = bounds.max.z - margin;
        if (minX >= maxX || minZ >= maxZ) { Debug.LogWarning("margin이 너무 커서 배치 공간이 없습니다."); return; }

        var arcadeProps = GetSelected(arcadeCategory).Concat(GetSelected(electronicsCategory)).Concat(GetSelected(shopCategory)).ToList();
        var seatProps = GetSelected(seatCategory);
        var decoProps = GetSelected(decoCategory);

        Undo.SetCurrentGroupName("Generate Bar Layout");
        int group = Undo.GetCurrentGroup();

        float usedInnerMargin = margin;

        if (placeAlongAllWalls && arcadeProps.Count > 0)
        {
            PlaceAlongEdge(arcadeProps, new Vector3(minX, topY, minZ), new Vector3(maxX, topY, minZ), Vector3.forward, 0f);
            PlaceAlongEdge(arcadeProps, new Vector3(minX, topY, maxZ), new Vector3(maxX, topY, maxZ), Vector3.back, 180f);
            PlaceAlongEdge(arcadeProps, new Vector3(minX, topY, minZ), new Vector3(minX, topY, maxZ), Vector3.right, 90f);
            PlaceAlongEdge(arcadeProps, new Vector3(maxX, topY, minZ), new Vector3(maxX, topY, maxZ), Vector3.left, -90f);
            usedInnerMargin = margin + 1.2f;
        }

        if (placeCenterSeating && seatProps.Count > 0)
        {
            float cMinX = minX + usedInnerMargin, cMaxX = maxX - usedInnerMargin;
            float cMinZ = minZ + usedInnerMargin, cMaxZ = maxZ - usedInnerMargin;
            if (cMinX < cMaxX && cMinZ < cMaxZ)
                PlaceGrid(seatProps, new Rect(cMinX, cMinZ, cMaxX - cMinX, cMaxZ - cMinZ), topY);
        }

        if (decoProps.Count > 0)
        {
            PlaceScattered(decoProps, new Rect(minX, minZ, maxX - minX, maxZ - minZ), topY, Mathf.Max(3, arcadeProps.Count));
        }

        Undo.CollapseUndoOperations(group);
    }

    List<GameObject> GetSelected(Category cat) => cat.entries.Where(e => e.selected).Select(e => e.prefab).ToList();

    Bounds GetWorldBounds(Transform root)
    {
        var renderers = root.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return new Bounds(root.position, Vector3.zero);
        var b = renderers[0].bounds;
        foreach (var r in renderers) b.Encapsulate(r.bounds);
        return b;
    }

    Vector2 GetPrefabFootprint(GameObject prefab)
    {
        var temp = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        temp.transform.rotation = Quaternion.identity;
        var b = GetWorldBounds(temp.transform);
        DestroyImmediate(temp);
        return new Vector2(Mathf.Max(0.1f, b.size.x), Mathf.Max(0.1f, b.size.z));
    }

    GameObject SpawnInstance(GameObject prefab, Vector3 worldPos, Quaternion worldRot)
    {
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.name = "[Bar] " + prefab.name;
        instance.transform.position = worldPos;
        instance.transform.rotation = worldRot;
        instance.transform.SetParent(floorRoot, true);
        Undo.RegisterCreatedObjectUndo(instance, "Generate Bar Layout");
        return instance;
    }

    // start -> end 직선을 따라 프리팹을 순환 배치. facing은 아이템이 바라볼 방향, baseYaw는 회전 보정용 각도.
    void PlaceAlongEdge(List<GameObject> props, Vector3 start, Vector3 end, Vector3 facing, float baseYaw)
    {
        Vector3 dir = (end - start);
        float length = dir.magnitude;
        if (length < 0.01f) return;
        dir.Normalize();

        var rot = Quaternion.LookRotation(facing, Vector3.up) * Quaternion.Euler(0, extraYawDegrees, 0);

        float cursor = 0f;
        int idx = 0;
        int safety = 0;
        while (cursor < length && safety < 200)
        {
            safety++;
            var prefab = props[idx % props.Count];
            var footprint = GetPrefabFootprint(prefab);
            float extent = Mathf.Abs(Vector3.Dot(new Vector3(footprint.x, 0, footprint.y), dir)) ;
            if (extent < 0.05f) extent = Mathf.Max(footprint.x, footprint.y);

            float placeAt = cursor + extent * 0.5f;
            if (placeAt > length) break;

            Vector3 pos = start + dir * placeAt;
            SpawnInstance(prefab, pos, rot);

            cursor += extent + spacing;
            idx++;
        }
    }

    void PlaceGrid(List<GameObject> props, Rect area, float topY)
    {
        float cell = 1.6f + spacing;
        int cols = Mathf.Max(1, Mathf.FloorToInt(area.width / cell));
        int rows = Mathf.Max(1, Mathf.FloorToInt(area.height / cell));

        int idx = 0;
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                float x = area.xMin + cell * (c + 0.5f);
                float z = area.yMin + cell * (r + 0.5f);
                var prefab = props[idx % props.Count];
                var rot = Quaternion.Euler(0, extraYawDegrees, 0);
                SpawnInstance(prefab, new Vector3(x, topY, z), rot);
                idx++;
            }
        }
    }

    void PlaceScattered(List<GameObject> props, Rect area, float topY, int count)
    {
        var rng = new System.Random(12345);
        for (int i = 0; i < count; i++)
        {
            float x = area.xMin + (float)rng.NextDouble() * area.width;
            float z = area.yMin + (float)rng.NextDouble() * area.height;
            var prefab = props[i % props.Count];
            var rot = Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0);
            SpawnInstance(prefab, new Vector3(x, topY, z), rot);
        }
    }

    void ClearGenerated()
    {
        if (floorRoot == null) return;
        var toRemove = new List<GameObject>();
        foreach (Transform child in floorRoot)
            if (child.name.StartsWith("[Bar] "))
                toRemove.Add(child.gameObject);
        Undo.SetCurrentGroupName("Clear Bar Layout");
        int group = Undo.GetCurrentGroup();
        foreach (var go in toRemove) Undo.DestroyObjectImmediate(go);
        Undo.CollapseUndoOperations(group);
    }
}
