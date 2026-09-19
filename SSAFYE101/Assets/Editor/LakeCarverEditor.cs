using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(LakeCarver))]
public class LakeCarverEditor : Editor
{
    private class Snapshot
    {
        public Terrain terrain;
        public float[,] heights;
        public float terrainPosY;
    }

    // Instance-ID keyed so it survives across separate button clicks in the same
    // editor session, but is intentionally NOT persisted (lost on domain reload) -
    // this is a scratch/session-only "before carve" backup, not scene data.
    private static readonly Dictionary<int, Snapshot> Snapshots = new Dictionary<int, Snapshot>();

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        LakeCarver marker = (LakeCarver)target;

        EditorGUILayout.Space();
        if (GUILayout.Button("Carve Lake Here"))
        {
            CarveLake(marker);
        }
        if (GUILayout.Button("Remove Lake (지형 원상복구)"))
        {
            RemoveLake(marker);
        }

        EditorGUILayout.Space();
        EditorGUILayout.HelpBox("스크립트를 재컴파일하면 위의 복구 데이터가 사라집니다. 그럴 땐 아래 버튼으로 이 터레인 조각 전체를 완전 평탄(높이 0, Y=0)하게 강제 리셋하세요. (이 지형이 원래 완전히 평평했던 경우에만 사용하세요!)", MessageType.Warning);
        if (GUILayout.Button("Force Flatten This Terrain (완전 평탄화, Y=0)"))
        {
            if (EditorUtility.DisplayDialog("완전 평탄화",
                "이 마커 아래에 있는 터레인 조각 전체를 높이 0, 위치 Y=0으로 강제 리셋합니다.\n이 터레인에 다른 지형 조각(경사 등)이 있었다면 그것도 같이 사라집니다.\n계속할까요?",
                "계속", "취소"))
            {
                ForceFlatten(marker);
            }
        }
    }

    private static void CarveLake(LakeCarver marker)
    {
        Vector3 center = marker.transform.position;

        Terrain terrain = FindTerrainUnder(center);
        if (terrain == null)
        {
            Debug.LogError("이 위치 아래에 Terrain을 못 찾았습니다.");
            return;
        }

        TerrainData data = terrain.terrainData;
        Vector3 terrainPos = terrain.transform.position;

        float neededHeightRange = marker.depth * 4f;
        if (data.size.y < neededHeightRange)
        {
            float oldRange = data.size.y;
            Undo.RegisterCompleteObjectUndo(data, "Increase Terrain Height Range");
            Vector3 sz = data.size;
            data.size = new Vector3(sz.x, Mathf.Max(neededHeightRange, 50f), sz.z);
            Debug.LogWarning($"터레인 '{terrain.name}'의 높이 범위(size.y)가 {oldRange:F2}라서 depth를 실제로 반영할 수 없었습니다. {data.size.y:F1}로 늘렸습니다.");
        }

        int res = data.heightmapResolution;

        // Snapshot the tile's current state ONCE per marker, before the first carve,
        // so "Remove Lake" can always restore the true original regardless of how
        // many times Carve is re-pressed with different shapes/sizes afterward.
        int markerId = marker.GetInstanceID();
        if (!Snapshots.ContainsKey(markerId))
        {
            Snapshots[markerId] = new Snapshot
            {
                terrain = terrain,
                heights = data.GetHeights(0, 0, res, res),
                terrainPosY = terrainPos.y
            };
        }

        float normX = (center.x - terrainPos.x) / data.size.x;
        float normZ = (center.z - terrainPos.z) / data.size.z;

        int centerHX = Mathf.RoundToInt(normX * (res - 1));
        int centerHZ = Mathf.RoundToInt(normZ * (res - 1));

        float halfXInHeightmap, halfZInHeightmap;
        if (marker.shape == LakeShape.Circle)
        {
            float radiusInHeightmapX = marker.radius / data.size.x * (res - 1);
            float radiusInHeightmapZ = marker.radius / data.size.z * (res - 1);
            halfXInHeightmap = radiusInHeightmapX;
            halfZInHeightmap = radiusInHeightmapZ;
        }
        else
        {
            halfXInHeightmap = (marker.sizeX * 0.5f) / data.size.x * (res - 1);
            halfZInHeightmap = (marker.sizeZ * 0.5f) / data.size.z * (res - 1);
        }

        int marginX = Mathf.CeilToInt(halfXInHeightmap) + 2;
        int marginZ = Mathf.CeilToInt(halfZInHeightmap) + 2;
        int xBase = Mathf.Clamp(centerHX - marginX, 0, res - 1);
        int zBase = Mathf.Clamp(centerHZ - marginZ, 0, res - 1);
        int xEnd = Mathf.Clamp(centerHX + marginX, 0, res - 1);
        int zEnd = Mathf.Clamp(centerHZ + marginZ, 0, res - 1);

        if (xEnd <= xBase || zEnd <= zBase)
        {
            Debug.LogError("계산된 영역이 비어 있습니다 (크기가 너무 작거나 위치가 터레인 경계 밖일 수 있음).");
            return;
        }

        float depthNorm = marker.depth / data.size.y;

        // Terrain heights can't go below normalized 0. If the ground here is already
        // sitting at (or near) that floor, there's no room to carve downward. Fix: lift
        // the WHOLE tile's heightmap up by depthNorm and move the tile's own transform
        // down by the same world-space depth - net zero everywhere except where we then
        // carve the local depression back down into the newly-created headroom.
        // (Always re-read from the ORIGINAL snapshot so repeated clicks don't keep
        // compounding the raise.)
        float[,] fullHeights = (float[,])Snapshots[markerId].heights.Clone();
        float originalBaseHeightNorm = fullHeights[centerHZ, centerHX];

        for (int z = 0; z < res; z++)
        {
            for (int x = 0; x < res; x++)
            {
                fullHeights[z, x] += depthNorm;
            }
        }

        float raisedBaseHeightNorm = originalBaseHeightNorm + depthNorm;

        for (int z = zBase; z <= zEnd; z++)
        {
            for (int x = xBase; x <= xEnd; x++)
            {
                float t;
                if (marker.shape == LakeShape.Circle)
                {
                    float dx = x - centerHX;
                    float dz = z - centerHZ;
                    float dist = Mathf.Sqrt(dx * dx + dz * dz);
                    float radiusInHeightmap = Mathf.Max(halfXInHeightmap, halfZInHeightmap);
                    t = Mathf.Clamp01(dist / radiusInHeightmap);
                }
                else
                {
                    // Chebyshev-ish (max-norm) distance gives a rectangular footprint.
                    float tx = Mathf.Abs(x - centerHX) / Mathf.Max(halfXInHeightmap, 0.0001f);
                    float tz = Mathf.Abs(z - centerHZ) / Mathf.Max(halfZInHeightmap, 0.0001f);
                    t = Mathf.Clamp01(Mathf.Max(tx, tz));
                }

                // smooth falloff: 1 at center, 0 at/after the edge
                float falloff = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - (1f - marker.edgeSoftness)) / Mathf.Max(marker.edgeSoftness, 0.0001f)));
                if (t >= 1f) falloff = 0f;

                fullHeights[z, x] = Mathf.Max(0f, raisedBaseHeightNorm - depthNorm * falloff);
            }
        }

        Undo.RegisterCompleteObjectUndo(data, "Carve Lake");
        Undo.RegisterCompleteObjectUndo(terrain.transform, "Carve Lake (shift terrain)");
        data.SetHeights(0, 0, fullHeights);
        terrain.transform.position = new Vector3(terrainPos.x, Snapshots[markerId].terrainPosY - marker.depth, terrainPos.z);
        data.SyncHeightmap();
        EditorUtility.SetDirty(terrain);
        EditorUtility.SetDirty(data);

        float basinWorldY = Snapshots[markerId].terrainPosY + originalBaseHeightNorm * data.size.y - marker.depth;
        float waterSurfaceY = basinWorldY + marker.depth * 0.55f; // roughly "half full" looking level

        CreateWaterPlane(marker, center, waterSurfaceY);

        Debug.Log($"호수 완성: terrain={terrain.name}, shape={marker.shape}, terrainPos.y {Snapshots[markerId].terrainPosY:F2} -> {terrain.transform.position.y:F2}, " +
                  $"중심 ({center.x:F1}, {center.z:F1}), 수면 높이 Y={waterSurfaceY:F2}");
    }

    private static void RemoveLake(LakeCarver marker)
    {
        int markerId = marker.GetInstanceID();
        if (!Snapshots.TryGetValue(markerId, out Snapshot snap))
        {
            Debug.LogWarning("복구할 스냅샷이 없습니다 (이 마커로 Carve Lake Here를 먼저 눌러야 스냅샷이 생깁니다). 스크립트를 재컴파일했다면 스냅샷이 사라졌을 수 있어요 - 그 경우 Ctrl+Z로 되돌려주세요.");
            return;
        }

        Terrain terrain = snap.terrain;
        if (terrain == null)
        {
            Debug.LogError("스냅샷에 저장된 Terrain을 찾을 수 없습니다 (삭제/재생성된 것으로 보임).");
            return;
        }

        Undo.RegisterCompleteObjectUndo(terrain.terrainData, "Remove Lake");
        Undo.RegisterCompleteObjectUndo(terrain.transform, "Remove Lake (restore terrain position)");
        terrain.terrainData.SetHeights(0, 0, snap.heights);
        Vector3 pos = terrain.transform.position;
        terrain.transform.position = new Vector3(pos.x, snap.terrainPosY, pos.z);
        terrain.terrainData.SyncHeightmap();
        EditorUtility.SetDirty(terrain);
        EditorUtility.SetDirty(terrain.terrainData);

        GameObject water = GameObject.Find(marker.gameObject.name + "_Water");
        if (water != null)
        {
            Undo.DestroyObjectImmediate(water);
        }

        Snapshots.Remove(markerId);
        Debug.Log($"호수 제거 완료: terrain={terrain.name} 원래 상태로 복구했습니다.");
    }

    private static void ForceFlatten(LakeCarver marker)
    {
        Terrain terrain = FindTerrainUnder(marker.transform.position);
        if (terrain == null)
        {
            Debug.LogError("이 위치 아래에 Terrain을 못 찾았습니다.");
            return;
        }

        TerrainData data = terrain.terrainData;
        int res = data.heightmapResolution;

        Undo.RegisterCompleteObjectUndo(data, "Force Flatten Terrain");
        Undo.RegisterCompleteObjectUndo(terrain.transform, "Force Flatten Terrain (reset position)");

        float[,] flat = new float[res, res];
        data.SetHeights(0, 0, flat);
        Vector3 pos = terrain.transform.position;
        terrain.transform.position = new Vector3(pos.x, 0f, pos.z);
        data.SyncHeightmap();
        EditorUtility.SetDirty(terrain);
        EditorUtility.SetDirty(data);

        GameObject water = GameObject.Find(marker.gameObject.name + "_Water");
        if (water != null)
        {
            Undo.DestroyObjectImmediate(water);
        }

        Snapshots.Remove(marker.GetInstanceID());
        Debug.Log($"완전 평탄화 완료: terrain={terrain.name}, position.y=0, 전체 높이=0으로 리셋했습니다.");
    }

    private static Terrain FindTerrainUnder(Vector3 worldPos)
    {
        Terrain[] terrains = Terrain.activeTerrains;
        foreach (Terrain t in terrains)
        {
            Vector3 p = t.transform.position;
            Vector3 size = t.terrainData.size;
            if (worldPos.x >= p.x && worldPos.x <= p.x + size.x &&
                worldPos.z >= p.z && worldPos.z <= p.z + size.z)
            {
                return t;
            }
        }
        return null;
    }

    private const string ShaderName = "Custom/SimpleWaterURP";
    private const string MaterialName = "Water Material Sample";
    private const string ResourcesFolder = "Assets/Resources";
    private const string MaterialAssetPath = ResourcesFolder + "/" + MaterialName + ".mat";

    private static void CreateWaterPlane(LakeCarver marker, Vector3 center, float waterY)
    {
        GameObject existing = GameObject.Find(marker.gameObject.name + "_Water");
        if (existing != null)
        {
            Undo.DestroyObjectImmediate(existing);
        }

        GameObject water = GameObject.CreatePrimitive(PrimitiveType.Plane);
        water.name = marker.gameObject.name + "_Water";
        Undo.RegisterCreatedObjectUndo(water, "Create Lake Water");

        // Unity's builtin Plane primitive is 10x10 world units at scale 1.
        float scaleX, scaleZ;
        if (marker.shape == LakeShape.Circle)
        {
            scaleX = (marker.radius * 2f) / 10f;
            scaleZ = scaleX;
        }
        else
        {
            scaleX = marker.sizeX / 10f;
            scaleZ = marker.sizeZ / 10f;
        }

        water.transform.position = new Vector3(center.x, waterY, center.z);
        water.transform.rotation = marker.shape == LakeShape.Rectangle ? marker.transform.rotation : Quaternion.identity;
        water.transform.localScale = new Vector3(scaleX, 1f, scaleZ);

        Collider col = water.GetComponent<Collider>();
        if (col != null)
        {
            Object.DestroyImmediate(col);
        }

        Renderer renderer = water.GetComponent<Renderer>();
        if (renderer != null)
        {
            Material mat = new Material(GetOrCreateWaterMaterial());
            mat.name = water.name + " Material";
            renderer.sharedMaterial = mat;
        }
    }

    private static Material GetOrCreateWaterMaterial()
    {
        Material existing = Resources.Load<Material>(MaterialName);
        if (existing != null)
        {
            return existing;
        }

        Shader shader = Shader.Find(ShaderName);
        if (shader == null)
        {
            Debug.LogError($"Simple Water: 셰이더 \"{ShaderName}\"를 못 찾았습니다.");
            return new Material(Shader.Find("Universal Render Pipeline/Lit"));
        }

        if (!AssetDatabase.IsValidFolder(ResourcesFolder))
        {
            AssetDatabase.CreateFolder("Assets", "Resources");
        }

        Material mat = new Material(shader) { name = MaterialName };
        mat.SetFloat("_WaveSpeed", 1.0f);
        mat.SetFloat("_WaveStrength", 0.15f);
        mat.SetFloat("_WaveScale", 1.0f);
        mat.SetColor("_ShallowColor", new Color(0.42f, 0.75f, 0.75f, 0.55f));
        mat.SetColor("_DeepColor", new Color(0.02f, 0.18f, 0.32f, 0.95f));
        mat.SetFloat("_WaterDepth", 3.0f);
        mat.SetFloat("_NormalTiling", 1.0f);
        mat.SetFloat("_NormalStrength", 0.5f);
        mat.SetFloat("_NormalSpeed", 0.1f);
        mat.SetFloat("_FresnelPower", 3.0f);
        mat.SetFloat("_ReflectionStrength", 0.6f);
        mat.SetColor("_FoamColor", Color.white);
        mat.SetFloat("_FoamDistance", 0.4f);
        mat.SetFloat("_FoamTiling", 1.0f);
        mat.SetFloat("_FoamSpeed", 0.1f);
        mat.SetColor("_SpecularColor", Color.white);
        mat.SetFloat("_Smoothness", 128.0f);
        mat.SetFloat("_SpecularStrength", 1.0f);
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;

        AssetDatabase.CreateAsset(mat, MaterialAssetPath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        return mat;
    }
}
