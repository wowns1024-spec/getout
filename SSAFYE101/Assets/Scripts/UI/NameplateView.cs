using System.Collections.Generic;
using GetOut.Network;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GetOut.UI
{
    /// <summary>
    /// 머리 위 이름표를 그린다. <see cref="NameplateSource"/> 가 「누구를·이름·색」을 주면
    /// 여기서 「어디에·언제」를 맡는다.
    ///
    /// <para>
    /// <b>UI 를 코드로 세운다 — 프리팹이 없다.</b> 이 저장소의 HUD 관례다
    /// (<c>CombatHudView.Build</c> 와 같은 꼴). 캔버스도 라벨도 코드로 만들고,
    /// 폰트·색은 로비 리소스에서 가져와 <b>로비와 같게</b> 맞춘다(사용자 확정).
    /// </para>
    ///
    /// <para>
    /// <b>스크린 스페이스 오버레이다.</b> 사용자 확정이 「스케일 불변 · 항상 카메라 정면 ·
    /// 페이드 최소」라, 픽셀 크기가 거리에 안 변하고 빌보드가 저절로 되는 오버레이가 맞다.
    /// 라벨은 매 프레임 <c>WorldToScreenPoint(머리)</c> 로 옮긴다.
    /// </para>
    ///
    /// <para>
    /// <b>집합은 <see cref="NameplateSource.Changed"/> 에서만, 자리는 매 프레임.</b>
    /// 이름·색·개수는 아바타가 뜨고 질 때만 바뀌므로 그때 라벨 풀을 맞춘다(TMP 글자 재생성을
    /// 매 프레임 하지 않으려는 것). <c>LateUpdate</c> 는 자리·가림·페이드만 본다 —
    /// 카메라·아바타가 다 움직인 뒤라야 위치가 맞다.
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NameplateView : MonoBehaviour
    {
        // 로비와 같은 색. 아군은 로비 기본 글자색(따뜻한 아이보리 ≈ 흰), 적은 로비 팔레트의 빨강.
        private static readonly Color AllyColor = LobbyUiTokens.WarmIvory;
        private static readonly Color EnemyColor = LobbyUiTokens.Error;

        [Header("자리")]
        [SerializeField]
        [Tooltip("머리 앵커 위로 얼마나 더 띄울지(월드 단위). 캡슐(높이 2, 피벗 발밑) 위로 살짝.")]
        private Vector3 worldOffset = new Vector3(0f, 2.1f, 0f);

        [Header("가림")]
        [SerializeField]
        [Tooltip("시야를 막는 레이어 — 벽·환경만. 플레이어는 넣지 말 것.")]
        private LayerMask occluders = ~0;

        [SerializeField]
        [Tooltip("머리 앞에서 이만큼 끊어 자기 콜라이더를 피한다(월드 단위).")]
        private float occlusionMargin = 0.5f;

        [Header("거리 페이드 (최소)")]
        [SerializeField] private float fadeStartDistance = 18f;
        [SerializeField] private float fadeEndDistance = 30f;
        [SerializeField, Range(0f, 1f)] private float minFarAlpha = 0.4f;

        private NameplateSource _source;
        private Camera _camera;
        private RectTransform _container;

        private readonly List<Label> _labels = new();
        private bool _dirty;

        private sealed class Label
        {
            public readonly RectTransform Rect;
            public readonly TMP_Text Text;
            public readonly CanvasGroup Group;

            public Label(RectTransform rect, TMP_Text text, CanvasGroup group)
            {
                Rect = rect;
                Text = text;
                Group = group;
            }
        }

        /// <summary>
        /// installer 가 부른다. 경기·로컬 카메라가 준비된 뒤여야 한다
        /// (<c>CombatHealthInstaller.IsLocalMatchReady</c> 게이트).
        /// </summary>
        public void Initialize(NetworkServices services, int sceneHandle, Camera camera)
        {
            _camera = camera;
            BuildCanvas();

            _source = new NameplateSource(services, sceneHandle);
            _source.Changed += MarkDirty;
            _dirty = true;
        }

        private void MarkDirty() => _dirty = true;

        // 오버레이 캔버스를 코드로 세운다 (CombatHudView.Build 와 같은 방식).
        private void BuildCanvas()
        {
            if (_container != null) { return; }

            var canvasObject = new GameObject("NameplateCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasObject.transform.SetParent(transform, false);

            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // 체력 HUD(11) 보다 뒤에 둔다 — 머리표가 HUD 를 덮지 않게.
            canvas.sortingOrder = 5;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1;

            _container = canvasObject.GetComponent<RectTransform>();
        }

        private void LateUpdate()
        {
            if (_source == null) { return; }

            if (_camera == null) { _camera = Camera.main; }
            if (_camera == null) { HideAll(); return; }

            var entries = _source.Entries;

            if (_dirty)
            {
                Reconcile(entries);
                _dirty = false;
            }

            for (var i = 0; i < _labels.Count; i++)
            {
                if (i >= entries.Count) { _labels[i].Group.alpha = 0f; continue; }
                Place(_labels[i], entries[i]);
            }
        }

        // 개수·이름·색을 목록에 맞춘다. Changed 뒤 한 번.
        private void Reconcile(IReadOnlyList<NameplateEntry> entries)
        {
            while (_labels.Count < entries.Count) { _labels.Add(CreateLabel()); }

            for (var i = 0; i < _labels.Count; i++)
            {
                var label = _labels[i];

                if (i >= entries.Count) { label.Group.alpha = 0f; continue; }

                var entry = entries[i];

                label.Text.text = entry.Name;
                label.Text.color = entry.Relation == NameplateRelation.Enemy ? EnemyColor : AllyColor;

                // 글자 폭에 맞춰 칸을 잡는다. 가운데 정렬이라 자리는 화면 좌표로만 옮기면 된다.
                label.Rect.sizeDelta = new Vector2(label.Text.preferredWidth + 8f, label.Text.preferredHeight + 4f);
            }
        }

        private void Place(Label label, NameplateEntry entry)
        {
            if (entry.Head == null) { label.Group.alpha = 0f; return; }

            var headWorld = entry.Head.position + worldOffset;
            var screen = _camera.WorldToScreenPoint(headWorld);

            if (screen.z <= 0f) { label.Group.alpha = 0f; return; }               // 카메라 뒤
            if (IsOccluded(headWorld, screen.z)) { label.Group.alpha = 0f; return; } // 벽 뒤

            label.Rect.position = new Vector3(screen.x, screen.y, 0f);
            label.Group.alpha = FadeAlpha(screen.z);
        }

        private bool IsOccluded(Vector3 headWorld, float distance)
        {
            var camPos = _camera.transform.position;
            var reach = distance - occlusionMargin;

            if (reach <= 0f) { return false; }

            return Physics.Raycast(camPos, (headWorld - camPos).normalized, reach, occluders, QueryTriggerInteraction.Ignore);
        }

        private float FadeAlpha(float distance)
        {
            if (distance <= fadeStartDistance) { return 1f; }
            return Mathf.Lerp(1f, minFarAlpha, Mathf.InverseLerp(fadeStartDistance, fadeEndDistance, distance));
        }

        private void HideAll()
        {
            for (var i = 0; i < _labels.Count; i++) { _labels[i].Group.alpha = 0f; }
        }

        private Label CreateLabel()
        {
            var go = new GameObject("Nameplate", typeof(RectTransform));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(_container, false);
            rect.pivot = new Vector2(0.5f, 0.5f);

            var text = go.AddComponent<TextMeshProUGUI>();
            text.font = LobbyUiResources.LoadFont(LobbyUiTokens.LabelL.Face);   // 로비 폰트(NotoMedium)
            text.fontSize = LobbyUiTokens.LabelL.Size;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.richText = false;
            text.raycastTarget = false;

            // 알파는 CanvasGroup 으로 — TMP 색을 매 프레임 다시 쓰면 정점색 갱신이 돈다.
            var group = go.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            group.alpha = 0f;   // 자리를 잡기 전 한 프레임 깜빡이지 않게 꺼서 시작

            return new Label(rect, text, group);
        }

        private void OnDestroy()
        {
            if (_source == null) { return; }

            _source.Changed -= MarkDirty;
            _source.Dispose();
            _source = null;
        }
    }
}
