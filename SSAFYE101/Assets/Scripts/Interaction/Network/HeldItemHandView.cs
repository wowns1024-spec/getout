using Fusion;
using GetOut.Core;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 손에 든 것을 3인칭으로 보여준다 — 복제된 HeldItem 을 읽어 오른손 뼈 아래에 종류별 모형을 건다.
    //
    // <b>왜 Interaction 인가.</b> 값도 우리 것이고(IInteractionStateQuery.HeldItem) 모형도 우리 것이다
    // (GroundItem.prefab 의 Visuals/Kind_*). 아바타 모델이 Humanoid 리그라 손 뼈를 런타임에 얻으므로
    // 소켓을 프리팹에 미리 만들어 둘 필요가 없고, 그래서 <b>Player 소유인 Capsule.prefab 을 안 건드린다</b>
    // (-355/MR !340 에서 남의 프리팹 수정이 되돌려진 전례).
    //
    // 부착은 AimProbe 와 같은 GetOrAttach 다 — 인스펙터 값이 없어 자동 부착이 안전하다.
    //
    // <b>모든 피어에서 돈다.</b> HeldItem 이 복제 상태라 남의 아바타에서도 읽히고, 그래서 남이 든 것이
    // 내 화면에 보인다. 판정·장부는 건드리지 않는 표시 전용 층이다(GroundItemKindView 와 같은 성격).
    //
    // <b>1인칭은 안 보여준다.</b> 내 아바타는 PlayerLookController 가 몸 전체를 ShadowsOnly 로 돌리므로
    // 손 모형만 남으면 도구가 허공에 뜬다. 같은 처리를 모형에도 걸어 몸과 일관되게 한다.
    // 1인칭 전용 표시(카메라 밑에 도구만 띄우기 등)는 별도 판단이다.
    [DisallowMultipleComponent]
    public sealed class HeldItemHandView : MonoBehaviour
    {
        // 첫 프레임에 반드시 한 번 적용되게 하는 센티널. None 으로 두면 맨손으로 시작하는 배우에서
        // 「이미 맞다」로 읽혀 소켓조차 만들지 않는다.
        private const HeldItemKind Unapplied = (HeldItemKind)byte.MaxValue;

        // 종류별로 손에 쥐는 자세. 바닥 모형은 눕혀 놓은 기준(긴 축이 수평)이라 그대로 달면 손등에 박힌다.
        //
        // <b>기준은 실측이다.</b> 손 뼈의 로컬 축을 재 보면 +Y 가 손목에서 손가락으로 뻗는 방향이고
        // (팔뚝 → 손 방향을 손 로컬로 풀면 (0.09, 1.00, -0.02)), +Z 가 캐릭터 정면 쪽이다
        // (월드로 (-0.35, 0.23, 0.91)). 뼈의 월드 축척은 약 1.22 다.
        //
        // <b>긴 축은 +Z 로 보낸다 — +Y 가 아니다.</b> 주먹으로 쥔 자루는 손가락 방향에 <b>수직</b>이다
        // (망치를 쥔 손을 생각하면 된다). 처음에 +Y 로 보냈다가 실측에서 걸렀다 —
        // 팔이 내려간 기본 자세에서 방망이가 손에서 아래로 뻗어 바닥을 0.32m 뚫었다.
        //
        // <b>어느 끝을 쥐는지는 모형마다 다르다.</b> 모형은 긴 축의 가운데가 원점이라 길이 절반만큼
        // 밀면 한쪽 끝이 손에 오는데, <b>그 끝이 손잡이인지는 모형을 봐야 안다.</b> 끝에 표식을 붙여
        // 위에서 내려다본 그림으로 일곱 종을 다 확인했고, 넷이 거꾸로였다(방망이는 타격부를,
        // 가위는 날을, 테이저건은 총구를, 빠루는 갈고리를 쥐고 있었다).
        //
        //   Euler(0, -90, 0)  +X 를 +Z 로 → <b>-X 쪽 끝</b>이 손에 온다
        //   Euler(0, +90, 0)  +X 를 -Z 로 → <b>+X 쪽 끝</b>이 손에 온다
        //
        // 모형의 로컬 치수(자기 루트 기준, 프리팹의 자체 축척은 여기서 덮어쓴다):
        //   방망이 0.800 × 0.072 × 0.072 (긴 축 X)   프라이팬 0.289 × 0.053 × 0.450 (긴 축 Z)
        //   빠루   0.700 × 0.045 × 0.190 (X)          가위     0.300 × 0.013 × 0.183 (X)
        //   마취총 0.900 × 0.053 × 0.187 (X)          테이저   0.350 × 0.105 × 0.243 (X)
        //   케이블타이 0.290 × 0.055 × 0.290
        //
        // 축척은 「원래 길이 × 이 값 × 뼈 축척 1.22 = 원하는 길이」로 푼다.
        private readonly struct Grip
        {
            public readonly Vector3 LocalPosition;
            public readonly Vector3 LocalEuler;
            public readonly float Scale;

            public Grip(Vector3 localPosition, Vector3 localEuler, float scale)
            {
                LocalPosition = localPosition;
                LocalEuler = localEuler;
                Scale = scale;
            }
        }

        private IInteractionStateQuery _state;
        private NetworkObject _networkObject;
        private Transform _socket;
        private GameObject _model;
        private HeldItemKind _applied = Unapplied;

        public static HeldItemHandView GetOrAttach(GameObject avatar)
        {
            HeldItemHandView view = avatar.GetComponent<HeldItemHandView>();
            return view != null ? view : avatar.AddComponent<HeldItemHandView>();
        }

        // 지금 손에 걸려 있는 모형(없으면 null). 하네스가 읽는다.
        public GameObject CurrentModel => _model;

        public HeldItemKind AppliedKind => _applied == Unapplied ? HeldItemKind.None : _applied;

        // LateUpdate 인 이유 — 애니메이션이 뼈를 움직인 뒤에 잡아야 첫 프레임부터 손을 따라간다.
        // 부모를 뼈로 두므로 매 프레임 따라가는 일 자체는 Unity 가 한다.
        private void LateUpdate()
        {
            if (_state == null)
            {
                _state = GetComponent<IInteractionStateQuery>();
                if (_state == null)
                {
                    // 릴레이가 없는 아바타(검증 씬의 더미 등) — 표시할 근거가 없다.
                    enabled = false;
                    return;
                }
                _networkObject = GetComponent<NetworkObject>();
            }

            HeldItemKind kind = _state.HeldItem;
            if (kind == _applied)
            {
                return;
            }
            if (!TryGetSocket(out Transform socket))
            {
                // 뼈가 아직 안 잡혔다(아바타 모델 로드 전). 다음 프레임에 다시 본다 — _applied 를 그대로 둔다.
                return;
            }
            _applied = kind;
            Rebuild(socket, kind);
        }

        private bool TryGetSocket(out Transform socket)
        {
            socket = _socket;
            if (socket != null)
            {
                return true;
            }
            Animator animator = GetComponentInChildren<Animator>(true);
            if (animator == null || !animator.isHuman)
            {
                return false;
            }
            Transform hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            if (hand == null)
            {
                return false;
            }
            // 소켓을 따로 두는 이유 — 종류별 자세를 여기서 주면 모형 자신의 로컬값을 안 건드린다.
            _socket = new GameObject("HeldItemSocket").transform;
            _socket.SetParent(hand, false);
            socket = _socket;
            return true;
        }

        private void Rebuild(Transform socket, HeldItemKind kind)
        {
            if (_model != null)
            {
                Destroy(_model);
                _model = null;
            }
            if (kind == HeldItemKind.None)
            {
                return;
            }
            GameObject source = FindSourceModel(kind);
            if (source == null)
            {
                // 모형이 없는 종류(락픽·함정 6종)는 그냥 안 보인다. 자리 표시를 띄우면 손에 정체불명 상자가 붙는다.
                return;
            }
            _model = Instantiate(source, socket, false);
            // 원본은 바닥 프리팹에서 꺼져 있다(GroundItemKindView 가 켜는 구조라 기본이 비활성).
            _model.SetActive(true);
            _model.name = "Held_" + kind;

            Grip grip = GripOf(kind);
            _model.transform.localPosition = grip.LocalPosition;
            _model.transform.localRotation = Quaternion.Euler(grip.LocalEuler);
            _model.transform.localScale = Vector3.one * grip.Scale;

            // 콜라이더가 딸려 오면 손에 든 물건이 자기 캐릭터를 밀거나 조준 레이를 가로챈다.
            Collider[] colliders = _model.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                colliders[i].enabled = false;
            }

            if (_networkObject != null && _networkObject.HasInputAuthority)
            {
                // 1인칭 — 몸과 같은 처리(그림자만). 몸이 안 그려지는데 도구만 보이면 허공에 뜬다.
                Renderer[] renderers = _model.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    renderers[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
                }
            }
        }

        // 모형 출처 = 바닥 장비 프리팹의 종류별 외형. 새 프리팹을 만들지 않는 이유는 둘이 같은 물건이라서다 —
        // 바닥에 떨어진 프라이팬과 손에 든 프라이팬이 다르게 생기면 그게 버그다.
        //
        // 장비 매니저는 컨텍스트와 같은 오브젝트(InteractionSystems)에 있어 모든 피어가 들고 있다.
        // Host 전용 등록(Context.EquipmentManager)을 쓰지 않는 이유가 그것이다 — 클라에서는 비어 있다.
        private GameObject FindSourceModel(HeldItemKind kind)
        {
            InteractionLedgerContext context = InteractionLedgerContext.FindInScene(gameObject.scene);
            if (context == null)
            {
                return null;
            }
            NetworkEquipmentManager manager = context.GetComponent<NetworkEquipmentManager>();
            GameObject prefab = manager != null ? manager.GroundItemModelSource : null;
            if (prefab == null)
            {
                return null;
            }
            // 이름 규약은 GroundItemKindView 가 켜고 끄는 그 자식들이다(Kind_<EquipmentKind>).
            Transform found = prefab.transform.Find("Visuals/Kind_" + kind);
            return found != null ? found.gameObject : null;
        }

        private static Grip GripOf(HeldItemKind kind)
        {
            switch (kind)
            {
                // 야구방망이 — 손잡이가 +X 쪽(얇은 끝)이라 +90 이다. -90 이면 굵은 타격부를 쥔다.
                // 0.8 × 0.9 × 1.22 = 약 0.88m.
                case HeldItemKind.BaseballBat:
                    return new Grip(new Vector3(0f, 0f, 0.36f), new Vector3(0f, 90f, 0f), 0.9f);
                // 프라이팬 — 긴 축이 이미 Z 고 손잡이가 -Z 쪽이라 회전이 필요 없다.
                // 한 번 180도 굴려 봤다가 되돌렸다(사용자 확인) — 원래 방향이 맞다.
                // 0.45 × 0.9 × 1.22 = 약 0.49m.
                case HeldItemKind.FryingPan:
                    return new Grip(new Vector3(0f, 0f, 0.20f), Vector3.zero, 0.9f);
                // 빠루 — 갈고리가 -X 쪽이다. 갈고리를 앞으로 보내고 평평한 끝을 쥔다.
                // 0.7 × 0.8 × 1.22 = 약 0.68m.
                case HeldItemKind.Crowbar:
                    return new Grip(new Vector3(0f, 0f, 0.28f), new Vector3(0f, 90f, 0f), 0.8f);
                // 가위 — 손잡이 고리가 +X 쪽, 날이 -X 쪽이다. 날이 앞으로 가야 한다.
                // 0.3 × 0.8 × 1.22 = 약 0.29m.
                case HeldItemKind.Scissors:
                    return new Grip(new Vector3(0f, 0f, 0.12f), new Vector3(0f, 90f, 0f), 0.8f);
                // 마취총 — 개머리판이 -X, 총구가 +X 라 -90 이 맞다(총구가 앞으로 간다).
                // 원본이 0.9m 짜리 장총이라 가장 많이 줄인다. 0.9 × 0.65 × 1.22 = 약 0.71m.
                case HeldItemKind.TranquilizerGun:
                    return new Grip(new Vector3(0f, 0f, 0.29f), new Vector3(0f, -90f, 0f), 0.65f);
                // 테이저건 — 그립이 +X 쪽이라 총구(-X)가 앞으로 가야 한다. 끝만 맞추면 위아래가 뒤집힌다:
                // 총 둘 다 옆으로 누운 모형이고(높이가 Y 가 아니라 Z 에 있다) 총구 방향이 서로 반대라,
                // Y 회전만 반대로 주면 총의 위쪽도 같이 뒤집힌다. 그래서 180도 굴려 마취총과 같은 쪽을 보게 한다.
                // 실측: 마취총 Euler(0,-90,0) 은 총의 위쪽을 소켓 -X 로 보내는데 Euler(0,90,0) 은 +X 로 보냈다.
                // 0.35 × 0.7 × 1.22 = 약 0.30m.
                case HeldItemKind.TaserGun:
                    return new Grip(new Vector3(0f, 0f, 0.12f), new Vector3(0f, -90f, 180f), 0.7f);
                // 케이블타이 — 묶음이라 잡는 끝이 없다. 손 안에 둔다.
                case HeldItemKind.CableTie:
                    return new Grip(new Vector3(0f, 0f, 0.06f), Vector3.zero, 0.55f);
                // 여기 오는 종류(락픽·함정)는 모형이 없어 실제로는 안 쓰인다 — 새 모형이 생겼을 때의 기본값.
                default:
                    return new Grip(new Vector3(0f, 0f, 0.10f), Vector3.zero, 0.6f);
            }
        }

        private void OnDestroy()
        {
            if (_model != null)
            {
                Destroy(_model);
            }
            if (_socket != null)
            {
                Destroy(_socket.gameObject);
            }
        }
    }
}
