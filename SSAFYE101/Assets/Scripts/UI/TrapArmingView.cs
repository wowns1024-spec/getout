using System.Collections.Generic;
using System.Globalization;
using GetOut.Interaction;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Tables;

namespace GetOut.UI
{
    /// <summary>자기 씬의 공개 목록에 있는 준비 중 함정만 표시한다. 은닉·활성화 판정은 공급자가 맡는다.</summary>
    public sealed class TrapArmingView : MonoBehaviour
    {
        private sealed class Marker
        {
            public GameObject Root;
            public RectTransform LabelRoot;
            public TMP_Text Label;
            public LobbyRadialSegmentGraphic[] Segments;
            public LineRenderer[] Brackets;
            public bool Seen;
            public int Tenths = -1, Filled = -1;
            public bool Korean;
            public Material TextMaterial;
        }
        private readonly Dictionary<int, Marker> _markers = new();
        private readonly List<int> _removed = new();
        private ILobbyPlayerMarkerSource _cameraSource;
        private StringTable _ko, _en;
        private Material _bracketMaterial;
        private bool _allowed;
        private int _scene;
        public int VisibleCount { get; private set; }
#if UNITY_EDITOR
        public Camera ReviewCamera { get; set; }
#endif
        private void Awake()
        {
            _scene = gameObject.scene.handle;
            _cameraSource = new LobbyPlayerMarkerSource(gameObject, null);
            _ko = Resources.Load<StringTable>("UI/TrapLoadoutKo"); _en = Resources.Load<StringTable>("UI/TrapLoadoutEn");
            var shader = Resources.Load<Shader>("UI/TrapPreview");
            if (shader != null)
            {
                _bracketMaterial = new Material(shader);
                _bracketMaterial.SetColor("_Color", LobbyUiTokens.HomeownerAmber);
                _bracketMaterial.SetFloat("_DepthTest", 4); // 벽 뒤로 표시되는 전역 마커를 만들지 않는다.
            }
        }
        public void SetPresentationAllowed(bool allowed)
        { _allowed = allowed; if (!allowed) Hide(); }
        private void LateUpdate()
        {
            var camera = _cameraSource.ViewCamera;
#if UNITY_EDITOR
            if (camera == null) camera = ReviewCamera;
#endif
            if (!_allowed || !UiLanguage.IsReady || camera == null || _bracketMaterial == null)
            { Hide(); return; }
            // 승인된 준비 괄호의 느린 밝기 변화. 시간 문구·진행 링·활성 판정은 피드 값만 따른다.
            float pulse = .65f - .2f * Mathf.Cos((float)(Time.unscaledTimeAsDouble % 1) * Mathf.PI * 2);
            _bracketMaterial.SetColor("_Color", LobbyUiTokens.WithAlpha(LobbyUiTokens.HomeownerAmber, pulse));
            foreach (var marker in _markers.Values) marker.Seen = false;
            VisibleCount = 0;
            foreach (var trap in PlacedTrapsFeed.Get(_scene))
            {
                if (trap.State != PlacedTrapState.Arming) continue;
                Vector3 screen = camera.WorldToViewportPoint(trap.Position);
                if (screen.z <= camera.nearClipPlane || screen.x < 0 || screen.x > 1 || screen.y < 0 || screen.y > 1) continue;
                if (!_markers.TryGetValue(trap.PlacementId, out var marker))
                { marker = Create(trap.PlacementId); _markers.Add(trap.PlacementId, marker); }
                marker.Seen = true; marker.Root.SetActive(true); VisibleCount++;
                marker.Root.transform.SetPositionAndRotation(trap.Position + trap.Rotation * Vector3.up * .035f, trap.Rotation);
                // 월드 고정 크기이며 가장자리 고정·거리 안내·투시를 사용하지 않는다.
                marker.LabelRoot.SetPositionAndRotation(trap.Position + camera.transform.up * .4f, camera.transform.rotation);
                int tenths = float.IsNaN(trap.ArmingRemainingSeconds) || float.IsInfinity(trap.ArmingRemainingSeconds) ? 0 :
                    Mathf.Max(0, Mathf.CeilToInt(trap.ArmingRemainingSeconds * 10));
                if (marker.Tenths != tenths || marker.Korean != UiLanguage.IsKorean)
                {
                    marker.Tenths = tenths; marker.Korean = UiLanguage.IsKorean;
                    var copy = marker.Korean ? _ko : _en;
                    marker.Label.text = (copy?.GetEntry("work-arming")?.LocalizedValue ?? "") + "\n" +
                        string.Format(CultureInfo.InvariantCulture, copy?.GetEntry("work-seconds")?.LocalizedValue ?? "{0}", (tenths / 10f).ToString("0.0", CultureInfo.InvariantCulture));
                }
                int filled = Mathf.Clamp(Mathf.CeilToInt(trap.ArmProgress01 * 12), 0, 12);
                if (marker.Filled != filled)
                {
                    marker.Filled = filled;
                    for (int i = 0; i < marker.Segments.Length; i++) marker.Segments[i].color =
                        LobbyUiTokens.WithAlpha(LobbyUiTokens.HomeownerAmber, i < filled ? 1 : .3f);
                }
            }
            _removed.Clear();
            foreach (var pair in _markers) if (!pair.Value.Seen) _removed.Add(pair.Key);
            foreach (int id in _removed) { Destroy(_markers[id].TextMaterial); Destroy(_markers[id].Root); _markers.Remove(id); }
        }
        private Marker Create(int id)
        {
            var marker = new Marker { Root = new GameObject("TrapArming-" + id), Segments = new LobbyRadialSegmentGraphic[12], Brackets = new LineRenderer[2] };
            marker.Root.transform.SetParent(transform, false);
            var rect = PersonalStatusHudElements.Rect("ArmingLabel", marker.Root.transform);
            rect.pivot = new Vector2(.5f, .5f); rect.sizeDelta = new Vector2(180, 100); rect.localScale = Vector3.one * .0035f;
            var canvas = rect.gameObject.AddComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace;
            marker.LabelRoot = rect;
            marker.Label = PersonalStatusHudElements.Label("ArmingText", rect, 18, LobbyUiTokens.FontFace.NotoMedium);
            marker.Label.alignment = TextAlignmentOptions.Center;
            marker.TextMaterial = new Material(marker.Label.fontSharedMaterial);
            marker.TextMaterial.EnableKeyword("OUTLINE_ON");
            marker.TextMaterial.SetColor(ShaderUtilities.ID_OutlineColor, LobbyUiTokens.InkNavy);
            marker.TextMaterial.SetFloat(ShaderUtilities.ID_OutlineWidth, .35f);
            marker.TextMaterial.EnableKeyword("UNDERLAY_ON");
            marker.TextMaterial.SetColor("_UnderlayColor", LobbyUiTokens.InkNavy);
            marker.TextMaterial.SetFloat("_UnderlayDilate", 1f);
            marker.TextMaterial.SetFloat("_UnderlaySoftness", 0f);
            marker.Label.fontSharedMaterial = marker.TextMaterial;
            marker.Label.UpdateMeshPadding();
            PersonalStatusHudElements.Place(marker.Label.rectTransform, 0, 0, 180, 60);
            for (int i = 0; i < 12; i++)
            {
                var segment = PersonalStatusHudElements.Rect("ArmingSegment" + i, rect).gameObject.AddComponent<LobbyRadialSegmentGraphic>();
                PersonalStatusHudElements.Place(segment.rectTransform, 90, -80, 0, 0);
                segment.Configure(90 - (i + 1) * 30 + 3, 90 - i * 30 - 3, 17, 21, LobbyUiTokens.HomeownerAmber);
                marker.Segments[i] = segment;
            }
            for (int side = 0; side < 2; side++)
            {
                var line = new GameObject("ArmingBracket" + side).AddComponent<LineRenderer>();
                line.transform.SetParent(marker.Root.transform, false); line.useWorldSpace = false;
                line.sharedMaterial = _bracketMaterial; line.widthMultiplier = .018f; line.positionCount = 17;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; line.receiveShadows = false;
                for (int i = 0; i < 17; i++)
                {
                    float angle = (side * 180 - 35 + 70f * i / 16) * Mathf.Deg2Rad;
                    line.SetPosition(i, new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * .25f);
                }
                marker.Brackets[side] = line;
            }
            return marker;
        }
        private void Hide() { VisibleCount = 0; foreach (var marker in _markers.Values) marker.Root.SetActive(false); }
        private void OnDisable() { Hide(); _cameraSource?.Clear(); }
        private void OnDestroy()
        {
            foreach (var marker in _markers.Values) if (marker.TextMaterial != null) Destroy(marker.TextMaterial);
            if (_bracketMaterial != null) Destroy(_bracketMaterial);
        }
    }
}
