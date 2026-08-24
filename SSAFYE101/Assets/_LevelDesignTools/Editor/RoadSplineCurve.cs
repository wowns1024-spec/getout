using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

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
    }
}
