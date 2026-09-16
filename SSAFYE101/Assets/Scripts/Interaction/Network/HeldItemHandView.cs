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

            // 두 손으로 드는 물건(총)만 참. 참이면 오른팔을 조준 자세로 올리고 왼손을 물건에 얹는다.
            public readonly bool TwoHanded;

            // 오른손(총을 쥔 손)이 갈 자리. <b>두 어깨 가운데를 원점으로 한 팔 길이 배수</b>다
            // (x 오른쪽, y 위, z 앞). 팔 길이로 재므로 캐릭터 크기가 바뀌어도 값을 다시 안 잡는다.
            //
            // 총마다 다르다. 권총은 두 손을 모아 몸 <b>가운데</b>에서 앞으로 뻗고(x 0),
            // 소총은 개머리판을 어깨에 붙이므로 쥔 손이 <b>오른쪽 가슴 앞에 머문다</b>(z 작게).
            // 둘 다 같은 값을 쓰면 양팔이 나란히 뻗어 「앞으로 나란히」가 된다.
            public readonly Vector3 AimLocal;

            // 왼손을 얹을 지점(소켓 로컬). 손목을 고정한 뒤의 소켓 축은 x 아래·y 오른쪽·z 앞이다.
            // 권총은 쥔 손을 감싸므로 거의 같은 자리, 소총은 총열 밑을 받치므로 앞으로 멀다.
            public readonly Vector3 SupportLocal;

            public Grip(Vector3 localPosition, Vector3 localEuler, float scale)
            {
                LocalPosition = localPosition;
                LocalEuler = localEuler;
                Scale = scale;
                TwoHanded = false;
                AimLocal = Vector3.zero;
                SupportLocal = Vector3.zero;
            }

            public Grip(Vector3 localPosition, Vector3 localEuler, float scale, Vector3 aimLocal, Vector3 supportLocal)
            {
                LocalPosition = localPosition;
                LocalEuler = localEuler;
                Scale = scale;
                TwoHanded = true;
                AimLocal = aimLocal;
                SupportLocal = supportLocal;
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
            if (kind != _applied)
            {
                if (!TryGetSocket(out Transform socket))
                {
                    // 뼈가 아직 안 잡혔다(아바타 모델 로드 전). 다음 프레임에 다시 본다 — _applied 를 그대로 둔다.
                    return;
                }
                _applied = kind;
                Rebuild(socket, kind);
            }
            // 자세는 매 프레임 다시 잡는다 — 애니메이션이 방금 팔을 다시 놓았기 때문이다.
            if (_socket != null && _model != null)
            {
                ApplyTwoHandedPose(transform, GetComponentInChildren<Animator>(true), _socket, _applied);
            }
        }

        // 총처럼 두 손으로 드는 물건이면 오른팔을 조준 자세로 올리고 왼손을 총에 얹는다.
        //
        // <b>유니티의 IK Pass 를 쓰지 않는다.</b> 그 체크박스는 Player 소유인 애니메이터 컨트롤러에 있고,
        // OnAnimatorIK 는 애니메이터가 붙은 오브젝트의 컴포넌트에서만 불린다(우리 뷰는 아바타 뿌리에 붙는다).
        // 대신 LateUpdate 에서 직접 푼다 — 이 시점이면 애니메이션이 이미 뼈를 다 놓은 뒤라 그 위에 덮어쓸 수 있다.
        //
        // <b>순서가 중요하다.</b> 소켓이 오른손의 자식이라 오른팔을 먼저 올려야 총이 움직이고,
        // 그 뒤에 왼손 목표를 소켓에서 읽어야 총 위의 제자리에 얹힌다.
        //
        // 손목 각도는 건드리지 않는다. 위치만 맞춰도 「겨누고 받치고 있다」로 읽히고,
        // 각도까지 강제하면 종류마다 맞는 값을 또 따로 찾아야 한다.
        //
        // <b>이 자세는 애니메이션을 덮어쓴다.</b> 총을 든 동안에는 상체 애니메이션보다 이쪽이 이긴다.
        // Player 가 나중에 조준 클립을 만들면 그때 이 코드를 걷어내는 것이 맞다.
        internal static void ApplyTwoHandedPose(Transform root, Animator animator, Transform socket, HeldItemKind kind)
        {
            // 겨누는 방향은 몸이 아니라 <b>눈</b>이 정한다 — 위아래를 봐야 하기 때문이다.
            // AimProbe 의 눈은 십자선이 쓰는 그 눈이라 총구와 십자선이 같은 곳을 가리킨다.
            // Player 의 Pitch·Yaw 가 복제 상태라 남의 아바타에서도 이 방향이 맞다(카메라가 꺼져 있어도 자세는 갱신된다).
            AimProbe probe = root != null ? root.GetComponent<AimProbe>() : null;
            Vector3 aimDirection = probe != null ? probe.Direction : (root != null ? root.forward : Vector3.forward);
            ApplyTwoHandedPose(root, animator, socket, kind, aimDirection);
        }

        internal static void ApplyTwoHandedPose(Transform root, Animator animator, Transform socket, HeldItemKind kind, Vector3 aimDirection)
        {
            if (root == null || animator == null || socket == null || !animator.isHuman)
            {
                return;
            }
            Grip grip = GripOf(kind);
            if (!grip.TwoHanded)
            {
                return;
            }
            Transform rightUpper = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            Transform rightFore = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            Transform rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            Transform leftUpper = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            if (rightUpper == null || rightFore == null || rightHand == null || leftUpper == null)
            {
                return;
            }

            // 기준점은 <b>두 어깨의 가운데</b>다 — 몸의 중심선이라 「가운데로 모은다」가 그대로 표현된다.
            // 오른쪽 어깨를 기준으로 삼으면 무엇을 들든 총이 몸 오른쪽으로 치우친다.
            Vector3 midShoulder = (leftUpper.position + rightUpper.position) * 0.5f;
            float armLength = Vector3.Distance(rightUpper.position, rightFore.position)
                + Vector3.Distance(rightFore.position, rightHand.position);

            // 겨누는 방향을 축 셋으로 푼다. 몸의 축을 그대로 쓰면 위아래를 봐도 총이 수평으로 남는다.
            Vector3 aimForward = aimDirection.sqrMagnitude > 1e-6f ? aimDirection.normalized : root.forward;
            Vector3 aimRight = Vector3.Cross(root.up, aimForward);
            if (aimRight.sqrMagnitude < 1e-6f)
            {
                // 똑바로 위나 아래를 볼 때 — 가로축이 정해지지 않으므로 몸의 오른쪽을 쓴다.
                aimRight = root.right;
            }
            aimRight = aimRight.normalized;
            Vector3 aimUp = Vector3.Cross(aimForward, aimRight).normalized;

            Vector3 aimTarget = midShoulder
                + aimRight * (grip.AimLocal.x * armLength)
                + aimUp * (grip.AimLocal.y * armLength)
                + aimForward * (grip.AimLocal.z * armLength);
            Vector3 rightPole = rightUpper.position - root.up * 0.5f + root.right * 0.3f;
            SolveTwoBoneIk(rightUpper, rightFore, rightHand, aimTarget, rightPole);

            // 손목 각도를 고정한다. 위치만 옮기면 손의 방향은 애니메이션이 준 그대로라 총이 팔 따라 돌아간다
            // (첫 실측에서 총구가 엉뚱한 데를 봤다). 겨누는 자세는 총이 <b>캐릭터 정면</b>을 봐야 성립한다.
            //
            // 두 총의 잡는 회전은 같은 규약으로 맞춰 두었다 — 총구가 소켓 +Z, 총의 위쪽이 소켓 -X.
            // 그래서 소켓의 +Z 를 <b>겨누는 방향</b>에, -X 를 위쪽에 두면 둘 다 바로 선다.
            // LookRotation(겨눈 방향, 그 가로축) 이 그 자세다: Z 가 앞, Y 가 오른쪽, X 가 아래로 간다.
            rightHand.rotation = Quaternion.LookRotation(aimForward, aimRight);

            Transform leftFore = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            Transform leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            if (leftFore == null || leftHand == null)
            {
                return;
            }
            // 오른팔이 움직인 뒤의 소켓에서 읽는다.
            Vector3 supportTarget = socket.TransformPoint(grip.SupportLocal);
            Vector3 leftPole = leftUpper.position - root.up * 0.5f - root.right * 0.3f;
            SolveTwoBoneIk(leftUpper, leftFore, leftHand, supportTarget, leftPole);
        }

        // 2본 IK — 어깨(a)·팔꿈치(b)·손(c) 셋만 있는 팔을 목표 지점에 닿게 푼다.
        //
        // 세 변의 길이를 알고 있으므로 코사인 법칙으로 두 관절의 <b>새 각도</b>를 바로 구하고,
        // 지금 각도와의 차이만큼 돌린다. 반복 계산이 없어 한 번에 끝난다.
        // 팔이 닿지 않는 거리면 목표를 팔 길이 안쪽으로 당긴다(쭉 편 자세가 된다).
        //
        // pole 은 팔꿈치가 향할 쪽이다. 이게 없으면 접히는 평면이 정해지지 않아 팔꿈치가
        // 프레임마다 아무 쪽으로나 뒤집힌다.
        private static void SolveTwoBoneIk(Transform a, Transform b, Transform c, Vector3 target, Vector3 pole)
        {
            Vector3 pa = a.position;
            Vector3 pb = b.position;
            Vector3 pc = c.position;

            float lab = Vector3.Distance(pa, pb);
            float lcb = Vector3.Distance(pc, pb);
            if (lab < 1e-5f || lcb < 1e-5f)
            {
                return;
            }
            float lat = Mathf.Clamp(Vector3.Distance(pa, target), 1e-4f, lab + lcb - 1e-4f);

            // 지금 각도
            float acAb0 = Mathf.Acos(Mathf.Clamp(Vector3.Dot((pc - pa).normalized, (pb - pa).normalized), -1f, 1f));
            float baBc0 = Mathf.Acos(Mathf.Clamp(Vector3.Dot((pa - pb).normalized, (pc - pb).normalized), -1f, 1f));
            float acAt0 = Mathf.Acos(Mathf.Clamp(Vector3.Dot((pc - pa).normalized, (target - pa).normalized), -1f, 1f));

            // 목표 거리에서의 새 각도 (코사인 법칙)
            float acAb1 = Mathf.Acos(Mathf.Clamp((lcb * lcb - lab * lab - lat * lat) / (-2f * lab * lat), -1f, 1f));
            float baBc1 = Mathf.Acos(Mathf.Clamp((lat * lat - lab * lab - lcb * lcb) / (-2f * lab * lcb), -1f, 1f));

            Vector3 bendAxis = Vector3.Cross(pc - pa, pole - pa);
            if (bendAxis.sqrMagnitude < 1e-8f)
            {
                bendAxis = Vector3.Cross(pc - pa, Vector3.up);
                if (bendAxis.sqrMagnitude < 1e-8f)
                {
                    return;
                }
            }
            bendAxis = bendAxis.normalized;

            Vector3 swingAxis = Vector3.Cross(pc - pa, target - pa);
            if (swingAxis.sqrMagnitude > 1e-8f)
            {
                swingAxis = swingAxis.normalized;
            }
            else
            {
                swingAxis = bendAxis;
                acAt0 = 0f;
            }

            a.rotation = Quaternion.AngleAxis(acAt0 * Mathf.Rad2Deg, swingAxis)
                * Quaternion.AngleAxis((acAb1 - acAb0) * Mathf.Rad2Deg, bendAxis)
                * a.rotation;
            b.rotation = Quaternion.AngleAxis((baBc1 - baBc0) * Mathf.Rad2Deg, bendAxis) * b.rotation;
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
                    // 소총 — 쥔 손은 오른쪽 가슴 앞에 머물고(개머리판이 어깨에 붙는다),
                    // 왼손이 총열 밑으로 멀리 나가 받친다. 두 손의 거리가 달라야 소총으로 보인다.
                    return new Grip(new Vector3(0f, 0f, 0.29f), new Vector3(0f, -90f, 0f), 0.65f,
                        new Vector3(0.34f, -0.14f, 0.26f),
                        new Vector3(0.06f, 0f, 0.34f));
                // 테이저건 — 그립이 +X 쪽이라 총구(-X)가 앞으로 가야 한다. 끝만 맞추면 위아래가 뒤집힌다:
                // 총 둘 다 옆으로 누운 모형이고(높이가 Y 가 아니라 Z 에 있다) 총구 방향이 서로 반대라,
                // Y 회전만 반대로 주면 총의 위쪽도 같이 뒤집힌다. 그래서 180도 굴려 마취총과 같은 쪽을 보게 한다.
                // 실측: 마취총 Euler(0,-90,0) 은 총의 위쪽을 소켓 -X 로 보내는데 Euler(0,90,0) 은 +X 로 보냈다.
                // 0.35 × 0.7 × 1.22 = 약 0.30m.
                case HeldItemKind.TaserGun:
                    // 권총 — 두 손을 모아 몸 가운데(x 0)에서 앞으로 뻗는다.
                    // 왼손은 손잡이를 같이 쥐므로 오른손 바로 옆(조금 아래·조금 왼쪽)이다.
                    return new Grip(new Vector3(0f, 0f, 0.12f), new Vector3(0f, -90f, 180f), 0.7f,
                        new Vector3(0f, -0.06f, 0.78f),
                        new Vector3(0.05f, -0.07f, -0.01f));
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
