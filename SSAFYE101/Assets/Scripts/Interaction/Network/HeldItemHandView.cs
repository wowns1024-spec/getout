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

        // 종류별로 손에 쥐는 자세. 바닥 모형은 눕혀 놓은 기준이라 그대로 달면 손등에 박히거나 누워서 나온다.
        // <b>첫 판 값이다 — 눈으로 보고 조정할 자리.</b> 값 하나가 한 종류에만 영향을 준다.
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
                // 야구방망이 — 길이 1.2m 가 로컬 X 축이다. 손잡이 끝을 쥐므로 자루 절반만큼 올려 세운다.
                case HeldItemKind.BaseballBat:
                    return new Grip(new Vector3(0f, 0.55f, 0f), new Vector3(0f, 0f, 90f), 1f);
                // 프라이팬 — 긴 축이 Z(1.01m)이고 손잡이가 그 한쪽이다. 팬 머리가 앞으로 가게 세운다.
                case HeldItemKind.FryingPan:
                    return new Grip(new Vector3(0f, 0.30f, 0f), new Vector3(90f, 0f, 0f), 0.7f);
                // 빠루 — X 축 1.05m. 방망이와 같은 자세, 조금 짧게.
                case HeldItemKind.Crowbar:
                    return new Grip(new Vector3(0f, 0.40f, 0f), new Vector3(0f, 0f, 90f), 0.8f);
                // 가위 — X 축 0.675m. 날이 앞을 보게 눕힌다.
                case HeldItemKind.Scissors:
                    return new Grip(new Vector3(0f, 0.12f, 0.05f), new Vector3(0f, 0f, 90f), 0.6f);
                // 총 둘 — 총열이 X 축이다. 총구가 앞을 보게 돌린다.
                case HeldItemKind.TranquilizerGun:
                    return new Grip(new Vector3(0f, 0.05f, 0.10f), new Vector3(0f, 90f, 0f), 0.5f);
                case HeldItemKind.TaserGun:
                    return new Grip(new Vector3(0f, 0.05f, 0.08f), new Vector3(0f, 90f, 0f), 0.7f);
                // 케이블타이 — 묶음이라 방향이 없다. 손 옆에 작게.
                case HeldItemKind.CableTie:
                    return new Grip(new Vector3(0f, 0.08f, 0f), Vector3.zero, 0.4f);
                default:
                    return new Grip(Vector3.zero, Vector3.zero, 0.5f);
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
