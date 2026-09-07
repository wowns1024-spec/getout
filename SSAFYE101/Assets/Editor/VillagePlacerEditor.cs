using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(VillagePlacer))]
public class VillagePlacerEditor : Editor
{
    // Palmov Island / Low Poly Cartoon Houses - guids pulled directly from each
    // FBX's .meta file, grouped so the placer can weight residential houses
    // heavily and sprinkle in shops/civic buildings for variety.
    private static readonly string[] ResidentialGuids =
    {
        "724185f1918824dd3a7e5209f3dc7d55", // house_big_1
        "31bb7ce1fa9274ad0a1a97d4adf14123", // house_big_2
        "515159da3ee2a4cd8bd987519dbcb057", // house_big_3
        "38aadea5c90e94107ae35dbe04059b8d", // house_big_4
        "0d4a86a2b431f4ab8a31faf5e751e42e", // house_small_1
        "a089161b667be45a592599ab3a9456aa", // house_small_2
        "6b45e5e15e1f0444e870ffbd8c2f54b8", // house_small_3
        "5972ec9a2dade4d73a1f9be7dd3b32ef", // house_small_4
    };

    private static readonly string[] ShopGuids =
    {
        "e15e330d874e44fc6a4fd0f6d593659f", // barbershop
        "965f9c56859064aaea3f1b470d7345c9", // burger_cafe_house
        "5042be60f2b9b418ebe12b2415f38028", // cafe_donuts_house
        "e7761529158fb4f9ea83e00119c4d79a", // cafe_house
        "eec83a95050684e9bba7cd6151119f3b", // clothing_store_house
        "458fe5c62b75b472f86ba76f09b36795", // fireworks_shop_house
        "bd7d25e4712be400696934621e482a01", // flower_shop_house
        "7bf04167acca441688ffadd071383aaa", // hot_dog_cafe_house
        "cfbae14f5296e4b4084a2e7686c5376f", // pizzeria_house
        "bf1190cb88d9c430db03dac1e44ed3cd", // supermarket_house
    };

    private static readonly string[] CivicGuids =
    {
        "f4ba34152dc254d73a953644760898d0", // city_hall_house
        "1e3fef9ae3c5f4023ba9ae62001dd0fa", // fire_station_house
        "7e24ee5ddfb364ed19b46154686b7e7e", // hospital_house
        "12a0f0fc33ed246a688920985105e0d4", // police_station_house
    };

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        VillagePlacer placer = (VillagePlacer)target;

        EditorGUILayout.Space();
        if (GUILayout.Button("Place Village"))
        {
            PlaceVillage(placer);
        }
        if (GUILayout.Button("Clear Village"))
        {
            ClearVillage(placer);
        }
    }

    private static void PlaceVillage(VillagePlacer placer)
    {
        Transform root = placer.transform;
        int waypointCount = root.childCount;

        List<Transform> waypoints = new List<Transform>();
        for (int i = 0; i < root.childCount; i++)
        {
            Transform child = root.GetChild(i);
            if (child.name != "Buildings")
            {
                waypoints.Add(child);
            }
        }

        if (waypoints.Count < 2)
        {
            Debug.LogError("경로점(자식 오브젝트)이 최소 2개 필요합니다. 도로를 따라 빈 오브젝트를 몇 개 만들어서 이 마커의 자식으로 넣고 위치를 옮겨주세요.");
            return;
        }

        List<GameObject> pool = BuildWeightedPool();

        Transform buildingsRoot = root.Find("Buildings");
        if (buildingsRoot == null)
        {
            GameObject go = new GameObject("Buildings");
            Undo.RegisterCreatedObjectUndo(go, "Place Village");
            go.transform.SetParent(root, false);
            buildingsRoot = go.transform;
        }

        Random.InitState(placer.seed);

        float totalLength = 0f;
        for (int i = 0; i < waypoints.Count - 1; i++)
        {
            totalLength += Vector3.Distance(waypoints[i].position, waypoints[i + 1].position);
        }

        int placedCount = 0;
        float traveled = 0f;
        int segIndex = 0;
        float segTraveled = 0f;
        float segLength = Vector3.Distance(waypoints[0].position, waypoints[1].position);

        while (traveled < totalLength)
        {
            while (segIndex < waypoints.Count - 2 && segTraveled >= segLength)
            {
                segIndex++;
                segTraveled = 0f;
                segLength = Vector3.Distance(waypoints[segIndex].position, waypoints[segIndex + 1].position);
            }

            Vector3 a = waypoints[segIndex].position;
            Vector3 b = waypoints[segIndex + 1].position;
            float segT = segLength > 0.0001f ? Mathf.Clamp01(segTraveled / segLength) : 0f;
            Vector3 point = Vector3.Lerp(a, b, segT);

            Vector3 tangent = (b - a);
            tangent.y = 0f;
            if (tangent.sqrMagnitude < 0.0001f) tangent = Vector3.forward;
            tangent.Normalize();
            Vector3 perp = new Vector3(-tangent.z, 0f, tangent.x);

            int sides = placer.bothSides ? 2 : 1;
            for (int s = 0; s < sides; s++)
            {
                float sideSign = s == 0 ? 1f : -1f;

                if (Random.value < placer.skipChance)
                {
                    continue;
                }

                GameObject prefab = pool[Random.Range(0, pool.Count)];
                if (prefab == null) continue;

                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, buildingsRoot);
                Undo.RegisterCreatedObjectUndo(instance, "Place Village");

                Vector3 offsetDir = perp * sideSign;
                Vector3 facingDir = -offsetDir; // face back toward the road

                float jitter = Random.Range(-placer.rotationJitterDegrees, placer.rotationJitterDegrees);
                Quaternion rot = Quaternion.LookRotation(facingDir, Vector3.up) * Quaternion.Euler(0f, jitter, 0f);

                float scale = Random.Range(placer.scaleMin, placer.scaleMax);

                instance.transform.position = point + offsetDir * placer.roadOffset;
                instance.transform.rotation = rot;
                instance.transform.localScale = Vector3.one * scale;

                // Push the building out further so its near edge (not its pivot)
                // sits roughly at roadOffset from the path, instead of overlapping it.
                Renderer[] renderers = instance.GetComponentsInChildren<Renderer>();
                if (renderers.Length > 0)
                {
                    Bounds bounds = renderers[0].bounds;
                    for (int r = 1; r < renderers.Length; r++) bounds.Encapsulate(renderers[r].bounds);
                    float depthAlongOffset = Mathf.Abs(Vector3.Dot(bounds.extents, offsetDir)) * 2f;
                    instance.transform.position += offsetDir * (depthAlongOffset * 0.5f);
                }

                SnapToTerrain(instance.transform);

                placedCount++;
            }

            traveled += placer.spacing;
            segTraveled += placer.spacing;
        }

        EditorUtility.SetDirty(buildingsRoot.gameObject);
        Debug.Log($"마을 배치 완료: 건물 {placedCount}개, 경로점 {waypoints.Count}개, 총 경로 길이 {totalLength:F1}");
    }

    private static void SnapToTerrain(Transform t)
    {
        Vector3 pos = t.position;
        Vector3 rayOrigin = new Vector3(pos.x, pos.y + 500f, pos.z);
        RaycastHit[] hits = Physics.RaycastAll(rayOrigin, Vector3.down, 4000f);
        float bestY = float.NegativeInfinity;
        bool found = false;
        foreach (RaycastHit h in hits)
        {
            if (h.collider is TerrainCollider && h.point.y > bestY)
            {
                bestY = h.point.y;
                found = true;
            }
        }
        if (found)
        {
            t.position = new Vector3(pos.x, bestY, pos.z);
        }
    }

    private static List<GameObject> BuildWeightedPool()
    {
        List<GameObject> pool = new List<GameObject>();
        AddLoaded(pool, ResidentialGuids, 3); // most common
        AddLoaded(pool, ShopGuids, 1);
        AddLoaded(pool, CivicGuids, 1);
        return pool;
    }

    private static void AddLoaded(List<GameObject> pool, string[] guids, int weight)
    {
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(path))
            {
                Debug.LogWarning($"guid {guid} 에 해당하는 에셋을 찾을 수 없습니다 (파일이 이동/삭제되었을 수 있음).");
                continue;
            }
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null)
            {
                Debug.LogWarning($"경로 {path} 에서 GameObject를 로드할 수 없습니다.");
                continue;
            }
            for (int i = 0; i < weight; i++)
            {
                pool.Add(asset);
            }
        }
    }

    private static void ClearVillage(VillagePlacer placer)
    {
        Transform buildingsRoot = placer.transform.Find("Buildings");
        if (buildingsRoot == null)
        {
            Debug.LogWarning("지울 마을이 없습니다 (Buildings 자식이 없음).");
            return;
        }
        Undo.DestroyObjectImmediate(buildingsRoot.gameObject);
        Debug.Log("마을을 지웠습니다.");
    }
}
