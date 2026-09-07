using UnityEngine;
using System;

namespace GistLevelDesigner {
    public class Main_Set_SO : ScriptableObject {
        public float         wallLength = 1f;
        public WallVariant[] wallVariants;
        public ObjectsSetEntry[] wallShapeEntries; // house-kit style wall shapes (simple placeable prefab per shape, shown in WALLS panel)
        public FloorEntry[]  floors;
        
        public void OnValidate() {
            if (floors != null) {
                for (int i = 0; i < floors.Length; i++) {
                    if (floors[i].size <= 0f) floors[i].size = 1f;
                }
            }
            LD_Window.ScriptableObjectUpdated(this);
        }
        
        // Resolves which material variant a placed wall GameObject belongs to,
        // by matching its name against each variant's piece prefab names
        // (names are assigned from the source prefab's name at instantiation time).
        // Falls back to the first variant ("Base") if no match is found.
        public WallVariant? ResolveVariantForInstance(GameObject instance) {
            if (wallVariants == null || instance == null) return null;
            string n = instance.name;
            for (int i = 0; i < wallVariants.Length; i++) {
                var v = wallVariants[i];
                if ((v.wall_I != null && v.wall_I.name == n) ||
                    (v.wall_L != null && v.wall_L.name == n) ||
                    (v.wall_T != null && v.wall_T.name == n) ||
                    (v.wall_X != null && v.wall_X.name == n)) {
                    return v;
                }
            }
            return wallVariants.Length > 0 ? wallVariants[0] : (WallVariant?)null;
        }
    }
    [Serializable]
    public struct FloorEntry {
        public GameObject floorPrefab;
        public float      size;
    }
    [Serializable]
    public struct WallVariant {
        public string     variantName;
        public GameObject wall_I;
        public GameObject wall_L;
        public GameObject wall_T;
        public GameObject wall_X;
        public GameObject wall_cap1;
        public GameObject wall_cap2;
    }
}
