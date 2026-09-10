using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 설치 미리보기의 임시 고스트 — 감지 반경 크기의 얇은 원반을 조준 지점에 초록(설치 가능)/빨강(불가)으로
    // 그린다. 판정·위치는 어댑터(NetworkTrapPlacementAuthority.Preview)가 내고 여기는 그리기만 한다.
    //
    // 자리표시다: 함정 외형 고스트·감지 반경 링·사유 아이콘 등 실물 에셋은 UI 몫이고, UI 뷰가 붙으면 어댑터의
    // "임시 고스트 부착"을 끄고 이 컴포넌트를 빼면 된다. 콜라이더를 두지 않는다 — 고스트가 조준 광선·설치
    // 지점 측정에 걸리면 안 된다.
    [RequireComponent(typeof(NetworkTrapPlacementAuthority))]
    public sealed class TrapPlacementPreviewView : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly Color ValidColor = new Color(0.2f, 0.9f, 0.3f, 1f);
        private static readonly Color InvalidColor = new Color(0.95f, 0.2f, 0.2f, 1f);
        private const float DiscThickness = 0.02f;

        private NetworkTrapPlacementAuthority _authority;
        private Transform _ghost;
        private Renderer _renderer;
        private Material _material;
        private MaterialPropertyBlock _block;
        private bool _lastValid;
        private bool _hasLastValid;

        private void Awake()
        {
            _authority = GetComponent<NetworkTrapPlacementAuthority>();
        }

        private void LateUpdate()
        {
            TrapPlacementPreview preview = _authority.Preview;
            if (!preview.IsShown)
            {
                if (_ghost != null && _ghost.gameObject.activeSelf)
                {
                    _ghost.gameObject.SetActive(false);
                }
                return;
            }
            if (_ghost == null)
            {
                BuildGhost();
            }
            if (!_ghost.gameObject.activeSelf)
            {
                _ghost.gameObject.SetActive(true);
            }
            // 원반 중심을 표면에서 두께 절반만큼 띄운다 — 바닥과 겹쳐 깜빡이지 않게.
            _ghost.SetPositionAndRotation(preview.Position + preview.Rotation * Vector3.up * (DiscThickness * 0.5f), preview.Rotation);
            float diameter = Mathf.Max(0.05f, preview.DetectionRadius * 2f);
            // 원기둥 프리미티브는 지름 1·높이 2 — 스케일 y는 높이의 절반이다.
            _ghost.localScale = new Vector3(diameter, DiscThickness * 0.5f, diameter);
            if (!_hasLastValid || _lastValid != preview.IsValid)
            {
                _hasLastValid = true;
                _lastValid = preview.IsValid;
                Color color = preview.IsValid ? ValidColor : InvalidColor;
                _block.SetColor(BaseColorId, color);
                _block.SetColor(ColorId, color);
                _renderer.SetPropertyBlock(_block);
            }
        }

        private void BuildGhost()
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "TrapPlacementGhost [임시 고스트 — UI 실물 착륙 전 자리표시]";
            Collider collider = go.GetComponent<Collider>();
            if (collider != null)
            {
                Destroy(collider);
            }
            // 아바타 자식으로 두면 아바타와 함께 사라진다. 월드 포즈는 매 프레임 덮어쓴다.
            go.transform.SetParent(transform, false);
            _ghost = go.transform;
            _renderer = go.GetComponent<Renderer>();
            _renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Color");
            }
            if (shader != null)
            {
                _material = new Material(shader);
                _renderer.sharedMaterial = _material;
            }
            _block = new MaterialPropertyBlock();
        }

        private void OnDestroy()
        {
            if (_material != null)
            {
                Destroy(_material);
            }
        }
    }
}
