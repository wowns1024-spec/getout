using System.Collections.Generic;
using GetOut.Network;
using TMPro;
using UnityEngine;

namespace GetOut.UI
{
    /// <summary>
    /// 머리 위 이름표를 그린다. <see cref="NameplateSource"/> 가 「누구를·이름·색」을 주면
    /// 여기서 「어디에·언제」를 맡는다.
    ///
    /// <para>
    /// <b>스크린 스페이스 오버레이다 — 월드 캔버스가 아니다.</b> 사용자 확정이 「스케일은
    /// 안 건드림 · 항상 카메라 정면 · 페이드 최소」라, 픽셀 크기가 거리에 안 변하고 빌보드가
    /// 저절로 되는 오버레이가 맞다. 라벨은 매 프레임 <c>WorldToScreenPoint(머리)</c> 로 옮긴다.
    /// </para>
    ///
    /// <para>
    /// <b>집합은 <see cref="NameplateSource.Changed"/> 에서만, 자리는 매 프레임.</b>
    /// 이름·색·개수는 아바타가 뜨고 질 때만 바뀌므로 그때 라벨 풀을 맞춘다(TMP 글자 재생성을
    /// 매 프레임 하지 않으려는 것). <c>LateUpdate</c> 는 자리·가림·페이드만 본다 — 카메라·아바타가
    /// 다 움직인 뒤라야 위치가 맞다.
    /// </para>
    ///
    /// <para>
    /// <b>가림(occlusion).</b> 사용자 확정 — 시야가 막히면 숨긴다. 카메라→머리 레이캐스트로
    /// 매 프레임 판정한다. <see cref="occluders"/> 는 <b>벽·환경 레이어</b>로 두어야 한다 —
    /// 플레이어 콜라이더를 포함하면 남의 몸에 가려 이름이 깜빡인다. 끝점의 자기 머리 콜라이더를
    /// 피하려고 <see cref="occlusionMargin"/> 만큼 앞에서 끊는다.
    /// </para>
    /// </summary>
    public sealed class NameplateView : MonoBehaviour
    {
        [Header("라벨")]
        [SerializeField]
        [Tooltip("로비 폰트가 박힌 TMP 라벨 프리팹. 이 밑으로 복제해 풀로 쓴다.")]
        private TMP_Text labelPrefab;

        [SerializeField]
        [Tooltip("라벨이 붙는 오버레이 캔버스의 RectTransform. 비우면 이 오브젝트의 RectTransform.")]
        private RectTransform container;

        [Header("색 (아군은 로비 기본색으로 맞춘다)")]
        [SerializeField] private Color allyColor = Color.white;
        [SerializeField] private Color enemyColor = Color.red;

        [Header("자리")]
        [SerializeField]
        [Tooltip("머리 앵커 위로 얼마나 더 띄울지(월드 단위).")]
        private Vector3 worldOffset = new Vector3(0f, 0.35f, 0f);

        [Header("가림")]
        [SerializeField]
        [Tooltip("시야를 막는 레이어 — 벽·환경만. 플레이어는 넣지 말 것.")]
        private LayerMask occluders = ~0;

        [SerializeField]
        [Tooltip("머리 앞에서 이만큼 끊어 자기 콜라이더를 피한다(월드 단위).")]
        private float occlusionMargin = 0.5f;

        [Header("거리 페이드 (최소)")]
        [SerializeField]
        [Tooltip("이 거리부터 알파를 내리기 시작한다(월드 단위).")]
        private float fadeStartDistance = 18f;

        [SerializeField]
        [Tooltip("이 거리에서 알파가 최소값까지 내려간다.")]
        private float fadeEndDistance = 30f;

        [SerializeField]
        [Range(0f, 1f)]
        [Tooltip("먼 거리에서도 남기는 최소 알파. 「페이드 최소」라 0 이 아니다.")]
        private float minFarAlpha = 0.4f;

        private NetworkServices _services;
        private NameplateSource _source;
        private Camera _camera;

        // 라벨 풀. 인덱스가 곧 Entries 인덱스다 — 집합을 맞출 때 같은 순서로 채운다.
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
        /// (<c>CombatHealthInstaller.IsLocalMatchReady</c> 와 같은 게이트).
        /// </summary>
        public void Initialize(NetworkServices services, int sceneHandle, Camera camera)
        {
            _services = services;
            _camera = camera;

            if (container == null) { container = GetComponent<RectTransform>(); }

            _source = new NameplateSource(services, sceneHandle);
            _source.Changed += MarkDirty;

            _dirty = true;   // 첫 프레임에 현재 목록을 한 번 맞춘다
        }

        private void MarkDirty() => _dirty = true;

        private void LateUpdate()
        {
            if (_source == null) { return; }

            // 카메라가 사라졌으면(씬 전환 도중) 다시 잡아 본다. 그래도 없으면 이번 프레임은 건다.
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
                var label = _labels[i];

                if (i >= entries.Count) { label.Group.alpha = 0f; continue; }

                Place(label, entries[i]);
            }
        }

        /// <summary>개수·이름·색을 목록에 맞춘다. <see cref="NameplateSource.Changed"/> 뒤 한 번.</summary>
        private void Reconcile(IReadOnlyList<NameplateEntry> entries)
        {
            while (_labels.Count < entries.Count) { _labels.Add(CreateLabel()); }

            for (var i = 0; i < _labels.Count; i++)
            {
                var label = _labels[i];

                if (i >= entries.Count)
                {
                    label.Group.alpha = 0f;   // 남는 라벨은 꺼 둔다. 파괴하지 않고 재사용한다.
                    continue;
                }

                var entry = entries[i];

                label.Text.text = entry.Name;
                label.Text.color = entry.Relation == NameplateRelation.Enemy ? enemyColor : allyColor;
            }
        }

        /// <summary>이 라벨을 대상 머리 위 화면 좌표에 놓고, 가림·거리로 알파를 정한다.</summary>
        private void Place(Label label, NameplateEntry entry)
        {
            // 앵커가 디스폰 도중 파괴됐을 수 있다. 다음 Changed 가 목록에서 걷어낸다 — 여기선 숨긴다.
            if (entry.Head == null) { label.Group.alpha = 0f; return; }

            var headWorld = entry.Head.position + worldOffset;
            var screen = _camera.WorldToScreenPoint(headWorld);

            // z <= 0 이면 카메라 뒤다. 그대로 두면 화면에 뒤집혀 나타난다.
            if (screen.z <= 0f) { label.Group.alpha = 0f; return; }

            if (IsOccluded(headWorld, screen.z)) { label.Group.alpha = 0f; return; }

            label.Rect.position = new Vector3(screen.x, screen.y, 0f);
            label.Group.alpha = FadeAlpha(screen.z);
        }

        /// <summary>카메라와 머리 사이에 벽이 있나. 끝점의 자기 콜라이더는 <see cref="occlusionMargin"/> 로 피한다.</summary>
        private bool IsOccluded(Vector3 headWorld, float distance)
        {
            var camPos = _camera.transform.position;
            var dir = headWorld - camPos;
            var reach = distance - occlusionMargin;

            if (reach <= 0f) { return false; }   // 아주 가까우면 가릴 벽이 낄 자리가 없다

            return Physics.Raycast(camPos, dir.normalized, reach, occluders, QueryTriggerInteraction.Ignore);
        }

        /// <summary>거리 페이드 — 최소. <see cref="fadeStartDistance"/> 까지 1, 그 뒤 <see cref="minFarAlpha"/> 까지만 내린다.</summary>
        private float FadeAlpha(float distance)
        {
            if (distance <= fadeStartDistance) { return 1f; }

            var t = Mathf.InverseLerp(fadeStartDistance, fadeEndDistance, distance);
            return Mathf.Lerp(1f, minFarAlpha, t);
        }

        private void HideAll()
        {
            for (var i = 0; i < _labels.Count; i++) { _labels[i].Group.alpha = 0f; }
        }

        private Label CreateLabel()
        {
            var text = Instantiate(labelPrefab, container);
            var rect = text.rectTransform;

            // 알파는 CanvasGroup 으로 준다 — TMP 색을 매 프레임 다시 쓰면 정점색 갱신이 돈다.
            var group = text.GetComponent<CanvasGroup>();
            if (group == null) { group = text.gameObject.AddComponent<CanvasGroup>(); }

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
