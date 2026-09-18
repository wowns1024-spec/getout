using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    /// <summary>
    /// 금고를 <b>집주인 화면에서만</b> 강조한다 — 벽 너머로, 경기 내내 (S15P21E101-455).
    ///
    /// <para>
    /// <b>왜 집주인만인가.</b> 금고는 도둑이 <b>찾아야 하는</b> 목표물이고 집주인은 <b>지켜야 하는</b>
    /// 물건이다. 자기 집이니 어디 있는지 아는 것이 맞고, 도둑에게는 찾는 것이 놀이다 —
    /// 그래서 -453 에서 금고를 밝게 칠한 것(도둑이 눈으로 찾게)과 이 강조는 서로 다른 축이다.
    /// </para>
    ///
    /// <para>
    /// <b>표시는 셸 아웃라인이다</b>(<c>GetOut/SafeHighlight</c>). 원본을 법선 방향으로 부풀려
    /// 뒷면만 그리므로, 금고가 눈에 보일 때는 테두리만 삐져나오고 벽에 가려지면 셸 전체가
    /// 실루엣으로 남는다. 「가까우면 조용하고 멀면 위치를 알려주는」 것이 한 패스로 나온다.
    /// </para>
    ///
    /// <para>
    /// ⚠️ <b>도둑 화면에서는 아무것도 만들지 않는다.</b> 셸은 처음 켜질 때 만든다 — 도둑으로 도는
    /// 판에서는 오브젝트도 재질도 생기지 않는다. 역할은 경기 중 바뀌지 않지만 <b>늦게 정해지므로</b>
    /// (명부가 서기 전에는 조회가 실패한다) 매 프레임 묻는다. 값 비교로 끊어 실제 토글은 바뀔 때만 한다.
    /// </para>
    /// </summary>
    [RequireComponent(typeof(NetworkSafeAuthority))]
    [DisallowMultipleComponent]
    public sealed class SafeHighlightView : NetworkBehaviour
    {
        /// <summary>
        /// 셸 셰이더. <b>프리팹에서 물려 둔다</b> — <c>Shader.Find</c> 만으로는 빌드에 안 실린다
        /// (Resources 밖의 셰이더는 참조가 있어야 포함된다).
        /// </summary>
        [SerializeField] private Shader _shader;

        /// <summary>강조 색. 금고의 회색·금색과 부딪히지 않는 주황 계열이 기본이다.</summary>
        [SerializeField] private Color _color = new Color(1f, 0.78f, 0.25f, 0.85f);

        /// <summary>부풀리는 두께(오브젝트 공간 — 금고 스케일이 곱해진다).</summary>
        [SerializeField] private float _thickness = 0.02f;

        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int ThicknessId = Shader.PropertyToID("_Thickness");

        private readonly List<Renderer> _shells = new List<Renderer>();
        private MaterialPropertyBlock _block;
        private Material _material;
        private bool _built;
        private bool _buildFailed;
        private bool _shown;

        /// <summary>지금 강조가 켜져 있는가 — 검증용(하네스가 역할별로 읽는다).</summary>
        public bool IsShown => _shown;

        /// <summary>만들어진 셸 개수 — 검증용. 0 이면 아직 안 만들었거나 그릴 메시가 없다.</summary>
        public int ShellCount => _shells.Count;

        public override void Render()
        {
            bool show = ShouldShow();
            if (show && !_built && !_buildFailed)
            {
                Build();
            }
            if (_shown == show)
            {
                return;
            }
            _shown = show;
            for (int i = 0; i < _shells.Count; i++)
            {
                if (_shells[i] != null)
                {
                    _shells[i].enabled = show;
                }
            }
        }

        /// <summary>
        /// 이 피어의 로컬 플레이어가 집주인인가.
        ///
        /// <para>
        /// <b>입력 권한자가 아니라 로컬 플레이어를 묻는다.</b> 금고의 입력 권한은 지금 조작하는
        /// 도둑에게 있거나 아무에게도 없다 — 내 화면에 무엇을 그릴지는 <b>내가 누구인가</b>로 정한다.
        /// </para>
        /// </summary>
        private bool ShouldShow()
        {
            if (Runner == null || Runner.LocalPlayer == PlayerRef.None)
            {
                return false;
            }
            InteractionLedgerContext context = InteractionLedgerContext.FindInScene(gameObject.scene);
            if (context == null)
            {
                return false;
            }
            return context.TryGetRole(ActorIds.From(Runner.LocalPlayer), out PlayerRole role)
                && role == PlayerRole.Homeowner;
        }

        /// <summary>
        /// 금고의 메시마다 셸을 하나씩 세운다.
        ///
        /// <para>
        /// <b>원본의 자식으로 둔다.</b> 로컬 트랜스폼을 항등으로 두면 문짝처럼 움직이는 부품도
        /// 따로 좇을 것 없이 그대로 따라간다 — 금고 문은 열리면서 도는데, 월드에 따로 세우면
        /// 그 회전을 매 프레임 베껴야 한다.
        /// </para>
        /// </summary>
        private void Build()
        {
            Shader shader = _shader != null ? _shader : Shader.Find("GetOut/SafeHighlight");
            if (shader == null)
            {
                Debug.LogWarning($"[{nameof(SafeHighlightView)}] 셸 셰이더가 없습니다 — 강조를 건너뜁니다.", this);
                _buildFailed = true;
                return;
            }
            _material = new Material(shader) { name = "SafeHighlight (런타임)" };
            _material.SetColor(ColorId, _color);
            _material.SetFloat(ThicknessId, _thickness);
            _block = new MaterialPropertyBlock();

            MeshFilter[] filters = GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < filters.Length; i++)
            {
                MeshFilter filter = filters[i];
                Renderer source = filter.GetComponent<Renderer>();
                if (filter.sharedMesh == null || source == null)
                {
                    continue;
                }
                GameObject shell = new GameObject("SafeHighlightShell");
                shell.transform.SetParent(filter.transform, false);
                shell.layer = filter.gameObject.layer;
                shell.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                MeshRenderer renderer = shell.AddComponent<MeshRenderer>();
                // 서브메시가 여럿이면 재질도 그만큼 있어야 전부 그려진다(원본과 같은 규칙).
                Material[] materials = new Material[filter.sharedMesh.subMeshCount];
                for (int m = 0; m < materials.Length; m++)
                {
                    materials[m] = _material;
                }
                renderer.sharedMaterials = materials;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.enabled = false;   // 켜는 것은 Render 가 한다

                // <b>부품 스케일로 두께를 나눈다.</b> 부풀림이 오브젝트 공간이라 그냥 두면 같은 값이
                // 부품마다 다른 굵기로 나온다 — 이 금고는 얇은 판(0.05)과 몸통(1.8)이 한 프리팹에
                // 섞여 있어 판만 뭉툭해진다. 월드에서 고르게 보이도록 가장 큰 축으로 나눈다
                // (비균등 스케일이면 완전히 같지는 않지만 테두리로는 눈에 띄지 않는다).
                Vector3 lossy = filter.transform.lossyScale;
                float widest = Mathf.Max(Mathf.Abs(lossy.x), Mathf.Max(Mathf.Abs(lossy.y), Mathf.Abs(lossy.z)));
                _block.SetFloat(ThicknessId, _thickness / Mathf.Max(widest, 1e-4f));
                renderer.SetPropertyBlock(_block);

                _shells.Add(renderer);
            }
            _built = true;
            if (_shells.Count == 0)
            {
                Debug.LogWarning($"[{nameof(SafeHighlightView)}] 그릴 메시를 못 찾았습니다 — 금고 외형이 MeshFilter 가 아닐 수 있습니다.", this);
            }
        }

        private void OnDestroy()
        {
            // 셸은 자식이라 금고와 함께 사라진다. 재질만 우리 것이다.
            if (_material != null)
            {
                Destroy(_material);
            }
        }
    }
}
