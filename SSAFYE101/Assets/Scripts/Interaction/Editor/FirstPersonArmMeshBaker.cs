using System.Collections.Generic;
using System.Text;
using Unity.Collections;
using UnityEditor;
using UnityEngine;

namespace GetOut.Interaction.Editor
{
    // 1인칭 팔 메시를 굽는 도구 — 아바타 메시에서 <b>팔 뼈에 실린 정점만</b> 남긴 메시를 만들어 에셋으로 저장한다.
    //
    // <b>왜 굽는가.</b> 1인칭에서 내 팔을 보이게 하려면 팔만 그리는 렌더러가 있어야 하는데, 이 프로젝트
    // 아바타는 파츠마다 SkinnedMeshRenderer 가 따로 있으면서도 <b>팔이 Body 안에 몸통·다리와 같이</b>
    // 들어 있다. 렌더러를 골라 켜는 것으로는 팔만 남길 수 없다. 그래서 메시 자체를 잘라 둔다.
    //
    //   Body  Costumes  Ears  Face_Accessories  Faces  Glasses  Gloves
    //   Hairstyle  Hat  Outfit  Outwear  Pants  Shoes  Shorts  Socks   ← 파츠마다 렌더러
    //   Skeleton                                                        ← 본은 하나를 공유
    //
    // <b>뼈 배열은 손대지 않는다.</b> 정점만 걸러 내고 bones·bindposes 는 원본 그대로 둔다. 그래야 구운
    // 메시를 아바타의 <b>실제 팔 뼈</b>에 그대로 물릴 수 있고(런타임에 bones 를 복사해 꽂는다), 애니메이션을
    // 따로 만들 필요 없이 휘두름·손목 스냅이 그대로 실린다. 안 쓰는 뼈가 배열에 남는 값은 그보다 싸다.
    //
    // <b>커스터마이징도 같이 구워야 한다.</b> 소매가 있는 의상 파츠(Outfit·Outwear)와 장갑(Gloves)도
    // 팔을 덮으므로, 팔 정점이 있는 파츠는 전부 굽는다. 파츠 교체가 팔 리그에도 그대로 가야 하기 때문이다.
    public sealed class FirstPersonArmMeshBaker : EditorWindow
    {
        [SerializeField] private GameObject _sourcePrefab;
        // 의상 변형이 들어 있는 폴더 — 상점에서 살 수 있는 것까지 한 번에 굽는다.
        [SerializeField] private string _variantFolder = "Assets/Asset/Character/Cute_Characters/Meshes";
        [SerializeField] private bool _includeVariants = true;
        // <b>Resources 아래에 둔다.</b> 이 메시를 쓰는 런타임 뷰는 아바타에 <b>런타임에 붙는</b> 컴포넌트라
        // (Player 소유 프리팹을 안 건드리려고) 인스펙터로 참조를 꽂을 자리가 없다. 이름으로 찾는 길이
        // Resources 뿐이다 — UI 파츠가 이미 같은 방식을 쓴다(Assets/UI/Resources).
        public const string DefaultOutputFolder = "Assets/Resources/FirstPersonArms";

        [SerializeField] private string _outputFolder = DefaultOutputFolder;
        [SerializeField] private float _armWeightThreshold = 0.5f;
        // <b>어디서부터 팔로 볼 것인가.</b> 1인칭에서는 팔꿈치 아래만 쓴다 — 위팔부터 구우면 리그를
        // 어디에 놓아도 어깨가 화면에 들어온다(실측 2026-09-16: "뭔 어깨를 보여주노"). 3인칭 참고용으로
        // 통째로 굽고 싶을 때만 위팔·어깨를 고른다.
        public enum ArmStart
        {
            LowerArm,   // 팔꿈치 아래 — 1인칭 기본
            UpperArm,
            Shoulder,
        }

        [SerializeField] private ArmStart _armStart = ArmStart.LowerArm;
        [SerializeField] private bool _keepPartialTriangles;

        private Vector2 _scroll;
        private string _report = string.Empty;

        [MenuItem("GetOut/Interaction/1인칭 팔 메시 굽기")]
        public static void Open()
        {
            GetWindow<FirstPersonArmMeshBaker>(true, "1인칭 팔 메시 굽기").minSize = new Vector2(460f, 420f);
        }

        private void OnGUI()
        {
            EditorGUILayout.HelpBox(
                "아바타 모델의 파츠마다, 팔 뼈에 실린 정점만 남긴 메시를 구워 에셋으로 저장한다.\n"
                + "뼈 배열과 바인드포즈는 원본 그대로 두므로 런타임에 아바타의 실제 팔 뼈에 그대로 물린다.",
                MessageType.Info);

            _sourcePrefab = (GameObject)EditorGUILayout.ObjectField(
                "아바타 모델", _sourcePrefab, typeof(GameObject), false);
            _outputFolder = EditorGUILayout.TextField("저장 폴더", _outputFolder);
            _includeVariants = EditorGUILayout.Toggle(
                new GUIContent("의상 변형까지", "상점에서 살 수 있는 변형 메시도 전부 굽는다"), _includeVariants);
            using (new EditorGUI.DisabledScope(!_includeVariants))
            {
                _variantFolder = EditorGUILayout.TextField("변형 폴더", _variantFolder);
            }

            EditorGUILayout.Space();
            _armWeightThreshold = EditorGUILayout.Slider(
                new GUIContent("팔 가중치 문턱", "이 값 이상이 팔 뼈에 실린 정점만 남긴다"),
                _armWeightThreshold, 0.05f, 0.95f);
            _armStart = (ArmStart)EditorGUILayout.EnumPopup(
                new GUIContent("시작 뼈", "1인칭은 팔꿈치 아래(LowerArm)만 쓴다 — 위팔부터면 어깨가 화면에 들어온다"),
                _armStart);
            _keepPartialTriangles = EditorGUILayout.Toggle(
                new GUIContent("걸친 삼각형도 남김", "세 점 중 하나만 팔이어도 남긴다 — 경계가 넓어지는 대신 너덜해진다"),
                _keepPartialTriangles);

            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(_sourcePrefab == null))
            {
                if (GUILayout.Button("굽기", GUILayout.Height(30f)))
                {
                    _report = Bake(_sourcePrefab, _outputFolder, _armWeightThreshold,
                        _armStart, _keepPartialTriangles,
                        _includeVariants ? _variantFolder : null);
                }
            }

            if (string.IsNullOrEmpty(_report))
            {
                return;
            }
            EditorGUILayout.Space();
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            EditorGUILayout.TextArea(_report, GUILayout.ExpandHeight(true));
            EditorGUILayout.EndScrollView();
        }

        // --- 굽기 ---

        private static string Bake(GameObject sourcePrefab, string outputFolder, float threshold,
            ArmStart armStart, bool keepPartialTriangles, string variantFolder = null)
        {
            StringBuilder report = new StringBuilder();
            GameObject instance = null;
            ModelImporter importer = null;
            bool restoreReadable = false;
            try
            {
                // 메시를 읽으려면 Read/Write 가 켜져 있어야 한다. 꺼져 있으면 잠깐 켜고 굽고 되돌린다 —
                // 이 도구 때문에 남의 임포트 설정이 바뀌어 있으면 안 된다.
                string sourcePath = AssetDatabase.GetAssetPath(sourcePrefab);
                importer = AssetImporter.GetAtPath(sourcePath) as ModelImporter;
                if (importer != null && !importer.isReadable)
                {
                    importer.isReadable = true;
                    importer.SaveAndReimport();
                    restoreReadable = true;
                    report.AppendLine($"Read/Write 를 잠시 켰다 — {sourcePath}");
                }

                instance = (GameObject)PrefabUtility.InstantiatePrefab(sourcePrefab);
                if (instance == null)
                {
                    return "모델을 인스턴스화하지 못했다";
                }

                if (!TryCollectArmBones(instance, armStart, out HashSet<Transform> armBones, out string how))
                {
                    return "팔 뼈를 찾지 못했다 — 휴머노이드 매핑도 이름 규칙도 안 맞는다";
                }
                report.AppendLine($"팔 뼈 {armBones.Count}개 ({how})");
                report.AppendLine();

                if (!AssetDatabase.IsValidFolder(outputFolder))
                {
                    CreateFolderPath(outputFolder);
                }

                SkinnedMeshRenderer[] renderers = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                int baked = 0;
                foreach (SkinnedMeshRenderer renderer in renderers)
                {
                    Mesh source = renderer.sharedMesh;
                    if (source == null)
                    {
                        continue;
                    }
                    Mesh armMesh = BakeOne(renderer, armBones, threshold, keepPartialTriangles,
                        out int keptVertices, out int keptTriangles, out int totalTriangles);
                    if (armMesh == null)
                    {
                        report.AppendLine($"{renderer.name,-18} 팔 정점 없음 — 건너뜀");
                        continue;
                    }
                    // <b>파일 이름은 원본 메시 이름이다.</b> 런타임 뷰가 렌더러의 sharedMesh.name 으로 찾는다 —
                    // 파츠 이름이 아니라 메시 이름으로 여는 이유는, 나중에 같은 파츠 자리에 다른 메시가
                    // 들어와도(의상 변형) 각자 제 팔을 찾게 하기 위해서다.
                    string path = $"{outputFolder}/{source.name}.asset";
                    AssetDatabase.DeleteAsset(path);
                    AssetDatabase.CreateAsset(armMesh, path);
                    baked++;
                    report.AppendLine(
                        $"{renderer.name,-18} 정점 {keptVertices,6}/{source.vertexCount,-6}"
                        + $" 삼각형 {keptTriangles,6}/{totalTriangles,-6} → {System.IO.Path.GetFileName(path)}");
                }
                // <b>변형까지 굽는다.</b> 기본 모델에 붙어 있는 메시만 구워 두면, 상점에서 다른 장갑이나
                // 외투를 산 순간 1인칭에 그 팔이 없다. 파츠 폴더의 메시를 전부 훑어 같은 규칙으로 굽는다 —
                // 같은 골격을 쓰는 조각들이라 뼈 번호 체계가 같아서 그대로 통한다.
                if (!string.IsNullOrEmpty(variantFolder) && AssetDatabase.IsValidFolder(variantFolder))
                {
                    baked += BakeVariants(variantFolder, outputFolder, armBones, threshold,
                        keepPartialTriangles, renderers, report);
                }
                AssetDatabase.SaveAssets();
                report.AppendLine();
                report.AppendLine($"메시 {baked}장을 구웠다 → {outputFolder}");
                return report.ToString();
            }
            finally
            {
                if (instance != null)
                {
                    DestroyImmediate(instance);
                }
                if (restoreReadable && importer != null)
                {
                    importer.isReadable = false;
                    importer.SaveAndReimport();
                }
            }
        }

        // 파츠 폴더의 변형 메시를 전부 굽는다.
        //
        // 변형은 자기 골격을 들고 있지 않은 조각 메시라 「어느 뼈가 팔인가」를 스스로 답할 수 없다.
        // 그래서 기본 모델의 렌더러에서 <b>뼈 배열을 빌려</b> 같은 잣대로 판정한다. 어느 렌더러의 것을
        // 빌릴지는 경로가 알려 준다 — 변형은 파츠 이름 폴더 밑에 있다(Meshes/Gloves/Gloves_07.fbx).
        private static int BakeVariants(string variantFolder, string outputFolder, HashSet<Transform> armBones,
            float threshold, bool keepPartialTriangles, SkinnedMeshRenderer[] baseRenderers, StringBuilder report)
        {
            report.AppendLine();
            report.AppendLine($"--- 의상 변형 ({variantFolder}) ---");
            int baked = 0;
            int skipped = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Mesh", new[] { variantFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                SkinnedMeshRenderer donor = FindDonor(baseRenderers, path);
                if (donor == null || donor.sharedMesh == null)
                {
                    continue;
                }
                foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    Mesh variant = asset as Mesh;
                    if (variant == null || variant.bindposes == null || variant.bindposes.Length == 0)
                    {
                        continue;
                    }
                    if (variant.name == donor.sharedMesh.name)
                    {
                        continue;   // 기본 모델에서 이미 구웠다
                    }
                    Mesh armMesh = BakeMesh(variant, donor.bones, armBones, threshold, keepPartialTriangles,
                        out int keptVertices, out int keptTriangles, out int totalTriangles);
                    if (armMesh == null)
                    {
                        skipped++;
                        continue;
                    }
                    string outPath = $"{outputFolder}/{variant.name}.asset";
                    AssetDatabase.DeleteAsset(outPath);
                    AssetDatabase.CreateAsset(armMesh, outPath);
                    baked++;
                }
            }
            report.AppendLine($"변형 {baked}장 (팔 없음 {skipped}장)");
            return baked;
        }

        // 이 변형이 어느 파츠의 것인지 — 경로의 폴더 이름과 기본 렌더러 이름을 맞춘다.
        private static SkinnedMeshRenderer FindDonor(SkinnedMeshRenderer[] baseRenderers, string assetPath)
        {
            string directory = System.IO.Path.GetDirectoryName(assetPath);
            string folder = directory != null ? System.IO.Path.GetFileName(directory) : string.Empty;
            foreach (SkinnedMeshRenderer candidate in baseRenderers)
            {
                if (string.Equals(candidate.name.Replace("_", " "), folder.Replace("_", " "),
                        System.StringComparison.OrdinalIgnoreCase))
                {
                    return candidate;
                }
            }
            return null;
        }

        // 파츠 하나를 굽는다. 팔 정점이 하나도 없으면 null(=구울 것이 없다).
        private static Mesh BakeOne(SkinnedMeshRenderer renderer, HashSet<Transform> armBones,
            float threshold, bool keepPartialTriangles,
            out int keptVertices, out int keptTriangles, out int totalTriangles) =>
            BakeMesh(renderer.sharedMesh, renderer.bones, armBones, threshold, keepPartialTriangles,
                out keptVertices, out keptTriangles, out totalTriangles);

        private static Mesh BakeMesh(Mesh source, Transform[] bones, HashSet<Transform> armBones,
            float threshold, bool keepPartialTriangles,
            out int keptVertices, out int keptTriangles, out int totalTriangles)
        {
            keptVertices = 0;
            keptTriangles = 0;
            totalTriangles = 0;
            if (source == null || bones == null)
            {
                return null;
            }
            bool[] boneIsArm = new bool[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                boneIsArm[i] = bones[i] != null && armBones.Contains(bones[i]);
            }

            bool[] vertexIsArm = MarkArmVertices(source, boneIsArm, threshold);
            if (vertexIsArm == null)
            {
                return null;
            }

            // 남길 정점에 새 번호를 준다. 원본 번호 → 새 번호(없으면 -1).
            int[] remap = new int[source.vertexCount];
            List<int> keep = new List<int>();
            for (int i = 0; i < source.vertexCount; i++)
            {
                if (vertexIsArm[i])
                {
                    remap[i] = keep.Count;
                    keep.Add(i);
                }
                else
                {
                    remap[i] = -1;
                }
            }
            if (keep.Count == 0)
            {
                return null;
            }
            keptVertices = keep.Count;

            Mesh result = new Mesh
            {
                name = $"{source.name}_FPArms",
                indexFormat = keep.Count > 65000
                    ? UnityEngine.Rendering.IndexFormat.UInt32
                    : UnityEngine.Rendering.IndexFormat.UInt16,
            };
            CopyVertexStreams(source, result, keep);
            CopySkin(source, result, keep);
            result.bindposes = source.bindposes;

            // 서브메시 수는 유지한다 — 비더라도 지우지 않는다. 지우면 머티리얼 슬롯과 어긋나서
            // 런타임에 어느 재질을 어디에 꽂아야 하는지 다시 풀어야 한다.
            result.subMeshCount = source.subMeshCount;
            List<int> triangles = new List<int>();
            List<int> kept = new List<int>();
            for (int sub = 0; sub < source.subMeshCount; sub++)
            {
                source.GetTriangles(triangles, sub);
                totalTriangles += triangles.Count / 3;
                kept.Clear();
                for (int t = 0; t + 2 < triangles.Count; t += 3)
                {
                    int a = remap[triangles[t]];
                    int b = remap[triangles[t + 1]];
                    int c = remap[triangles[t + 2]];
                    bool take = keepPartialTriangles
                        ? a >= 0 || b >= 0 || c >= 0
                        : a >= 0 && b >= 0 && c >= 0;
                    // 걸친 삼각형을 남기더라도 세 점이 다 있어야 그릴 수 있다 — 하나라도 잘려 나갔으면 버린다.
                    if (!take || a < 0 || b < 0 || c < 0)
                    {
                        continue;
                    }
                    kept.Add(a);
                    kept.Add(b);
                    kept.Add(c);
                }
                keptTriangles += kept.Count / 3;
                result.SetTriangles(kept, sub, false);
            }
            if (keptTriangles == 0)
            {
                DestroyImmediate(result);
                return null;
            }
            result.RecalculateBounds();
            return result;
        }

        // 정점마다 «팔 뼈에 실린 가중치의 합»을 재서 문턱을 넘는 것만 참으로 둔다.
        //
        // 정점당 영향 뼈가 넷을 넘을 수 있어 새 API(BonesPerVertex + BoneWeight1)를 먼저 본다.
        // 그쪽이 비어 있는 메시는 예전 boneWeights 로 읽는다.
        private static bool[] MarkArmVertices(Mesh source, bool[] boneIsArm, float threshold)
        {
            bool[] marked = new bool[source.vertexCount];
            bool any = false;

            using (NativeArray<byte> perVertex = source.GetBonesPerVertex())
            using (NativeArray<BoneWeight1> weights = source.GetAllBoneWeights())
            {
                if (perVertex.Length == source.vertexCount && weights.Length > 0)
                {
                    int cursor = 0;
                    for (int v = 0; v < source.vertexCount; v++)
                    {
                        float sum = 0f;
                        int count = perVertex[v];
                        for (int i = 0; i < count; i++)
                        {
                            BoneWeight1 w = weights[cursor + i];
                            if (w.boneIndex >= 0 && w.boneIndex < boneIsArm.Length && boneIsArm[w.boneIndex])
                            {
                                sum += w.weight;
                            }
                        }
                        cursor += count;
                        marked[v] = sum >= threshold;
                        any |= marked[v];
                    }
                    return any ? marked : null;
                }
            }

            BoneWeight[] legacy = source.boneWeights;
            if (legacy == null || legacy.Length != source.vertexCount)
            {
                return null;
            }
            for (int v = 0; v < legacy.Length; v++)
            {
                BoneWeight w = legacy[v];
                float sum = 0f;
                if (IsArm(boneIsArm, w.boneIndex0)) { sum += w.weight0; }
                if (IsArm(boneIsArm, w.boneIndex1)) { sum += w.weight1; }
                if (IsArm(boneIsArm, w.boneIndex2)) { sum += w.weight2; }
                if (IsArm(boneIsArm, w.boneIndex3)) { sum += w.weight3; }
                marked[v] = sum >= threshold;
                any |= marked[v];
            }
            return any ? marked : null;
        }

        private static bool IsArm(bool[] boneIsArm, int index) =>
            index >= 0 && index < boneIsArm.Length && boneIsArm[index];

        // 정점 스트림을 남길 순서대로 옮긴다. 있는 것만 옮긴다 — 없는 스트림을 빈 배열로 채우면
        // 셰이더가 쓰레기를 읽는다.
        private static void CopyVertexStreams(Mesh source, Mesh result, List<int> keep)
        {
            result.SetVertices(Pick(source.vertices, keep));
            if (source.normals != null && source.normals.Length == source.vertexCount)
            {
                result.SetNormals(Pick(source.normals, keep));
            }
            if (source.tangents != null && source.tangents.Length == source.vertexCount)
            {
                result.SetTangents(Pick(source.tangents, keep));
            }
            if (source.colors != null && source.colors.Length == source.vertexCount)
            {
                result.SetColors(Pick(source.colors, keep));
            }
            List<Vector4> uv = new List<Vector4>();
            for (int channel = 0; channel < 8; channel++)
            {
                source.GetUVs(channel, uv);
                if (uv.Count != source.vertexCount)
                {
                    continue;
                }
                List<Vector4> picked = new List<Vector4>(keep.Count);
                for (int i = 0; i < keep.Count; i++)
                {
                    picked.Add(uv[keep[i]]);
                }
                result.SetUVs(channel, picked);
            }
        }

        // 스킨 가중치를 남길 정점만 옮긴다. <b>뼈 번호는 다시 매기지 않는다</b> — bones 배열을 원본
        // 그대로 쓸 것이기 때문이다(런타임에 아바타의 뼈를 같은 순서로 꽂는다).
        //
        // <b>가중치는 손대지 않는다.</b> 한때 팔이 아닌 뼈의 몫을 버리고 정규화했었다 — 팔만 복제하던
        // 시절에는 그 몫이 진짜 몸통을 가리켜 메시가 늘어났기 때문이다. 그런데 그렇게 하면 재킷 소매가
        // 갈라진다. 소매는 어깨·가슴 뼈에 크게 물려 있어서, 그 지지대를 뽑으면 형태가 무너진다
        // (실측 2026-09-16: 소매가 리본처럼 찢어졌다).
        //
        // 런타임이 <b>골격을 통째로</b> 복제하는 쪽으로 바뀌면서 그 이유가 없어졌다 — 가슴 뼈의 복제본도
        // 같은 리그 안에 있으므로 원래 가중치가 그대로 맞다.
        private static void CopySkin(Mesh source, Mesh result, List<int> keep)
        {
            using (NativeArray<byte> perVertex = source.GetBonesPerVertex())
            using (NativeArray<BoneWeight1> weights = source.GetAllBoneWeights())
            {
                if (perVertex.Length == source.vertexCount && weights.Length > 0)
                {
                    // 정점마다 가중치가 어디서 시작하는지는 앞 정점들의 개수 합이다 — 미리 훑어 둔다.
                    int[] offset = new int[source.vertexCount];
                    int running = 0;
                    for (int v = 0; v < source.vertexCount; v++)
                    {
                        offset[v] = running;
                        running += perVertex[v];
                    }

                    NativeArray<byte> outPerVertex = new NativeArray<byte>(keep.Count, Allocator.Temp);
                    List<BoneWeight1> outWeights = new List<BoneWeight1>(keep.Count * 4);
                    for (int i = 0; i < keep.Count; i++)
                    {
                        int v = keep[i];
                        int count = perVertex[v];
                        outPerVertex[i] = (byte)count;
                        for (int w = 0; w < count; w++)
                        {
                            outWeights.Add(weights[offset[v] + w]);
                        }
                    }
                    NativeArray<BoneWeight1> flat = new NativeArray<BoneWeight1>(outWeights.Count, Allocator.Temp);
                    for (int i = 0; i < outWeights.Count; i++)
                    {
                        flat[i] = outWeights[i];
                    }
                    result.SetBoneWeights(outPerVertex, flat);
                    outPerVertex.Dispose();
                    flat.Dispose();
                    return;
                }
            }

            BoneWeight[] legacy = source.boneWeights;
            if (legacy != null && legacy.Length == source.vertexCount)
            {
                result.boneWeights = Pick(legacy, keep);
            }
        }

        private static T[] Pick<T>(T[] source, List<int> keep)
        {
            T[] picked = new T[keep.Count];
            for (int i = 0; i < keep.Count; i++)
            {
                picked[i] = source[keep[i]];
            }
            return picked;
        }

        // --- 팔 뼈 찾기 ---

        // <b>위팔(또는 어깨)부터 아래 전부</b>를 팔로 본다. 손가락을 하나하나 열거하지 않는 이유는
        // 비틀림 뼈(twist)나 장비 부착점처럼 매핑에 없는 뼈가 팔에 섞여 있어도 같이 잡히기 때문이다.
        private static bool TryCollectArmBones(GameObject instance, ArmStart armStart,
            out HashSet<Transform> bones, out string how)
        {
            bones = new HashSet<Transform>();
            how = "휴머노이드 매핑";

            Animator animator = instance.GetComponentInChildren<Animator>(true);
            if (animator != null && animator.isHuman)
            {
                AddSubtree(bones, animator.GetBoneTransform(LeftBoneOf(armStart)));
                AddSubtree(bones, animator.GetBoneTransform(RightBoneOf(armStart)));
                if (bones.Count > 0)
                {
                    return true;
                }
            }

            // 매핑이 없는 모델을 위한 대비책 — 이름으로 찾는다. 규칙이 어긋나면 여기서 실패하고,
            // 그때는 사람이 뼈를 지정해야 한다(조용히 틀린 메시를 굽는 것보다 낫다).
            how = "이름 규칙";
            foreach (Transform bone in instance.GetComponentsInChildren<Transform>(true))
            {
                string name = bone.name.ToLowerInvariant();
                if (name.Contains("twist"))
                {
                    continue;
                }
                bool isArmRoot =
                    armStart == ArmStart.LowerArm
                        ? name.Contains("lowerarm") || name.Contains("forearm") || name.Contains("lower_arm")
                        : name.Contains("upperarm") || name.Contains("upper_arm") || name.Contains("arm_upper")
                          || (armStart == ArmStart.Shoulder && name.Contains("shoulder"));
                if (isArmRoot)
                {
                    AddSubtree(bones, bone);
                }
            }
            return bones.Count > 0;
        }

        private static HumanBodyBones LeftBoneOf(ArmStart start) =>
            start == ArmStart.Shoulder ? HumanBodyBones.LeftShoulder
            : start == ArmStart.UpperArm ? HumanBodyBones.LeftUpperArm
            : HumanBodyBones.LeftLowerArm;

        private static HumanBodyBones RightBoneOf(ArmStart start) =>
            start == ArmStart.Shoulder ? HumanBodyBones.RightShoulder
            : start == ArmStart.UpperArm ? HumanBodyBones.RightUpperArm
            : HumanBodyBones.RightLowerArm;

        private static void AddSubtree(HashSet<Transform> bones, Transform root)
        {
            if (root == null)
            {
                return;
            }
            foreach (Transform bone in root.GetComponentsInChildren<Transform>(true))
            {
                bones.Add(bone);
            }
        }

        private static void CreateFolderPath(string folder)
        {
            string[] parts = folder.Split('/');
            string path = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = path + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(path, parts[i]);
                }
                path = next;
            }
        }
    }
}
