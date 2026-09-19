using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using GistLevelDesigner;

namespace LevelDesignTools {
    public static class HouseKitImport {

        [MenuItem("Tools/Level Design/Import Modular House Collection")]
        public static void Run() {
            const string folder = "Assets/Asset/BackgroundProp/modular_house_collection";
            const string objectsSetPath = "Assets/GistLevelDesigner/Sample/Sets/LD_Objects_Set.asset";
            const string mainSetPath = "Assets/GistLevelDesigner/Sample/Sets/LD_Main_Set.asset";
            const string prefabsSourcesFolder = "Assets/GistLevelDesigner/Sample/PrefabsSources";

            var sb = new StringBuilder();

            // ---------- Step 0: collect all model assets in the folder ----------
            var allGuids = AssetDatabase.FindAssets("t:GameObject", new[] { folder });
            var baseNameToPath = new Dictionary<string, string>();
            foreach (var guid in allGuids) {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var baseName = Path.GetFileNameWithoutExtension(path);
                baseNameToPath[baseName] = path;
            }
            sb.AppendLine("모델 에셋 총 " + baseNameToPath.Count + "개 발견.");

            // ---------- Step 1: upgrade every embedded material in the folder to URP ----------
            var upgraders = MaterialUpgrader.FetchAllUpgradersForPipeline(typeof(UniversalRenderPipelineAsset));
            int matUpgraded = 0, matAlreadyURP = 0, matFailed = 0, matChecked = 0;
            foreach (var kvp in baseNameToPath) {
                var subAssets = AssetDatabase.LoadAllAssetsAtPath(kvp.Value);
                foreach (var obj in subAssets) {
                    if (!(obj is Material mat) || mat.shader == null) continue;
                    matChecked++;
                    if (mat.shader.name.StartsWith("Universal Render Pipeline/")) { matAlreadyURP++; continue; }
                    string beforeShader = mat.shader.name;
                    string message = "";
                    bool found = upgraders != null && MaterialUpgrader.Upgrade(mat, upgraders, MaterialUpgrader.UpgradeFlags.LogMessageWhenNoUpgraderFound, ref message);
                    if (found && mat.shader != null && mat.shader.name.StartsWith("Universal Render Pipeline/")) {
                        EditorUtility.SetDirty(mat);
                        matUpgraded++;
                        sb.AppendLine("Material upgraded: " + mat.name + " (" + beforeShader + " -> " + mat.shader.name + ")");
                    } else {
                        matFailed++;
                        sb.AppendLine("Material FAILED: " + mat.name + " (shader: " + beforeShader + ") " + message);
                    }
                }
            }
            AssetDatabase.SaveAssets();
            sb.AppendLine("머티리얼: 검사 " + matChecked + ", 변환 " + matUpgraded + ", 이미URP " + matAlreadyURP + ", 실패 " + matFailed);

            // ---------- Step 2: build the 4 stacked house-wall prefabs + resolve Door/Doorway ----------
            var shapeDefs = new (string shapeName, string baseName, string mainName, string topName)[] {
                ("Straight",     "Structure_Wall_Straight_Base",     "Structure_Wall_Straight_Main",     "Structure_Wall_Straight_Top"),
                ("Curved_Small", "Structure_Wall_Curved_Small_Base", "Structure_Wall_Curved_Small_Main", "Structure_Wall_Curved_Small_Top"),
                ("Curved_Large", "Structure_Wall_Curved_Large_Base", "Structure_Wall_Curved_Large_Main", "Structure_Wall_Curved_Large_Top"),
                ("Inner_Joint",  "Structure_Wall_Inner_Joint_Base",  "Structure_Wall_Inner_Joint_Main",  "Structure_Wall_Inner_Joint_Top"),
                ("Door",         null,                               "Structure_Wall_Door",              null),
                ("Doorway",      null,                               "Structure_Wall_Doorway",           null),
            };
            var wallShapeConsumed = new HashSet<string>(); // base names consumed by the wall-shape pipeline

            var wallShapeEntries = new List<ObjectsSetEntry>();
            foreach (var (shapeName, baseName, mainName, topName) in shapeDefs) {
                GameObject basePrefab = ResolvePrefab(baseNameToPath, baseName, wallShapeConsumed);
                GameObject mainPrefab = ResolvePrefab(baseNameToPath, mainName, wallShapeConsumed);
                GameObject topPrefab = ResolvePrefab(baseNameToPath, topName, wallShapeConsumed);

                GameObject finalPrefab;
                if (basePrefab == null && topPrefab == null) {
                    // Door / Doorway: single-piece, use the imported model directly, no new prefab needed
                    finalPrefab = mainPrefab;
                    if (finalPrefab == null) { sb.AppendLine("SKIP shape " + shapeName + ": main part not found"); continue; }
                } else {
                    string outPath = prefabsSourcesFolder + "/HouseWall_" + shapeName + ".prefab";
                    finalPrefab = BuildStackedPrefab(shapeName, basePrefab, mainPrefab, topPrefab, outPath);
                    sb.AppendLine("Stacked prefab created: " + outPath + " (Base=" + (basePrefab != null) + ", Main=" + (mainPrefab != null) + ", Top=" + (topPrefab != null) + ")");
                }

                wallShapeEntries.Add(new ObjectsSetEntry { name = "House Wall - " + shapeName.Replace("_", " "), prefab = finalPrefab });
            }

            var mainSO = AssetDatabase.LoadAssetAtPath<Main_Set_SO>(mainSetPath);
            if (mainSO == null) {
                Debug.LogError("[HouseKitImport] Main_Set_SO를 찾을 수 없습니다: " + mainSetPath);
                return;
            }
            mainSO.wallShapeEntries = wallShapeEntries.ToArray();
            sb.AppendLine("WALLS(wallShapeEntries)에 " + wallShapeEntries.Count + "개 등록.");

            // ---------- Step 3: floors - register Structure_Floor ----------
            const string floorBaseName = "Structure_Floor";
            var floorList = new List<FloorEntry>(mainSO.floors ?? new FloorEntry[0]);
            if (baseNameToPath.TryGetValue(floorBaseName, out var floorPath)) {
                var floorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(floorPath);
                if (floorPrefab != null) {
                    float size = MeasureFootprintSize(floorPrefab);
                    floorList.Add(new FloorEntry { floorPrefab = floorPrefab, size = size });
                    sb.AppendLine("Floor added: " + floorPrefab.name + " (size=" + size + ")");
                }
            } else {
                sb.AppendLine("SKIP floor: " + floorBaseName + " not found");
            }
            mainSO.floors = floorList.ToArray();

            EditorUtility.SetDirty(mainSO);
            AssetDatabase.SaveAssets();

            // ---------- Step 4: everything else -> OBJECTS ----------
            var objSO = AssetDatabase.LoadAssetAtPath<Objects_Set_SO>(objectsSetPath);
            if (objSO == null) {
                Debug.LogError("[HouseKitImport] Objects_Set_SO를 찾을 수 없습니다: " + objectsSetPath);
                return;
            }
            var existingGuids = new HashSet<string>();
            var objEntries = new List<ObjectsSetEntry>(objSO.entries ?? new ObjectsSetEntry[0]);
            foreach (var e in objEntries) {
                if (e.prefab == null) continue;
                if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(e.prefab, out string g, out long lid)) existingGuids.Add(g);
            }

            int added = 0, skippedDupe = 0;
            foreach (var kvp in baseNameToPath) {
                if (kvp.Key == floorBaseName) continue;
                if (wallShapeConsumed.Contains(kvp.Key)) continue;
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(kvp.Value);
                if (prefab == null) continue;
                if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(prefab, out string guid, out long localId)) continue;
                if (existingGuids.Contains(guid)) { skippedDupe++; continue; }
                objEntries.Add(new ObjectsSetEntry { name = prefab.name, prefab = prefab });
                existingGuids.Add(guid);
                added++;
            }
            objSO.entries = objEntries.ToArray();
            EditorUtility.SetDirty(objSO);
            AssetDatabase.SaveAssets();

            sb.AppendLine("OBJECTS에 " + added + "개 등록 (중복 " + skippedDupe + "). OBJECTS 총 " + objEntries.Count + "개.");

            LD_Window.ScriptableObjectUpdated(mainSO);
            LD_Window.ScriptableObjectUpdated(objSO);

            File.WriteAllText("Assets/_LevelDesignTools/Editor/house_kit_import_report.txt", sb.ToString());
            AssetDatabase.Refresh();
            Debug.Log("[HouseKitImport] 완료. WALLS " + wallShapeEntries.Count + "개, FLOORS +" + (baseNameToPath.ContainsKey(floorBaseName) ? 1 : 0) + ", OBJECTS +" + added + "개(중복 " + skippedDupe + "). 리포트: house_kit_import_report.txt");
        }

        private static GameObject ResolvePrefab(Dictionary<string, string> map, string baseName, HashSet<string> consumed) {
            if (string.IsNullOrEmpty(baseName)) return null;
            if (!map.TryGetValue(baseName, out var path)) return null;
            consumed.Add(baseName);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        // Stacks Base/Main/Top parts bottom-to-top (regardless of each part's own pivot) and saves as a new prefab asset.
        private static GameObject BuildStackedPrefab(string shapeName, GameObject basePrefab, GameObject mainPrefab, GameObject topPrefab, string outputPath) {
            var root = new GameObject("HouseWall_" + shapeName);
            float currentTopY = 0f;

            void PlacePart(GameObject partPrefab) {
                if (partPrefab == null) return;
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(partPrefab, root.transform);
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;
                var renderers = inst.GetComponentsInChildren<Renderer>();
                if (renderers.Length == 0) return;
                Bounds b = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
                float localMinY = b.min.y; // root is at world origin with identity rotation/scale, so world == local here
                inst.transform.localPosition = new Vector3(0f, currentTopY - localMinY, 0f);
                currentTopY += b.size.y;
            }

            PlacePart(basePrefab);
            PlacePart(mainPrefab);
            PlacePart(topPrefab);

            var dir = Path.GetDirectoryName(outputPath);
            if (!AssetDatabase.IsValidFolder(dir)) Directory.CreateDirectory(dir);
            var saved = PrefabUtility.SaveAsPrefabAsset(root, outputPath);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static float MeasureFootprintSize(GameObject prefab) {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            var renderers = inst.GetComponentsInChildren<Renderer>();
            float result = 1f;
            if (renderers.Length > 0) {
                Bounds b = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
                result = Mathf.Max(b.size.x, b.size.z);
                result = Mathf.Round(result);
                if (result <= 0f) result = 1f;
            }
            Object.DestroyImmediate(inst);
            return result;
        }
    }
}
