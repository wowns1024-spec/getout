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
        // 1인칭 숨김을 지금 걸어 둔 상태인가 — 매 프레임 렌더러를 훑지 않으려고 든다.
        //
        // <b>세 값이다</b>(2026-09-19). 참·거짓 둘로 두었더니 「한 번도 안 걸었다」와 「거짓으로 걸었다」가
        // 같은 값이라, 새 모형이 처음부터 보이는 상태(1인칭 팔이 이미 서 있음)면 첫 호출이 "이미 맞다"로
        // 빠져나가 그림자 모드를 안 걸었다 — 프리팹 기본값 On 이 그대로 남아 <b>카메라 밑의 사본이 그림자를
        // 한 벌 더 던졌다</b>(사용자 지적: "둥둥 뜨는 그림자가 하나 더 남는다").
        private bool? _hiddenApplied;
        private Transform _socket;
        private GameObject _model;
        private HeldItemKind _applied = Unapplied;

        // <b>그림자는 진짜 손이 진다</b>(사용자 지적 2026-09-19: "그림자를 보면 도구는 반영이 안된듯,
        // 방망이는 휘두를 때는 그래도 따라가긴 함").
        //
        // 1인칭 팔이 서면 소켓이 <b>카메라 밑 복제 손</b>으로 옮겨 간다(ReparentSocketForFirstPerson).
        // 그러면 진짜 몸은 빈손이 되고 몸이 던지는 그림자에도 도구가 없다 — 그림자의 팔만 애니메이션대로
        // 움직여서 「휘두르면 팔은 따라가는데 도구는 없다」가 된다.
        //
        // <b>팔이 쓰는 해법과 같다</b>(FirstPersonArmsView: 원본이 그림자를 지고 사본은 그림자를 끈다).
        // 다만 여기서는 눈에 보이는 쪽이 사본이므로 방향이 뒤집힌다 — <b>그림자 전용 쌍둥이</b>를 진짜
        // 손에 하나 더 걸고 그 쌍둥이만 그림자를 진다. 쌍둥이는 3인칭 규칙으로 놓는다(남의 화면에
        // 보이는 그 자세가 그림자에도 맞다).
        private Transform _shadowSocket;
        private GameObject _shadowModel;
        private HeldItemKind _shadowApplied = Unapplied;
        private AnimatorIkRelay _ikRelay;
        private float _poseWeight;

        // 자세가 붙고 떨어지는 데 걸리는 시간. 0 이면 총을 드는 순간 팔이 툭 하고 꺾인다.
        private const float PoseBlendSeconds = 0.18f;

        // 애니메이터의 IK 구간을 받아 오는 다리.
        //
        // <b>왜 따로 붙이나.</b> OnAnimatorIK 는 <b>애니메이터가 붙은 그 오브젝트</b>의 컴포넌트에서만 불린다.
        // 우리 뷰는 아바타 뿌리에 붙고 애니메이터는 그 아래 모델에 있어서 우리 뷰로는 못 받는다.
        // 그래서 모델 쪽에 이 작은 컴포넌트를 런타임에 붙여 받아 넘긴다(프리팹은 그대로 둔다).
        //
        // 이 구간은 애니메이터 레이어의 <b>IK Pass</b> 가 켜져 있을 때만 돈다. 꺼져 있으면 한 번도 안 불리고,
        // 그때는 뷰가 LateUpdate 에서 손수 푼다 — 그 갈림을 «몇 프레임째에 불렸나»로 판단한다.
        [DisallowMultipleComponent]
        private sealed class AnimatorIkRelay : MonoBehaviour
        {
            public HeldItemHandView Owner;
            public int LastIkFrame = -999;

            private void OnAnimatorIK(int layerIndex)
            {
                LastIkFrame = Time.frameCount;
                if (Owner != null)
                {
                    Owner.WriteIkGoals(GetComponent<Animator>());
                }
            }
        }

        public static HeldItemHandView GetOrAttach(GameObject avatar)
        {
            HeldItemHandView view = avatar.GetComponent<HeldItemHandView>();
            return view != null ? view : avatar.AddComponent<HeldItemHandView>();
        }

        // 지금 손에 걸려 있는 모형(없으면 null). 하네스가 읽는다.
        public GameObject CurrentModel => _model;

        // <b>그리는 종류 — 장부의 종류와 다를 수 있다.</b>
        //
        // 자동차에 탄 동안에는 <b>손에 든 것을 전부 내린다</b>(사용자 요청 2026-09-19).
        //
        // 처음에는 돈보따리만 내렸다 — 자루가 두 손을 앞으로 모으는 자세를 얹어서 탄 사람만 혼자
        // 자루를 껴안고 있었기 때문이다. 그런데 <b>나머지 도구도 같은 이유로 어색하다</b>: 방망이를 든 채
        // 좌석에 앉아 있고, 자루를 든 사람만 맨손으로 타서 둘이 서로 달랐다(사용자 지적).
        //
        // 규칙도 이쪽이다 — "돈보따리를 든 캐릭터는 … 무기로 공격하거나 일반 장비를 사용할 수 없다.
        // <b>탑승 중에도 같은 이유로</b> 공격과 일반 장비 사용을 막는다"(GAME_RULES 136행).
        // 탄 사람의 손은 어차피 노므로 무엇을 들고 있든 화면에 들 이유가 없다.
        //
        // <b>표시만 비운다.</b> 장부는 그대로다 — 돈보따리 반출 판정도, 손 칸도 이 뷰를 보지 않는다.
        // 내리면 그 프레임에 다시 손에 걸린다.
        internal static HeldItemKind DisplayKindOf(IInteractionStateQuery state)
        {
            if (state == null)
            {
                return HeldItemKind.None;
            }
            return state.IsSeated ? HeldItemKind.None : state.HeldItem;
        }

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

            HeldItemKind kind = DisplayKindOf(_state);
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
            // 팔이 늦게 설 수 있다 — 갈림이 바뀌었으면 그때 다시 건다(안 바뀌면 아무 일도 안 한다).
            ApplyFirstPersonVisibility();
            ApplySettleHiding();
            ReparentSocketForFirstPerson();
            SyncShadowCopy();
            ApplyRunnerVisibility();
            // 자세는 매 프레임 다시 잡는다 — 애니메이션이 방금 팔을 다시 놓았기 때문이다.
            Animator animator = GetComponentInChildren<Animator>(true);
            bool wantPose = _socket != null && _model != null && GripOf(_applied).TwoHanded;
            _poseWeight = PoseBlendSeconds > 0f
                ? Mathf.MoveTowards(_poseWeight, wantPose ? 1f : 0f, Time.deltaTime / PoseBlendSeconds)
                : (wantPose ? 1f : 0f);

            // 두 손이 아닌 것(방망이·프라이팬·빠루·가위·케이블타이)은 여기서 몸 기준으로 세운다.
            // 총 둘은 아래 두 갈래가 조준 각도로 따로 세우므로 건드리지 않는다.
            if (!wantPose)
            {
                ApplyBodyAlignedGrip();
                // 빠루는 그 위에 <b>1인칭 각도</b>를 덧씌운다(사용자 요청 2026-09-22 "3인칭 손에 든 모습을
                // 1인칭처럼"). 휘두르는 동안·쓰러진 동안은 손 뼈를 그대로 따라간다 — ApplyFirstPersonMirror 주석.
                ApplyFirstPersonMirror();
            }

            EnsureIkRelay(animator);
            if (_ikRelay != null && _ikRelay.LastIkFrame >= Time.frameCount - 1)
            {
                // 이 프레임에 IK 구간이 돌았다 = 애니메이터가 팔을 이미 옮겼다. 팔은 덧칠하지 않는다.
                //
                // <b>손목만 우리가 잡는다.</b> 실기에서 위치 목표는 그대로 먹는데(손이 목표에 정확히 갔다)
                // 회전 목표만 안 먹었다 — 손 각도가 애니메이션 그대로라 총이 위로 섰다.
                // 그래서 팔 위치는 유니티 IK(가중치·관절 한계)에 맡기고 손목 각도만 여기서 쓴다.
                ApplyWristOnly(animator);
                CenterShadowSocketBetweenHands(animator);
                KeepMeasuredUpright();
                return;
            }
            if (wantPose)
            {
                ApplyTwoHandedPose(transform, animator, _socket, _applied);
                PoseShadowSocket();
            }
            CenterShadowSocketBetweenHands(animator);
            KeepMeasuredUpright();
        }

        // 한 손으로 드는 것의 쥔 각도를 바로잡는다.
        //
        // 예전에는 소켓을 손 뼈에 그대로 얹어 두었다(로컬 회전 항등). 그러면 도구 방향이 <b>손 뼈가
        // 그 순간 어디를 보고 있느냐</b>에 전적으로 달린다 — 나는 정지 자세 한 장을 샘플링해 종류별
        // 각도를 맞췄는데, 실기에서는 애니메이터가 돌면서 손 뼈 자세가 그 한 장과 달라 방망이가
        // 바닥을 향했다(사용자 실기 2026-09-16: "맨처음마냥 바닥을 향해있었음").
        //
        // 총만 멀쩡했던 것은 총이 소켓의 <b>월드 회전</b>을 조준 각도로 직접 박기 때문이다 — 손 뼈 자세를
        // 아예 안 본다. 한때 나머지도 그렇게 몸 축에 못 박아 봤는데, 쥔 느낌이 사라졌다:
        // 여섯 종이 전부 총처럼 수평으로 앞을 겨누고, 손목이 돌아도 도구가 안 돌아 휘두를 때
        // 회전 없이 미끄러졌다(사용자 지적 2026-09-16).
        //
        // 그래서 소켓은 손 뼈에 그대로 둔다. 고칠 것은 축이 아니라 <b>각도</b>였다.
        // <b>남의 화면의 방망이·빠루를 내 눈에 보이는 그대로 든다.</b>
        //
        // 1인칭 팔은 눈 기준 고정 자세라 도구가 늘 같은 각도로 서는데(방망이 곧게, 빠루 갈고리 위), 3인칭은
        // 애니메이션 손 뼈에 매달려 그 각도가 다르다 — 빠루가 가슴 앞에 사선으로 눕고 방망이가 뒤로 기운다
        // (사용자 지적 2026-09-22 "빠루랑 방망이 1인칭은 좋은데 3인칭은 뭔가 좀 안 맞음"). 종류별 각도를 손으로
        // 맞추는 대신 <b>1인칭 손의 회전을 그대로 옮긴다</b>: 1인칭 손이 눈 기준으로 갖는 회전(아래 상수, 실측)을
        // 몸 기준으로 소켓에 박고 그립도 1인칭 값을 쓰면, 서서 앞을 볼 때 두 화면이 같은 방향이 된다.
        //
        // <b>두 때는 손 뼈를 따른다.</b> 휘두르는 동안 소켓을 몸에 못 박으면 손목이 돌아도 도구가 안 돌아
        // 미끄러진다(2026-09-16 지적) — 공격 순번이 오르면 회복 시간만큼 놓는다. 쓰러졌을 때(기절·수면·무력화)도
        // 몸 뿌리는 서 있으므로 못 박으면 도구만 수직으로 남아 <b>허공에 뜬다</b>(사용자 지적 2026-09-22 "왜 도구가
        // 둥둥 떠다닐까") — 손을 따라 같이 눕는다. 전환은 0.15초로 섞어 툭 튀지 않게 한다.
        //
        // 상수는 2026-09-22 실측(프라이팬·방망이 동일, 1인칭 손 자세가 종류를 안 탄다).
        private static readonly Quaternion FirstPersonHandInEye = Quaternion.Euler(288.41f, 18.43f, 147.90f);
        private const float MirrorBlendSeconds = 0.15f;
        private const float MirrorSwingMinSeconds = 0.25f;
        private const float MirrorSwingMaxSeconds = 0.8f;
        private float _mirrorWeight;
        private float _mirrorSwingUntil = -1f;
        private byte _mirrorLastAttack;
        private bool _mirrorHasAttack;
        private IIncapacitationQuery _incapacitation;

        // 빠루만이다. 방망이도 넣어 봤는데 사용자 결정(2026-09-23)으로 뺐다 — 3인칭 방망이는 예전 각도 그대로 둔다.
        private static bool MirrorsFirstPerson(HeldItemKind kind)
            => kind == HeldItemKind.Crowbar;

        private void ApplyFirstPersonMirror()
        {
            if (!MirrorsFirstPerson(_applied))
            {
                _mirrorWeight = 0f;
                return;
            }
            TrackMirrorSwing();
            if (_incapacitation == null)
            {
                _incapacitation = GetComponent<IIncapacitationQuery>();
            }
            bool down = _incapacitation != null
                && _incapacitation.TryGetIncapacitation(out IncapacitationKind kind)
                && kind != IncapacitationKind.None;
            bool swinging = Time.time < _mirrorSwingUntil;
            float target = swinging || down ? 0f : 1f;
            _mirrorWeight = MirrorBlendSeconds > 0f
                ? Mathf.MoveTowards(_mirrorWeight, target, Time.deltaTime / MirrorBlendSeconds)
                : target;
            // 1인칭 손 위의 원본은 이미 1인칭 그 자체다 — 진짜 손 위에 있을 때(남의 화면)만 옮긴다.
            if (!HasFirstPersonHand)
            {
                MirrorFirstPerson(_socket, _model);
            }
            // 그림자 쌍둥이는 언제나 진짜 손이다(내 그림자도 남이 보는 것과 같아야 한다).
            MirrorFirstPerson(_shadowSocket, _shadowModel);
        }

        private void MirrorFirstPerson(Transform socket, GameObject model)
        {
            if (socket == null || model == null)
            {
                return;
            }
            Grip tp = GripOf(_applied);
            if (!FirstPersonGripOf(_applied, out Grip fp))
            {
                fp = tp;
            }
            Quaternion pinned = transform.rotation * FirstPersonHandInEye;
            socket.rotation = Quaternion.Slerp(socket.rotation, pinned, _mirrorWeight);
            Vector3 tpPos = new Vector3(tp.LocalPosition.x, 0f, tp.LocalPosition.z);
            Vector3 fpPos = new Vector3(fp.LocalPosition.x, 0f, fp.LocalPosition.z);
            model.transform.localRotation = Quaternion.Slerp(Quaternion.Euler(tp.LocalEuler), Quaternion.Euler(fp.LocalEuler), _mirrorWeight);
            model.transform.localPosition = Vector3.Lerp(tpPos, fpPos, _mirrorWeight);
        }

        // 공격 순번이 오르면(그 무기로) 회복 시간만큼 「휘두르는 중」으로 본다 — FirstPersonArmsView.TrackAttack 과 같은 읽기.
        private void TrackMirrorSwing()
        {
            byte now = _state.AttackSequence;
            if (!_mirrorHasAttack)
            {
                _mirrorLastAttack = now;
                _mirrorHasAttack = true;
                return;
            }
            if (now == _mirrorLastAttack)
            {
                return;
            }
            _mirrorLastAttack = now;
            if (_state.AttackWeapon == _applied)
            {
                _mirrorSwingUntil = Time.time + Mathf.Clamp(_state.AttackRecoverySeconds, MirrorSwingMinSeconds, MirrorSwingMaxSeconds);
            }
        }

        private void ApplyBodyAlignedGrip()
        {
            ApplyBodyAlignedGrip(_socket, _model);
            // 그림자 쌍둥이도 같은 값이다 — 손 뼈 기준이라 어느 손에 달렸든 식이 같다.
            ApplyBodyAlignedGrip(_shadowSocket, _shadowModel);
        }

        private void ApplyBodyAlignedGrip(Transform socket, GameObject model)
        {
            if (socket == null || model == null)
            {
                return;
            }

            // 자리는 손, 방향은 몸 — 둘을 갈라 둔다.
            //
            // 손바닥 오프셋(y)은 <b>손 뼈 축</b>으로 남긴다. 손목 관절에서 손가락 쪽으로 밀어 쥐는 자리를
            // 만드는 값이라, 몸 기준으로 돌려 버리면 그 값이 「위쪽」이 되어 도구가 손 위에 떠 버린다
            // (사용자 실기 2026-09-16: 가위가 손에서 떴다). localPosition 은 부모(손) 기준이라
            // 소켓의 월드 회전을 덮어써도 그대로 손을 따라간다.
            //
            // 길이 오프셋(z)은 모형이 소켓 안에서 들고 있으므로 자동으로 몸 기준이 된다.
            socket.localPosition = new Vector3(0f, GripFor(_applied).LocalPosition.y, 0f);
            socket.localRotation = RestCorrection;
        }

        // 손 뼈 위에 얹는 <b>고정 보정</b> — 쥔 각도를 「자연스러운 자리」로 한 번 돌려 둔다.
        //
        // 이 값이 왜 필요한가. 실기 idle 에서 손 뼈의 로컬 +Z 가 <b>거의 똑바로 위</b>를 본다
        // (몸 기준 (-0.03, 1.00, 0.07), 실측 2026-09-16). 소켓을 손 뼈에 그냥 얹으면 도구가 그 축을 따라
        // 서므로 방망이가 손에서 수직으로 솟는다. 내가 각도를 맞출 때 쓴 것은 에디터에서 정지 클립을
        // 샘플링한 자세였고 거기서는 같은 축이 (-0.47, 0.28, 0.84) — 앞쪽이었다. 그래서 에디터에서는
        // 자연스럽고 게임에서는 어긋났다.
        //
        // 값은 그 둘을 잇는 회전이다: Inverse(실기 idle) * (에디터 샘플). 보정 뒤 소켓 forward 가
        // (-0.469, 0.279, 0.838) 로 샘플과 일치하는 것을 실기에서 확인했다.
        //
        // <b>몸 축에 못 박지 않는 이유.</b> 한때 그렇게 했는데, 그러면 손목이 돌아도 도구가 안 돈다 —
        // 휘두를 때 방망이가 회전 없이 미끄러진다(사용자 지적). 소켓이 손 뼈의 자식으로 남아 있으므로
        // 이 방식은 위치도 회전도 손을 그대로 따라가고, 이 보정은 그 위에 얹힌 <b>상수</b>일 뿐이다.
        private static readonly Quaternion RestCorrection = Quaternion.Euler(0f, 0f, 0f);

        // 손목 각도만 덮어쓴다 — 팔 위치는 건드리지 않는다.
        private void ApplyWristOnly(Animator animator)
        {
            if (animator == null || !animator.isHuman || _poseWeight <= 0.001f)
            {
                return;
            }
            if (!GripOf(_applied).TwoHanded)
            {
                return;
            }
            Transform rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            if (rightHand == null)
            {
                return;
            }
            Quaternion want = BodyAimRotation();
            ApplyGripRotations(rightHand, _socket, want, _poseWeight);
            ApplyGripRotations(rightHand, _shadowSocket, want, _poseWeight);
        }

        // 3인칭 조준 각도 — 손목 갈래와 그림자 쌍둥이가 같이 쓴다. 몸 축으로 푼다(1인칭은 카메라 축이다).
        private Quaternion BodyAimRotation()
        {
            Vector3 aimForward = AimDirectionOf(transform);
            aimForward = aimForward.sqrMagnitude > 1e-6f ? aimForward.normalized : transform.forward;
            Vector3 aimRight = Vector3.Cross(transform.up, aimForward);
            if (aimRight.sqrMagnitude < 1e-6f)
            {
                aimRight = transform.right;
            }
            return Quaternion.LookRotation(aimForward, aimRight.normalized);
        }

        // <b>자루를 두 손 가운데로 보낸다</b>(사용자 지적 2026-09-20: "돈보따리 팔이 왜 치우쳐 있냐").
        //
        // 소켓은 <b>오른손</b>의 자식이라 자루도 오른손에 달린다. 오른손이 몸 중심선에 서고 왼손만 24cm
        // 옆으로 뻗으니, 남의 화면에서는 한쪽 팔만 자루를 들고 다른 팔은 허공을 잡은 모양이었다.
        //
        // 1인칭은 이미 같은 방식으로 푼다(FirstPersonArmsView.PoseMoneyBag — 소켓을 손 안에서 옮긴다).
        // 여기서도 <b>두 손의 한가운데</b>로 옮겨 양팔이 자루를 좌우에서 같은 거리로 받치게 한다.
        // 손 자리 자체도 중심선 좌우로 갈라 두었다(GripOf 의 AimLocal.x).
        //
        // 매 프레임 다시 넣는다 — 손이 움직이면 소켓이 그 손을 따라가 버리기 때문이다.
        private void CenterShadowSocketBetweenHands(Animator animator)
        {
            if (_applied != HeldItemKind.MoneyBag || animator == null || !animator.isHuman)
            {
                return;
            }
            Transform right = animator.GetBoneTransform(HumanBodyBones.RightHand);
            Transform left = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            if (right == null || left == null)
            {
                return;
            }
            Vector3 center = (right.position + left.position) * 0.5f + transform.up * MoneyBagShadowLift;
            if (_shadowSocket != null)
            {
                _shadowSocket.position = center;
            }
            // <b>남의 화면의 원본도 같은 자리다.</b> 진짜 손 위에 있을 때(1인칭 손으로 안 옮겨 갔을 때) 원본은 오른손에
            // 그대로 매달려 자루가 오른쪽 허벅지 옆에 붙었다 — 그림자 쌍둥이만 가운데로 보내고 원본은 빠져 있었다
            // (사용자 지적 2026-09-22). 1인칭 손 위의 원본은 PoseMoneyBag 이 소켓을 옮기므로 건드리지 않는다.
            if (_socket != null && !HasFirstPersonHand)
            {
                _socket.position = center;
            }
        }

        // 자루를 두 손보다 <b>위로</b> 올려 두는 양(m, 3인칭).
        //
        // 자루는 아래가 불룩하고 위로 갈수록 좁아진다(매듭). 두 손 한가운데에 그냥 두면 손이 <b>좁은
        // 윗부분</b> 옆에 서서 손과 자루 사이에 틈이 보였다(사용자 지적 2026-09-20: "오른손이랑 자루가
        // 살짝 떠 있다"). 손은 그대로 두고 자루만 올려 <b>불룩한 아래쪽</b>이 손 높이에 오게 한다 —
        // 1인칭도 같은 이유로 같은 값을 따로 둔다(FirstPersonArmsView.MoneyBagLift).
        private const float MoneyBagShadowLift = 0.08f;

        // 두 손 물건의 그림자 쌍둥이 — 진짜 손이 놓인 뒤에 소켓 각도를 박는다(원본과 같은 규약).
        private void PoseShadowSocket()
        {
            if (_shadowSocket == null || _shadowModel == null || !GripOf(_applied).TwoHanded)
            {
                return;
            }
            _shadowSocket.rotation = BodyAimRotation();
        }

        // <b>총이 보는 쪽만 정한다. 손 각도는 건드리지 않는다.</b>
        //
        // 겨누는 자세를 손목으로 만들면 손이 가로로 눕는다 — 총구를 앞으로 보내려고 손을 돌리면
        // 손가락이 옆을 가리키기 때문이다. 그래서 조준 각도는 <b>소켓</b>이 든다
        // (총은 소켓의 자식이라 그대로 앞을 본다).
        //
        // <b>손 뼈는 애니메이션이 준 모양 그대로 둔다.</b> 한때 여기서 쥐는 모양까지 지어내 봤는데,
        // 애니메이션 쪽이 더 자연스러웠다(사용자 확인 — 손대지 않은 왼손이 더 나았다).
        // 소켓이 따로 도니 손이 어떤 모양이든 총 방향은 안 흔들린다.
        private static void ApplyGripRotations(Transform hand, Transform socket, Quaternion aimRotation, float weight = 1f)
        {
            if (hand == null)
            {
                return;
            }
            if (socket != null)
            {
                socket.rotation = aimRotation;
            }
        }

        private void EnsureIkRelay(Animator animator)
        {
            if (_ikRelay != null || animator == null)
            {
                return;
            }
            _ikRelay = animator.GetComponent<AnimatorIkRelay>();
            if (_ikRelay == null)
            {
                _ikRelay = animator.gameObject.AddComponent<AnimatorIkRelay>();
            }
            _ikRelay.Owner = this;
        }

        // IK Pass 가 켜져 있을 때의 경로 — 뼈를 직접 돌리지 않고 <b>목표만 건넨다</b>.
        //
        // 손수 푸는 쪽보다 나은 점 둘이다. ① 가중치가 있어 자세가 서서히 붙고 떨어진다.
        // ② 유니티가 휴머노이드 관절 가동 범위를 지켜서 팔꿈치가 꺾이지 않는다.
        // 팔꿈치가 향할 쪽은 힌트로 준다 — 없으면 접히는 방향이 안 정해진다.
        // 한 손 도구를 들었을 때 손을 <b>조금 들어 올린다</b>(3인칭).
        //
        // 기본 자세는 팔이 몸 옆에 내려온 채라 도구가 허리 높이에서 앞으로 향한다. 3인칭만 보면
        // 그게 자연스러운데, <b>1인칭에서는 화면 아래에 깔려</b> 무엇을 들었는지 잘 안 읽힌다.
        // 1인칭 쪽을 기준으로 삼기로 하고(사용자 확정 2026-09-17), 3인칭을 거기에 맞춘다.
        //
        // 통째로 들어 올리지는 않는다 — 겨누는 물건이 아니라 들고 있는 물건이다. 애니메이션이 놓은
        // 자리에서 몸 위쪽으로 조금 밀고, 가중치도 절반쯤만 준다. 휘두르는 동안에도 그만큼만 얹힌다.
        //
        // 이 구간은 애니메이터 레이어의 IK Pass 가 켜져 있어야 돈다 — 상체 레이어에 켜져 있다.
        private const float OneHandedLiftMeters = 0.12f;
        private const float OneHandedLiftWeight = 0.55f;

        // <b>프라이팬만 빼고</b> 들어 올린다.
        //
        // 팬은 원반이 커서(0.405m) 손잡이 끝을 쥐는데, 팔을 접으면 그 원반이 아래팔 위로 올라와
        // <b>손목에 얹힌 것처럼</b> 보인다(사용자 지적 2026-09-17). 잡는 자리를 더 밀어 피할 수도 없다 —
        // 손이 손잡이 밖으로 나가 허공에 뜬다. 겹치는 도구가 팬 하나뿐이라 팬만 예외로 둔다.
        private void WriteOneHandedLift(Animator animator)
        {
            if (_applied == Unapplied || _applied == HeldItemKind.None || GripOf(_applied).TwoHanded
                || _applied == HeldItemKind.FryingPan)
            {
                animator.SetIKPositionWeight(AvatarIKGoal.RightHand, 0f);
                return;
            }
            Vector3 hand = animator.GetIKPosition(AvatarIKGoal.RightHand);
            animator.SetIKPositionWeight(AvatarIKGoal.RightHand, OneHandedLiftWeight);
            animator.SetIKPosition(AvatarIKGoal.RightHand, hand + transform.up * OneHandedLiftMeters);
        }

        private void WriteIkGoals(Animator animator)
        {
            if (animator == null)
            {
                return;
            }
            if (_poseWeight <= 0.001f || _socket == null)
            {
                animator.SetIKRotationWeight(AvatarIKGoal.RightHand, 0f);
                animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, 0f);
                WriteOneHandedLift(animator);
                return;
            }
            Vector3 aimPos;
            Quaternion aimRot;
            Vector3 supportPos;
            Vector3 rightHint;
            Vector3 leftHint;
            if (!TryComputeGunTargets(transform, animator, _applied, AimDirectionOf(transform),
                    out aimPos, out aimRot, out supportPos, out rightHint, out leftHint))
            {
                return;
            }
            animator.SetIKPositionWeight(AvatarIKGoal.RightHand, _poseWeight);
            animator.SetIKPosition(AvatarIKGoal.RightHand, aimPos);
            animator.SetIKRotationWeight(AvatarIKGoal.RightHand, _poseWeight);
            animator.SetIKRotation(AvatarIKGoal.RightHand, aimRot);
            animator.SetIKHintPositionWeight(AvatarIKHint.RightElbow, _poseWeight * 0.35f);
            animator.SetIKHintPosition(AvatarIKHint.RightElbow, rightHint);

            animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, _poseWeight);
            animator.SetIKPosition(AvatarIKGoal.LeftHand, supportPos);
            animator.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, _poseWeight * 0.35f);
            animator.SetIKHintPosition(AvatarIKHint.LeftElbow, leftHint);
        }

        private void OnDisable()
        {
            if (_ikRelay != null)
            {
                _ikRelay.Owner = null;
            }
        }

        // 겨누는 방향은 몸이 아니라 <b>눈</b>이 정한다 — 위아래를 봐야 하기 때문이다.
        // AimProbe 의 눈은 십자선이 쓰는 그 눈이라 총구와 십자선이 같은 곳을 가리킨다.
        // Player 의 Pitch·Yaw 가 복제 상태라 남의 아바타에서도 이 방향이 맞다(카메라가 꺼져 있어도 자세는 갱신된다).
        private static Vector3 AimDirectionOf(Transform root)
        {
            AimProbe probe = root != null ? root.GetComponent<AimProbe>() : null;
            return probe != null ? probe.Direction : (root != null ? root.forward : Vector3.forward);
        }

        // 총처럼 두 손으로 드는 물건이면 오른팔을 조준 자세로 올리고 왼손을 총에 얹는다.
        //
        // <b>IK Pass 가 꺼져 있을 때의 경로다.</b> 켜져 있으면 WriteIkGoals 가 대신 돌고 이쪽은 건너뛴다.
        // 여기서는 뼈 회전을 직접 써서 애니메이션을 덮는다 — 가중치도 관절 한계도 없다.
        //
        // <b>덮는 범위는 팔뿐이다.</b> 양쪽 위팔·아래팔과 오른손목 다섯 개만 건드린다.
        // 척추·머리·다리는 애니메이션 그대로라 피격 모션의 몸통 움직임은 살아 있다.
        // Player 가 나중에 조준 클립을 만들면 그때 이 코드를 걷어내는 것이 맞다.
        internal static void ApplyTwoHandedPose(Transform root, Animator animator, Transform socket, HeldItemKind kind)
        {
            ApplyTwoHandedPose(root, animator, socket, kind, AimDirectionOf(root));
        }

        internal static void ApplyTwoHandedPose(Transform root, Animator animator, Transform socket, HeldItemKind kind, Vector3 aimDirection)
        {
            Vector3 aimPos;
            Quaternion aimRot;
            Vector3 supportPos;
            Vector3 rightHint;
            Vector3 leftHint;
            if (!TryComputeGunTargets(root, animator, kind, aimDirection,
                    out aimPos, out aimRot, out supportPos, out rightHint, out leftHint))
            {
                return;
            }
            Transform rightUpper = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            Transform rightFore = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            Transform rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            SolveTwoBoneIk(rightUpper, rightFore, rightHand, aimPos, rightHint);
            ApplyGripRotations(rightHand, socket, aimRot);

            Transform leftUpper = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            Transform leftFore = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            Transform leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            if (leftFore == null || leftHand == null)
            {
                return;
            }
            SolveTwoBoneIk(leftUpper, leftFore, leftHand, supportPos, leftHint);
        }

        // 두 경로가 같이 쓰는 목표 계산. <b>뼈를 건드리지 않는다</b> — 값만 낸다.
        //
        // 왼손 목표를 소켓에서 직접 읽지 않고 오른손 목표로부터 계산하는 이유: IK Pass 경로에서는
        // 이 계산 시점에 오른손이 아직 안 움직였다(목표를 건넨 뒤에 유니티가 푼다). 소켓은 오른손의
        // 자식이고 로컬 자세가 원점이라, 오른손이 갈 자리와 각도만 알면 소켓이 갈 자리도 안다.
        private static bool TryComputeGunTargets(Transform root, Animator animator, HeldItemKind kind, Vector3 aimDirection,
            out Vector3 aimPos, out Quaternion aimRot, out Vector3 supportPos, out Vector3 rightHint, out Vector3 leftHint)
        {
            if (root == null || animator == null || !animator.isHuman)
            {
                aimPos = Vector3.zero;
                aimRot = Quaternion.identity;
                supportPos = Vector3.zero;
                rightHint = Vector3.zero;
                leftHint = Vector3.zero;
                return false;
            }
            return TryComputeGunTargets(kind,
                animator.GetBoneTransform(HumanBodyBones.RightUpperArm),
                animator.GetBoneTransform(HumanBodyBones.RightLowerArm),
                animator.GetBoneTransform(HumanBodyBones.RightHand),
                animator.GetBoneTransform(HumanBodyBones.LeftUpperArm),
                aimDirection, root.up, root.right, root.forward,
                out aimPos, out aimRot, out supportPos, out rightHint, out leftHint);
        }

        // 뼈와 축을 직접 받는 갈래 — 1인칭 팔(FirstPersonArmsView)이 <b>복제 골격</b>과 <b>카메라 축</b>으로
        // 같은 계산을 돌리려고 쓴다. 3인칭은 몸 축(up = 몸의 위)으로 풀어 위아래를 보면 팔이 따라 오르내리고,
        // 1인칭은 카메라 축으로 풀어 화면에서 안 움직인다. 식은 하나, 축만 다르다.
        internal static bool TryComputeGunTargets(HeldItemKind kind,
            Transform rightUpper, Transform rightFore, Transform rightHand, Transform leftUpper,
            Vector3 aimDirection, Vector3 up, Vector3 right, Vector3 forward,
            out Vector3 aimPos, out Quaternion aimRot, out Vector3 supportPos, out Vector3 rightHint, out Vector3 leftHint)
        {
            aimPos = Vector3.zero;
            aimRot = Quaternion.identity;
            supportPos = Vector3.zero;
            rightHint = Vector3.zero;
            leftHint = Vector3.zero;
            Grip grip = GripOf(kind);
            if (!grip.TwoHanded)
            {
                return false;
            }
            if (rightUpper == null || rightFore == null || rightHand == null || leftUpper == null)
            {
                return false;
            }

            // 기준점은 <b>두 어깨의 가운데</b>다 — 몸의 중심선이라 「가운데로 모은다」가 그대로 표현된다.
            // 오른쪽 어깨를 기준으로 삼으면 무엇을 들든 총이 몸 오른쪽으로 치우친다.
            Vector3 midShoulder = (leftUpper.position + rightUpper.position) * 0.5f;
            float armLength = Vector3.Distance(rightUpper.position, rightFore.position)
                + Vector3.Distance(rightFore.position, rightHand.position);

            // 겨누는 방향을 축 셋으로 푼다. 몸의 축을 그대로 쓰면 위아래를 봐도 총이 수평으로 남는다.
            Vector3 aimForward = aimDirection.sqrMagnitude > 1e-6f ? aimDirection.normalized : forward;
            Vector3 aimRight = Vector3.Cross(up, aimForward);
            if (aimRight.sqrMagnitude < 1e-6f)
            {
                // 똑바로 위나 아래를 볼 때 — 가로축이 정해지지 않으므로 몸의 오른쪽을 쓴다.
                aimRight = right;
            }
            aimRight = aimRight.normalized;
            Vector3 aimUp = Vector3.Cross(aimForward, aimRight).normalized;

            aimPos = midShoulder
                + aimRight * (grip.AimLocal.x * armLength)
                + aimUp * (grip.AimLocal.y * armLength)
                + aimForward * (grip.AimLocal.z * armLength);

            // 두 총의 잡는 회전은 같은 규약이다 — 총구가 소켓 +Z, 총의 위쪽이 소켓 -X.
            // 그래서 소켓의 +Z 를 겨누는 방향에, -X 를 위쪽에 두면 둘 다 바로 선다.
            aimRot = Quaternion.LookRotation(aimForward, aimRight);

            Vector3 handScale = rightHand.lossyScale;
            supportPos = aimPos + aimRot * Vector3.Scale(grip.SupportLocal, handScale);

            // 팔꿈치가 향할 쪽. 아래로 세게 끌면 팔이 과하게 접혀 보이므로 살짝 아래·살짝 바깥만 준다.
            //
            // <b>여기도 팔 길이 배수다.</b> 절대 미터로 두면 캐릭터를 바꿨을 때(커스터마이징) 큰 몸에서는
            // 힘이 약해지고 작은 몸에서는 과해진다. 이 파일에서 길이를 다루는 값은 전부 팔 길이 기준이다.
            Vector3 hintOffset = (-up * 0.92f - forward * 0.15f) * armLength;
            Vector3 hintSide = right * (0.37f * armLength);
            rightHint = rightUpper.position + hintOffset + hintSide;
            leftHint = leftUpper.position + hintOffset - hintSide;
            return true;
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

        // 도구를 <b>어느 손에 달지</b> 고른다.
        //
        // 1인칭 팔이 서 있으면 그쪽 손이다. 1인칭 팔은 화면 안으로 들어 올린 복제본이라, 진짜 손에
        // 달아 두면 <b>내 화면에서만</b> 도구가 골반에 남아 빈손으로 휘두르는 그림이 된다.
        // 남의 화면은 그대로 진짜 손이다 — 1인칭 팔은 내 피어에만 있기 때문이다.
        //
        // 두 손의 로컬 좌표계가 같아서(복제가 진짜 것의 로컬값을 그대로 베낀다) 옮겨 달 때
        // 쥔 자세를 다시 잡을 필요가 없다.
        private void ReparentSocketForFirstPerson()
        {
            if (_socket == null || _networkObject == null || !_networkObject.HasInputAuthority)
            {
                return;
            }
            Transform want = FirstPersonArmsView.TryGetSocketParent(gameObject, out Transform fpHand)
                ? fpHand
                : null;
            if (want == null || _socket.parent == want)
            {
                return;
            }
            _socket.SetParent(want, false);
        }

        private void Rebuild(Transform socket, HeldItemKind kind)
        {
            DestroyVisual(ref _model);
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
            _model = InstantiateVisualOnly(source, socket);
            _model.name = "Held_" + kind;

            Grip grip = GripFor(kind);
            // 한 손 물건은 y(손바닥 오프셋)를 소켓이 든다 — 그 값만 손 뼈 축에 남아야 해서다.
            // 두 손 물건(총)은 소켓 자체를 조준 각도로 세우므로 예전처럼 한 벡터로 둔다.
            _model.transform.localPosition = grip.TwoHanded
                ? grip.LocalPosition
                : new Vector3(grip.LocalPosition.x, 0f, grip.LocalPosition.z);
            _model.transform.localRotation = Quaternion.Euler(grip.LocalEuler);
            _model.transform.localScale = Vector3.one * grip.Scale;
            _measuredUpright = MeasuredFitOf(kind, out float trapSize);
            if (_measuredUpright)
            {
                _measuredFlip = FlipOf(kind);
                // 손에 둘 높이는 <b>눈에 보이는 자세</b> 기준이다(0 = 아래쪽, 1 = 위쪽). 뒤집어 드는 종류는
                // 모형의 위아래가 반대로 오므로 재기 전에 비율을 뒤집어 넘긴다.
                float anchorHeight = AnchorHeightOf(kind);
                if (_measuredFlip != Quaternion.identity)
                {
                    anchorHeight = 1f - anchorHeight;
                }
                FitToHand(_model.transform, trapSize, anchorHeight,
                    out _measuredBottom, out _measuredFactor, out _measuredSize);
                // <b>돈보따리만 손바닥 오프셋을 안 쓴다.</b> 자루는 두 손 <b>가운데</b>에 놓고 소켓이 그
                // 자리를 직접 잡는다(1인칭 PoseMoneyBag). 여기서 또 손가락 쪽으로 밀면 그만큼 자루가
                // 오른손으로 쏠려 「양팔이 한쪽으로 쏠린다」가 다시 난다.
                _measuredPalm = kind == HeldItemKind.MoneyBag ? Vector3.zero : grip.LocalPosition;
                KeepMeasuredUpright();
            }


            _hiddenApplied = null;   // 새 모형이니 1인칭 처리를 반드시 다시 건다
            _settleHidden = null;
            ApplyFirstPersonVisibility();
        }

        // <b>숨은 러너의 사본은 그리지 않는다</b>(에디터 멀티피어). Fusion 은 스폰 때 있던 렌더러에만 가시성
        // 링크를 달아서, 런타임에 만든 이 모형은 숨은 러너 것도 그대로 그려졌다 — 기절 촬영에서 서 있는 사본의
        // 도구가 누운 몸 옆 허공에 떠 보인 것이 그것이다(2026-09-22, 감사 F1). 빌드는 러너가 하나라 무관하다.
        private void ApplyRunnerVisibility()
        {
            bool hidden = _networkObject != null && _networkObject.Runner != null && !_networkObject.Runner.GetVisible();
            if (_model != null && _model.activeSelf == hidden)
            {
                _model.SetActive(!hidden);
            }
            if (_shadowModel != null && _shadowModel.activeSelf == hidden)
            {
                _shadowModel.SetActive(!hidden);
            }
        }

        // 1인칭에서 이 도구를 숨길지 가른다.
        //
        // 예전에는 무조건 숨겼다 — 몸이 안 그려지는데 도구만 보이면 허공에 떠서다. 지금은 1인칭 팔이
        // 서면(FirstPersonArmsView) <b>손이 보이므로 도구도 보여야 한다.</b> 팔은 늦게 설 수 있어
        // (아바타 모델 로드 대기) 그 갈림이 바뀌는 순간에만 다시 건다.
        private void ApplyFirstPersonVisibility()
        {
            if (_model == null || _networkObject == null || !_networkObject.HasInputAuthority)
            {
                return;
            }
            bool hide = !FirstPersonArmsView.IsShowingOn(gameObject);
            if (hide == _hiddenApplied)
            {
                return;
            }
            _hiddenApplied = hide;
            // 숨길 때는 소켓이 진짜 손에 그대로 있으므로 <b>원본이 그림자를 진다</b>(몸과 같은 처리).
            // 보일 때는 소켓이 카메라 밑으로 옮겨 가 있어 이 사본의 그림자가 엉뚱한 자리에서 진다 —
            // 그래서 <b>그림자를 끄고</b> 진짜 손의 쌍둥이(SyncShadowCopy)에게 맡긴다.
            UnityEngine.Rendering.ShadowCastingMode mode = hide
                ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly
                : UnityEngine.Rendering.ShadowCastingMode.Off;
            Renderer[] renderers = _model.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].shadowCastingMode = mode;
            }
        }

        // <b>팔이 안 그려지는 동안에는 손에 든 것도 안 그린다.</b>
        //
        // 1인칭 팔은 세운 직후·순간이동 직후 몇 프레임을 쉰다(FirstPersonArmsView 의 정착창) — 그동안
        // 손에 든 것만 그리면 <b>총이 허공에 뜬 채로</b> 남는다(사용자 지적 2026-09-20). 팔과 같이 쉰다.
        //
        // 내 화면에서만 끈다. 그림자 쌍둥이는 진짜 손에 그대로 있으므로 남의 화면과 그림자는 안 바뀐다.
        private bool? _settleHidden;

        private void ApplySettleHiding()
        {
            if (_model == null || _networkObject == null || !_networkObject.HasInputAuthority)
            {
                return;
            }
            bool hide = FirstPersonArmsView.IsSettlingOn(gameObject);
            if (_settleHidden.HasValue && _settleHidden.Value == hide)
            {
                return;
            }
            _settleHidden = hide;
            Renderer[] renderers = _model.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].enabled = !hide;
            }
        }

        // 소켓이 1인칭 손에 매달려 있는가 — 「내 아바타이고 1인칭 팔이 서 있다」와 같은 조건이다
        // (ReparentSocketForFirstPerson 이 그때 옮긴다).
        private bool HasFirstPersonHand => _networkObject != null && _networkObject.HasInputAuthority
                                           && FirstPersonArmsView.IsShowingOn(gameObject);

        // 그림자 전용 쌍둥이를 진짜 손에 세우거나 걷는다(필드 주석 참고).
        //
        // 1인칭 팔이 서 있는 동안에만 필요하다 — 안 서면 원본이 진짜 손에 그대로 있어 그림자도 그대로 진다.
        private void SyncShadowCopy()
        {
            bool want = _model != null && _applied != HeldItemKind.None && HasFirstPersonHand;
            if (!want)
            {
                if (_shadowSocket != null)
                {
                    DestroyVisual(ref _shadowModel);
                    GameObject socketObject = _shadowSocket.gameObject;
                    _shadowSocket = null;
                    Destroy(socketObject);
                }
                _shadowApplied = Unapplied;
                return;
            }
            if (_shadowModel != null && _shadowApplied == _applied)
            {
                return;
            }
            Animator animator = GetComponentInChildren<Animator>(true);
            Transform hand = animator != null && animator.isHuman
                ? animator.GetBoneTransform(HumanBodyBones.RightHand)
                : null;
            if (hand == null)
            {
                return;   // 뼈가 아직 없다 — 다음 프레임에 다시 본다
            }
            if (_shadowSocket == null)
            {
                _shadowSocket = new GameObject("HeldItemShadowSocket").transform;
                _shadowSocket.SetParent(hand, false);
            }
            DestroyVisual(ref _shadowModel);
            GameObject source = FindSourceModel(_applied);
            if (source == null)
            {
                _shadowApplied = _applied;   // 모형이 없는 종류 — 없는 그림자를 매 프레임 다시 찾지 않는다
                return;
            }
            _shadowModel = InstantiateVisualOnly(source, _shadowSocket);
            _shadowModel.name = "Shadow_" + _applied;
            // 쥔 자세는 원본 사본에서 그대로 베낀다 — 같은 값을 두 번 계산할 이유가 없다.
            _shadowModel.transform.localPosition = _model.transform.localPosition;
            _shadowModel.transform.localRotation = _model.transform.localRotation;
            _shadowModel.transform.localScale = _model.transform.localScale;
            Renderer[] renderers = _shadowModel.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            }
            _shadowApplied = _applied;
        }

        // 모형 출처 = 바닥 장비 프리팹의 종류별 외형. 새 프리팹을 만들지 않는 이유는 둘이 같은 물건이라서다 —
        // 바닥에 떨어진 프라이팬과 손에 든 프라이팬이 다르게 생기면 그게 버그다.
        //
        // 장비 매니저는 컨텍스트와 같은 오브젝트(InteractionSystems)에 있어 모든 피어가 들고 있다.
        // Host 전용 등록(Context.EquipmentManager)을 쓰지 않는 이유가 그것이다 — 클라에서는 비어 있다.
        private GameObject FindSourceModel(HeldItemKind kind)
        {
            // <b>함정은 설치된 실물에서 빌린다.</b> 바닥 장비 프리팹에는 함정 외형이 없다 — 함정은
            // 장비가 아니기 때문이다. 그래서 한동안 함정 손은 그냥 빈손이었는데, G 로 고른 뒤 숫자키로
            // 무기에 돌아갈 때까지 계속 그 손이라 남의 화면에 무엇을 하려는지 안 보였다
            // (사용자 지적 2026-09-17). 속박 중에 케이블타이를 쥐여 준 것과 같은 이유다.
            if (TrapKindOf(kind, out TrapKind trap))
            {
                NetworkTrapPlacementAuthority placement = GetComponent<NetworkTrapPlacementAuthority>();
                return placement != null ? placement.PlacedTrapVisual(trap) : null;
            }

            InteractionLedgerContext context = InteractionLedgerContext.FindInScene(gameObject.scene);
            if (context == null)
            {
                return null;
            }
            // <b>돈보따리는 세계에 있는 그 자루에서 빌린다.</b> 한 판에 하나뿐인 실물이라 프리팹을
            // 따로 둘 이유가 없고, 바닥에 놓인 자루와 손에 든 자루가 달라 보이면 그게 버그다
            // (바닥 장비를 빌리는 것과 같은 이유). 운반 중에는 실물 쪽 렌더러가 꺼져 있으므로
            // 사본에서 다시 켠다 — InstantiateVisualOnly 가 한다.
            if (kind == HeldItemKind.MoneyBag)
            {
                MoneyBagCarryView carry = context.MoneyBagAuthority != null
                    ? context.MoneyBagAuthority.GetComponent<MoneyBagCarryView>()
                    : null;
                return carry != null ? carry.CarriedVisual : null;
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

        // 재서 맞추는 종류(함정 여섯 + 돈보따리)와 그 가장 긴 변(소켓 기준 m — 손 뼈 축척 약 1.22 가 곱해진다).
        // 실물 크기가 제각각이라(레고 1.1m, 펀치 1.3m, 밀가루 2.4m) 상수로는 어떤 것은 파묻히고 어떤 것은 팔뚝만 했다.
        // 슬라임은 납작해서 조금 크게(사용자 요청).
        //
        // 돈보따리는 이 목록에서 <b>가장 크다</b> — 훔친 돈 자루는 한눈에 보여야 하고, 들면 다른 것을
        // 아무것도 못 하는 물건이라 손을 꽉 채우는 편이 맞다.
        private static bool MeasuredFitOf(HeldItemKind kind, out float size)
        {
            switch (kind)
            {
                case HeldItemKind.TrapLego: size = 0.20f; return true;
                case HeldItemKind.TrapBanana: size = 0.20f; return true;
                case HeldItemKind.TrapSlime: size = 0.26f; return true;
                case HeldItemKind.TrapCollapse: size = 0.20f; return true;
                case HeldItemKind.TrapPunch: size = 0.20f; return true;
                case HeldItemKind.TrapFlour: size = 0.24f; return true;
                case HeldItemKind.TrapBounce: size = 0.20f; return true;
                // 자루는 <b>몸에 비해</b> 정해야 한다(사용자 지적 2026-09-20: "3인칭이 상당히 이상하다").
                // 실측: 우리 아바타는 두 어깨가 y 0.80, 팔 길이가 0.32m 인 짧은 몸이다. 0.40 이면
                // <b>팔보다 긴 자루</b>라 두 손으로 안았는데도 가슴부터 턱까지 덮였다. 팔 길이 안쪽으로 줄인다.
                case HeldItemKind.MoneyBag: size = 0.30f; return true;
                default: size = 0f; return false;
            }
        }

        // 손에 든 함정의 자세 — 재서 맞출 때 남겨 두는 값. KeepMeasuredUpright 가 매 프레임 쓴다.
        private bool _measuredUpright;
        private Vector3 _measuredBottom;
        private float _measuredFactor = 1f;
        private Vector3 _measuredPalm;
        // 잰 경계의 치수(모형 로컬). 돈보따리가 <b>어느 축이 앞면인지</b>를 이 값으로 고른다.
        private Vector3 _measuredSize = Vector3.one;
        // 세우기 전에 모형을 한 번 <b>뒤집어</b> 두는 값 — 종류마다 다르다(FlipOf).
        private Quaternion _measuredFlip = Quaternion.identity;

        // 모형의 <b>어디를 손에 두는가</b> — 잰 경계의 높이 비율이다(0 = 바닥, 0.5 = 가운데, 1 = 꼭대기).
        //
        // 바닥이 기본이다 — 바닥에 놓인 물건은 바닥으로 놓아야 손 위에 뜨지 않는다. 덩치가 있는 둘만 다르다.
        private static float AnchorHeightOf(HeldItemKind kind)
        {
            switch (kind)
            {
                // <b>밀가루 자루는 바닥을 맞춰도 떠 보인다</b>(사용자 지적 2026-09-20, 세 번째: "여전히 떠 있다,
                // 밀가루만은 다르게 해야 할 듯"). 숫자로는 다른 함정과 같았다 — 자루 바닥도 슬라임 바닥도
                // 손목 위 4.4cm 로 <b>같은 자리</b>였다. 다른 것은 <b>부피</b>다: 슬라임은 두께 4.5cm 짜리
                // 납작한 판이라 손에 붙어 보이고, 자루는 24cm 짜리 덩어리라 닿는 점이 자루에 가려 안 보인다.
                //
                // 그래서 자루만 손이 <b>안쪽</b>을 쥔다 — 손이 자루 속으로 들어가 아래위로 걸친다.
                // 가운데(0.5)까지 넣었더니 자루가 손 밑으로 처졌다(사용자: "쪼끔만 더 올리라") — 바닥 쪽으로
                // 조금 되돌린 값이다. 0 에 가까울수록 자루가 올라간다.
                case HeldItemKind.TrapFlour: return 0.35f;
                // 두 손으로 <b>안는</b> 물건 — 바닥을 손에 맞추면 자루가 손 위로 솟아 가슴을 덮는다.
                case HeldItemKind.MoneyBag: return 0.5f;
                default: return 0f;
            }
        }

        // <b>밀가루 자루만 뒤집어 든다</b>(사용자 결정 2026-09-20: "손에 들고 있을 때는 그냥 프리팹을 뒤집으라").
        //
        // 설치된 밀가루는 <b>천장에 매달린</b> 물건이라 밧줄이 위, 자루가 그 아래다. 그 방향 그대로 손에
        // 얹으면 매다는 쪽이 손바닥에 오고 자루는 위로 솟는다 — 손에서 떠 보이는 것이 그 때문이다.
        // 뒤집으면 자루가 손바닥에 앉고 밧줄이 위로 간다: 자루를 밧줄째 들어 올린 모양이다.
        //
        // 놓는 기준(_measuredBottom)도 뒤집힌 틀에서 잡는다 — FitToHand 의 flipped 인자가 그 일을 한다.
        private static Quaternion FlipOf(HeldItemKind kind)
        {
            return kind == HeldItemKind.TrapFlour ? Quaternion.Euler(180f, 0f, 0f) : Quaternion.identity;
        }

        // <b>함정은 똑바로 세워 든다 — 「똑바로」의 기준은 세계가 아니라 지금 보고 있는 틀이다.</b>
        //
        // 소켓 기준 고정 각도로 두면 손이 어느 쪽을 향하느냐에 따라 함정이 기울고 뒤집힌다 — 카메라 쪽으로 눕히고
        // 곧게 세우고를 몇 판이나 돌았다(2026-09-17). 그래서 위를 못 박기로 했는데, <b>세계의 위</b>로 박은 것이
        // 과했다: 고개를 숙이면 손은 기우는데 함정만 수직으로 남아 손에서 빠져나온 것처럼 보인다.
        //
        // 사용자 정정(2026-09-19): "idle 상태 기준 수직을 들게 하라는 것이었지, 방향을 바꿨을 때도 무조건
        // 바닥의 법선 방향으로 들라는 뜻이 아니었다." 그래서 위는 <b>그 손이 매달린 틀의 위</b>로 잡는다 —
        // 1인칭 사본은 눈의 위, 진짜 몸(남의 화면·그림자 쌍둥이)은 몸의 위다. 똑바로 서서 앞을 볼 때는 둘 다
        // 세계의 위와 같으므로 <b>idle 에서는 예전과 똑같이 수직</b>이고, 고개를 숙이면 손과 같이 기운다.
        //
        // 앞은 손가락이 뻗는 쪽(소켓 +Y)을 그 틀의 수평면에 눕힌 방향이다 — 몸을 돌리면 같이 돈다.
        // 경계의 바닥 가운데는 손바닥 자리에 둔다.
        private void KeepMeasuredUpright()
        {
            // 소켓이 1인칭 손으로 옮겨 가 있으면 그 손의 틀은 <b>눈</b>이다(리그가 카메라 자식이다).
            Transform eye = FirstPersonArmsView.TryGetEye(gameObject);
            bool onFirstPersonHand = eye != null && HasFirstPersonHand;
            KeepMeasuredUpright(_socket, _model,
                onFirstPersonHand ? eye.up : transform.up,
                onFirstPersonHand ? eye.forward : transform.forward);
            // 그림자 쌍둥이는 진짜 손에 매달려 있으므로 언제나 몸의 틀이다.
            KeepMeasuredUpright(_shadowSocket, _shadowModel, transform.up, transform.forward);
        }

        private void KeepMeasuredUpright(Transform socket, GameObject model, Vector3 up, Vector3 viewForward)
        {
            if (!_measuredUpright || model == null || socket == null)
            {
                return;
            }
            up = up.sqrMagnitude > 1e-6f ? up.normalized : Vector3.up;
            Transform t = model.transform;
            t.rotation = (_applied == HeldItemKind.MoneyBag
                ? MoneyBagRotation(up, viewForward)
                : UprightRotation(socket, up)) * _measuredFlip;
            t.localPosition = _measuredPalm - t.localRotation * (_measuredBottom * _measuredFactor);
        }

        // 함정 — 손가락이 뻗는 쪽을 앞으로 삼아 세운다.
        private static Quaternion UprightRotation(Transform socket, Vector3 up)
        {
            Vector3 forward = Vector3.ProjectOnPlane(socket.up, up);
            if (forward.sqrMagnitude < 1e-6f)
            {
                forward = Vector3.ProjectOnPlane(socket.forward, up);
                if (forward.sqrMagnitude < 1e-6f)
                {
                    forward = Vector3.forward;
                }
            }
            return Quaternion.LookRotation(forward.normalized, up);
        }

        // <b>돈보따리는 앞면을 보는 쪽으로 돌린다</b>(사용자 지적 2026-09-19: "옆면이 보인다, 앞면이 보이게").
        //
        // 예전에는 함정과 같은 식을 썼는데, 두 손 물건이라 소켓의 <b>월드 회전이 조준 각도로 박힌다</b>
        // (ApplyGripRotations). 그 소켓의 +Y 는 <b>조준 기준 오른쪽</b>이라 「손가락이 뻗는 쪽」이 아니었다 —
        // 자루의 정면이 늘 내 오른쪽을 향해서 화면에는 옆구리만 보였다.
        //
        // 그래서 자루만 손을 보지 않고 <b>보는 방향에서 직접</b> 각도를 잡는다. 어느 축이 앞면인지는
        // <b>재 놓은 경계</b>로 안다 — 자루는 납작해서 앞면의 법선이 가장 얇은 가로축이다. 상수로 90도를
        // 박지 않는 이유가 그것이다(모형을 바꾸면 축이 달라진다).
        private Quaternion MoneyBagRotation(Vector3 up, Vector3 viewForward)
        {
            Vector3 toViewer = -Vector3.ProjectOnPlane(viewForward, up);
            if (toViewer.sqrMagnitude < 1e-6f)
            {
                toViewer = -viewForward;
                if (toViewer.sqrMagnitude < 1e-6f)
                {
                    toViewer = Vector3.back;
                }
            }
            Quaternion rotation = Quaternion.LookRotation(toViewer.normalized, up);
            // 얇은 쪽이 X 면 그 축을 보는 쪽으로 돌린다(+X 를 +Z 로 보내는 회전이 -90 이다).
            return _measuredSize.x < _measuredSize.z
                ? rotation * Quaternion.Euler(0f, -90f, 0f)
                : rotation;
        }

        // <b>함정은 재서 맞춘다 — 상수 축척이 아니라.</b>
        //
        // 렌더러 경계를 재서 가장 긴 변이 정해진 크기가 되게 줄인다. 경계의 <b>바닥 가운데</b>(프리팹 기준)를
        // 돌려주면 KeepMeasuredUpright 가 그 점을 손바닥 자리에 둔다. 가운데를 맞췄더니 흩어진 레고 조각이 손 위
        // 허공에 떴다(사용자 지적) — 바닥에 놓인 물건은 바닥으로 놓아야 한다. 피벗이 어디 있든 상관없다.
        private static void FitToHand(Transform model, float size, float anchorHeight, out Vector3 bottomCenter,
            out float factor, out Vector3 measuredSize)
        {
            bottomCenter = Vector3.zero;
            factor = 1f;
            measuredSize = Vector3.one;
            model.localPosition = Vector3.zero;
            model.localRotation = Quaternion.identity;
            model.localScale = Vector3.one;

            Bounds bounds = default;
            bool first = true;
            // <b>몸통 하나를 따로 기억한다 — 손에 두는 기준은 이쪽이다.</b>
            //
            // 손에 두는 자리는 경계에서 잰 한 점인데, 부속이 몸통보다 아래로 내려가면 그 부속 끝이
            // 손에 오고 몸통은 그만큼 <b>공중에 뜬다</b>. 그래서 크기는 전체로 재고(다 들어가야 하니까)
            // 기준점만 <b>가장 큰 조각</b>으로 잡는다. 조각이 여럿이면(레고) 어느 것을 골라도 바닥이
            // 비슷해 답이 안 바뀌고, 부속이 달린 물건에서만 답이 갈린다.
            //
            // <b>밀가루를 이 규칙으로 고치려던 것은 빗나갔다</b>(2026-09-20 실측): 그 자루의 밧줄은 아래로
            // 늘어진 줄이 아니라 <b>몸통을 감는 띠</b>라(FlourFallColumn 주석의 실측과 같다) 이 규칙이
            // 답을 바꾸지 않았다. 자루가 떠 보인 것은 부피 탓이었고, 그쪽은 쥐는 높이(AnchorHeightOf)로
            // 따로 잡았다. 규칙 자체는 부속 달린 다른 모형에 여전히 옳아 남겨 둔다.
            Bounds body = default;
            bool bodyFound = false;
            float bodyVolume = 0f;
            // <b>MeshFilter 만 훑으면 안 된다.</b> 바운스 패드의 외형은 SkinnedMeshRenderer 하나뿐이라
            // (MeshFilter 0개) 재는 것이 없어 first 가 참인 채 빠져나갔고, 축척이 통째로 건너뛰어져
            // 실물 크기 1.2m 가 그대로 손에 붙었다(사용자 지적 2026-09-18 "손에 든 게 개 크다").
            // 다른 함정 여섯은 전부 MeshFilter 라 이 구멍이 바운스에서만 드러났다.
            //
            // 두 렌더러가 같은 것을 뜻하므로 같은 자리에서 잰다 — 메시와 그 트랜스폼만 있으면 된다.
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy)
                {
                    continue;
                }
                MeshFilter filter = renderer.GetComponent<MeshFilter>();
                SkinnedMeshRenderer skinned = renderer as SkinnedMeshRenderer;
                Mesh source = filter != null ? filter.sharedMesh : (skinned != null ? skinned.sharedMesh : null);
                if (source == null)
                {
                    continue;
                }
                Bounds mesh = source.bounds;
                Matrix4x4 toModel = model.worldToLocalMatrix * renderer.transform.localToWorldMatrix;
                Bounds part = default;
                bool partFirst = true;
                for (int c = 0; c < 8; c++)
                {
                    Vector3 corner = mesh.center + Vector3.Scale(mesh.extents,
                        new Vector3((c & 1) == 0 ? -1f : 1f, (c & 2) == 0 ? -1f : 1f, (c & 4) == 0 ? -1f : 1f));
                    Vector3 point = toModel.MultiplyPoint3x4(corner);
                    if (partFirst)
                    {
                        part = new Bounds(point, Vector3.zero);
                        partFirst = false;
                    }
                    else
                    {
                        part.Encapsulate(point);
                    }
                    if (first)
                    {
                        bounds = new Bounds(point, Vector3.zero);
                        first = false;
                    }
                    else
                    {
                        bounds.Encapsulate(point);
                    }
                }
                float volume = part.size.x * part.size.y * part.size.z;
                if (!bodyFound || volume > bodyVolume)
                {
                    body = part;
                    bodyVolume = volume;
                    bodyFound = true;
                }
            }
            if (first)
            {
                return;
            }
            float longest = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
            factor = longest > 1e-4f ? size / longest : 1f;
            // 놓는 기준은 몸통(가장 큰 조각)의 바닥 가운데다 — 위 주석 참고. 조각이 하나뿐이면 전체와 같다.
            Bounds anchor = bodyFound ? body : bounds;
            // 어디를 손에 둘지는 종류가 정한다(AnchorHeightOf) — 바닥에서 꼭대기 사이의 비율이다.
            // 뒤집어 드는 종류는 회전(FlipOf)이 따로 걸리므로 여기서는 늘 <b>모형 기준</b>으로 잰다.
            bottomCenter = new Vector3(anchor.center.x,
                Mathf.Lerp(anchor.min.y, anchor.max.y, anchorHeight), anchor.center.z);
            measuredSize = bounds.size;
            model.localScale = Vector3.one * factor;
        }

        private static bool TrapKindOf(HeldItemKind kind, out TrapKind trap)
        {
            switch (kind)
            {
                case HeldItemKind.TrapLego: trap = TrapKind.Lego; return true;
                case HeldItemKind.TrapBanana: trap = TrapKind.Banana; return true;
                case HeldItemKind.TrapSlime: trap = TrapKind.Slime; return true;
                case HeldItemKind.TrapPunch: trap = TrapKind.Punch; return true;
                case HeldItemKind.TrapCollapse: trap = TrapKind.Collapse; return true;
                case HeldItemKind.TrapFlour: trap = TrapKind.Flour; return true;
                case HeldItemKind.TrapBounce: trap = TrapKind.Bounce; return true;
                default: trap = TrapKind.Lego; return false;
            }
        }

        // 두 손으로 드는 것인가 — 1인칭 팔이 자세 갈래를 고를 때 읽는다.
        internal static bool IsTwoHanded(HeldItemKind kind) => GripOf(kind).TwoHanded;

        private static Grip GripOf(HeldItemKind kind)
        {
            switch (kind)
            {
                // 함정 — 설치된 실물을 그대로 빌려 오므로 <b>그 크기 그대로면 손보다 크다.</b>
                // 넷은 FitToHand 가 실물을 재서 축척·자세·자리를 정한다(MeasuredFitOf). 자리는 손바닥 — 손가락 쪽으로
                // 조금 올려 쥔 것처럼 보이게 한다.
                case HeldItemKind.TrapLego:
                case HeldItemKind.TrapBanana:
                case HeldItemKind.TrapSlime:
                case HeldItemKind.TrapPunch:
                case HeldItemKind.TrapCollapse:
                case HeldItemKind.TrapFlour:
                case HeldItemKind.TrapBounce:
                    return new Grip(new Vector3(0f, 0.05f, 0.06f), Vector3.zero, 1f);
                // 돈보따리 — 함정과 같은 문법으로 재서 맞춘다(실물에서 빌려 오므로 크기가 제각각인 것도 같다).
                // 자루는 무거운 물건이라 손가락 앞으로 밀지 않고 손바닥 위에 얹는다.
                //
                // <b>두 손으로 든다</b>(사용자 결정 2026-09-18). 이 목록에서 가장 큰 물건(0.40)을 한 손에
                // 달아 두니 자루가 팔 하나에 매달린 모양이었다. 무게가 있는 것은 두 손으로 안아야 한다.
                //
                // ⚠️ <b>총과 같은 통로를 쓰지만 조준 자세가 아니다.</b> AimLocal 은 「오른손이 갈 자리」일
                // 뿐이고, 총은 그 자리를 어깨 높이 앞(권총 y -0.06)으로 잡아 조준이 된다. 자루는 반대로
                // <b>배 앞으로 내린다</b> — 어깨 가운데에서 팔 길이의 0.75배(약 24cm) 아래, 0.45배(약 15cm)
                // 앞이다. 1인칭에서 화면 가운데를 자루가 덮지 않게 하는 것이 이 값의 목적이다(같은 날 요청).
                //
                // y·z 를 합쳐 팔 길이의 0.87배라 팔이 다 펴지지 않는다 — 1.0 을 넘기면 IK 가 못 풀고
                // 팔이 뻗은 채 굳는다.
                //
                // 1인칭도 이 값 하나를 쓴다. FirstPersonArmsView 가 IsTwoHanded 로 갈래를 고르고 같은
                // TryComputeGunTargets 를 <b>카메라 축</b>으로 돌린다 — 그래서 여기만 고치면 양쪽이 같이 바뀐다.
                //
                // x 는 <b>중심선에서 오른쪽으로 벌리는 양</b>이다(0.10 → 0.41, 2026-09-20). 오른손이 중심선에
                // 서 있고 왼손만 옆으로 뻗어 양팔이 한쪽으로 쏠려 보였다(사용자 지적). 왼손이 오른손에서
                // 0.22 × 손 축척(≈26cm) 떨어지므로, 오른손을 그 절반만큼 오른쪽으로 보내면 두 손이
                // 중심선 좌우로 갈라선다 — <b>손 자리는 여기서 끝이다</b>(사용자 확인 2026-09-20: "3인칭에서
                // 손은 만족이야"). 자루를 그 손에 맞추는 값은 CenterShadowSocketBetweenHands 에 있다.
                //
                // SupportLocal.x 는 0 이다(0.03 → 0, 2026-09-20). 그 값이 왼손을 오른손보다 4cm 낮게
                // 놓아 두 팔이 어긋나 보였다(사용자 요청: "왼손 오른손 완벽 대칭"). 자루를 가운데 두고
                // 두 손이 같은 높이에서 좌우로만 갈라서게, 가로 간격(y)만 남긴다.
                //
                // <b>y·z 를 배 앞으로 당겼다</b>(사용자 지적 2026-09-22 "돈주머니도 1인칭은 괜찮은데 3인칭이 영…").
                // (-0.75, 0.45)는 어깨에서 팔 길이의 0.87배라 팔이 거의 펴진 채 <b>허벅지 옆에 늘어뜨린</b> 모양이었다 —
                // 1인칭은 자루를 배 앞에서 두 손으로 안는다(FirstPersonArmsView.PoseMoneyBag). 어깨 아래 0.41·앞 0.62
                // (합 0.80)이면 팔꿈치가 굽고 두 손이 배 앞에 온다. 실측(2026-09-22): 어깨 가운데 0.68m, 팔 0.32m →
                // 손 높이 약 0.55m(배), 앞 0.20m.
                case HeldItemKind.MoneyBag:
                    return new Grip(new Vector3(0f, 0.06f, 0.04f), Vector3.zero, 1f,
                        new Vector3(0.41f, -0.41f, 0.62f),
                        new Vector3(0f, -0.22f, 0f));
                // 야구방망이 — 손잡이가 +X 쪽(얇은 끝)이라 +90 이다. -90 이면 굵은 타격부를 쥔다.
                // 0.8 × 0.9 × 1.22 = 약 0.88m.
                //
                // <b>남의 화면에서는 곧게 세운다</b>(사용자 요청 2026-09-18: "3인칭도 1인칭마냥 곧게").
                // 3인칭 손과 1인칭 손은 자세가 다르다 — 같은 값을 주면 1인칭에서는 곧게 서고 3인칭에서는
                // 사선으로 눕는다. 그래서 여기는 3인칭 기준으로 다시 잡고, 1인칭은 예전 값을 그대로
                // FirstPersonGripOf 로 옮겼다(화면이 안 바뀌어야 한다).
                //
                // 값은 실기에서 쟀다: 3인칭 손의 회전에 이 로컬 회전을 곱하면 손잡이(+X)가 몸 기준 거의
                // 아래(0.10, -0.97, 0.20)를 향한다 — 타격부가 위로 서고 조금 뒤로 눕는다. 자리는 손잡이
                // 끝이 손바닥에 오게 역산했다(반 길이 0.34 × 축척).
                case HeldItemKind.BaseballBat:
                    return new Grip(new Vector3(-0.060f, -0.281f, 0.077f), new Vector3(353.4f, 352.6f, 73.4f), 0.9f);
                // 프라이팬 — 긴 축이 이미 Z 고 손잡이가 -Z 쪽이라 회전이 필요 없다.
                // 한 번 180도 굴려 봤다가 되돌렸다(사용자 확인) — 원래 방향이 맞다.
                // 0.45 × 0.9 × 1.22 = 약 0.49m.
                //
                // Z 로 90도 굴린다 — 팬 면이 위를 보면(요리 자세) 휘둘러도 <b>테두리로</b> 때린다.
                // 넓은 바닥으로 치려면 면이 서 있어야 한다(사용자 확정 2026-09-16).
                // 손바닥 쪽으로 조금 올린다 — 1인칭에서 손을 코앞에서 보니 팬이 <b>손등에 얹힌</b> 것처럼
                // 보였다(사용자 지적 2026-09-17). 3인칭에서는 팔에 가려 안 드러나던 오차다.
                // z 0.17 → 0.21: 원반 가장자리가 손목에서 13cm 뿐이라 1인칭에서 주먹에 닿아 보였다(사용자 지적, 세 번째).
                // 4cm 더 밀어도 손잡이 끝이 손목 중심 앞 1.5cm 라 손은 아직 손잡이를 쥔다.
                // 방망이 손잡이처럼 <b>손바닥 안에</b> 쥔다(사용자 결정 2026-09-17): 손바닥 오프셋 없이(y 0), 손잡이 끝이
                // 손목 뒤 4cm 까지 들어오게(z 0.20 — 손잡이 반 길이 0.245). 0.30 으로 밀었더니 허공에 떴다.
                // Z 회전 -90: 1인칭에서 팬 <b>바닥</b>으로 때리게 면을 뒤집은 값이고, 3인칭도 이 값을 따른다
                // (사용자 결정 2026-09-17: "3인칭을 1인칭 기준으로"). +90 이던 때는 1인칭에서 안쪽 면으로 쳤다.
                case HeldItemKind.FryingPan:
                    return new Grip(new Vector3(0f, 0f, 0.20f), new Vector3(0f, 0f, -90f), 0.9f);
                // 빠루 — 갈고리가 -X 쪽이다. 갈고리를 앞으로 보내고 평평한 끝을 쥔다.
                // 0.7 × 0.8 × 1.22 = 약 0.68m.
                case HeldItemKind.Crowbar:
                    // z 0.28 → 0.24: 1인칭에서 손 위에 떠 보였다(사용자 지적 2026-09-17) — 방망이처럼 손바닥 깊이 쥔다(끝이 손목 뒤 10cm).
                    return new Grip(new Vector3(0f, 0f, 0.24f), new Vector3(0f, 90f, 0f), 0.8f);
                // 가위 — 손잡이 고리가 +X 쪽, 날이 -X 쪽이다. 날이 앞으로 가야 한다.
                //
                // <b>이것만 y 가 0 이 아니다.</b> 손 뼈는 손목 관절에 있고 손가락은 거기서 +Y 로 0.085 떨어져 있다(실측).
                // 긴 도구는 y 0 에서도 몸집이 손 밖으로 많이 나가 상관없는데, 가위는 짧아서
                // 무게 중심이 그대로 손목에 머물러 팔에 묻혔다(사용자 지적). 손바닥 높이로 내린다.
                // 0.3 × 0.9 × 1.22 = 약 0.33m.
                // 손가락 끝을 넘어가 있었다 — 손목 쪽으로 당긴다(같은 날 같은 지적).
                case HeldItemKind.Scissors:
                    return new Grip(new Vector3(0f, 0.03f, 0.13f), new Vector3(0f, 90f, 0f), 0.9f);
                // 마취총 — 개머리판이 -X, 총구가 +X 라 -90 이 맞다(총구가 앞으로 간다).
                // 원본이 0.9m 짜리 장총이라 가장 많이 줄인다. 0.9 × 0.65 × 1.22 = 약 0.71m.
                case HeldItemKind.TranquilizerGun:
                    // 소총 — 쥔 손은 오른쪽 가슴 앞에 머물고(개머리판이 어깨에 붙는다),
                    // 왼손이 총열 밑으로 멀리 나가 받친다. 두 손의 거리가 달라야 소총으로 보인다.
                    //
                    // 가로 -0.055 는 <b>손이 총의 옆면을 잡게</b> 하는 값이다. 모형의 무게중심이 자기 원점에서
                    // 한쪽으로 치우쳐 있어(로컬 +Y 로 0.046) 그냥 달면 총이 손보다 3.6cm 오른쪽에 서고,
                    // 손등에 얹힌 것처럼 보인다. 되민 만큼에 총 두께 절반을 더해 손이 오른쪽 옆면에 붙게 했다.
                    return new Grip(new Vector3(0f, -0.055f, 0.29f), new Vector3(0f, -90f, 0f), 0.65f,
                        new Vector3(0.26f, -0.10f, 0.58f),
                        new Vector3(0.06f, 0f, 0.30f));
                // 테이저건 — 그립이 +X 쪽이라 총구(-X)가 앞으로 가야 한다. 끝만 맞추면 위아래가 뒤집힌다:
                // 총 둘 다 옆으로 누운 모형이고(높이가 Y 가 아니라 Z 에 있다) 총구 방향이 서로 반대라,
                // Y 회전만 반대로 주면 총의 위쪽도 같이 뒤집힌다. 그래서 180도 굴려 마취총과 같은 쪽을 보게 한다.
                // 실측: 마취총 Euler(0,-90,0) 은 총의 위쪽을 소켓 -X 로 보내는데 Euler(0,90,0) 은 +X 로 보냈다.
                // 0.35 × 0.7 × 1.22 = 약 0.30m.
                case HeldItemKind.TaserGun:
                    // 권총 — <b>총이 몸 한가운데, 두 손은 그 좌우로 대칭</b>이다.
                    //
                    // 오른손을 중심선에 두면 총은 가운데 오지만 왼손만 왼쪽으로 붙어 팔이 짝짝이가 된다.
                    // 그래서 오른손을 중심선에서 오른쪽으로 조금 띄우고(AimLocal.x), 총을 손 기준 왼쪽으로
                    // 같은 만큼 밀어(LocalPosition.y, 소켓 +Y 가 오른쪽) 총이 중심선에 오게 한 뒤,
                    // 왼손을 총 반대편 같은 거리에 둔다(SupportLocal.y).
                    //
                    // 값은 실측 기준이다 — 팔 길이 0.326, 손 뼈 축척 약 1.24. 한쪽 3.5cm 씩 벌린다:
                    //   오른손  0.11 × 0.326 = 0.036m 오른쪽
                    //   왼손    0.057 × 1.24 = 0.071m 왼쪽 → 중심선에서 0.035m 왼쪽
                    //   총      +0.026 — 모형의 무게중심이 자기 원점에서 한쪽으로 치우쳐 있어(로컬 +Y 로 0.073)
                    //           손에 그냥 달면 6.7cm 왼쪽으로 쏠린다. 실측한 그만큼 되민 값이다.
                    return new Grip(new Vector3(0f, 0.026f, 0.12f), new Vector3(0f, -90f, 180f), 0.7f,
                        new Vector3(0.11f, -0.06f, 0.78f),
                        new Vector3(0.055f, -0.08f, -0.01f));
                // 케이블타이 — 묶음이라 잡는 끝이 없다. 띄우는 때도 속박 홀드 3초뿐이라
                // 한눈에 읽혀야 한다 — 손바닥 높이로 올리고(y) 손가락 앞까지 밀어(z) 크기도 키운다.
                // 0.55 에서는 손 안에 파묻혀 띄는지 안 띄는지가 안 보였다(사용자 지적).
                case HeldItemKind.CableTie:
                    return new Grip(new Vector3(0f, 0.05f, 0.14f), Vector3.zero, 0.8f);
                // 이 값은 <b>남의 화면 기준</b>이다. 내 눈앞에서는 같은 크기가 손을 덮어서, 1인칭만
                // 따로 잡는다(FirstPersonGripOf).
                // 여기 오는 종류(락픽·함정)는 모형이 없어 실제로는 안 쓰인다 — 새 모형이 생겼을 때의 기본값.
                default:
                    return new Grip(new Vector3(0f, 0f, 0.10f), Vector3.zero, 0.6f);
            }
        }

        // <b>내 화면(1인칭 팔)에서만 다른 값을 쓰는 종류 — 지금은 케이블타이 하나다.</b>
        //
        // 두 화면은 도구를 다른 거리에서 본다. 3인칭은 몇 미터 밖이고 1인칭은 렌즈에서 0.3m 다. 같은
        // 크기가 저기서는 겨우 읽히고 여기서는 손을 덮는다. 케이블타이가 그랬다: 3인칭에서 안 보인다는
        // 지적에 0.55 → 0.8 로 키웠는데(위 주석), 1인칭에서 재 보니 가장 긴 변이 0.23m 에 손바닥에서
        // 0.15m 나 떠 있었다(실측 2026-09-18). 0.45 로 줄이고 앞으로 미는 양도 0.06 으로 당기면 0.13m —
        // 실제 타이 묶음만 하고 손가락에 붙는다.
        //
        // 3인칭 값은 그대로 둔다. 남의 화면에서 작아지면 09-17 에 고친 그 문제로 돌아간다.
        //
        // <b>다른 종류는 여기 넣지 않는다</b>(사용자 지시 2026-09-18). 프라이팬과 방망이도 한 번 넣었다가
        // 되돌렸다 — 도구를 든 모습은 예전 그대로 두기로 했다.
        private static bool FirstPersonGripOf(HeldItemKind kind, out Grip grip)
        {
            switch (kind)
            {
                case HeldItemKind.CableTie:
                    grip = new Grip(new Vector3(0f, 0.03f, 0.06f), Vector3.zero, 0.45f);
                    return true;
                // 야구방망이 — <b>여기 값이 예전의 그 값이다</b>. 3인칭을 곧게 세우느라 GripOf 를 다시
                // 잡았으므로, 내 화면이 그대로이려면 옛 값을 여기로 옮겨야 한다. 1인칭에서 이 값은
                // 방망이를 곧게 세운다(사용자 확인).
                case HeldItemKind.BaseballBat:
                    grip = new Grip(new Vector3(0f, 0f, 0.36f), new Vector3(0f, 90f, 0f), 0.9f);
                    return true;
                default:
                    grip = default(Grip);
                    return false;
            }
        }

        // 지금 이 모형이 <b>내 1인칭 팔</b>에 달려 있는가. 소켓을 1인칭 손으로 옮기는 조건과 같다
        // (ReparentSocketForFirstPerson) — 입력 권한이 있는 아바타만 1인칭 팔을 세운다.
        private Grip GripFor(HeldItemKind kind)
        {
            if (_networkObject != null && _networkObject.HasInputAuthority
                && FirstPersonGripOf(kind, out Grip mine))
            {
                return mine;
            }
            return GripOf(kind);
        }

        // <b>외형만 복제한다 — 프리팹에 붙은 나머지는 전부 떼어 낸다.</b>
        //
        // 손에 거는 모형은 <b>그림</b>일 뿐이다. 그런데 빌려 오는 출처가 프리팹 통째라 그림이 아닌 것이
        // 같이 딸려 온다. 바닥 장비 모형은 콜라이더 정도지만(자기 캐릭터를 밀거나 조준 레이를 가로챈다),
        // 설치된 함정 실물은 NetworkObject·어댑터·은닉 뷰·발동 릴레이·연출까지 한 벌이다. 그것을
        // Runner 없이 Instantiate 하면 스폰되지 않은 네트워크 오브젝트가 손에 매달린 채 살아 있고,
        // 무엇이 언제 깨어나 무슨 짓을 할지는 그 프리팹의 사정에 달린다.
        //
        // 그래서 <b>깨어나기 전에</b> 떼어 낸다 — 꺼진 부모 밑에서 만들면 Awake/OnEnable 이 안 돈다.
        // 남기는 것은 변환·메시·렌더러뿐이고, 의존 관계 때문에 두 번에 나눠 뗀다(NetworkBehaviour 는
        // NetworkObject 를, ParticleSystemRenderer 는 ParticleSystem 을 요구한다 — 요구하는 쪽을 먼저).
        // <b>지우기 전에 끈다.</b> Destroy 는 그 프레임을 <b>그린 뒤에</b> 처리되므로, 끄지 않고 부르면
        // 사라질 물건이 한 프레임 더 그려진다 — 손을 바꾸는 순간 옛 도구가 화면에 잠깐 남는다
        // (사용자 지적 2026-09-19: "1·2번 전환 때 맨손인데 잔상이 앞에 좀 남는다"). 25~35fps 에서
        // 한 프레임은 30~40ms 라 눈에 걸린다.
        private static void DestroyVisual(ref GameObject model)
        {
            if (model == null)
            {
                return;
            }
            model.SetActive(false);
            Destroy(model);
            model = null;
        }

        private static GameObject InstantiateVisualOnly(GameObject source, Transform socket)
        {
            GameObject staging = new GameObject("HeldItemStaging");
            staging.SetActive(false);
            staging.transform.SetParent(socket, false);

            GameObject model = Instantiate(source, staging.transform, false);
            Component[] all = model.GetComponentsInChildren<Component>(true);
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = all.Length - 1; i >= 0; i--)
                {
                    Component c = all[i];
                    if (c == null || c is Transform || c is MeshFilter || c is MeshRenderer || c is SkinnedMeshRenderer)
                    {
                        continue;
                    }
                    bool requiredByOthers = c is NetworkObject || c is ParticleSystem || c is Rigidbody;
                    if ((pass == 0) == requiredByOthers)
                    {
                        continue;
                    }
                    DestroyImmediate(c);
                }
            }
            // 원본은 바닥 프리팹에서 꺼져 있다(GroundItemKindView 가 켜는 구조라 기본이 비활성).
            model.SetActive(true);
            // <b>렌더러도 켠다.</b> 꺼지는 방식이 출처마다 다르다 — 바닥 장비는 오브젝트를 끄고,
            // 돈보따리는 렌더러를 끈다(운반 중에는 실물을 안 그리고 손이 그린다). 사본은 그 끈 상태를
            // 그대로 물려받으므로 여기서 켜 주지 않으면 손이 빈 채로 보인다.
            Renderer[] copied = model.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < copied.Length; i++)
            {
                copied[i].enabled = true;
            }
            model.transform.SetParent(socket, false);
            Destroy(staging);
            return model;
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
            // 쌍둥이는 진짜 손(아바타 모델)에 매달려 있어 아바타와 같이 사라지지만, 뷰만 떼는 경우도 있다.
            if (_shadowSocket != null)
            {
                Destroy(_shadowSocket.gameObject);
            }
        }
    }
}
