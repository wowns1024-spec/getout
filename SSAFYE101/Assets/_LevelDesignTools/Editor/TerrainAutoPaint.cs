using UnityEngine;
using UnityEditor;
using System.IO;

// 높이(Height) + 경사(Slope) 기반으로 Terrain을 자동 채색하는 에디터 툴.
// 씬에 있는 "모든" Terrain 타일(비활성/숨김 포함)을 한 번에, 같은 높이 기준으로 처리합니다.
// (타일마다 따로 정규화하면 낮은 언덕도 눈으로 칠해지는 등 타일 간 경계가 어색해지므로,
//  전체 타일을 통틀어 하나의 월드 높이 기준을 먼저 구하고 그 기준으로 모든 타일을 칠합니다.)
public static class TerrainAutoPaint
{
    private const string LayerFolder = "Assets/_LevelDesignTools/TerrainLayers";

    // 필요하면 이 값들을 조절해서 채색 기준을 바꿀 수 있습니다.
    // 눈은 "맵 전체에서 제일 높은 곳 대비 %"가 아니라 절대 높이(미터) 기준입니다.
    // -> 8개 타일 중 어느 것이든, 실제로 이 높이를 넘는 부분은 다 눈이 섞입니다.
    private const float SnowHeightStartMeters = 150f; // 이 높이(m)부터 눈이 섞이기 시작
    private const float SnowHeightFullMeters = 220f;  // 이 높이(m) 이상은 완전한 눈
    private const float RockSlopeStart = 20f;    // 20도부터 바위가 섞이기 시작
    private const float RockSlopeFull = 40f;     // 40도 이상은 완전한 바위

    [MenuItem("Tools/Level Design/Auto Paint Terrain (Height + Slope)")]
    public static void AutoPaint()
    {
        Terrain[] terrains = Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        if (terrains == null || terrains.Length == 0)
        {
            Debug.LogWarning("씬에서 Terrain을 하나도 찾지 못했습니다.");
            return;
        }

        TerrainLayer[] sharedLayers = EnsureSharedLayers();

        // 1단계: 모든 타일을 통틀어 실제 월드 높이 최소/최대값을 먼저 구한다.
        float globalMinWorldH = float.MaxValue;
        float globalMaxWorldH = float.MinValue;

        foreach (Terrain terrain in terrains)
        {
            if (terrain == null || terrain.terrainData == null) continue;
            TerrainData data = terrain.terrainData;

            float[,] heights = data.GetHeights(0, 0, data.heightmapResolution, data.heightmapResolution);
            float baseY = terrain.transform.position.y;
            float tileMinH = float.MaxValue, tileMaxH = float.MinValue;
            foreach (float h in heights)
            {
                float worldH = baseY + h * data.size.y;
                if (worldH < globalMinWorldH) globalMinWorldH = worldH;
                if (worldH > globalMaxWorldH) globalMaxWorldH = worldH;
                if (worldH < tileMinH) tileMinH = worldH;
                if (worldH > tileMaxH) tileMaxH = worldH;
            }
            Debug.Log($"[TerrainAutoPaint] '{terrain.name}' 개별 높이 범위: {tileMinH:F1} ~ {tileMaxH:F1}");
        }

        Debug.Log($"[TerrainAutoPaint] 전체 {terrains.Length}개 타일 기준 월드 높이 범위: {globalMinWorldH:F1} ~ {globalMaxWorldH:F1}");

        // 2단계: 위에서 구한 공통 기준으로 모든 타일을 칠한다.
        int painted = 0;
        foreach (Terrain terrain in terrains)
        {
            if (terrain == null)
            {
                Debug.LogWarning("[TerrainAutoPaint] Terrain 참조가 null이라 건너뜁니다.");
                continue;
            }
            TerrainData data = terrain.terrainData;
            if (data == null)
            {
                Debug.LogWarning($"[TerrainAutoPaint] '{terrain.name}' 은 TerrainData가 연결되어 있지 않아 건너뜁니다.");
                continue;
            }

            // 일부 타일은 이미 (깨진/누락된) TerrainLayer 슬롯이 3개 차 있는 상태라
            // 길이만 보고 건너뛰면 안 됨 -> 항상 공용 레이어로 강제 교체한다.
            data.terrainLayers = sharedLayers;

            if (data.alphamapResolution <= 0)
            {
                Debug.LogWarning($"[TerrainAutoPaint] '{terrain.name}' 의 alphamapResolution이 {data.alphamapResolution} 이라 512로 재설정합니다.");
                data.alphamapResolution = 512;
            }

            Debug.Log($"[TerrainAutoPaint] '{terrain.name}' 처리 시작 - alphamap {data.alphamapWidth}x{data.alphamapHeight}, heightmap {data.heightmapResolution}, layers {data.terrainLayers.Length}");

            try
            {
                PaintOneTerrain(terrain, data, globalMinWorldH, globalMaxWorldH);
                painted++;
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[TerrainAutoPaint] '{terrain.name}' 채색 중 오류 발생, 이 타일은 건너뜁니다: {e.Message}");
            }
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"Terrain 자동 채색 완료: 총 {terrains.Length}개 중 {painted}개 타일 처리 (정상: 눈, 급경사: 바위, 낮고 평평한 곳: 잔디)");
    }

    private static void PaintOneTerrain(Terrain terrain, TerrainData data, float globalMinWorldH, float globalMaxWorldH)
    {
        int alphaW = data.alphamapWidth;
        int alphaH = data.alphamapHeight;
        int layerCount = data.terrainLayers.Length; // 0=Grass, 1=Rock, 2=Snow (뒤에 더 있어도 0으로 둠)

        if (alphaW <= 0 || alphaH <= 0)
        {
            Debug.LogWarning($"[TerrainAutoPaint] '{terrain.name}' alphamap 해상도가 유효하지 않아 건너뜁니다 ({alphaW}x{alphaH}).");
            return;
        }

        float baseY = terrain.transform.position.y;
        bool hasRange = (globalMaxWorldH - globalMinWorldH) > 0.0001f;

        float[,,] alphamaps = new float[alphaH, alphaW, layerCount];

        for (int y = 0; y < alphaH; y++)
        {
            for (int x = 0; x < alphaW; x++)
            {
                float normX = (float)x / Mathf.Max(1, alphaW - 1);
                float normY = (float)y / Mathf.Max(1, alphaH - 1);

                float worldHeight = baseY + terrain.SampleHeight(new Vector3(normX * data.size.x, 0f, normY * data.size.z));

                float steepness = data.GetSteepness(normX, normY); // degrees

                // 절대 높이(m) 기준 - 이 타일의 최고 높이가 낮아도, 실제로 SnowHeightStartMeters를 넘으면 눈이 섞입니다.
                float snowWeight = Mathf.InverseLerp(SnowHeightStartMeters, SnowHeightFullMeters, worldHeight);
                float rockWeight = Mathf.InverseLerp(RockSlopeStart, RockSlopeFull, steepness);

                float grassWeight = Mathf.Clamp01(1f - Mathf.Max(snowWeight, rockWeight));
                float remaining = 1f - grassWeight;

                float snowFinal = 0f, rockFinal = 0f;
                float sum = snowWeight + rockWeight;
                if (sum > 0.0001f)
                {
                    snowFinal = remaining * (snowWeight / sum);
                    rockFinal = remaining * (rockWeight / sum);
                }

                if (layerCount > 0) alphamaps[y, x, 0] = grassWeight;
                if (layerCount > 1) alphamaps[y, x, 1] = rockFinal;
                if (layerCount > 2) alphamaps[y, x, 2] = snowFinal;
            }
        }

        data.SetAlphamaps(0, 0, alphamaps);
        EditorUtility.SetDirty(terrain);
        EditorUtility.SetDirty(data);
    }

    private static TerrainLayer[] EnsureSharedLayers()
    {
        string grassPath = $"{LayerFolder}/Grass_Auto.terrainlayer";
        string rockPath = $"{LayerFolder}/Rock_Auto.terrainlayer";
        string snowPath = $"{LayerFolder}/Snow_Auto.terrainlayer";

        TerrainLayer grass = AssetDatabase.LoadAssetAtPath<TerrainLayer>(grassPath);
        TerrainLayer rock = AssetDatabase.LoadAssetAtPath<TerrainLayer>(rockPath);
        TerrainLayer snow = AssetDatabase.LoadAssetAtPath<TerrainLayer>(snowPath);

        if (grass != null && rock != null && snow != null)
        {
            return new TerrainLayer[] { grass, rock, snow };
        }

        if (!AssetDatabase.IsValidFolder(LayerFolder))
        {
            Directory.CreateDirectory(Path.Combine(Directory.GetCurrentDirectory(), LayerFolder));
            AssetDatabase.Refresh();
        }

        grass = grass != null ? grass : CreateProceduralLayer("Grass_Auto", new Color(0.30f, 0.45f, 0.20f), new Color(0.22f, 0.35f, 0.14f));
        rock = rock != null ? rock : CreateProceduralLayer("Rock_Auto", new Color(0.45f, 0.42f, 0.38f), new Color(0.30f, 0.28f, 0.26f));
        snow = snow != null ? snow : CreateProceduralLayer("Snow_Auto", new Color(0.95f, 0.96f, 1.00f), new Color(0.82f, 0.85f, 0.90f));

        Debug.Log("공용 잔디/바위/눈 Terrain Layer를 생성했습니다 (Assets/_LevelDesignTools/TerrainLayers). 모든 Terrain 타일이 이 레이어를 공유합니다.");

        return new TerrainLayer[] { grass, rock, snow };
    }

    private static TerrainLayer CreateProceduralLayer(string name, Color colorA, Color colorB)
    {
        string texPath = $"{LayerFolder}/{name}.png";
        string fullTexPath = Path.Combine(Directory.GetCurrentDirectory(), texPath);

        Texture2D tex = new Texture2D(256, 256, TextureFormat.RGBA32, true);
        for (int y = 0; y < 256; y++)
        {
            for (int x = 0; x < 256; x++)
            {
                float n = Mathf.PerlinNoise(x * 0.08f, y * 0.08f);
                tex.SetPixel(x, y, Color.Lerp(colorA, colorB, n));
            }
        }
        tex.Apply();
        File.WriteAllBytes(fullTexPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(texPath);

        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(texPath);
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Default;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.mipmapEnabled = true;
            importer.SaveAndReimport();
        }

        string layerPath = $"{LayerFolder}/{name}.terrainlayer";
        TerrainLayer layer = new TerrainLayer();
        layer.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        layer.tileSize = new Vector2(20f, 20f);
        AssetDatabase.CreateAsset(layer, layerPath);
        return layer;
    }
}
