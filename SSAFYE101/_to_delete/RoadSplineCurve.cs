using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using GistLevelDesigner;

namespace LevelDesignTools
{
    public static class RoadSplineCurve
    {
        [MenuItem("Tools/Level Design/1. Merge Selected Meshes")]
        public static void MergeSelectedMeshes()
        {
            var gos = Selection.gameObjects;
            if (gos == null || gos.Length < 2)
            {
                Debug.LogError("[RoadSplineCurve] 합칠 오브젝트를 2개 이상 선택하세요.");
                return;
            }

            var validList = new List<GameObject>();
            foreach (var go in gos)
            {
                var mf = go.GetComponent<MeshFilter>();
                var mr = go.GetComponent<MeshRenderer>();
                if (mf != null && mf.sharedMesh != null && mr != null) validList.Add(go);
            }
            if (validList.Count < 2)
            {
                Debug.LogError("[RoadSplineCurve] MeshFilter/MeshRenderer가 있는 오브젝트가 2개 이상 필요합니다.");
                return;
            }

            GameObject first = validList[0];
            var mergedGO = new GameObject(first.name + " (Merged)");
            mergedGO.transform.SetParent(first.transform.parent, false);
            mergedGO.transform.position = first.transform.position;
            mergedGO.transform.rotation = first.transform.rotation;

            var combines = new List<CombineInstance>();
            var materials = new List<Material>();

            foreach (var go in validList)
            {
                var mf = go.GetComponent<MeshFilter>();
                var mr = go.GetComponent<MeshRenderer>();
                var mesh = mf.sharedMesh;
                var mats = mr.sharedMaterials;

                for (int sm = 0; sm < mesh.subMeshCount; sm++)
                {
                    var ci = new CombineInstance();
                    ci.mesh = mesh;
                    ci.subMeshIndex = sm;
                    ci.transform = mergedGO.transform.worldToLocalMatrix * go.transform.localToWorldMatrix;
                    combines.Add(ci);

                    materials.Add(sm < mats.Length ? mats[sm] : (mats.Length > 0 ? mats[mats.Length - 1] : null));
                }
            }

            Mesh combined = new Mesh();
            combined.name = first.name + "_Merged";
            combined.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            combined.CombineMeshes(combines.ToArray(), false, true);
            combined.RecalculateBounds();

            var newMF = mergedGO.AddComponent<MeshFilter>();
            newMF.sharedMesh = combined;
            var newMR = mergedGO.AddComponent<MeshRenderer>();
            newMR.sharedMaterials = materials.ToArray();

            foreach (var go in validList) go.SetActive(false);

            Selection.activeGameObject = mergedGO;
            EditorUtility.SetDirty(mergedGO);
            Debug.Log("[RoadSplineCurve] " + validList.Count + "개 오브젝트를 '" + mergedGO.name + "' 하나로 병합했습니다 (서브메시/머티리얼 유지). 원본은 비활성화했습니다.");
        }

        [MenuItem("Tools/Level Design/2. Freeze Rotation To Mesh")]
        public static void FreezeRotationToMesh()
        {
            var gos = Selection.gameObjects;
            if (gos == null || gos.Length == 0)
            {
                Debug.LogError("[RoadSplineCurve] 회전을 고정할 오브젝트를 선택하세요.");
                return;
            }

            int fixedCount = 0;
            foreach (var go in gos)
            {
                var mf = go.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;

                Quaternion rot = go.transform.rotation;
                if (Quaternion.Angle(rot, Quaternion.identity) < 0.001f) continue;

                Mesh src = mf.sharedMesh;
                Mesh baked = Object.Instantiate(src);
                baked.name = src.name;

                Vector3[] verts = baked.vertices;
                for (int i = 0; i < verts.Length; i++) verts[i] = rot * verts[i];
                baked.vertices = verts;

                Vector3[] normals = baked.normals;
                if (normals != null && normals.Length == verts.Length)
                {
                    for (int i = 0; i < normals.Length; i++) normals[i] = rot * normals[i];
                    baked.normals = normals;
                }

                Vector4[] tangents = baked.tangents;
                if (tangents != null && tangents.Length == verts.Length)
                {
                    for (int i = 0; i < tangents.Length; i++)
                    {
                        Vector3 t = rot * (Vector3)tangents[i];
                        tangents[i] = new Vector4(t.x, t.y, t.z, tangents[i].w);
                    }
                    baked.tangents = tangents;
                }

                baked.RecalculateBounds();
                mf.sharedMesh = baked;

                var mc = go.GetComponent<MeshCollider>();
                if (mc != null) mc.sharedMesh = baked;

                go.transform.rotation = Quaternion.identity;
                EditorUtility.SetDirty(go);
                fixedCount++;
            }

            Debug.Log("[RoadSplineCurve] " + fixedCount + "개 오브젝트의 회전을 메시에 반영하고 Rotation을 (0,0,0)으로 리셋했습니다.");
        }

        [MenuItem("Tools/Level Design/3. Create Frame Demo (Hole in Rectangle)")]
        public static void CreateFrameDemo()
        {
            float W = 10f, D = 10f;         // 바깥 크기
            float w = 4f, d = 4f;           // 구멍 크기
            float thickness = 0.1f;         // 두께(Y) - 슬라브 얇게
            float basementDepth = 3f;       // 구멍 아래 지하실 바닥까지의 깊이

            var parent = new GameObject("Basement Frame Demo");

            CreateStrip(parent.transform, "Top", W, thickness, (D - d) / 2f, 0f, 0f, (D + d) / 4f);
            CreateStrip(parent.transform, "Bottom", W, thickness, (D - d) / 2f, 0f, 0f, -(D + d) / 4f);
            CreateStrip(parent.transform, "Left", (W - w) / 2f, thickness, d, -(W + w) / 4f, 0f, 0f);
            CreateStrip(parent.transform, "Right", (W - w) / 2f, thickness, d, (W + w) / 4f, 0f, 0f);
            CreateStrip(parent.transform, "Basement Floor", w, thickness, d, 0f, -basementDepth, 0f);

            Selection.activeGameObject = parent;
            EditorUtility.SetDirty(parent);
            Debug.Log("[RoadSplineCurve] 바깥 10x10, 구멍 4x4, 두께 0.1, 지하 바닥 깊이 3 프레임 데모를 생성했습니다. 값들을 참고해서 실제 치수로 바꿔 쓰면 됩니다.");
        }

        private static void CreateStrip(Transform parent, string name, float sizeX, float sizeY, float sizeZ, float posX, float posY, float posZ)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = new Vector3(posX, posY, posZ);
            cube.transform.localScale = new Vector3(sizeX, sizeY, sizeZ);
        }

        // === 5. Terrain 나무(Tree Prototype) 복구 ===
        // - index 0/1의 missing 참조를 prop_tree_A / prop_tree_E 로 재연결
        // - 두 FBX를 감싸는 래퍼 프리팹을 만들고 LOD Group(LOD0 하나)을 추가해서
        //   "must use the Nature/Soft Occlusion shader" 경고도 함께 해소 (셰이더 교체 없이 URP/Lit 그대로 사용)
        private const string TreeA_FBX = "Assets/Asset/BackgroundProp/CartoonTracksPack1/Track1/Meshes/Prefab_Meshes/prop_tree_A.FBX";
        private const string TreeE_FBX = "Assets/Asset/BackgroundProp/CartoonTracksPack1/Track1/Meshes/Prefab_Meshes/prop_tree_E.FBX";
        private const string GeneratedFolder = "Assets/_LevelDesignTools/GeneratedPrefabs";

        [MenuItem("Tools/Level Design/5. Fix Terrain Tree References (Missing + LOD) %#5")]
        public static void FixTerrainTrees()
        {
            if (!AssetDatabase.IsValidFolder(GeneratedFolder))
                AssetDatabase.CreateFolder("Assets/_LevelDesignTools", "GeneratedPrefabs");

            GameObject treeA = CreateTerrainTreePrefab(TreeA_FBX);
            GameObject treeE = CreateTerrainTreePrefab(TreeE_FBX);

            if (treeA == null || treeE == null)
            {
                Debug.LogError("[RoadSplineCurve] 나무 프리팹 생성 실패로 중단합니다.");
                return;
            }

            var terrains = Object.FindObjectsByType<Terrain>(FindObjectsSortMode.None);
            Debug.Log("[RoadSplineCurve] 씬에서 발견한 Terrain 개수: " + terrains.Length);
            int fixedTerrains = 0;
            int fixedSlots = 0;

            foreach (var terrain in terrains)
            {
                var data = terrain.terrainData;
                if (data == null) continue;

                var protos = data.treePrototypes;
                if (protos == null || protos.Length == 0) continue;

                bool changed = false;
                for (int i = 0; i < protos.Length; i++)
                {
                    if (protos[i].prefab == null)
                    {
                        if (i == 0) { protos[i].prefab = treeA; changed = true; fixedSlots++; }
                        else if (i == 1) { protos[i].prefab = treeE; changed = true; fixedSlots++; }
                    }
                }

                if (changed)
                {
                    data.treePrototypes = protos;
                    EditorUtility.SetDirty(data);
                    EditorUtility.SetDirty(terrain);
                    fixedTerrains++;
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[RoadSplineCurve] Terrain " + fixedTerrains + "개, 총 " + fixedSlots + "개의 missing tree 슬롯을 복구했습니다. " +
                "(index0 -> prop_tree_A, index1 -> prop_tree_E, 둘 다 LOD Group 추가된 프리팹으로 교체하여 셰이더 경고도 함께 해소했습니다.)");
        }

        // === 6. PrefabsSources 안의 새 프리팹들을 LD_Objects_Set에 등록 (레벨 디자이너 창에 반영) ===
        [MenuItem("Tools/Level Design/6. Register PrefabsSources Into LD Objects Set")]
        public static void RegisterPrefabsIntoObjectsSet()
        {
            const string setPath = "Assets/GistLevelDesigner/Sample/Sets/LD_Objects_Set.asset";
            const string prefabsFolder = "Assets/GistLevelDesigner/Sample/PrefabsSources";

            var so = AssetDatabase.LoadAssetAtPath<Objects_Set_SO>(setPath);
            if (so == null)
            {
                Debug.LogError("[RoadSplineCurve] LD_Objects_Set을 찾을 수 없습니다: " + setPath);
                return;
            }

            var entryList = new List<ObjectsSetEntry>(so.entries ?? new ObjectsSetEntry[0]);
            var existingPrefabs = new HashSet<GameObject>(
                entryList.Where(e => e.prefab != null).Select(e => e.prefab));

            var guids = AssetDatabase.FindAssets("t:Prefab", new[] { prefabsFolder });
            int added = 0;
            foreach (var guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null || existingPrefabs.Contains(prefab)) continue;

                string entryName = System.IO.Path.GetFileNameWithoutExtension(path);
                entryList.Add(new ObjectsSetEntry { name = entryName, prefab = prefab });
                existingPrefabs.Add(prefab);
                added++;
            }

            so.entries = entryList.ToArray();
            EditorUtility.SetDirty(so);
            AssetDatabase.SaveAssets();
            LD_Window.ScriptableObjectUpdated(so);

            Debug.Log("[RoadSplineCurve] LD_Objects_Set에 프리팹 " + added + "개를 새로 등록했습니다. (전체 " + entryList.Count + "개, 레벨 디자이너 창을 새로고침했습니다)");
        }

        // === 7. [OBSOLETE - already ran once; Main_Set_SO schema changed to WallVariant[] in step 13] ===
        // Originally moved wall_I/L/T/X/cap1/cap2 out of OBJECTS into WALLS's fixed slots.
        // That migration already completed; the single-slot fields it wrote to no longer exist
        // on Main_Set_SO, so this tool is removed rather than kept broken.

        // === 8. PrefabsSources 프리팹들이 쓰는 Built-in 셰이더 머티리얼을 URP로 변환 ===
        [MenuItem("Tools/Level Design/8. Upgrade PrefabsSources Materials To URP")]
        public static void UpgradeMaterialsToURP()
        {
            const string prefabsFolder = "Assets/GistLevelDesigner/Sample/PrefabsSources";

            var upgraders = MaterialUpgrader.FetchAllUpgradersForPipeline(typeof(UniversalRenderPipelineAsset));
            if (upgraders == null || upgraders.Count == 0)
            {
                Debug.LogError("[RoadSplineCurve] URP MaterialUpgrader 목록을 가져오지 못했습니다.");
                return;
            }

            var guids = AssetDatabase.FindAssets("t:Prefab", new[] { prefabsFolder });
            var materials = new HashSet<Material>();
            foreach (var guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) continue;
                var renderers = prefab.GetComponentsInChildren<Renderer>(true);
                foreach (var r in renderers)
                    foreach (var m in r.sharedMaterials)
                        if (m != null) materials.Add(m);
            }

            int upgraded = 0, alreadyURP = 0, failed = 0;
            foreach (var mat in materials)
            {
                if (mat.shader == null) continue;
                if (mat.shader.name.StartsWith("Universal Render Pipeline/"))
                {
                    alreadyURP++;
                    continue;
                }

                string beforeShader = mat.shader.name;
                string message = "";
                bool found = MaterialUpgrader.Upgrade(mat, upgraders, MaterialUpgrader.UpgradeFlags.LogMessageWhenNoUpgraderFound, ref message);
                if (found && mat.shader != null && mat.shader.name.StartsWith("Universal Render Pipeline/"))
                {
                    EditorUtility.SetDirty(mat);
                    upgraded++;
                    Debug.Log("[RoadSplineCurve] 머티리얼 변환: " + mat.name + " (" + beforeShader + " -> " + mat.shader.name + ")");
                }
                else
                {
                    failed++;
                    Debug.LogWarning("[RoadSplineCurve] 머티리얼 변환 실패/대상아님: " + mat.name + " (셰이더: " + beforeShader + ") " + message);
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[RoadSplineCurve] 머티리얼 URP 변환 완료: 변환됨 " + upgraded + "개, 이미 URP " + alreadyURP + "개, 변환 못함 " + failed + "개 (검사한 총 머티리얼 " + materials.Count + "개)");
        }

        // === 9. floor3에 WOOD_Plain 머티리얼(A/B) 각각 적용한 바리에이션을 만들어 Level Designer FLOORS에 등록 ===
        [MenuItem("Tools/Level Design/9. Add Floor3 Wood Plain Variants")]
        public static void AddFloor3WoodPlainVariants()
        {
            const string floor3Path = "Assets/GistLevelDesigner/Sample/PrefabsSources/floor3.prefab";
            const string mainSetPath = "Assets/GistLevelDesigner/Sample/Sets/LD_Main_Set.asset";
            const string materialsFolder = "Assets/Cartoon_Texture_Pack/WOOD/WOOD_Plain/Materials";

            var floor3 = AssetDatabase.LoadAssetAtPath<GameObject>(floor3Path);
            var mainSO = AssetDatabase.LoadAssetAtPath<Main_Set_SO>(mainSetPath);
            if (floor3 == null || mainSO == null)
            {
                Debug.LogError("[RoadSplineCurve] floor3 프리팹 또는 LD_Main_Set을 찾을 수 없습니다.");
                return;
            }

            // floor3가 기존에 등록된 사이즈를 그대로 재사용 (같은 메쉬이므로 그리드 크기도 동일해야 함)
            float floorSize = 1f;
            bool foundSize = false;
            if (mainSO.floors != null)
            {
                foreach (var fe in mainSO.floors)
                {
                    if (fe.floorPrefab == floor3) { floorSize = fe.size; foundSize = true; break; }
                }
            }
            if (!foundSize) Debug.LogWarning("[RoadSplineCurve] floor3가 floors 목록에 없어 기본 size=1을 사용합니다.");

            var matGuids = AssetDatabase.FindAssets("t:Material", new[] { materialsFolder });
            if (matGuids.Length == 0)
            {
                Debug.LogError("[RoadSplineCurve] " + materialsFolder + " 에서 머티리얼을 찾을 수 없습니다.");
                return;
            }

            var upgraders = MaterialUpgrader.FetchAllUpgradersForPipeline(typeof(UniversalRenderPipelineAsset));
            var floorList = new List<FloorEntry>(mainSO.floors ?? new FloorEntry[0]);
            int added = 0;

            foreach (var matGuid in matGuids)
            {
                string matPath = AssetDatabase.GUIDToAssetPath(matGuid);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null) continue;

                // 이 머티리얼도 Built-in 셰이더면 URP로 변환 (안 그러면 새 바리에이션도 핑크로 나옴)
                if (mat.shader != null && !mat.shader.name.StartsWith("Universal Render Pipeline/"))
                {
                    string msg = "";
                    MaterialUpgrader.Upgrade(mat, upgraders, MaterialUpgrader.UpgradeFlags.LogMessageWhenNoUpgraderFound, ref msg);
                    EditorUtility.SetDirty(mat);
                }

                string matName = System.IO.Path.GetFileNameWithoutExtension(matPath);
                string outputPath = "Assets/GistLevelDesigner/Sample/PrefabsSources/floor3_" + matName + ".prefab";

                GameObject instance = null;
                try
                {
                    instance = (GameObject)PrefabUtility.InstantiatePrefab(floor3);
                    instance.name = "floor3_" + matName;
                    var renderer = instance.GetComponent<MeshRenderer>();
                    if (renderer == null)
                    {
                        Debug.LogError("[RoadSplineCurve] floor3에 MeshRenderer가 없습니다.");
                        continue;
                    }
                    var slotCount = renderer.sharedMaterials.Length;
                    var newMats = new Material[slotCount];
                    for (int i = 0; i < slotCount; i++) newMats[i] = mat;
                    renderer.sharedMaterials = newMats;

                    if (AssetDatabase.LoadAssetAtPath<GameObject>(outputPath) != null)
                        AssetDatabase.DeleteAsset(outputPath);

                    GameObject newPrefab = PrefabUtility.SaveAsPrefabAsset(instance, outputPath);
                    if (newPrefab == null)
                    {
                        Debug.LogError("[RoadSplineCurve] SaveAsPrefabAsset 실패: " + outputPath);
                        continue;
                    }

                    bool alreadyInFloors = false;
                    foreach (var fe in floorList)
                        if (fe.floorPrefab == newPrefab) { alreadyInFloors = true; break; }
                    if (!alreadyInFloors)
                    {
                        floorList.Add(new FloorEntry { floorPrefab = newPrefab, size = floorSize });
                        added++;
                    }
                    Debug.Log("[RoadSplineCurve] 바리에이션 생성: " + outputPath);
                }
                finally
                {
                    if (instance != null) Object.DestroyImmediate(instance);
                }
            }

            mainSO.floors = floorList.ToArray();
            EditorUtility.SetDirty(mainSO);
            AssetDatabase.SaveAssets();
            LD_Window.ScriptableObjectUpdated(mainSO);

            Debug.Log("[RoadSplineCurve] floor3 Wood Plain 바리에이션 " + added + "개를 Level Designer FLOORS에 추가했습니다.");
        }

        // === 10. WALLS(wall_I/L/T/X, wall_cap1/2) 높이를 배율만큼 늘림 ===
        private const float WallHeightMultiplier = 1.5f;
        private static readonly string[] WallPrefabPaths = {
            "Assets/GistLevelDesigner/Sample/PrefabsSources/wall_I.prefab",
            "Assets/GistLevelDesigner/Sample/PrefabsSources/wall_L.prefab",
            "Assets/GistLevelDesigner/Sample/PrefabsSources/wall_T.prefab",
            "Assets/GistLevelDesigner/Sample/PrefabsSources/wall_X.prefab",
            "Assets/GistLevelDesigner/Sample/PrefabsSources/wall_cap1.prefab",
            "Assets/GistLevelDesigner/Sample/PrefabsSources/wall_cap2.prefab",
        };

        [MenuItem("Tools/Level Design/10. Increase Wall Height (x2.5)")]
        public static void IncreaseWallHeight()
        {
            int changed = 0;
            foreach (var path in WallPrefabPaths)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                {
                    Debug.LogError("[RoadSplineCurve] 벽 프리팹을 찾을 수 없습니다: " + path);
                    continue;
                }

                using (var editScope = new PrefabUtility.EditPrefabContentsScope(path))
                {
                    var root = editScope.prefabContentsRoot;
                    // 원본 기준 절대값으로 설정 (여러 번 실행해도 계속 곱해지지 않도록).
                    var scale = root.transform.localScale;
                    scale.y = WallHeightMultiplier;
                    root.transform.localScale = scale;
                }
                changed++;
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[RoadSplineCurve] 벽 프리팹 " + changed + "개(wall_I/L/T/X, wall_cap1/2)의 높이를 " + WallHeightMultiplier +
                "배로 늘렸습니다. 가로/세로 폭은 그대로라 기존 배치된 벽들의 그리드 정렬에는 영향이 없습니다. " +
                "이미 씬에 배치된 벽 오브젝트가 있다면 프리팹 원본을 참조하고 있어 자동으로 같이 커집니다.");
        }

        // === 진단용: wall_I 메쉬의 정점 Y분포를 파일로 덤프 (프리팹 스케일이 아니라 실제 메쉬 구조 확인용) ===
        [MenuItem("Tools/Level Design/D1. Dump Wall Mesh Analysis")]
        public static void DumpWallMeshAnalysis()
        {
            string[] names = { "wall_I", "wall_L", "wall_T", "wall_X", "wall_cap1", "wall_cap2" };
            var sb = new System.Text.StringBuilder();
            foreach (var n in names)
            {
                string path = "Assets/GistLevelDesigner/Sample/PrefabsSources/" + n + ".prefab";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) { sb.AppendLine(n + ": prefab not found"); continue; }
                var mf = prefab.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) { sb.AppendLine(n + ": no mesh"); continue; }
                var mesh = mf.sharedMesh;
                var verts = mesh.vertices;
                var bounds = mesh.bounds;
                sb.AppendLine("== " + n + " (mesh: " + mesh.name + ", vertCount=" + verts.Length + ") ==");
                sb.AppendLine("bounds.center=" + bounds.center + " bounds.size=" + bounds.size);

                // Y값별로 정점을 그룹핑 (소수점 3자리 반올림) 하고, 각 그룹의 X/Z 범위도 같이 기록
                var groups = new SortedDictionary<float, List<Vector3>>();
                foreach (var v in verts)
                {
                    float yKey = Mathf.Round(v.y * 1000f) / 1000f;
                    if (!groups.ContainsKey(yKey)) groups[yKey] = new List<Vector3>();
                    groups[yKey].Add(v);
                }
                foreach (var kv in groups)
                {
                    float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
                    foreach (var v in kv.Value)
                    {
                        if (v.x < minX) minX = v.x;
                        if (v.x > maxX) maxX = v.x;
                        if (v.z < minZ) minZ = v.z;
                        if (v.z > maxZ) maxZ = v.z;
                    }
                    sb.AppendLine("  y=" + kv.Key + "  count=" + kv.Value.Count +
                        "  x:[" + minX.ToString("F3") + "," + maxX.ToString("F3") + "]" +
                        "  z:[" + minZ.ToString("F3") + "," + maxZ.ToString("F3") + "]");
                }
                sb.AppendLine();
            }

            string outPath = "Assets/_LevelDesignTools/WallMeshAnalysis.txt";
            System.IO.File.WriteAllText(outPath, sb.ToString());
            AssetDatabase.Refresh();
            Debug.Log("[RoadSplineCurve] 벽 메쉬 분석 결과를 " + outPath + " 에 저장했습니다.");
        }

        // === 11. WALLS 6종의 실제 메쉬 정점에 높이 1.5배를 굽고(bake), Transform 스케일은 (1,1,1)로 되돌림 ===
        private const float WallMeshHeightMultiplier = 1.3f;
        private const string WallMeshOutputFolder = "Assets/_LevelDesignTools/GeneratedMeshes";

        [MenuItem("Tools/Level Design/11. Bake Wall Height Into Mesh (x1.5)")]
        public static void BakeWallHeightIntoMesh()
        {
            if (!AssetDatabase.IsValidFolder(WallMeshOutputFolder))
                AssetDatabase.CreateFolder("Assets/_LevelDesignTools", "GeneratedMeshes");

            int changed = 0;
            foreach (var path in WallPrefabPaths)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                {
                    Debug.LogError("[RoadSplineCurve] 벽 프리팹을 찾을 수 없습니다: " + path);
                    continue;
                }

                string name = System.IO.Path.GetFileNameWithoutExtension(path);
                var newMesh = BuildHeightScaledMesh(name, out bool ok);
                if (!ok) continue;

                using (var editScope = new PrefabUtility.EditPrefabContentsScope(path))
                {
                    var root = editScope.prefabContentsRoot;
                    var mf = root.GetComponent<MeshFilter>();
                    if (mf == null)
                    {
                        Debug.LogError("[RoadSplineCurve] " + name + "에 MeshFilter가 없습니다.");
                        continue;
                    }
                    mf.sharedMesh = newMesh;
                    // 메쉬에 이미 구웠으니 Transform 스케일은 원본(1,1,1)으로 되돌림.
                    root.transform.localScale = Vector3.one;
                }
                changed++;
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[RoadSplineCurve] 벽 프리팹 " + changed + "개의 메쉬 정점에 높이 " + WallMeshHeightMultiplier +
                "배를 직접 구워넣고, Transform Scale은 (1,1,1)로 초기화했습니다.");
        }

        private static Mesh BuildHeightScaledMesh(string wallName, out bool ok)
        {
            ok = false;
            string sourcePath = "Assets/GistLevelDesigner/Sample/PrefabsSources/" + wallName + ".prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
            if (prefab == null) { Debug.LogError("[RoadSplineCurve] " + sourcePath + " 를 찾을 수 없습니다."); return null; }
            var mf = prefab.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) { Debug.LogError("[RoadSplineCurve] " + wallName + "에 메쉬가 없습니다."); return null; }

            var srcMesh = mf.sharedMesh;
            var newMesh = Object.Instantiate(srcMesh);
            newMesh.name = wallName + "_h" + WallMeshHeightMultiplier;

            var verts = newMesh.vertices;
            for (int i = 0; i < verts.Length; i++) verts[i].y *= WallMeshHeightMultiplier;
            newMesh.vertices = verts;
            newMesh.RecalculateBounds();
            // 노멀/탄젠트는 순수 Y축 균일 스케일이라 방향은 바뀌지 않으므로 그대로 재사용, 바운드만 갱신.

            string outPath = WallMeshOutputFolder + "/" + newMesh.name + ".asset";
            if (AssetDatabase.LoadAssetAtPath<Mesh>(outPath) != null) AssetDatabase.DeleteAsset(outPath);
            AssetDatabase.CreateAsset(newMesh, outPath);

            ok = true;
            return AssetDatabase.LoadAssetAtPath<Mesh>(outPath);
        }

        // === 12. WALLS(wall_I/L/T/X/cap1/cap2)를 Cartoon_Texture_Pack/WALLS 의 7개 머티리얼 각각으로
        //         복제한 "스타일 세트"를 만들어, Sets에서 바로 바꿔 끼울 수 있는 Main_Set_SO 7개로 등록 ===
        private static readonly string[] WallPieceNames = { "wall_I", "wall_L", "wall_T", "wall_X", "wall_cap1", "wall_cap2" };
        private const string WallMaterialsFolder = "Assets/Cartoon_Texture_Pack/WALLS";
        private const string WallSetsFolder = "Assets/GistLevelDesigner/Sample/Sets";
        private const string BaseMainSetPath = "Assets/GistLevelDesigner/Sample/Sets/LD_Main_Set.asset";

        [MenuItem("Tools/Level Design/12. Create Wall Material Variant Sets")]
        public static void CreateWallMaterialVariantSets()
        {
            var baseMainSO = AssetDatabase.LoadAssetAtPath<Main_Set_SO>(BaseMainSetPath);
            if (baseMainSO == null)
            {
                Debug.LogError("[RoadSplineCurve] 기준이 되는 LD_Main_Set을 찾을 수 없습니다: " + BaseMainSetPath);
                return;
            }

            var matGuids = AssetDatabase.FindAssets("t:Material", new[] { WallMaterialsFolder });
            if (matGuids.Length == 0)
            {
                Debug.LogError("[RoadSplineCurve] " + WallMaterialsFolder + " 에서 머티리얼을 찾을 수 없습니다.");
                return;
            }

            var upgraders = MaterialUpgrader.FetchAllUpgradersForPipeline(typeof(UniversalRenderPipelineAsset));
            int setsCreated = 0, prefabsCreated = 0;

            foreach (var matGuid in matGuids)
            {
                string matPath = AssetDatabase.GUIDToAssetPath(matGuid);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null) continue;

                if (mat.shader != null && !mat.shader.name.StartsWith("Universal Render Pipeline/"))
                {
                    string msg = "";
                    MaterialUpgrader.Upgrade(mat, upgraders, MaterialUpgrader.UpgradeFlags.LogMessageWhenNoUpgraderFound, ref msg);
                    EditorUtility.SetDirty(mat);
                }

                string matName = System.IO.Path.GetFileNameWithoutExtension(matPath);
                var pieceMap = new Dictionary<string, GameObject>();

                foreach (var pieceName in WallPieceNames)
                {
                    string srcPath = "Assets/GistLevelDesigner/Sample/PrefabsSources/" + pieceName + ".prefab";
                    var srcPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(srcPath);
                    if (srcPrefab == null)
                    {
                        Debug.LogError("[RoadSplineCurve] " + srcPath + " 를 찾을 수 없습니다.");
                        continue;
                    }

                    string outPath = "Assets/GistLevelDesigner/Sample/PrefabsSources/" + pieceName + "_" + matName + ".prefab";
                    GameObject instance = null;
                    try
                    {
                        instance = (GameObject)PrefabUtility.InstantiatePrefab(srcPrefab);
                        instance.name = pieceName + "_" + matName;
                        var renderer = instance.GetComponent<MeshRenderer>();
                        if (renderer == null)
                        {
                            Debug.LogError("[RoadSplineCurve] " + pieceName + "에 MeshRenderer가 없습니다.");
                            continue;
                        }
                        var slotCount = renderer.sharedMaterials.Length;
                        var newMats = new Material[slotCount];
                        for (int i = 0; i < slotCount; i++) newMats[i] = mat;
                        renderer.sharedMaterials = newMats;

                        if (AssetDatabase.LoadAssetAtPath<GameObject>(outPath) != null)
                            AssetDatabase.DeleteAsset(outPath);

                        GameObject newPrefab = PrefabUtility.SaveAsPrefabAsset(instance, outPath);
                        if (newPrefab == null)
                        {
                            Debug.LogError("[RoadSplineCurve] SaveAsPrefabAsset 실패: " + outPath);
                            continue;
                        }
                        pieceMap[pieceName] = newPrefab;
                        prefabsCreated++;
                    }
                    finally
                    {
                        if (instance != null) Object.DestroyImmediate(instance);
                    }
                }

                // [obsolete as of Tool 13] Per-material prefabs above are still created/reused,
                // but packaging them into a separate swappable Main_Set_SO is superseded by
                // Tool 13's single WallVariant[] array on the base Main_Set. Nothing more to do here.
                setsCreated++;
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[RoadSplineCurve] 머티리얼 " + matGuids.Length + "개에 대해 프리팹 " + prefabsCreated +
                "개를 준비했습니다 (누락분 " + (matGuids.Length * WallPieceNames.Length - prefabsCreated) + "개). " +
                "이제 Tool 13(Build Wall Variants Array On Main Set)을 실행해 하나의 Main_Set에 전부 등록하세요.");
        }

        private static GameObject CreateTerrainTreePrefab(string fbxPath)
        {
            AssetDatabase.Refresh();

            string fbxName = System.IO.Path.GetFileNameWithoutExtension(fbxPath);
            string outputPath = GeneratedFolder + "/" + fbxName + "_TerrainTree.prefab";

            // 이미 만들어진 래퍼 프리팹이 있으면 그대로 재사용 (재실행해도 안전하게)
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(outputPath);
            if (existing != null)
            {
                Debug.Log("[RoadSplineCurve] 이미 존재하는 래퍼 프리팹을 재사용합니다: " + outputPath);
                return existing;
            }

            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbx == null)
            {
                Debug.LogError("[RoadSplineCurve] FBX를 찾을 수 없습니다: " + fbxPath);
                return null;
            }

            GameObject instance = null;
            try
            {
                instance = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
                instance.name = fbxName;

                var renderers = instance.GetComponentsInChildren<Renderer>();
                if (renderers.Length == 0)
                {
                    Debug.LogError("[RoadSplineCurve] " + fbxPath + " 안에 Renderer가 없습니다.");
                    return null;
                }

                foreach (var r in renderers)
                {
                    foreach (var mat in r.sharedMaterials)
                    {
                        if (mat != null) mat.enableInstancing = true;
                    }
                }

                var lodGroup = instance.AddComponent<LODGroup>();
                var lod0 = new LOD(0.01f, renderers);
                lodGroup.SetLODs(new LOD[] { lod0 });
                lodGroup.RecalculateBounds();

                if (AssetDatabase.LoadAssetAtPath<GameObject>(outputPath) != null)
                    AssetDatabase.DeleteAsset(outputPath);

                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(instance, outputPath);
                if (prefab == null)
                {
                    Debug.LogError("[RoadSplineCurve] SaveAsPrefabAsset 실패: " + outputPath);
                    return null;
                }

                Debug.Log("[RoadSplineCurve] Terrain용 래퍼 프리팹 생성: " + outputPath + " (LOD Group 추가, GPU Instancing 활성화)");
                return prefab;
            }
            catch (System.Exception e)
            {
                Debug.LogError("[RoadSplineCurve] " + fbxPath + " 프리팹 생성 중 예외: " + e);
                return null;
            }
            finally
            {
                if (instance != null) Object.DestroyImmediate(instance);
            }
        }

        // === 13. WallVariant[] 배열을 만들어 기준 Main_Set(LD_Main_Set)에 등록.
        //         Base + 7개 머티리얼(Tool 12에서 이미 만들어둔 프리팹들)을 한 세트 안에 전부 담아
        //         WALLS 패널에서 모양x머티리얼 조합을 전부 골라 쓸 수 있게 함 ===
        [MenuItem("Tools/Level Design/13. Build Wall Variants Array On Main Set")]
        public static void BuildWallVariantsArray() {
            var mainSO = AssetDatabase.LoadAssetAtPath<Main_Set_SO>(BaseMainSetPath);
            if (mainSO == null) { Debug.LogError("[RoadSplineCurve] LD_Main_Set.asset를 찾을 수 없습니다: " + BaseMainSetPath); return; }

            string piecesDir = "Assets/GistLevelDesigner/Sample/PrefabsSources/";
            var materialSuffixes = new string[] {
                "", "_Wall_Brick_A", "_Wall_Brick_B", "_Wall_Brick_C", "_Wall_Brick_D",
                "_Wall_Stone_A", "_Wall_Stone_B", "_Wall_Stone_C"
            };
            var displayNames = new string[] {
                "Base", "Wall_Brick_A", "Wall_Brick_B", "Wall_Brick_C", "Wall_Brick_D",
                "Wall_Stone_A", "Wall_Stone_B", "Wall_Stone_C"
            };

            var variants = new List<WallVariant>();
            int missing = 0;
            for (int i = 0; i < materialSuffixes.Length; i++) {
                string suffix = materialSuffixes[i];
                GameObject wall_I = AssetDatabase.LoadAssetAtPath<GameObject>(piecesDir + "wall_I" + suffix + ".prefab");
                GameObject wall_L = AssetDatabase.LoadAssetAtPath<GameObject>(piecesDir + "wall_L" + suffix + ".prefab");
                GameObject wall_T = AssetDatabase.LoadAssetAtPath<GameObject>(piecesDir + "wall_T" + suffix + ".prefab");
                GameObject wall_X = AssetDatabase.LoadAssetAtPath<GameObject>(piecesDir + "wall_X" + suffix + ".prefab");
                GameObject wall_cap1 = AssetDatabase.LoadAssetAtPath<GameObject>(piecesDir + "wall_cap1" + suffix + ".prefab");
                GameObject wall_cap2 = AssetDatabase.LoadAssetAtPath<GameObject>(piecesDir + "wall_cap2" + suffix + ".prefab");
                if (wall_I == null) { Debug.LogWarning("[RoadSplineCurve] 프리팹을 찾을 수 없음: " + piecesDir + "wall_I" + suffix + ".prefab"); missing++; }
                if (wall_L == null) { Debug.LogWarning("[RoadSplineCurve] 프리팹을 찾을 수 없음: " + piecesDir + "wall_L" + suffix + ".prefab"); missing++; }
                if (wall_T == null) { Debug.LogWarning("[RoadSplineCurve] 프리팹을 찾을 수 없음: " + piecesDir + "wall_T" + suffix + ".prefab"); missing++; }
                if (wall_X == null) { Debug.LogWarning("[RoadSplineCurve] 프리팹을 찾을 수 없음: " + piecesDir + "wall_X" + suffix + ".prefab"); missing++; }
                if (wall_cap1 == null) { Debug.LogWarning("[RoadSplineCurve] 프리팹을 찾을 수 없음: " + piecesDir + "wall_cap1" + suffix + ".prefab"); missing++; }
                if (wall_cap2 == null) { Debug.LogWarning("[RoadSplineCurve] 프리팹을 찾을 수 없음: " + piecesDir + "wall_cap2" + suffix + ".prefab"); missing++; }

                variants.Add(new WallVariant {
                    variantName = displayNames[i],
                    wall_I = wall_I,
                    wall_L = wall_L,
                    wall_T = wall_T,
                    wall_X = wall_X,
                    wall_cap1 = wall_cap1,
                    wall_cap2 = wall_cap2,
                });
            }

            mainSO.wallVariants = variants.ToArray();
            EditorUtility.SetDirty(mainSO);
            AssetDatabase.SaveAssets();
            Debug.Log("[RoadSplineCurve] Main_Set_SO(" + BaseMainSetPath + ")에 벽 바리에이션 " + variants.Count + "개(누락된 조각 " + missing + "개)를 등록했습니다. WALLS 패널에 전체 " + (variants.Count * 4) + "개 버튼(모양 4종 x 세트 " + variants.Count + "개)이 나타납니다.");
        }

        // === 14. OBJECTS를 지정한 키프 리스트(B_SM, B_BIG, shell, rack, fan, prop_tyre 5종)만 남기고 전부 제거 ===
        [MenuItem("Tools/Level Design/14. Trim OBJECTS To Keep List")]
        public static void TrimObjectsToKeepList() {
            const string objectsSetPath = "Assets/GistLevelDesigner/Sample/Sets/LD_Objects_Set.asset";
            var objSO = AssetDatabase.LoadAssetAtPath<Objects_Set_SO>(objectsSetPath);
            if (objSO == null) { Debug.LogError("[RoadSplineCurve] LD_Objects_Set을 찾을 수 없습니다: " + objectsSetPath); return; }

            var keepGuids = new HashSet<string> {
                "891f549f92101e44f93175761fbb2c72", // B_SM
                "e34b0bd4b81087e4ca1579a7cb852ca7", // B_BIG
                "81ff6a04131981f428b6028f2c275a10", // shell
                "da2ff6588ca33c54cb5b72ae7eea8f83", // rack
                "d62e1cee122b1204a9ac652107964b11", // fan
                "c96005c10ed680c41a5133506284190a", // prop_tyre_1x1_A
                "321a4a3b949d658458d1a83ec552afd0", // prop_tyre_1x1_B
                "56382aa0344aee94a9bb260cbea4ba2d", // prop_tyre_4x1_A
                "40c109bc233a059458cfecc0a51b9b90", // prop_tyre_4x1_B
                "867d636f7aa2cb54c983833bc70722ea", // prop_tyre_4x8
            };

            var entries = objSO.entries ?? new ObjectsSetEntry[0];
            var kept = new List<ObjectsSetEntry>();
            int removed = 0;
            foreach (var e in entries) {
                string guid = "";
                long localId;
                if (e.prefab != null) {
                    AssetDatabase.TryGetGUIDAndLocalFileIdentifier(e.prefab, out guid, out localId);
                }
                if (!string.IsNullOrEmpty(guid) && keepGuids.Contains(guid)) {
                    kept.Add(e);
                } else {
                    removed++;
                }
            }

            objSO.entries = kept.ToArray();
            EditorUtility.SetDirty(objSO);
            AssetDatabase.SaveAssets();
            LD_Window.ScriptableObjectUpdated(objSO);
            Debug.Log("[RoadSplineCurve] OBJECTS에서 " + removed + "개를 제거하고 " + kept.Count + "개(B_SM, B_BIG, shell, rack, fan, prop_tyre 계열 5종)만 남겼습니다.");
        }

        // === 15. 계단(Stair) 범위만큼 Terrain에 구멍 뚫기 ===
        [MenuItem("Tools/Level Design/15. Carve Terrain Hole Under Stairs")]
        public static void CarveTerrainHoleUnderStairs()
        {
            var sb = new System.Text.StringBuilder();
            var stairRoots = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
                .Where(t => t.gameObject.name.StartsWith("Stair"))
                .ToArray();

            sb.AppendLine("Stair-named objects found: " + stairRoots.Length);
            foreach (var root in stairRoots) sb.AppendLine("  - " + root.name + " @ " + root.position + " (children renderers: " + root.GetComponentsInChildren<Renderer>().Length + ")");

            var stairRenderers = stairRoots
                .SelectMany(t => t.GetComponentsInChildren<Renderer>())
                .Distinct()
                .ToArray();

            if (stairRenderers.Length == 0)
            {
                sb.AppendLine("NO RENDERERS FOUND under 'Stair'-named objects.");
                File.WriteAllText("Assets/_LevelDesignTools/Editor/stair_hole_report.txt", sb.ToString());
                AssetDatabase.Refresh();
                Debug.LogWarning("[RoadSplineCurve] 'Stair'로 시작하는 오브젝트 하위에서 Renderer를 찾지 못했습니다.");
                return;
            }

            Bounds combined = stairRenderers[0].bounds;
            foreach (var r in stairRenderers) combined.Encapsulate(r.bounds);

            sb.AppendLine("Stair renderers found: " + stairRenderers.Length);
            foreach (var r in stairRenderers) sb.AppendLine("  - " + r.gameObject.name + " bounds.center=" + r.bounds.center + " size=" + r.bounds.size);
            sb.AppendLine("Combined world bounds: center=" + combined.center + " size=" + combined.size + " min=" + combined.min + " max=" + combined.max);

            var terrains = Terrain.activeTerrains;
            sb.AppendLine("Terrains in scene: " + terrains.Length);

            int carvedCount = 0;
            foreach (var t in terrains)
            {
                Vector3 pos = t.transform.position;
                Vector3 size = t.terrainData.size;
                Vector3 tMin = pos;
                Vector3 tMax = pos + size;
                bool overlaps = combined.min.x < tMax.x && combined.max.x > tMin.x &&
                                combined.min.z < tMax.z && combined.max.z > tMin.z;
                sb.AppendLine("Terrain '" + t.name + "' pos=" + pos + " size=" + size + " holesRes=" + t.terrainData.holesResolution + " overlaps=" + overlaps);

                if (!overlaps) continue;

                float minX = Mathf.Max(combined.min.x, tMin.x);
                float maxX = Mathf.Min(combined.max.x, tMax.x);
                float minZ = Mathf.Max(combined.min.z, tMin.z);
                float maxZ = Mathf.Min(combined.max.z, tMax.z);

                int holesRes = t.terrainData.holesResolution;
                int xStart = Mathf.FloorToInt((minX - tMin.x) / size.x * holesRes);
                int xEnd = Mathf.CeilToInt((maxX - tMin.x) / size.x * holesRes);
                int zStart = Mathf.FloorToInt((minZ - tMin.z) / size.z * holesRes);
                int zEnd = Mathf.CeilToInt((maxZ - tMin.z) / size.z * holesRes);

                xStart = Mathf.Clamp(xStart, 0, holesRes - 1);
                zStart = Mathf.Clamp(zStart, 0, holesRes - 1);
                int w = Mathf.Clamp(xEnd - xStart, 1, holesRes - xStart);
                int h = Mathf.Clamp(zEnd - zStart, 1, holesRes - zStart);

                bool[,] holes = new bool[h, w];
                for (int i = 0; i < h; i++)
                    for (int j = 0; j < w; j++)
                        holes[i, j] = false; // false = hole

                t.terrainData.SetHoles(xStart, zStart, holes);
                EditorUtility.SetDirty(t.terrainData);
                EditorUtility.SetDirty(t);
                carvedCount++;

                sb.AppendLine("  -> Carved hole on '" + t.name + "' holesGrid x=[" + xStart + "," + (xStart + w) + ") z=[" + zStart + "," + (zStart + h) + ")");

                // readback verification
                var readback = t.terrainData.GetHoles(xStart, zStart, w, h);
                int holeTexels = 0, solidTexels = 0;
                for (int i = 0; i < h; i++)
                    for (int j = 0; j < w; j++)
                        if (readback[i, j]) solidTexels++; else holeTexels++;
                sb.AppendLine("  -> Readback: " + holeTexels + " hole texels, " + solidTexels + " solid texels (expected all hole).");

                // check a neighboring untouched texel just outside the carved rect is still solid
                int checkX = Mathf.Clamp(xStart - 3, 0, holesRes - 1);
                int checkZ = Mathf.Clamp(zStart - 3, 0, holesRes - 1);
                var neighbor = t.terrainData.GetHoles(checkX, checkZ, 1, 1);
                sb.AppendLine("  -> Neighbor check at (" + checkX + "," + checkZ + "): solid=" + neighbor[0, 0] + " (expected true, untouched).");
            }

            AssetDatabase.SaveAssets();
            File.WriteAllText("Assets/_LevelDesignTools/Editor/stair_hole_report.txt", sb.ToString());
            AssetDatabase.Refresh();
            Debug.Log("[RoadSplineCurve] 계단 범위(min=" + combined.min + ", max=" + combined.max + ")에 맞춰 Terrain " + carvedCount + "개에 구멍을 뚫었습니다. 자세한 내용은 stair_hole_report.txt 참고.");
        }

        // === 16. 계단 범위에 뚫었던 Terrain 구멍을 원래대로 되돌리기 (Tool 15 되돌리기) ===
        [MenuItem("Tools/Level Design/16. Revert Terrain Hole Under Stairs")]
        public static void RevertTerrainHoleUnderStairs()
        {
            var sb = new System.Text.StringBuilder();
            var stairRoots = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
                .Where(t => t.gameObject.name.StartsWith("Stair"))
                .ToArray();

            var stairRenderers = stairRoots
                .SelectMany(t => t.GetComponentsInChildren<Renderer>())
                .Distinct()
                .ToArray();

            if (stairRenderers.Length == 0)
            {
                sb.AppendLine("NO RENDERERS FOUND under 'Stair'-named objects. Nothing to revert.");
                File.WriteAllText("Assets/_LevelDesignTools/Editor/stair_hole_revert_report.txt", sb.ToString());
                AssetDatabase.Refresh();
                Debug.LogWarning("[RoadSplineCurve] 'Stair'로 시작하는 오브젝트를 찾지 못해 되돌릴 수 없습니다.");
                return;
            }

            Bounds combined = stairRenderers[0].bounds;
            foreach (var r in stairRenderers) combined.Encapsulate(r.bounds);

            var terrains = Terrain.activeTerrains;
            int revertedCount = 0;
            foreach (var t in terrains)
            {
                Vector3 pos = t.transform.position;
                Vector3 size = t.terrainData.size;
                Vector3 tMin = pos;
                Vector3 tMax = pos + size;
                bool overlaps = combined.min.x < tMax.x && combined.max.x > tMin.x &&
                                combined.min.z < tMax.z && combined.max.z > tMin.z;
                if (!overlaps) continue;

                float minX = Mathf.Max(combined.min.x, tMin.x);
                float maxX = Mathf.Min(combined.max.x, tMax.x);
                float minZ = Mathf.Max(combined.min.z, tMin.z);
                float maxZ = Mathf.Min(combined.max.z, tMax.z);

                int holesRes = t.terrainData.holesResolution;
                int xStart = Mathf.FloorToInt((minX - tMin.x) / size.x * holesRes);
                int xEnd = Mathf.CeilToInt((maxX - tMin.x) / size.x * holesRes);
                int zStart = Mathf.FloorToInt((minZ - tMin.z) / size.z * holesRes);
                int zEnd = Mathf.CeilToInt((maxZ - tMin.z) / size.z * holesRes);

                xStart = Mathf.Clamp(xStart, 0, holesRes - 1);
                zStart = Mathf.Clamp(zStart, 0, holesRes - 1);
                int w = Mathf.Clamp(xEnd - xStart, 1, holesRes - xStart);
                int h = Mathf.Clamp(zEnd - zStart, 1, holesRes - zStart);

                bool[,] holes = new bool[h, w];
                for (int i = 0; i < h; i++)
                    for (int j = 0; j < w; j++)
                        holes[i, j] = true; // true = solid (no hole) -> revert

                t.terrainData.SetHoles(xStart, zStart, holes);
                EditorUtility.SetDirty(t.terrainData);
                EditorUtility.SetDirty(t);
                revertedCount++;

                var readback = t.terrainData.GetHoles(xStart, zStart, w, h);
                int solidTexels = 0;
                for (int i = 0; i < h; i++)
                    for (int j = 0; j < w; j++)
                        if (readback[i, j]) solidTexels++;
                sb.AppendLine("Reverted terrain '" + t.name + "' holesGrid x=[" + xStart + "," + (xStart + w) + ") z=[" + zStart + "," + (zStart + h) + ") -> solidTexels=" + solidTexels + "/" + (w * h) + " (expected all solid).");
            }

            AssetDatabase.SaveAssets();
            File.WriteAllText("Assets/_LevelDesignTools/Editor/stair_hole_revert_report.txt", sb.ToString());
            AssetDatabase.Refresh();
            Debug.Log("[RoadSplineCurve] Terrain " + revertedCount + "개의 계단 구멍을 원래대로 되돌렸습니다 (구멍 제거, 지형 복구). 자세한 내용은 stair_hole_revert_report.txt 참고.");
        }

        // === 17. 모든 Terrain에 현재 구멍이 있는지 스캔 (디버그용) ===
        [MenuItem("Tools/Level Design/17. Scan All Terrains For Holes (Debug)")]
        public static void ScanAllTerrainHoles()
        {
            var sb = new System.Text.StringBuilder();
            var terrains = Terrain.activeTerrains;
            sb.AppendLine("Terrains: " + terrains.Length);
            foreach (var t in terrains)
            {
                var td = t.terrainData;
                int res = td.holesResolution;
                bool[,] holes = td.GetHoles(0, 0, res, res);
                int holeCount = 0;
                int minX = int.MaxValue, maxX = int.MinValue, minZ = int.MaxValue, maxZ = int.MinValue;
                for (int z = 0; z < res; z++)
                {
                    for (int x = 0; x < res; x++)
                    {
                        if (!holes[z, x])
                        {
                            holeCount++;
                            if (x < minX) minX = x;
                            if (x > maxX) maxX = x;
                            if (z < minZ) minZ = z;
                            if (z > maxZ) maxZ = z;
                        }
                    }
                }
                if (holeCount > 0)
                {
                    sb.AppendLine("Terrain '" + t.name + "' pos=" + t.transform.position + " HAS HOLES: count=" + holeCount + " texelRect x=[" + minX + "," + maxX + "] z=[" + minZ + "," + maxZ + "]");
                }
                else
                {
                    sb.AppendLine("Terrain '" + t.name + "' pos=" + t.transform.position + " no holes.");
                }
            }
            File.WriteAllText("Assets/_LevelDesignTools/Editor/terrain_hole_scan_report.txt", sb.ToString());
            AssetDatabase.Refresh();
            Debug.Log("[RoadSplineCurve] 전체 Terrain 구멍 스캔 완료. terrain_hole_scan_report.txt 참고.");
        }

        // === 공용 헬퍼: 폴더의 프리팹을 OBJECTS에 등록 + 폴더의 머티리얼을 URP로 변환 ===
        private static void AddFolderToObjectsWithURP(string folderPath, string reportFileName, string logPrefix)
        {
            const string objectsSetPath = "Assets/GistLevelDesigner/Sample/Sets/LD_Objects_Set.asset";
            var sb = new System.Text.StringBuilder();

            // Step 1: materials to URP first
            var upgraders = MaterialUpgrader.FetchAllUpgradersForPipeline(typeof(UniversalRenderPipelineAsset));
            int matUpgraded = 0, matAlreadyURP = 0, matFailed = 0, matChecked = 0;
            if (upgraders == null || upgraders.Count == 0)
            {
                sb.AppendLine("WARNING: URP MaterialUpgrader 목록을 가져오지 못했습니다. 머티리얼 변환을 건너뜁니다.");
            }
            else
            {
                var matGuids = AssetDatabase.FindAssets("t:Material", new[] { folderPath });
                matChecked = matGuids.Length;
                foreach (var guid in matGuids)
                {
                    var mat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                    if (mat == null || mat.shader == null) continue;
                    if (mat.shader.name.StartsWith("Universal Render Pipeline/")) { matAlreadyURP++; continue; }

                    string beforeShader = mat.shader.name;
                    string message = "";
                    bool found = MaterialUpgrader.Upgrade(mat, upgraders, MaterialUpgrader.UpgradeFlags.LogMessageWhenNoUpgraderFound, ref message);
                    if (found && mat.shader != null && mat.shader.name.StartsWith("Universal Render Pipeline/"))
                    {
                        EditorUtility.SetDirty(mat);
                        matUpgraded++;
                        sb.AppendLine("Material upgraded: " + mat.name + " (" + beforeShader + " -> " + mat.shader.name + ")");
                    }
                    else
                    {
                        matFailed++;
                        sb.AppendLine("Material FAILED: " + mat.name + " (shader: " + beforeShader + ") " + message);
                    }
                }
                AssetDatabase.SaveAssets();
            }

            // Step 2: register prefabs into OBJECTS
            var objSO = AssetDatabase.LoadAssetAtPath<Objects_Set_SO>(objectsSetPath);
            if (objSO == null) { Debug.LogError("[RoadSplineCurve] LD_Objects_Set을 찾을 수 없습니다: " + objectsSetPath); return; }

            var existingGuids = new HashSet<string>();
            var entries = new List<ObjectsSetEntry>(objSO.entries ?? new ObjectsSetEntry[0]);
            foreach (var e in entries)
            {
                if (e.prefab == null) continue;
                string g; long lid;
                if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(e.prefab, out g, out lid)) existingGuids.Add(g);
            }

            var prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { folderPath });
            int added = 0, skippedDupe = 0, skippedLoadFail = 0;
            foreach (var guid in prefabGuids)
            {
                if (existingGuids.Contains(guid)) { skippedDupe++; continue; }
                string assetPath = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
                if (prefab == null) { skippedLoadFail++; sb.AppendLine("LOAD FAIL: " + assetPath); continue; }

                entries.Add(new ObjectsSetEntry { name = prefab.name, prefab = prefab });
                existingGuids.Add(guid);
                added++;
                sb.AppendLine("Prefab added: " + prefab.name + " (" + assetPath + ")");
            }

            objSO.entries = entries.ToArray();
            EditorUtility.SetDirty(objSO);
            AssetDatabase.SaveAssets();
            LD_Window.ScriptableObjectUpdated(objSO);

            File.WriteAllText("Assets/_LevelDesignTools/Editor/" + reportFileName, sb.ToString());
            AssetDatabase.Refresh();
            Debug.Log("[RoadSplineCurve] " + logPrefix + ": 머티리얼 변환됨 " + matUpgraded + "개(이미URP " + matAlreadyURP + ", 실패 " + matFailed + ", 총검사 " + matChecked + ") / 프리팹 OBJECTS 등록 " + added + "개(중복 " + skippedDupe + ", 로드실패 " + skippedLoadFail + "). 현재 OBJECTS 총 " + entries.Count + "개.");
        }

        // === 18. Low Poly Instruments 폴더 재작업 (프리팹 등록 + 머티리얼 URP) ===
        [MenuItem("Tools/Level Design/18. Add Low Poly Instruments To OBJECTS (+URP Materials)")]
        public static void AddLowPolyInstrumentsToObjectsRedo()
        {
            AddFolderToObjectsWithURP("Assets/Asset/BackgroundProp/Low Poly Instruments", "add_instruments_report.txt", "Low Poly Instruments");
        }

        // === 19. Playground Low Poly 폴더 재작업 (프리팹 등록 + 머티리얼 URP) ===
        [MenuItem("Tools/Level Design/19. Add Playground Low Poly To OBJECTS (+URP Materials)")]
        public static void AddPlaygroundLowPolyToObjectsRedo()
        {
            AddFolderToObjectsWithURP("Assets/Asset/BackgroundProp/Playground Low Poly", "add_playground_report.txt", "Playground Low Poly");
        }
    }

    public class BasementRoomWindow : EditorWindow
    {
        static float width = 10f;
        static float depth = 10f;
        static float wallThickness = 0.3f;
        static float wallHeight = 3f;
        static float floorThickness = 0.2f;

        [MenuItem("Tools/Level Design/4. Basement Room Generator (Resizable)")]
        public static void ShowWindow()
        {
            GetWindow<BasementRoomWindow>("Basement Room");
        }

        void OnGUI()
        {
            GUILayout.Label("방 크기 (바닥 기준)", EditorStyles.boldLabel);
            width = EditorGUILayout.FloatField("Width (X)", width);
            depth = EditorGUILayout.FloatField("Depth (Z)", depth);
            GUILayout.Space(8);
            GUILayout.Label("벽 / 바닥 두께 (고정값, Scale로 늘리지 않음)", EditorStyles.boldLabel);
            wallThickness = EditorGUILayout.FloatField("Wall Thickness", wallThickness);
            wallHeight = EditorGUILayout.FloatField("Wall Height", wallHeight);
            floorThickness = EditorGUILayout.FloatField("Floor Thickness", floorThickness);
            GUILayout.Space(12);

            if (GUILayout.Button("Generate / Regenerate", GUILayout.Height(30)))
            {
                Generate();
            }
        }

        static void Generate()
        {
            string rootName = "Basement Room (Generated)";
            var old = GameObject.Find(rootName);
            if (old != null) Object.DestroyImmediate(old);

            var parent = new GameObject(rootName);

            MakeBox(parent.transform, "Floor", width, floorThickness, depth, 0f, -floorThickness / 2f, 0f);

            float wy = wallHeight / 2f;
            MakeBox(parent.transform, "Wall North", width, wallHeight, wallThickness, 0f, wy, depth / 2f - wallThickness / 2f);
            MakeBox(parent.transform, "Wall South", width, wallHeight, wallThickness, 0f, wy, -(depth / 2f - wallThickness / 2f));
            float innerDepth = depth - 2f * wallThickness;
            MakeBox(parent.transform, "Wall East", wallThickness, wallHeight, innerDepth, width / 2f - wallThickness / 2f, wy, 0f);
            MakeBox(parent.transform, "Wall West", wallThickness, wallHeight, innerDepth, -(width / 2f - wallThickness / 2f), wy, 0f);

            Selection.activeGameObject = parent;
            EditorUtility.SetDirty(parent);
            Debug.Log("[RoadSplineCurve] 지하실 기초를 생성했습니다 (Width=" + width + ", Depth=" + depth + "). 크기를 바꾸려면 이 창에서 값만 수정하고 다시 Generate 하세요 - 벽 두께는 항상 고정됩니다. 기존 merge된 오브젝트와 이름이 달라 겹치지 않으니, 확인 후 기존 것은 직접 지우면 됩니다.");
        }

        static void MakeBox(Transform parent, string name, float sizeX, float sizeY, float sizeZ, float posX, float posY, float posZ)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = new Vector3(posX, posY, posZ);
            cube.transform.localScale = new Vector3(sizeX, sizeY, sizeZ);
        }

    }
}
