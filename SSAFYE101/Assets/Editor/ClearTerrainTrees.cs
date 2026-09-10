using UnityEditor;
using UnityEngine;

// main 브랜치에서 이미 적용된 "터레인 나무 전부 삭제" 작업을 이 브랜치에도 동일하게 반영하기 위한 툴.
// prop_tree_A/E_TerrainTree 래퍼 프리팹의 원본 FBX가 소실되어 계속 임포트 에러를 내던 문제를
// 나무 인스턴스/프로토타입을 통째로 비워서 근본적으로 해결한다.
public static class ClearTerrainTrees
{
    [MenuItem("Tools/Clear All Terrain Trees (main 반영)")]
    private static void Clear()
    {
        Terrain[] terrains = Terrain.activeTerrains;
        int totalTreesRemoved = 0;
        int terrainsTouched = 0;

        foreach (Terrain t in terrains)
        {
            TerrainData data = t.terrainData;
            if (data == null) continue;

            int treeCount = data.treeInstanceCount;
            int protoCount = data.treePrototypes.Length;

            if (treeCount == 0 && protoCount == 0) continue;

            Undo.RegisterCompleteObjectUndo(data, "Clear Terrain Trees");
            data.SetTreeInstances(new TreeInstance[0], true);
            data.treePrototypes = new TreePrototype[0];
            data.RefreshPrototypes();

            EditorUtility.SetDirty(data);
            EditorUtility.SetDirty(t);

            totalTreesRemoved += treeCount;
            terrainsTouched++;

            Debug.Log($"[ClearTerrainTrees] {t.name}: 나무 {treeCount}그루, 프로토타입 {protoCount}개 제거");
        }

        Debug.Log($"[ClearTerrainTrees] 완료: 터레인 {terrainsTouched}개, 총 나무 {totalTreesRemoved}그루 제거");
    }
}
