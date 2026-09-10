using System;
using System.IO;
using System.Linq;
using GetOut.Network;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GetOut.UI.Editor
{
    /// <summary>승인된 Demo 환경을 UI 로비에 조립한다. 원본 씬·Prefab은 저장하지 않는다.</summary>
    public static class LobbyEnvironmentIntegrator
    {
        public const string DemoPath = "Assets/Asset/BackgroundProp/Hayq Art/GrantStadium/Scenes/Demo.unity";
        public const string LobbyPath = "Assets/Scenes/UI/Lobby.unity";
        private const string EnvironmentName = "LobbyEnvironment_Demo";

        [Serializable]
        private sealed class SpawnEvidence
        {
            public string name;
            public int order;
            public string role;
            public Vector3 position;
            public string ground;
            public float groundY;
            public bool capsuleClear;
        }

        [Serializable]
        private sealed class ValidationEvidence
        {
            public string scene = LobbyPath;
            public string source = DemoPath;
            public string unityVersion;
            public int terrainCount;
            public int colliderCount;
            public int cameraCount;
            public int listenerCount;
            public bool sceneCameraLinked;
            public bool spawnEnabled;
            public string limitation = "정적 씬·충돌 검사. Network 아바타/입력/5인 실행은 별도 검증 필요.";
            public SpawnEvidence[] spawns;
        }

        [MenuItem("GetOut/UI/Integrate Approved Lobby Demo")]
        public static void IntegrateDemo()
        {
            RequireCleanEditor();
            SceneSetup[] setup = EditorSceneManager.GetSceneManagerSetup();
            Scene source = default;
            try
            {
                Scene lobby = EditorSceneManager.OpenScene(LobbyPath, OpenSceneMode.Single);
                if (lobby.GetRootGameObjects().Any(root => root.name == EnvironmentName))
                    throw new InvalidOperationException("이미 환경이 있습니다. 기존 작업을 덮어쓰지 않습니다. Validate만 실행하세요.");
                if (Components<LobbyUiController>(lobby).Length != 1 || Components<Camera>(lobby).Length != 0)
                    throw new InvalidOperationException("예상과 다른 UI/카메라 구성입니다. 자동 조립을 중단합니다.");

                source = EditorSceneManager.OpenScene(DemoPath, OpenSceneMode.Additive);
                SceneManager.SetActiveScene(source);
                Material skybox = RenderSettings.skybox;
                Color ambientSky = RenderSettings.ambientSkyColor;
                Color ambientEquator = RenderSettings.ambientEquatorColor;
                Color ambientGround = RenderSettings.ambientGroundColor;
                var ambientMode = RenderSettings.ambientMode;
                float ambientIntensity = RenderSettings.ambientIntensity;
                bool fog = RenderSettings.fog;
                Color fogColor = RenderSettings.fogColor;
                var fogMode = RenderSettings.fogMode;
                float fogDensity = RenderSettings.fogDensity;
                float fogStart = RenderSettings.fogStartDistance;
                float fogEnd = RenderSettings.fogEndDistance;
                Light sun = RenderSettings.sun;

                SceneManager.SetActiveScene(lobby);
                GameObject environment = new GameObject(EnvironmentName);
                // 로드된 오브젝트만 이동한다. Demo 파일을 저장하지 않으므로 원본·내부 참조를 보존한다.
                foreach (GameObject root in source.GetRootGameObjects())
                {
                    SceneManager.MoveGameObjectToScene(root, lobby);
                    root.transform.SetParent(environment.transform, true);
                }
                EditorSceneManager.CloseScene(source, true);
                source = default;
                RenderSettings.skybox = skybox;
                RenderSettings.ambientMode = ambientMode;
                RenderSettings.ambientSkyColor = ambientSky;
                RenderSettings.ambientEquatorColor = ambientEquator;
                RenderSettings.ambientGroundColor = ambientGround;
                RenderSettings.ambientIntensity = ambientIntensity;
                RenderSettings.fog = fog;
                RenderSettings.fogColor = fogColor;
                RenderSettings.fogMode = fogMode;
                RenderSettings.fogDensity = fogDensity;
                RenderSettings.fogStartDistance = fogStart;
                RenderSettings.fogEndDistance = fogEnd;
                RenderSettings.sun = sun;

                Camera camera = Components<Camera>(lobby).Single();
                camera.name = "LobbyEnvironmentCamera";
                LobbyUiController controller = Components<LobbyUiController>(lobby).Single();
                SerializedObject ui = new SerializedObject(controller);
                ui.FindProperty("sceneEnvironmentCamera").objectReferenceValue = camera;
                ui.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.RecordPrefabInstancePropertyModifications(controller);

                Renderer field = Components<Renderer>(lobby).Single(renderer => renderer.name == "SM_Football_Field");
                GameObject points = new GameObject("LobbySpawnPoints");
                CharacterController shape = LoadPlayerShape();
                Physics.SyncTransforms();
                for (int i = 0; i < 5; i++)
                {
                    // Demo 축구장 중앙의 3m 간격 초안. 실제 표면과 몸체 여유를 검사한 경우에만 저장한다.
                    Vector3 sample = field.bounds.center + Vector3.right * ((i - 2) * 3f);
                    if (!Physics.Raycast(sample + Vector3.up * 100f, Vector3.down, out RaycastHit hit,
                        200f, ~0, QueryTriggerInteraction.Ignore) || hit.collider.gameObject.scene != lobby)
                        throw new InvalidOperationException($"스폰 후보 {i}의 바닥이 없습니다.");
                    GameObject point = new GameObject($"LobbySpawnPoint_{i:00}");
                    point.transform.SetParent(points.transform, false);
                    point.transform.SetPositionAndRotation(
                        new Vector3(sample.x, hit.point.y + shape.height * 0.5f - shape.center.y + 0.15f, sample.z),
                        Quaternion.identity);
                    PlayerSpawnPoint component = point.AddComponent<PlayerSpawnPoint>();
                    SerializedObject serialized = new SerializedObject(component);
                    serialized.FindProperty("role").intValue = (int)SpawnRole.Any;
                    serialized.FindProperty("order").intValue = i;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
                ValidationEvidence evidence = Validate(lobby);
                if (!EditorSceneManager.SaveScene(lobby, LobbyPath))
                    throw new IOException("UI 로비 씬을 저장하지 못했습니다.");
                SaveEvidence(evidence);
                Debug.Log("[UI-136] 환경·5개 Any 스폰 조립 및 저장 완료. Bootstrap 스폰 플래그는 변경하지 않았습니다.");
            }
            finally
            {
                if (source.IsValid() && source.isLoaded) EditorSceneManager.CloseScene(source, true);
                // 실패 시에도 중간 씬을 디스크에 저장하지 않고 기존 Editor 구성을 복원한다.
                RestoreSetup(setup);
            }
        }

        [MenuItem("GetOut/UI/Validate Lobby Environment")]
        public static void ValidateLobbyEnvironment()
        {
            RequireCleanEditor();
            SceneSetup[] setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                Scene lobby = EditorSceneManager.OpenScene(LobbyPath, OpenSceneMode.Single);
                SaveEvidence(Validate(lobby));
            }
            finally { RestoreSetup(setup); }
        }

        public static void RunRegressionChecks()
        {
            ValidateLobbyEnvironment();
            LobbySceneValidator.ValidateLobbyScene();
            LobbyUiResourceValidator.ValidateViewConstruction();
            LobbyUiTypographyValidator.Validate();
            SceneSetup[] setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                Scene lobby = EditorSceneManager.OpenScene(LobbyPath, OpenSceneMode.Single);
                PlayerSpawnPoint first = Components<PlayerSpawnPoint>(lobby).Single(point => point.Order == 0);
                SerializedObject point = new SerializedObject(first);
                point.FindProperty("order").intValue = 1;
                point.ApplyModifiedPropertiesWithoutUndo();
                RequireValidationFailure(lobby, "중복 Order");
                point.FindProperty("order").intValue = 0;
                point.FindProperty("role").intValue = (int)SpawnRole.Homeowner;
                point.ApplyModifiedPropertiesWithoutUndo();
                RequireValidationFailure(lobby, "로비 역할 불일치");
                point.FindProperty("role").intValue = (int)SpawnRole.Any;
                point.ApplyModifiedPropertiesWithoutUndo();
                Vector3 original = first.transform.position;
                first.transform.position = new Vector3(-10000f, 100f, -10000f);
                RequireValidationFailure(lobby, "바닥 없는 스폰");
                first.transform.position = original;
                GameObject obstacle = GameObject.CreatePrimitive(PrimitiveType.Cube);
                try
                {
                    obstacle.transform.position = original;
                    RequireValidationFailure(lobby, "몸체 겹침");
                }
                finally { UnityEngine.Object.DestroyImmediate(obstacle); }
                Validate(lobby);
                Debug.Log("[UI-136] REGRESSION PASS: 기존 UI 한영 검사 + 중복 Order/역할/바닥/겹침 거절 4건 + 정상 상태 복귀. 씬 저장 없음.");
            }
            finally { RestoreSetup(setup); }
        }

        private static void RequireValidationFailure(Scene scene, string label)
        {
            try { Validate(scene); }
            catch (InvalidOperationException)
            {
                Debug.Log($"[UI-136] NEGATIVE PASS: {label}");
                return;
            }
            throw new InvalidOperationException($"잘못된 상태를 허용했습니다: {label}");
        }

        private static ValidationEvidence Validate(Scene lobby)
        {
            PlayerSpawnPoint[] points = Components<PlayerSpawnPoint>(lobby).OrderBy(point => point.Order).ToArray();
            if (points.Length != 5 || points.Where((point, index) => point.Order != index || point.Role != SpawnRole.Any).Any())
                throw new InvalidOperationException("로비 스폰은 Any 역할과 고유 Order 0..4를 가진 5개여야 합니다.");
            if (Components<LobbyUiController>(lobby).Length != 1 || Components<LobbyNetworkBinder>(lobby).Length != 1)
                throw new InvalidOperationException("UI Controller/Network Binder 구성이 변경됐습니다.");
            foreach (GameObject root in lobby.GetRootGameObjects())
                foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                    if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject) != 0)
                        throw new InvalidOperationException($"Missing Script: {child.name}");
            Camera camera = Components<Camera>(lobby).Single();
            bool cameraLinked = new SerializedObject(Components<LobbyUiController>(lobby).Single())
                .FindProperty("sceneEnvironmentCamera").objectReferenceValue == camera;
            if (!cameraLinked || !camera.enabled || Components<AudioListener>(lobby).Count(listener => listener.enabled) != 1)
                throw new InvalidOperationException("환경 카메라 참조 또는 AudioListener 개수를 확인하세요.");
            Terrain[] terrains = Components<Terrain>(lobby);
            if (terrains.Length == 0 || terrains.Any(terrain => terrain.terrainData == null ||
                terrain.GetComponent<TerrainCollider>() == null || !terrain.GetComponent<TerrainCollider>().enabled ||
                terrain.GetComponent<TerrainCollider>().terrainData != terrain.terrainData))
                throw new InvalidOperationException("Terrain과 바닥 Collider의 데이터가 일치하지 않습니다.");
            CharacterController shape = LoadPlayerShape();
            Physics.SyncTransforms();
            SpawnEvidence[] records = new SpawnEvidence[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 position = points[i].transform.position;
                if (!Physics.Raycast(position, Vector3.down, out RaycastHit ground, 4f, ~0, QueryTriggerInteraction.Ignore) ||
                    ground.collider.gameObject.scene != lobby || Vector3.Angle(ground.normal, Vector3.up) > shape.slopeLimit)
                    throw new InvalidOperationException($"{points[i].name}: 안전한 바닥이 없습니다.");
                Vector3 center = position + shape.center;
                float segment = Mathf.Max(0f, shape.height * 0.5f - shape.radius);
                bool clear = !Physics.CheckCapsule(center - Vector3.up * segment, center + Vector3.up * segment,
                    shape.radius, ~0, QueryTriggerInteraction.Ignore);
                if (!clear) throw new InvalidOperationException($"{points[i].name}: 스폰 몸체가 지형과 겹칩니다.");
                for (int j = 0; j < i; j++)
                    if (Vector3.Distance(position, points[j].transform.position) < shape.radius * 2f + 0.5f)
                        throw new InvalidOperationException("스폰 지점 사이의 몸체 여유가 부족합니다.");
                records[i] = new SpawnEvidence { name = points[i].name, role = points[i].Role.ToString(),
                    order = points[i].Order, position = position, ground = ground.collider.name,
                    groundY = ground.point.y, capsuleClear = clear };
                Debug.Log($"[UI-136] SPAWN {points[i].name}: {position:F3}, ground={ground.collider.name}@{ground.point.y:F3}, capsuleClear={clear}");
            }
            string[] enabledScenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
            if (!enabledScenes.SequenceEqual(new[] { "Assets/Scenes/Bootstrap.unity", LobbyPath, "Assets/Scenes/LevelDesign/Game Main.unity" }))
                throw new InvalidOperationException("빌드 씬 순서가 기존 Bootstrap/UI Lobby/Game Main과 다릅니다.");
            bool spawnEnabled = ReadBootstrapSpawnFlag();
            if (spawnEnabled) throw new InvalidOperationException("입력·카메라 통합 검증 전에는 Bootstrap 로비 스폰을 활성화하지 않습니다.");
            return new ValidationEvidence { unityVersion = Application.unityVersion, terrainCount = terrains.Length,
                colliderCount = Components<Collider>(lobby).Length, cameraCount = Components<Camera>(lobby).Length,
                listenerCount = Components<AudioListener>(lobby).Length, sceneCameraLinked = cameraLinked,
                spawnEnabled = spawnEnabled, spawns = records };
        }

        private static bool ReadBootstrapSpawnFlag()
        {
            Scene bootstrap = EditorSceneManager.OpenScene("Assets/Scenes/Bootstrap.unity", OpenSceneMode.Additive);
            try
            {
                BootstrapSceneLoader loader = Components<BootstrapSceneLoader>(bootstrap).Single();
                return new SerializedObject(loader).FindProperty("spawnPlayersInLobby").boolValue;
            }
            finally { EditorSceneManager.CloseScene(bootstrap, true); }
        }

        private static CharacterController LoadPlayerShape()
        {
            // 현재 공급된 플레이어 크기를 읽는다. Network 아바타나 해당 Prefab을 생성/수정하지 않는다.
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Scripts/Player/Capsule.prefab");
            CharacterController shape = prefab != null ? prefab.GetComponent<CharacterController>() : null;
            if (shape == null || prefab.transform.localScale != Vector3.one)
                throw new InvalidOperationException("플레이어 몸체 또는 스케일을 확인할 수 없습니다.");
            return shape;
        }

        private static void SaveEvidence(ValidationEvidence evidence)
        {
            string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../../docs/ui_ux"));
            Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory, "S136_Lobby_Environment_Validation.json"), JsonUtility.ToJson(evidence, true));
            Debug.Log("[UI-136] PASS: 정적 환경·스폰·UI·빌드 순서 검사. 실제 Network 실행 검증과 구분합니다.");
        }

        [MenuItem("GetOut/UI/Inspect Lobby Demo")]
        public static void InspectDemo()
        {
            RequireCleanEditor();
            SceneSetup[] setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                Scene scene = EditorSceneManager.OpenScene(DemoPath, OpenSceneMode.Single);
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
                    Bounds bounds = new Bounds(root.transform.position, Vector3.zero);
                    foreach (Renderer renderer in renderers) bounds.Encapsulate(renderer.bounds);
                    Debug.Log($"[UI-136] ROOT {root.name}: position={root.transform.position:F3}, bounds={bounds}, renderers={renderers.Length}, colliders={root.GetComponentsInChildren<Collider>(true).Length}");
                }
                foreach (Terrain terrain in Components<Terrain>(scene))
                    Debug.Log($"[UI-136] TERRAIN {terrain.name}: position={terrain.transform.position:F3}, size={terrain.terrainData.size}");
                foreach (Renderer renderer in Components<Renderer>(scene).Where(r =>
                    r.name.IndexOf("ground", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    r.name.IndexOf("field", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    r.name.IndexOf("grass", StringComparison.OrdinalIgnoreCase) >= 0))
                    Debug.Log($"[UI-136] FIELD {renderer.name}: bounds={renderer.bounds}");
            }
            finally { RestoreSetup(setup); }
        }

        private static T[] Components<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();

        private static void RestoreSetup(SceneSetup[] setup)
        {
            // 배치 최초 진입의 이름 없는 빈 씬은 RestoreSceneManagerSetup이 받을 수 없다.
            if (setup.Length == 0 || setup.All(scene => string.IsNullOrEmpty(scene.path)))
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            else
                EditorSceneManager.RestoreSceneManagerSetup(setup);
        }

        private static void RequireCleanEditor()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Play Mode 종료 후 실행하세요.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("저장하지 않은 씬이 있습니다. 먼저 저장하거나 별도 작업공간에서 실행하세요.");
        }
    }
}
