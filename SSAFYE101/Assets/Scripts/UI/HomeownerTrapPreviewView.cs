using System.Collections.Generic;
using GetOut.Core;
using GetOut.Interaction;
using UnityEngine;
using UnityEngine.Rendering;

namespace GetOut.UI
{
    /// <summary>S399/S422 미리보기와 감지 형상을 소비한다. 유효성/설치 진행은 판정하지 않는다.</summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(-100)]
    public sealed class HomeownerTrapPreviewView : MonoBehaviour
    {
        private static readonly Dictionary<int, HomeownerTrapPreviewView> Owners = new();
        private readonly Dictionary<TrapKind, GameObject> _models = new();
        private readonly HashSet<TrapKind> _sphereKinds = new();

        /// <summary>
        /// 고스트 외형의 XZ 발자국(카탈로그 기준, 미터). 타일 크기로 늘릴 때 나누는 값이다.
        ///
        /// <para>
        /// 붕괴 아트는 <b>2m 각 타일을 가정</b>해 널빤지를 박아 두었는데 맵의 바닥 타일은 실측
        /// 1.00~5.74m(평균 3.24)다. 그대로 그리면 방향은 맞아도 <b>넓이가 틀려서</b> 어디까지
        /// 꺼지는지 오독한다 — 평균 타일에서 실제로는 고스트보다 훨씬 넓게 꺼진다.
        /// 발동 뒤 잔해 테두리는 이미 실측 크기로 늘리고 있다(FloorCollapseView) — 설치 전
        /// 미리보기만 고정이었다.
        /// </para>
        /// </summary>
        private readonly Dictionary<TrapKind, Vector2> _ghostFootprint = new();
        private readonly List<MeshFilter> _extraRanges = new();
        private readonly List<TrapDetectionShape> _extraGeometry = new();
        private readonly List<Vector3> _rangePoints = new(), _rangeNormals = new();
        private readonly List<int> _rangeIndices = new();
        private HomeownerTrapPreviewLease _lease;
        private int? _scene;
        private bool _prepared, _owns, _allowed;
        private GameObject _root;
        private Transform _pose, _sphere, _cut;
        private Material _ghostMaterial, _rangeMaterial, _cutMaterial, _badgeMaterial;
        private Mesh _sphereMesh, _cutMesh;
        private SpriteRenderer _badge;
        private Sprite _valid, _invalid;
        private Camera _camera;
        private ILobbyPlayerMarkerSource _cameraSource;
        public bool IsVisible => _root != null && _root.activeSelf;
        public bool IsPrepared => _prepared;
        public TrapPlacementPreview Displayed { get; private set; }

        public void Initialize(int sceneHandle)
        {
            if (_scene.HasValue || gameObject.scene.handle != sceneHandle) throw new System.InvalidOperationException("미리보기 씬 수명 불일치");
            _scene = sceneHandle;
            // 기존 UI 어댑터의 Runner/LocalPlayer 카메라 조회를 재사용한다.
            _cameraSource = new LobbyPlayerMarkerSource(gameObject, null);
            var catalog = Resources.Load<TrapPreviewVisualCatalog>("UI/TrapPreviewVisualCatalog");
            var shader = Resources.Load<Shader>("UI/TrapPreview");
            var valid = LobbyUiResources.LoadUiIcon("trap-hud-success");
            var invalid = LobbyUiResources.LoadUiIcon("hud-prohibited");
            if (catalog == null || shader == null || valid == null || invalid == null || catalog.Entries == null) return;
            foreach (var entry in catalog.Entries)
            {
                if (entry.Parts == null || entry.Parts.Length == 0) return;
                foreach (var part in entry.Parts) if (part.Mesh == null) return;
            }
            _ghostMaterial = new Material(shader); _ghostMaterial.SetFloat("_Edge", .65f);
            _rangeMaterial = new Material(shader); _cutMaterial = new Material(shader);
            _root = new GameObject("LocalTrapPreview"); _root.transform.SetParent(transform, false); _root.SetActive(false);
            _pose = Child("TrapAppearance", _root.transform);
            foreach (var entry in catalog.Entries)
            {
                var model = Child(entry.Kind.ToString(), _pose); _models.Add(entry.Kind, model.gameObject);
                if (entry.ShowsDetectionSphere) _sphereKinds.Add(entry.Kind);
                // 고스트의 XZ 발자국을 재 둔다 — 타일 크기에 맞춰 늘릴 때 나눌 기준이다.
                // 상수로 박지 않는 이유: 아트가 바뀌면 기준도 따라가야 하고, 종류마다 다르다.
                var footprint = new Bounds();
                bool measured = false;
                foreach (var part in entry.Parts)
                {
                    var target = Child("VisualMesh", model);
                    target.localPosition = part.Position; target.localRotation = part.Rotation; target.localScale = part.Scale;
                    Render(target, part.Mesh, _ghostMaterial);
                    var local = part.Mesh.bounds;
                    var m = Matrix4x4.TRS(part.Position, part.Rotation, part.Scale);
                    for (int c = 0; c < 8; c++)
                    {
                        var corner = local.center + Vector3.Scale(local.extents,
                            new Vector3((c & 1) == 0 ? -1f : 1f, (c & 2) == 0 ? -1f : 1f, (c & 4) == 0 ? -1f : 1f));
                        var p = m.MultiplyPoint3x4(corner);
                        if (!measured) { footprint = new Bounds(p, Vector3.zero); measured = true; }
                        else footprint.Encapsulate(p);
                    }
                }
                if (measured) _ghostFootprint[entry.Kind] = new Vector2(footprint.size.x, footprint.size.z);
            }
            // 단위 구의 위도/경도 선을 그린다. 실제 경계는 shader의 공급 평면으로 절단한다.
            _sphereMesh = WireSphere(); _sphere = Child("DetectionSphere", _root.transform); Render(_sphere, _sphereMesh, _rangeMaterial);
            _cutMesh = Circle(); _cut = Child("DetectionCutBoundary", _root.transform); Render(_cut, _cutMesh, _cutMaterial);
            _valid = Sprite.Create(valid, new Rect(0, 0, valid.width, valid.height), new Vector2(.5f, .5f), valid.width);
            _invalid = Sprite.Create(invalid, new Rect(0, 0, invalid.width, invalid.height), new Vector2(.5f, .5f), invalid.width);
            _badge = Child("PlacementValidity", _root.transform).gameObject.AddComponent<SpriteRenderer>();
            // 상태 아이콘만 지형 깊이 검사를 생략한다. 함정 외형과 감지 범위는 지형에 가려진다.
            _badgeMaterial = new Material(shader) { renderQueue = 3990 };
            _badgeMaterial.SetFloat("_Badge", 1);
            _badgeMaterial.SetFloat("_DepthTest", (float)CompareFunction.Always);
            _badgeMaterial.SetColor("_Color", Color.white);
            _badgeMaterial.SetColor("_OutlineColor", LobbyUiTokens.InkNavy);
            _badge.sharedMaterial = _badgeMaterial;
            _lease = Child("PlaceholderLease", transform).gameObject.AddComponent<HomeownerTrapPreviewLease>();
            _lease.Initialize(sceneHandle);
            _prepared = _models.ContainsKey(TrapKind.Lego) && _models.ContainsKey(TrapKind.Banana) && _models.ContainsKey(TrapKind.Slime);
            // 실제 준비가 끝난 뒤 OnEnable을 통해 억제 소유권을 취득한다.
            enabled = false; enabled = _prepared;
        }
        private static Transform Child(string name, Transform parent)
        {
            var result = new GameObject(name).transform; result.SetParent(parent, false); return result;
        }
        private static void Render(Transform target, Mesh mesh, Material material)
        {
            target.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = target.gameObject.AddComponent<MeshRenderer>();
            var materials = new Material[mesh.subMeshCount];
            for (int i = 0; i < materials.Length; i++) materials[i] = material;
            renderer.sharedMaterials = materials; renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
        }
        public void SetPresentationAllowed(bool allowed) { _allowed = allowed; if (!allowed) Hide(); }
        private void OnEnable()
        {
            if (!_prepared || !_scene.HasValue) return;
            if (Owners.TryGetValue(_scene.Value, out var owner) && owner != null && owner != this) { enabled = false; return; }
            Owners[_scene.Value] = this; _owns = true;
            _lease.enabled = true;
        }
        private void OnDisable()
        {
            Hide();
            _cameraSource?.Clear(); _camera = null;
            if (!_owns || !_scene.HasValue) return;
            _lease.enabled = false;
            if (Owners.TryGetValue(_scene.Value, out var owner) && owner == this) Owners.Remove(_scene.Value);
            _owns = false;
        }
        private void Hide() { if (_root != null) _root.SetActive(false); Displayed = default; }
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        private static bool Finite(Vector3 value) => Finite(value.x) && Finite(value.y) && Finite(value.z);
        private void LateUpdate()
        {
            if (!_owns || !_scene.HasValue) return;
            if (gameObject.scene.handle != _scene.Value) { enabled = false; return; }
            var p = TrapPreviewFeed.Get(_scene.Value);
            bool gated = !_allowed || !p.IsShown || InputFocus.IsUiFocused(_scene.Value);
            bool supported = _models.ContainsKey(p.Kind);
            // 임시 View보다 먼저 교체한다. 미지원 종류에서 양쪽 표시가 모두 사라지지 않게 한다.
            // 억제 API 호출은 Lease의 OnEnable/OnDisable 짝으로만 이루어진다.
            _lease.enabled = gated || supported;
            if (gated || !supported ||
                !Finite(p.Position) || !Finite(p.DetectionCenter) || !Finite(p.DetectionRadius) || p.DetectionRadius <= 0 ||
                !Finite(p.SurfaceNormal) || p.SurfaceNormal.sqrMagnitude < .5f)
            { Hide(); return; }
            Displayed = p; _root.SetActive(true);
            _pose.SetPositionAndRotation(p.Position, p.Rotation);
            foreach (var model in _models) model.Value.SetActive(model.Key == p.Kind);
            ApplyTileFootprint(p);
            var primary = p.ShapeCount > 0 ? p.Shapes[0] : TrapDetectionShape.Sphere(p.DetectionCenter, p.DetectionRadius);
            // 감지 범위 구는 그리지 않는다 (사용자 결정 2026-09-18).
            //
            // ★ 카탈로그의 ShowsDetectionSphere 는 이미 주먹·밀가루에서 0 이었는데, 형상 계약(422)이
            // 들어오면서 ShapesFor 의 첫 형상이 언제나 구가 되어 그 설정이 사문화됐다 — 끄기로 해 둔
            // 함정에서도 위도·경도 와이어 구가 떴다. 설치 자리를 고르는 동안 화면을 가리는 쪽이 컸다.
            //
            // <b>구 밖의 부피는 그대로 그린다</b>(DrawExtraRanges) — 주먹의 박스·밀가루의 낙하 기둥은
            // 범위 장식이 아니라 「어디까지 맞는가」라서, 자리를 고르는 데 실제로 쓰인다.
            bool showsSphere = false;
            _sphere.gameObject.SetActive(showsSphere);
            DrawExtraRanges(p);
            var normal = p.SurfaceNormal.normalized;
            var planePoint = p.Position - normal * TrapSurfaceSide.Tolerance;
            _rangeMaterial.SetFloat("_ClipEnabled", p.DetectionFrontOnly ? 1 : 0);
            _rangeMaterial.SetVector("_ClipPlane", new Vector4(normal.x, normal.y, normal.z, -Vector3.Dot(normal, planePoint)));
            float distance = Vector3.Dot(primary.Center - planePoint, normal);
            bool intersects = showsSphere && p.DetectionFrontOnly && Mathf.Abs(distance) < primary.Radius;
            _cut.gameObject.SetActive(intersects);
            if (intersects)
            {
                _cut.SetPositionAndRotation(primary.Center - normal * distance, p.Rotation);
                _cut.localScale = Vector3.one * Mathf.Sqrt(primary.Radius * primary.Radius - distance * distance);
            }
            Color color = p.IsValid ? LobbyUiTokens.Success : LobbyUiTokens.Error;
            _camera = _cameraSource.ViewCamera;
#if UNITY_EDITOR
            // 오프라인 렌더 검사에는 아바타가 없다. 실제 경기 준비 후에는 맵 카메라로 대체하지 않는다.
            if (_camera == null && !LocalAvatarCamera.IsReady(_scene.Value)) _camera = Camera.main;
#endif
            if (_camera == null) { Hide(); return; }
            // 근접 시 여러 반투명 면이 중첩되는 문제만 완화한다. 외형/감지 형상의 크기는 유지한다.
            float distanceToPreview = _camera == null ? float.MaxValue :
                Mathf.Min(Vector3.Distance(_camera.transform.position, p.Position), Vector3.Distance(_camera.transform.position, p.DetectionCenter));
            float readability = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.25f, 3f, distanceToPreview / p.DetectionRadius));
            _ghostMaterial.SetColor("_Color", new Color(color.r, color.g, color.b, Mathf.Lerp(.035f, .2f, readability)));
            _ghostMaterial.SetFloat("_Edge", Mathf.Lerp(.12f, .65f, readability));
            _rangeMaterial.SetColor("_Color", new Color(color.r, color.g, color.b, Mathf.Lerp(.35f, .8f, readability)));
            _cutMaterial.SetColor("_Color", new Color(color.r, color.g, color.b, Mathf.Lerp(.6f, 1, readability)));
            _badge.sprite = p.IsValid ? _valid : _invalid; _badge.color = p.IsValid ? Color.white : color;
            UpdateBadge(p.Position);
        }
        /// <summary>
        /// 타일 스냅이 있는 종류(붕괴)의 고스트를 <b>실제로 꺼질 타일 크기</b>로 늘린다.
        ///
        /// <para>
        /// 자리는 이미 맞다 — 타일 스냅이 Position 을 타일 윗면 중심으로 옮겨 두기 때문이다.
        /// 남은 것이 넓이였다. XZ 만 늘리고 <b>높이(Y)는 건드리지 않는다</b> — 널빤지 두께가
        /// 타일 크기를 따라 두꺼워질 이유가 없다.
        /// </para>
        ///
        /// <para>
        /// ⚠️ 타일이 없으면(벽·천장 함정, 또는 6m 를 넘어 타일로 안 쳐지는 면) 원래 크기로
        /// 되돌린다. 안 되돌리면 직전에 조준했던 타일의 축척이 그대로 남는다.
        /// </para>
        /// </summary>
        private void ApplyTileFootprint(TrapPlacementPreview preview)
        {
            if (!_models.TryGetValue(preview.Kind, out var go)) return;
            var model = go.transform;
            if (!preview.HasTile
                || !_ghostFootprint.TryGetValue(preview.Kind, out var basis)
                || basis.x <= 1e-3f || basis.y <= 1e-3f
                || !Finite(preview.TileSize) || preview.TileSize.x <= 0f || preview.TileSize.z <= 0f)
            {
                if (model.localScale != Vector3.one) model.localScale = Vector3.one;
                if (model.localPosition != Vector3.zero) model.localPosition = Vector3.zero;
                return;
            }
            var scaled = new Vector3(preview.TileSize.x / basis.x, 1f, preview.TileSize.z / basis.y);
            if (model.localScale != scaled) model.localScale = scaled;
            // <b>묶음 중심으로 옮긴다.</b> 함정 자리(Position)는 밟은 타일 하나의 중심인데, 실제로
            // 꺼지는 묶음은 그 타일의 한쪽 모서리에 붙은 발자국이라 중심이 반 타일 어긋난다. 크기만
            // 늘리고 자리를 두면 고스트가 실제 구멍과 어긋난 채 커진다(사용자 지적 2026-09-20
            // "고스트랑 실제 크기는 같은데 설치 위치가 다르다").
            //
            // 설치된 뚜껑도 같은 자리로 간다(FloorCollapseView.FitLidToHole) — 고스트와 실물이
            // 같은 값을 보게 해 둔 것이다. 높이는 건드리지 않는다: 묶음 윗면 = 타일 윗면이라 같다.
            var at = new Vector3(preview.TileCenter.x, model.position.y, preview.TileCenter.z);
            if (model.position != at) model.position = at;
        }

        private static bool ValidShape(TrapDetectionShape shape)
        {
            var q = shape.Rotation;
            if (!Finite(shape.Center) || !Finite(shape.Size) || !Finite(q.x) || !Finite(q.y) || !Finite(q.z) || !Finite(q.w) ||
                q.x*q.x + q.y*q.y + q.z*q.z + q.w*q.w < .5f) return false;
            return shape.Kind switch
            {
                TrapDetectionShapeKind.Sphere => shape.Radius > 0,
                TrapDetectionShapeKind.Box => shape.Size.x > 0 && shape.Size.y > 0 && shape.Size.z > 0,
                TrapDetectionShapeKind.Capsule => shape.Radius > 0 && shape.Size.y >= 0,
                _ => false
            };
        }
        private void DrawExtraRanges(TrapPlacementPreview preview)
        {
            // 감지 범위는 구뿐 아니라 <b>추가 형상도 그리지 않는다</b>(사용자 결정 2026-09-18).
            //
            // 한 번은 「구 밖의 부피는 자리를 고르는 데 쓰인다」고 보고 남겼는데, 밀가루의 낙하 기둥이
            // 캡슐이라 위도·경도 와이어가 <b>길쭉한 지구본</b>으로 떴다 — 끄기로 한 그 표시와 같은
            // 그림이다(사용자 지적 "밀가루에 타원형 지구본 같은 게 왜 생김").
            //
            // 0 으로 두면 새로 만들지 않고 이미 만든 것도 아래에서 전부 내려간다.
            int count = 0;
            while (_extraRanges.Count < count)
            {
                var child = Child("DetectionExtra" + _extraRanges.Count, _root.transform);
                Render(child, _sphereMesh, _rangeMaterial);
                _extraRanges.Add(child.GetComponent<MeshFilter>());
                _extraGeometry.Add(default);
            }
            for (int i = 0; i < _extraRanges.Count; i++)
            {
                var filter = _extraRanges[i];
                // 구는 여기서도 뺀다 — 첫 형상만 끄고 추가 형상의 구를 남기면 같은 것이 반쯤 남는다.
                bool visible = i < count && ValidShape(preview.Shapes[i + 1])
                    && preview.Shapes[i + 1].Kind != TrapDetectionShapeKind.Sphere;
                filter.gameObject.SetActive(visible);
                if (!visible) continue;
                var shape = preview.Shapes[i + 1];
                var previous = _extraGeometry[i];
                // 중심/회전만 바뀌면 메시를 재생성하지 않는다. 공급 배열 대신 형상 치수만 비교한다.
                if (filter.sharedMesh == _sphereMesh || previous.Kind != shape.Kind || previous.Size != shape.Size)
                {
                    filter.sharedMesh = DetectionWire(shape, filter.sharedMesh == _sphereMesh ? null : filter.sharedMesh,
                        _rangePoints, _rangeIndices, _rangeNormals);
                    _extraGeometry[i] = shape;
                }
                filter.transform.SetPositionAndRotation(shape.Center, shape.Rotation);
                filter.transform.localScale = Vector3.one;
            }
        }

        // 공급 계약의 전체 크기/전체 높이를 메시로 옮긴다. 물리 검색이나 함정 종류별 수치는 사용하지 않는다.
        private static Mesh DetectionWire(TrapDetectionShape shape, Mesh mesh, List<Vector3> points, List<int> indices, List<Vector3> normals)
        {
            points.Clear(); indices.Clear(); normals.Clear();
            void Segment(Vector3 a, Vector3 b)
            { int start = points.Count; points.Add(a); points.Add(b); indices.Add(start); indices.Add(start + 1); }
            if (shape.Kind == TrapDetectionShapeKind.Box)
            {
                var half = shape.Size * .5f;
                for (int axis = 0; axis < 3; axis++)
                    for (int a = -1; a <= 1; a += 2)
                        for (int b = -1; b <= 1; b += 2)
                        {
                            var from = Vector3.zero; from[axis] = -half[axis];
                            from[(axis + 1) % 3] = a * half[(axis + 1) % 3];
                            from[(axis + 2) % 3] = b * half[(axis + 2) % 3];
                            var to = from; to[axis] = half[axis]; Segment(from, to);
                        }
            }
            else
            {
                float radius = shape.Radius;
                float offset = shape.Kind == TrapDetectionShapeKind.Capsule ? shape.CapsuleBodyLength * .5f : 0;
                // 위도 고리와 경선: 캡슐은 양 반구의 중심만 몸통 길이 절반만큼 이동한다.
                for (int sign = -1; sign <= 1; sign += 2)
                    for (int latitude = 0; latitude < 4; latitude++)
                    {
                        float angle = Mathf.PI * .5f * latitude / 4;
                        AddCircle(points, indices, Vector3.up * sign * (offset + radius * Mathf.Sin(angle)),
                            Vector3.right, Vector3.forward, radius * Mathf.Cos(angle));
                    }
                for (int meridian = 0; meridian < 8; meridian++)
                {
                    float azimuth = Mathf.PI * 2 * meridian / 8;
                    Vector3 radial = new Vector3(Mathf.Cos(azimuth), 0, Mathf.Sin(azimuth));
                    Segment(radial * radius - Vector3.up * offset, radial * radius + Vector3.up * offset);
                    for (int sign = -1; sign <= 1; sign += 2)
                        for (int arc = 0; arc < 24; arc++)
                        {
                            float a = Mathf.PI * .5f * arc / 24, b = Mathf.PI * .5f * (arc + 1) / 24;
                            Segment(radial * (radius * Mathf.Cos(a)) + Vector3.up * sign * (offset + radius * Mathf.Sin(a)),
                                radial * (radius * Mathf.Cos(b)) + Vector3.up * sign * (offset + radius * Mathf.Sin(b)));
                        }
                }
            }
            // 조준 중 밀가루 높이가 매 프레임 달라져도 메시·버퍼를 재사용한다.
            if (mesh == null) { mesh = new Mesh(); mesh.MarkDynamic(); }
            mesh.name = "Preview" + shape.Kind; mesh.Clear(); mesh.SetVertices(points); mesh.SetIndices(indices, MeshTopology.Lines, 0);
            for (int i = 0; i < points.Count; i++) normals.Add(Vector3.up);
            mesh.SetNormals(normals); mesh.RecalculateBounds(); return mesh;
        }
        private void UpdateBadge(Vector3 position)
        {
            _badge.enabled = _camera != null;
            if (!_badge.enabled) return;
            Vector3 screen = _camera.WorldToScreenPoint(position);
            // 카메라 뒤/근평면 안의 설치점에 화면 앞 표식을 만들어 내지 않는다.
            _badge.enabled = screen.z > _camera.nearClipPlane;
            if (!_badge.enabled) return;
            Rect viewport = _camera.pixelRect;
            float unit = viewport.height / 1080f;
            float size = 48 * unit, margin = 24 * unit + size * .5f;
            // 반경 대신 화면상의 설치점에 붙인다. 상단 타이머와 하단 HUD 영역을 비워 둔다.
            screen.x = Mathf.Clamp(screen.x, viewport.xMin + margin, viewport.xMax - margin);
            screen.y = Mathf.Clamp(screen.y + 64 * unit, viewport.yMin + viewport.height * .18f + size * .5f,
                viewport.yMax - viewport.height * .16f - size * .5f);
            Vector3 world = _camera.ScreenToWorldPoint(screen);
            Vector3 top = _camera.ScreenToWorldPoint(screen + Vector3.up * size);
            _badge.transform.SetPositionAndRotation(world, _camera.transform.rotation);
            _badge.transform.localScale = Vector3.one * (Vector3.Distance(world, top) / _badge.sprite.bounds.size.y);
        }
        private static Mesh Circle()
        {
            var points = new List<Vector3>(); var indices = new List<int>();
            AddCircle(points, indices, Vector3.zero, Vector3.right, Vector3.forward, 1);
            return Lines(points, indices, "PreviewCircle");
        }
        private static Mesh WireSphere()
        {
            var points = new List<Vector3>(); var indices = new List<int>();
            for (int i = 1; i < 6; i++)
            {
                float angle = Mathf.PI * i / 6;
                AddCircle(points, indices, Vector3.up * Mathf.Cos(angle), Vector3.right, Vector3.forward, Mathf.Sin(angle));
            }
            for (int i = 0; i < 6; i++)
            {
                float angle = Mathf.PI * i / 6;
                AddCircle(points, indices, Vector3.zero, new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)), Vector3.up, 1);
            }
            return Lines(points, indices, "PreviewSphere");
        }
        private static void AddCircle(List<Vector3> points, List<int> indices, Vector3 center, Vector3 x, Vector3 y, float radius)
        {
            const int segments = 96; int start = points.Count;
            for (int i = 0; i < segments; i++)
            {
                float angle = Mathf.PI * 2 * i / segments;
                points.Add(center + (x * Mathf.Cos(angle) + y * Mathf.Sin(angle)) * radius);
                indices.Add(start + i); indices.Add(start + (i + 1) % segments);
            }
        }
        private static Mesh Lines(List<Vector3> points, List<int> indices, string name)
        {
            var mesh = new Mesh { name = name }; mesh.SetVertices(points); mesh.SetIndices(indices, MeshTopology.Lines, 0);
            var normals = new Vector3[points.Count]; for (int i = 0; i < normals.Length; i++) normals[i] = Vector3.up;
            mesh.normals = normals; mesh.RecalculateBounds(); return mesh;
        }
        private void OnDestroy()
        {
            // OnDisable이 억제를 반환한다. 리소스 소유권은 이 View에만 있다.
            if (_root != null) Destroy(_root);
            foreach (var filter in _extraRanges)
                if (filter != null && filter.sharedMesh != _sphereMesh) Destroy(filter.sharedMesh);
            foreach (var resource in new Object[] { _ghostMaterial, _rangeMaterial, _cutMaterial, _badgeMaterial, _sphereMesh, _cutMesh, _valid, _invalid })
                if (resource != null) Destroy(resource);
        }
    }
}
