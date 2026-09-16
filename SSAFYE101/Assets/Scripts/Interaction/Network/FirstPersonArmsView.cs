using System.Collections.Generic;
using Fusion;
using UnityEngine;
using UnityEngine.Rendering;

namespace GetOut.Interaction.Network
{
    // 1인칭에서 <b>내 팔</b>을 보여준다 — 구워 둔 팔 전용 메시를 아바타의 실제 팔 뼈에 물려 한 벌 더 그린다.
    //
    // <b>왜 필요한가.</b> PlayerLookController 가 내 아바타의 렌더러를 전부 ShadowsOnly 로 돌린다.
    // 1인칭에서 제 몸통·머리가 보이면 안 되니 맞는 처리인데, `GetComponentsInChildren<Renderer>()` 가
    // 아바타 밑을 통째로 쓸어 담아 <b>팔·손과 손에 든 도구까지</b> 같이 꺼진다.
    //
    // <b>왜 렌더러를 골라 켜지 않는가.</b> 아바타가 파츠마다 렌더러를 갖고 있으면서도 팔이 Body 안에
    // 몸통·다리와 같이 들어 있다. 껐다 켜는 것으로는 팔만 남길 수 없어서, 팔 정점만 남긴 메시를 미리
    // 구워 둔다(에디터 도구: GetOut/Interaction/1인칭 팔 메시 굽기).
    //
    // <b>카메라 자식으로 안 붙인다.</b> 구운 메시의 bones·bindposes 가 원본 그대로라, 아바타의 진짜 팔
    // 뼈를 같은 순서로 꽂으면 <b>실제 팔이 있는 자리에 그대로</b> 그려진다. 그래서 1인칭 전용 애니메이션이
    // 필요 없다 — 휘두름도 손목 스냅도 3인칭과 같은 뼈에서 온다. 손에 든 도구도 같은 손 뼈에 달려 있으니
    // 팔과 어긋날 수가 없다.
    //
    // 그림자는 원본이 계속 진다(ShadowsOnly 로 남아 있다). 그래서 이 렌더러는 그림자를 끈다 — 안 끄면
    // 같은 팔이 그림자를 두 번 던진다.
    //
    // <b>입력 권한자에서만 돈다.</b> 남의 아바타는 원래 몸이 다 보이므로 팔을 한 벌 더 그릴 이유가 없다.
    [DisallowMultipleComponent]
    public sealed class FirstPersonArmsView : MonoBehaviour
    {
        // 구운 메시가 있는 곳 — 에디터 도구의 저장 폴더와 같은 이름이어야 한다.
        private const string ResourceFolder = "FirstPersonArms/";

        // <b>팔 뿌리를 카메라 밑에 단다 — 어깨가 아니라.</b>
        //
        // 처음에는 진짜 어깨에 매달고 각도만 들어 올렸다. 그런데 이 캐릭터는 머리가 커서 카메라가
        // 어깨보다 <b>0.66m 위, 0.26m 앞</b>에 있고 위팔~손 길이는 0.25m 뿐이다(실측 2026-09-16).
        // 어깨를 축으로 아무리 돌려도 손이 닿는 최고점이 카메라 아래 0.41m 라, 50도 넘게 내려다봐야
        // 보이는 것은 그대로였다. 어깨 회전으로는 풀리지 않는 문제다.
        //
        // 그래서 팔 사슬의 뿌리를 <b>카메라 자식</b>으로 옮겨 단다. 화면에 대해 늘 같은 자리에 있고,
        // 고개를 돌리면 같이 따라온다 — 1인칭 팔이 원래 그렇게 동작한다.
        //
        // <b>회전은 여전히 진짜 뼈에서 베낀다.</b> 매 프레임 로컬 회전을 통째로 옮겨 오므로 휘두름도
        // 손목 스냅도 그대로 실린다. 우리가 정하는 것은 «어디에 매다느냐»와 «어느 쪽을 보게 하느냐»
        // 둘뿐이고, 그 둘은 아래 값으로 고정한다.
        // <b>의상까지 전부 그린다.</b> 이 캐릭터의 팔은 재킷 소매가 덮고 있어서, 살(Body)과 장갑만
        // 그리면 맨팔이 나와 아예 다른 사람이 된다(사진 대조 2026-09-16).

        // 리그를 카메라 밑 어디에 놓을지. 복제한 <b>몸 전체</b>가 여기에 매달리지만 그려지는 것은
        // 팔뿐이라, 이 값은 사실상 「팔이 화면 어디서 나오는가」를 정한다.
        private static readonly Vector3 RigLocalPosition = new Vector3(0f, -0.64f, 0.22f);
        private static readonly Vector3 RigLocalEuler = new Vector3(0f, 0f, 0f);

        // 복제한 위팔에 얹는 보정 — 3인칭 차렷 자세를 화면 쪽으로 들어 올린다. 애니메이션 위에
        // 더해지므로 휘두름은 그대로 남는다.
        // <b>쏘면 반동이 온다</b>(1인칭에만).
        //
        // 3인칭에는 휘두름·발사 모션이 따로 있지만 1인칭은 팔을 카메라 밑에 매달아 놓은 것이라
        // 총을 쏴도 화면이 미동도 하지 않는다 — 쏜 느낌이 없다(사용자 요청 2026-09-17).
        //
        // 총 2종에만 건다. 근접은 휘두름 자체가 크게 보이므로 반동을 얹을 이유가 없다.
        // 리그를 <b>뒤로 밀고 위로 젖혔다가</b> 제자리로 돌아오게 한다 — 팔만 움직이고 시점은 안 흔든다.
        // 시점을 흔드는 것은 카메라 주인(Player)의 몫이라 우리가 건드릴 자리가 아니다.
        // 뒤로만 민다. 위로 젖히는 것도 넣어 봤는데 총구가 들려 어색했다(사용자 지적 2026-09-17).
        private const float RecoilBackMeters = 0.05f;
        private const float RecoilRecoverSeconds = 0.18f;

        // 서 있을 때의 자세 — 복제 뼈에 매 프레임 이 값을 씌운다.
        private Quaternion[] _restPose;
        private GetOut.Core.HeldItemKind _poseKind = (GetOut.Core.HeldItemKind)byte.MaxValue;
        // 지금 들고 있는 자세를 <b>서 있을 때</b> 찍었는가. 아니면 멈추는 순간 다시 찍는다.
        private bool _poseWasStanding;

        // 공중인지는 애니메이터에게 묻는다 — Player 의 이동 컨트롤러가 매 프레임 채우고, 그 접지
        // 여부가 복제값이라 어느 피어에서나 참이다. 공중에서는 자세 기억을 멈춘다.
        private static readonly int IsJumpId = Animator.StringToHash("IsJump");
        private Animator _animator;

        private bool Airborne => _animator != null && _animator.GetBool(IsJumpId);

        // 가만히 서 있는가 — 걷기 값은 Player 의 이동 컨트롤러가 채운다(Hor·Vert). 공중이거나
        // 우리가 얹은 움직임이 도는 중이면 그 순간의 자세는 「서 있는 자세」가 아니다.
        private static readonly int HorId = Animator.StringToHash("Hor");
        private static readonly int VertId = Animator.StringToHash("Vert");
        private const float StandingThreshold = 0.05f;

        private bool Standing =>
            _animator != null && !Airborne && _swing <= 0f && _recoil <= 0f
            && Mathf.Abs(_animator.GetFloat(HorId)) < StandingThreshold
            && Mathf.Abs(_animator.GetFloat(VertId)) < StandingThreshold;

        // <b>휘두름은 우리가 그린다.</b> 3인칭 휘두름 클립을 그대로 쓰면 몸 전체가 도는 동작이
        // 1인칭에 실려 화면이 뒤집힌다. 어깨를 한 번 젖혔다 내리는 호 하나면 「쳤다」가 읽힌다.
        // 크게 그렸더니 두 손으로 내려치는 것처럼 보였다(사용자 지적 2026-09-17). 「쳤다」가 읽힐
        // 만큼만 짧게 민다 — 3인칭에 이미 제대로 된 휘두름 클립이 있고, 1인칭은 그 신호만 있으면 된다.
        private const float SwingSeconds = 0.16f;
        private const float SwingThroughDegrees = 12f;
        private float _swing;   // 1 = 방금 쳤다, 0 = 끝

        private byte _lastAttackSequence;
        private bool _hasAttackSequence;
        private float _recoil;   // 1 = 방금 쐈다, 0 = 제자리

        // 발사를 순번으로 안다 — 같은 값을 Player 의 공격 모션도 읽는다(412).
        private void TrackRecoil()
        {
            if (_state == null)
            {
                return;
            }
            byte now = _state.AttackSequence;
            if (!_hasAttackSequence)
            {
                _lastAttackSequence = now;
                _hasAttackSequence = true;
            }
            else if (now != _lastAttackSequence)
            {
                _lastAttackSequence = now;
                if (_state.AttackWeapon == GetOut.Core.HeldItemKind.TranquilizerGun
                    || _state.AttackWeapon == GetOut.Core.HeldItemKind.TaserGun)
                {
                    _recoil = 1f;
                }
                else if (_state.AttackWeapon != GetOut.Core.HeldItemKind.None)
                {
                    _swing = 1f;
                }
            }
            if (_recoil > 0f)
            {
                _recoil = Mathf.MoveTowards(_recoil, 0f, Time.deltaTime / RecoilRecoverSeconds);
            }
            if (_swing > 0f)
            {
                _swing = Mathf.MoveTowards(_swing, 0f, Time.deltaTime / SwingSeconds);
            }
            if (_rigRoot == null)
            {
                return;
            }
            _rigRoot.localPosition = RigLocalPosition - new Vector3(0f, 0f, RecoilBackMeters * _recoil);
        }

        // 손이 이보다 가까우면 그 팔은 접는다 — 렌즈에 얼굴을 들이민 꼴이라 형태가 안 읽힌다.
        private const float LensMinDistance = 0.32f;

        // 손이 화면에서 이보다 아래면 끌어올린다. 0 이 화면 아래 끝이다.
        private const float ViewportFloor = 0.12f;
        // 끌어올린 뒤 아래팔이 향할 쪽(카메라 기준) — <b>거의 앞으로</b>, 살짝만 위·안쪽.
        //
        // 처음에 (−0.25, 0.45, 0.86) 으로 꽤 세워 뒀더니 총을 겨눈 것처럼 들려 올라갔다. 방망이·빠루는
        // 겨누는 물건이 아니라 들고 있는 물건이다 — 화면 아래에서 손만 걸치는 정도가 맞다.
        private static readonly Vector3 RightForearmAim = new Vector3(-0.20f, -0.47f, 0.86f);

        private static readonly Vector3 RightArmOffsetEuler = new Vector3(0f, 0f, 0f);
        private static readonly Vector3 LeftArmOffsetEuler = new Vector3(0f, 0f, 0f);

        // 원본 렌더러와 그 짝으로 세운 팔 렌더러. 원본이 꺼지면 팔도 꺼져야 해서 짝을 들고 있는다.
        private readonly struct Pair
        {
            public readonly SkinnedMeshRenderer Source;
            public readonly SkinnedMeshRenderer Arms;
            // 이 짝을 세울 때 원본이 들고 있던 메시. 옷을 갈아입으면 이 값이 원본과 어긋난다.
            public readonly Mesh SourceMesh;

            public Pair(SkinnedMeshRenderer source, SkinnedMeshRenderer arms, Mesh sourceMesh)
            {
                Source = source;
                Arms = arms;
                SourceMesh = sourceMesh;
            }
        }

        // 진짜 뼈 ↔ 1인칭용 복제 뼈. 복제는 매 프레임 진짜 것의 로컬값을 베끼고, 사슬의 뿌리에서만
        // 「화면으로 올리는」 보정을 한 번 더 얹는다.
        private readonly struct BoneLink
        {
            public readonly Transform Real;
            public readonly Transform Copy;
            public readonly bool IsChainRoot;

            public BoneLink(Transform real, Transform copy, bool isChainRoot)
            {
                Real = real;
                Copy = copy;
                IsChainRoot = isChainRoot;
            }
        }

        private readonly List<Pair> _pairs = new List<Pair>();
        private readonly List<BoneLink> _bones = new List<BoneLink>();
        private readonly List<BoneLink> _chainRoots = new List<BoneLink>();
        private readonly Dictionary<Transform, Transform> _boneMap = new Dictionary<Transform, Transform>();
        private Transform _fpRightHand;
        private Transform _rigRoot;
        private GetOut.Core.IInteractionStateQuery _state;
        private Transform _realLowerArm;
        // 복제한 아래팔 — 렌즈에 들어온 쪽을 접을 때 쓴다.
        private Transform _fpRightLowerArm;
        private Transform _fpLeftLowerArm;
        private Transform _fpLeftHand;
        private Camera _eye;
        private Transform _fpRightUpperArm;
        private Transform _fpLeftUpperArm;
        private NetworkObject _networkObject;
        private bool _resolved;
        private bool _built;

        public static FirstPersonArmsView GetOrAttach(GameObject avatar)
        {
            FirstPersonArmsView view = avatar.GetComponent<FirstPersonArmsView>();
            return view != null ? view : avatar.AddComponent<FirstPersonArmsView>();
        }

        // 이 아바타에서 1인칭 팔이 서 있는가. 손에 든 것 표시(HeldItemHandView)가 「도구를 숨길지」를
        // 이 값으로 가른다 — 팔이 보이는데 도구만 숨으면 빈손으로 휘두르는 그림이 된다.
        public static bool IsShowingOn(GameObject avatar)
        {
            FirstPersonArmsView view = avatar != null ? avatar.GetComponent<FirstPersonArmsView>() : null;
            return view != null && view._built;
        }

        // 1인칭 오른손 뼈 — 도구를 여기에 달아야 <b>올라온 팔</b>과 같이 움직인다.
        //
        // 진짜 손에 달아 두면 내 화면에서만 도구가 골반에 남는다. 남의 화면은 그대로 진짜 손이다
        // (1인칭 팔은 내 피어에만 있으므로 각자 제 것을 본다).
        public static bool TryGetSocketParent(GameObject avatar, out Transform hand)
        {
            FirstPersonArmsView view = avatar != null ? avatar.GetComponent<FirstPersonArmsView>() : null;
            hand = view != null && view._built ? view._fpRightHand : null;
            return hand != null;
        }

        // LateUpdate 인 이유는 HeldItemHandView 와 같다 — 아바타 모델이 늦게 붙을 수 있어서, 설 때까지
        // 매 프레임 다시 본다. 한 번 서고 나면 하는 일은 원본의 켜짐 상태를 따라가는 것뿐이다.
        private void LateUpdate()
        {
            if (!_resolved)
            {
                _networkObject = GetComponent<NetworkObject>();
                _resolved = true;
            }
            if (_state == null)
            {
                _state = GetComponent<GetOut.Core.IInteractionStateQuery>();
            }
            if (_networkObject == null || !_networkObject.HasInputAuthority)
            {
                // 남의 아바타 — 할 일이 없다. 다시 물어볼 일도 없다.
                enabled = false;
                return;
            }
            if (!_built)
            {
                TryBuild();
                return;
            }
            TrackRecoil();
            FollowRealArms();
            MirrorSourceState();
        }

        private void TryBuild()
        {
            SkinnedMeshRenderer[] sources = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (sources.Length == 0)
            {
                // 아바타 모델이 아직 안 붙었다 — 다음 프레임에 다시 본다.
                return;
            }
            if (!TryBuildRig())
            {
                // 휴머노이드 뼈가 아직 안 잡혔다 — 다음 프레임에 다시 본다.
                return;
            }
            for (int i = 0; i < sources.Length; i++)
            {
                SkinnedMeshRenderer source = sources[i];
                if (source == null || source.sharedMesh == null || IsOurs(source))
                {
                    continue;
                }
                Mesh arms = Resources.Load<Mesh>(ResourceFolder + source.sharedMesh.name);
                if (arms == null)
                {
                    // 팔이 안 걸리는 파츠(모자·신발…)는 구운 메시가 없다. 정상이다.
                    continue;
                }
                _pairs.Add(new Pair(source, Create(source, arms), source.sharedMesh));
            }
            // 짝이 하나도 없으면 아직 세운 게 아니다 — 다음 프레임에 다시 본다. 구운 메시가 통째로
            // 없는 프로젝트에서는 매 프레임 Resources 를 두드리게 되므로 한 번만 경고하고 접는다.
            if (_pairs.Count > 0)
            {
                _built = true;
                return;
            }
            Debug.LogWarning("[FirstPersonArmsView] 구운 1인칭 팔 메시를 못 찾았다 — "
                             + "GetOut/Interaction/1인칭 팔 메시 굽기 로 Resources/FirstPersonArms 에 구워야 한다");
            enabled = false;
        }

        private SkinnedMeshRenderer Create(SkinnedMeshRenderer source, Mesh arms)
        {
            GameObject holder = new GameObject("FirstPersonArms_" + source.name);
            Transform holderTransform = holder.transform;
            // 원본 렌더러와 같은 자리에 둔다. 뼈가 모양을 정하므로 이 변환이 결과를 바꾸지는 않지만,
            // 경계 계산과 하이어라키를 원본과 같은 자리에 두는 편이 나중에 읽기 쉽다.
            holderTransform.SetParent(source.transform.parent, false);
            holderTransform.localPosition = source.transform.localPosition;
            holderTransform.localRotation = source.transform.localRotation;
            holderTransform.localScale = source.transform.localScale;

            SkinnedMeshRenderer renderer = holder.AddComponent<SkinnedMeshRenderer>();
            renderer.sharedMesh = arms;
            // <b>뼈를 순서 그대로 꽂되, 팔만 복제본으로 바꿔 끼운다.</b> 구운 메시가 원본의 bones 순서·
            // bindposes 를 지키고 있어서 배열 자리는 그대로 두면 된다. 팔이 아닌 뼈는 정점이 하나도
            // 안 실려 있으므로 진짜 것을 가리켜도 그려지는 것에 영향이 없다.
            Transform[] bones = source.bones;
            Transform[] remapped = new Transform[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                remapped[i] = bones[i] != null && _boneMap.TryGetValue(bones[i], out Transform copy) ? copy : bones[i];
            }
            renderer.bones = remapped;
            renderer.rootBone = source.rootBone != null && _boneMap.TryGetValue(source.rootBone, out Transform rootCopy)
                ? rootCopy
                : source.rootBone;
            renderer.sharedMaterials = source.sharedMaterials;
            renderer.quality = source.quality;
            // 경계를 손으로 안 잡는다 — 팔만 남은 메시의 경계는 원본과 달라서, 시야 밖 판정이 틀리면
            // 고개를 돌릴 때 팔이 통째로 사라진다. 매 프레임 다시 재게 둔다.
            renderer.updateWhenOffscreen = true;
            // 그림자는 원본(ShadowsOnly)이 이미 진다. 여기서 또 지면 같은 팔이 두 겹으로 그림자를 만든다.
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = source.receiveShadows;
            return renderer;
        }

        // 양팔 사슬을 통째로 복제한다. 사슬의 뿌리(위팔)만 진짜 부모(어깨)에 매달고, 그 아래는 복제끼리
        // 잇는다 — 그래야 뿌리 하나만 돌려도 손끝까지 같이 올라온다.
        // <b>골격을 통째로 복제한다 — 팔만이 아니라.</b>
        //
        // 팔 사슬만 복제했더니 재킷 소매가 갈라졌다. 소매 정점은 어깨·가슴 뼈에도 크게 물려 있는데,
        // 그 뼈들이 저 멀리 진짜 몸에 남아 있으면 메시가 두 곳으로 찢긴다. 가중치를 팔로 몰아 정규화해
        // 봤지만 이번엔 소매가 지지대를 잃고 무너졌다(실측 2026-09-16).
        //
        // 몸 전체를 복제하면 그 문제가 통째로 사라진다 — 모든 뼈의 상대 관계가 원본과 같으므로
        // 변형이 3인칭과 동일하다. 그려지는 것은 구운 팔 메시뿐이라 몸이 보이지도 않는다.
        // 값은 뼈 40여 개의 로컬값을 매 프레임 베끼는 것뿐이다.
        private bool TryBuildRig()
        {
            Animator animator = GetComponentInChildren<Animator>(true);
            Camera eye = GetComponentInChildren<Camera>(true);
            if (animator == null || !animator.isHuman || eye == null)
            {
                return false;
            }
            Transform hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            if (hips == null)
            {
                return false;
            }
            Transform skeleton = hips;
            while (skeleton.parent != null && skeleton.parent != animator.transform)
            {
                skeleton = skeleton.parent;
            }

            _rigRoot = new GameObject("FirstPersonArmRig").transform;
            _rigRoot.SetParent(eye.transform, false);
            _rigRoot.localPosition = RigLocalPosition;
            _rigRoot.localRotation = Quaternion.Euler(RigLocalEuler);
            CopyChain(skeleton, _rigRoot, true);

            _animator = animator;
            _eye = eye;
            _boneMap.TryGetValue(animator.GetBoneTransform(HumanBodyBones.RightLowerArm) ?? skeleton, out _fpRightLowerArm);
            _boneMap.TryGetValue(animator.GetBoneTransform(HumanBodyBones.LeftLowerArm) ?? skeleton, out _fpLeftLowerArm);
            _boneMap.TryGetValue(animator.GetBoneTransform(HumanBodyBones.LeftHand) ?? skeleton, out _fpLeftHand);
            _realLowerArm = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            _boneMap.TryGetValue(animator.GetBoneTransform(HumanBodyBones.RightHand) ?? skeleton, out _fpRightHand);
            _boneMap.TryGetValue(animator.GetBoneTransform(HumanBodyBones.RightUpperArm) ?? skeleton, out _fpRightUpperArm);
            _boneMap.TryGetValue(animator.GetBoneTransform(HumanBodyBones.LeftUpperArm) ?? skeleton, out _fpLeftUpperArm);
            return true;
        }

        private void CopyChain(Transform real, Transform parent, bool isChainRoot)
        {
            Transform copy = new GameObject("FP_" + real.name).transform;
            copy.SetParent(parent, false);
            // 사슬의 뿌리는 홀더가 자리를 정한다 — 진짜 어깨의 위치를 따라가면 다시 몸에 붙는다.
            copy.localPosition = isChainRoot ? Vector3.zero : real.localPosition;
            copy.localRotation = real.localRotation;
            copy.localScale = real.localScale;
            _boneMap[real] = copy;
            BoneLink link = new BoneLink(real, copy, isChainRoot);
            _bones.Add(link);
            if (isChainRoot)
            {
                _chainRoots.Add(link);
            }
            for (int i = 0; i < real.childCount; i++)
            {
                CopyChain(real.GetChild(i), copy, false);
            }
        }

        // 복제 팔의 자세를 정한다.
        //
        // <b>3인칭 애니메이션을 그대로 따라가지 않는다.</b> 한때 매 프레임 진짜 뼈를 통째로 베꼈는데,
        // 그러면 점프·피격·휘두름 같은 <b>몸 전체의 동작</b>이 1인칭 화면에 그대로 실려 이상해졌다
        // (사용자 지적 2026-09-17: "점프할 때도 그 애니메이션 그대로 반영하다보니 좀 이상해져").
        //
        // 그래서 <b>서 있을 때의 자세를 기억해 두고 그것만 쓴다.</b> 기억은 땅에 서 있고 방금 공격하지
        // 않았을 때만 갱신한다 — 그 사이에 손에 든 것이 바뀌면 자세도 자연스럽게 따라 바뀐다.
        //
        // 필요한 움직임은 우리가 따로 얹는다(반동·휘두름). 3인칭에서 무엇을 하든 1인칭은 우리가
        // 정한 것만 한다.
        private void FollowRealArms()
        {
            // <b>기억은 가만히 서 있을 때만 잡는다.</b>
            //
            // 한때 땅에 있기만 하면 매 프레임 갱신했는데, 그러면 걷기·조준 애니메이션이 기억을 계속
            // 덮어써서 결국 3인칭 동작이 그대로 실렸다 — 걸으면 소총이 밑으로 내려갔다.
            //
            // 그래서 「든 것이 바뀔 때 한 번」으로 줄였더니 이번엔 <b>달리면서 바꾸면 달리는 자세가
            // 굳었다</b>(사용자 지적 2026-09-17). 찍는 순간이 언제인지가 곧 그 도구의 1인칭 자세다.
            //
            // 그래서 서 있을 때만 찍는다. 달리는 중에 바꿨으면 <b>멈추는 순간</b> 다시 찍는다 —
            // 그때까지는 이전 자세로 버틴다(팔이 아예 없는 것보다 낫다). 처음 한 장은 자세가 아직
            // 없으므로 상황을 안 가리고 찍고, 서는 순간 제대로 갱신된다.
            GetOut.Core.HeldItemKind kind = _state != null ? _state.HeldItem : GetOut.Core.HeldItemKind.None;
            bool havePose = _restPose != null && _restPose.Length == _bones.Count;
            bool standing = Standing;
            bool remember = !havePose
                            || (standing && (kind != _poseKind || !_poseWasStanding));
            if (remember)
            {
                _restPose = new Quaternion[_bones.Count];
                _poseKind = kind;
                _poseWasStanding = standing;
            }
            for (int i = 0; i < _bones.Count; i++)
            {
                BoneLink link = _bones[i];
                if (link.Real == null || link.Copy == null)
                {
                    continue;
                }
                if (remember)
                {
                    _restPose[i] = link.Real.localRotation;
                }
                link.Copy.localRotation = _restPose[i];
                link.Copy.localScale = link.Real.localScale;
                if (!link.IsChainRoot)
                {
                    // 뿌리의 자리는 리그가 잡는다. 나머지는 뼈 길이를 그대로 옮겨야 팔이 안 늘어난다.
                    link.Copy.localPosition = link.Real.localPosition;
                }
            }
            if (_fpRightUpperArm != null)
            {
                _fpRightUpperArm.localRotation = Quaternion.Euler(RightArmOffsetEuler) * _fpRightUpperArm.localRotation;
            }
            if (_fpLeftUpperArm != null)
            {
                _fpLeftUpperArm.localRotation = Quaternion.Euler(LeftArmOffsetEuler) * _fpLeftUpperArm.localRotation;
            }
            PullArmsIntoView();
            ApplySwing();
            FoldArmsInTheLens();
        }

        // <b>화면 아래로 내려간 팔만 끌어올린다.</b>
        //
        // 두 손 무기는 조준 자세가 팔을 이미 올려 준다(실측: 손이 화면 (0.52, 0.23)). 한 손 도구는
        // 팔이 내려가 있어 손이 화면 훨씬 아래에 있다(가위 (0.86, -0.84)) — 그래서 방망이는 긴 자루
        // 끝만 프레임에 걸치고 손은 안 보였다.
        //
        // 어깨 각도를 상수로 더하는 방법은 쓰지 않는다. 그러면 이미 올라와 있는 두 손 무기까지 같이
        // 밀려 올라간다. 대신 <b>지금 손이 화면 어디 있는지</b>를 보고, 밑에 있을 때만 그 손이 정해진
        // 자리에 오도록 어깨를 돌린다 — 자세가 바뀌면 보정도 저절로 걷힌다.
        //
        // 잡는 것은 손의 <b>자리</b>가 아니라 아래팔이 <b>향하는 쪽</b>이다. 손을 화면 한 점에 박아 봤더니
        // 아래팔이 위로 꺾여 팔이 이상하게 솟았다(실측 2026-09-17). 방향을 잡으면 팔은 아래에서
        // 자연스럽게 들어오고 손이 어디 놓이는지는 팔 길이가 정한다.
        // <b>끌어올리는 것은 오른팔뿐이다.</b> 도구는 오른손이 쥔다.
        //
        // 양쪽을 다 올려 봤더니 한 손 도구를 <b>두 손으로 받쳐 든 꼴</b>이 됐다(사용자 지적 2026-09-17).
        // 왼팔은 애니메이션이 놓은 자리에 둔다 — 한 손 도구면 내려가 있어 화면 밖이고, 두 손 무기면
        // 조준 자세가 알아서 올려 준다. 「몇 손으로 드는 물건인가」를 물을 필요가 없어진다.
        private void PullArmsIntoView()
        {
            // <b>프라이팬은 뺀다.</b> 3인칭에서 손을 들어 올릴 때와 같은 이유다 — 팬은 원반이 커서
            // 팔을 접으면 그 원반이 아래팔 위로 올라와 손목에 얹힌 것처럼 보인다. 3인칭은 리프트에서
            // 빼서 고쳤고, 1인칭도 같은 예외를 둔다(사용자 지적 2026-09-17).
            if (_state != null && _state.HeldItem == GetOut.Core.HeldItemKind.FryingPan)
            {
                return;
            }
            PullIntoView(_fpRightUpperArm, _fpRightLowerArm, _fpRightHand, RightForearmAim);
        }

        private void PullIntoView(Transform upperArm, Transform lowerArm, Transform hand, Vector3 cameraSpaceAim)
        {
            if (upperArm == null || lowerArm == null || hand == null || _eye == null)
            {
                return;
            }
            Vector3 viewport = _eye.WorldToViewportPoint(hand.position);
            if (viewport.z <= 0f || viewport.y >= ViewportFloor)
            {
                return;   // 이미 화면 안이다 — 손대지 않는다
            }
            Vector3 current = hand.position - lowerArm.position;
            if (current.sqrMagnitude < 1e-6f)
            {
                return;
            }
            // <b>손은 팔을 따라 같이 돈다.</b> 한때 손 각도를 붙잡아 도구를 3인칭처럼 수평으로 눕혀
            // 봤는데, 1인칭에서는 오히려 <b>도구가 서는 쪽이 자연스럽다</b>(사용자 확정 2026-09-17).
            // 눕히면 화면 아래에 깔려 무엇을 들었는지 잘 안 읽힌다.
            //
            // 그래서 1인칭을 기준으로 두고 3인칭을 여기에 맞춘다 — HeldItemHandView 가 한 손 도구를
            // 들었을 때 IK 로 손을 조금 들어 올린다. 두 그림이 같은 자세를 보게 된다.
            Vector3 want = _eye.transform.TransformDirection(cameraSpaceAim.normalized);
            upperArm.rotation = Quaternion.FromToRotation(current.normalized, want) * upperArm.rotation;
        }

        // 휘두름 호 — 앞쪽 0.25 구간에서 들어 올리고 나머지에서 내려친다.
        private void ApplySwing()
        {
            if (_swing <= 0f || _fpRightUpperArm == null || _eye == null)
            {
                return;
            }
            // 한 번 내려갔다 돌아오는 짧은 밀기. 사인 한 마루면 충분하다.
            float angle = Mathf.Sin((1f - _swing) * Mathf.PI) * SwingThroughDegrees;
            _fpRightUpperArm.rotation =
                Quaternion.AngleAxis(angle, _eye.transform.right) * _fpRightUpperArm.rotation;
        }

        // <b>렌즈에 들어온 팔은 접는다.</b>
        //
        // 리그를 앞으로 너무 당기면 팔이 근평면을 파고들어 빨간 파편처럼 깨진다(실측 2026-09-17).
        // 자리를 잘 잡아 두면 안 걸리지만, 휘두르는 동작이 팔을 순간적으로 눈앞까지 끌고 올 수 있어
        // 마지막 방어로 둔다. 거리로 가르므로 쥐는 방식이 늘어나도 규칙이 안 바뀐다.
        //
        // 접는 방법은 뼈 축척 0 이다. 구운 메시는 양팔이 한 덩어리라 한쪽만 끌 수가 없다 —
        // 그 팔의 뼈를 한 점으로 모으면 그쪽 정점만 사라진다.
        private void FoldArmsInTheLens()
        {
            if (_eye == null)
            {
                return;
            }
            Fold(_fpRightLowerArm, _fpRightHand);
            Fold(_fpLeftLowerArm, _fpLeftHand);
            // <b>두 손 총을 들면 왼팔을 접는다.</b>
            //
            // 총은 조준 각도를 따라 매 프레임 움직이는데 1인칭 팔은 자세가 얼어 있다 — 왼손이 총을
            // 따라가지 못해 총열을 뚫고 나온다(사용자 지적 2026-09-17: "관통되어 보임").
            //
            // 왼손을 총에 붙여 따라다니게 만들 수도 있지만, 그러면 얼려 둔 이유(3인칭 동작이 안 실리게)가
            // 무너진다. 총은 제 모형이 이미 화면을 채우므로 받치는 손이 없어도 그림이 성립한다.
            if (_state != null
                && (_state.HeldItem == GetOut.Core.HeldItemKind.TranquilizerGun
                    || _state.HeldItem == GetOut.Core.HeldItemKind.TaserGun)
                && _fpLeftLowerArm != null)
            {
                _fpLeftLowerArm.localScale = Vector3.zero;
            }
        }

        private void Fold(Transform lowerArm, Transform hand)
        {
            if (lowerArm == null || hand == null)
            {
                return;
            }
            float distance = Vector3.Distance(hand.position, _eye.transform.position);
            if (distance < LensMinDistance)
            {
                lowerArm.localScale = Vector3.zero;
            }
        }

        // 원본을 따라간다 — 꺼짐/켜짐도, <b>옷이 갈렸는지도</b>.
        //
        // 상점에서 장갑이나 외투를 사면 파츠의 메시가 통째로 바뀐다(에셋에 팔에 걸리는 변형만
        // Gloves 12 · Outwear 56 · Body 16 · Outfit 9 · Costumes 51 종이 있다). 한 번 세우고 안 보면
        // 1인칭에만 옛날 옷이 남는다. 그래서 매 프레임 원본 메시를 견주고, 갈렸으면 구운 짝을
        // 다시 찾아 끼운다. 참조 비교 한 번이라 값은 사실상 없다.
        //
        // 그 변형의 팔 메시를 안 구워 뒀으면 <b>그 파츠만 끈다.</b> 옛날 옷을 남기거나 맨팔을
        // 드러내는 것보다 아무것도 안 그리는 편이 덜 틀린다.
        private void MirrorSourceState()
        {
            for (int i = _pairs.Count - 1; i >= 0; i--)
            {
                Pair pair = _pairs[i];
                if (pair.Source != null && pair.Arms != null && pair.Source.sharedMesh != pair.SourceMesh)
                {
                    Mesh swapped = pair.Source.sharedMesh != null
                        ? Resources.Load<Mesh>(ResourceFolder + pair.Source.sharedMesh.name)
                        : null;
                    pair.Arms.sharedMesh = swapped;
                    pair.Arms.sharedMaterials = pair.Source.sharedMaterials;
                    _pairs[i] = new Pair(pair.Source, pair.Arms, pair.Source.sharedMesh);
                    pair = _pairs[i];
                }
                if (pair.Source == null || pair.Arms == null)
                {
                    if (pair.Arms != null)
                    {
                        Destroy(pair.Arms.gameObject);
                    }
                    _pairs.RemoveAt(i);
                    continue;
                }
                bool on = pair.Source.enabled && pair.Source.gameObject.activeInHierarchy
                          && pair.Arms.sharedMesh != null && ShouldShow;
                if (pair.Arms.enabled != on)
                {
                    pair.Arms.enabled = on;
                }
            }
            if (_pairs.Count == 0)
            {
                // 아바타 모델이 통째로 갈렸다 — 다시 세운다.
                _built = false;
            }
        }

        // <b>맨손이면 아무것도 안 보인다.</b>
        //
        // 한때 점프나 큰 팔 동작도 보여 줄 이유로 쳤는데, 그러면 3인칭 동작이 그대로 화면에 실려
        // 오히려 이상했다(사용자 지적 2026-09-17). 손에 무언가를 들었을 때만 내보낸다 — 1인칭 팔이
        // 있어야 하는 이유가 「든 것을 보여 주는 것」 하나이기 때문이다.
        private bool ShouldShow =>
            _state != null && _state.HeldItem != GetOut.Core.HeldItemKind.None;

        private bool IsOurs(SkinnedMeshRenderer renderer)
        {
            for (int i = 0; i < _pairs.Count; i++)
            {
                if (_pairs[i].Arms == renderer)
                {
                    return true;
                }
            }
            return renderer.gameObject.name.StartsWith("FirstPersonArms_");
        }
    }
}
