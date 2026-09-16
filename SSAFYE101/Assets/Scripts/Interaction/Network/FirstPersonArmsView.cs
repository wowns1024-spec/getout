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

        // <b>팔을 화면 안으로 올린다.</b>
        //
        // 진짜 뼈를 그대로 쓰면 3인칭 차렷 자세를 그대로 물려받아, 팔이 눈보다 0.7m 아래에 놓인다 —
        // 75° 를 내려다봐야 보인다(실측 2026-09-16). 그래서 <b>복제한 팔</b>을 따로 세워 어깨에서
        // 한 번 더 돌린다. 진짜 팔은 건드리지 않으므로 남의 화면에 보이는 자세도, 그림자도 그대로다.
        //
        // 돌리는 축을 뼈의 로컬 축이 아니라 <b>몸 기준</b>으로 잡는다. 뼈의 로컬 축은 모델마다 달라서
        // 값을 다시 잡아야 하지만, "몸의 오른쪽 축으로 앞으로 들어 올린다"는 모델이 바뀌어도 같다.
        private const float RaiseDegrees = 42f;      // 몸 오른쪽 축 둘레 — 앞으로 들어 올리는 각
        private const float InwardDegrees = 10f;     // 몸 위쪽 축 둘레 — 화면 가운데로 모으는 각

        // 원본 렌더러와 그 짝으로 세운 팔 렌더러. 원본이 꺼지면 팔도 꺼져야 해서 짝을 들고 있는다.
        private readonly struct Pair
        {
            public readonly SkinnedMeshRenderer Source;
            public readonly SkinnedMeshRenderer Arms;

            public Pair(SkinnedMeshRenderer source, SkinnedMeshRenderer arms)
            {
                Source = source;
                Arms = arms;
            }
        }

        // 진짜 뼈 ↔ 1인칭용 복제 뼈. 복제는 매 프레임 진짜 것의 로컬값을 베끼고, 사슬의 뿌리에서만
        // 「화면으로 올리는」 보정을 한 번 더 얹는다.
        private readonly struct BoneLink
        {
            public readonly Transform Real;
            public readonly Transform Copy;

            public BoneLink(Transform real, Transform copy)
            {
                Real = real;
                Copy = copy;
            }
        }

        private readonly List<Pair> _pairs = new List<Pair>();
        private readonly List<BoneLink> _bones = new List<BoneLink>();
        private readonly List<BoneLink> _chainRoots = new List<BoneLink>();
        private readonly Dictionary<Transform, Transform> _boneMap = new Dictionary<Transform, Transform>();
        private Transform _fpRightHand;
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
            if (!TryBuildArmCopies())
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
                _pairs.Add(new Pair(source, Create(source, arms)));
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
        private bool TryBuildArmCopies()
        {
            Animator animator = GetComponentInChildren<Animator>(true);
            if (animator == null || !animator.isHuman)
            {
                return false;
            }
            Transform left = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            Transform right = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            if (left == null || right == null)
            {
                return false;
            }
            CopyChain(left, left.parent, true);
            CopyChain(right, right.parent, true);
            Transform realHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            if (realHand != null)
            {
                _boneMap.TryGetValue(realHand, out _fpRightHand);
            }
            return true;
        }

        private void CopyChain(Transform real, Transform parent, bool isChainRoot)
        {
            Transform copy = new GameObject("FP_" + real.name).transform;
            copy.SetParent(parent, false);
            copy.localPosition = real.localPosition;
            copy.localRotation = real.localRotation;
            copy.localScale = real.localScale;
            _boneMap[real] = copy;
            BoneLink link = new BoneLink(real, copy);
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

        // 복제 팔이 진짜 팔을 따라가게 하고, 사슬 뿌리에서만 화면 쪽으로 들어 올린다.
        //
        // 로컬값을 먼저 통째로 베끼므로 <b>애니메이션이 그대로 실린다</b> — 휘두르면 복제도 휘두른다.
        // 그 위에 얹는 보정은 어깨 각도 하나뿐이라 동작을 먹지 않는다.
        private void FollowRealArms()
        {
            for (int i = 0; i < _bones.Count; i++)
            {
                BoneLink link = _bones[i];
                if (link.Real == null || link.Copy == null)
                {
                    continue;
                }
                link.Copy.localPosition = link.Real.localPosition;
                link.Copy.localRotation = link.Real.localRotation;
                link.Copy.localScale = link.Real.localScale;
            }
            Quaternion lift = Quaternion.AngleAxis(-RaiseDegrees, transform.right);
            for (int i = 0; i < _chainRoots.Count; i++)
            {
                BoneLink root = _chainRoots[i];
                if (root.Real == null || root.Copy == null)
                {
                    continue;
                }
                // 왼팔·오른팔이 서로 반대로 모여야 가운데로 온다 — 어느 쪽인지는 몸 기준 x 부호가 말해 준다.
                float side = Mathf.Sign(transform.InverseTransformPoint(root.Real.position).x);
                Quaternion inward = Quaternion.AngleAxis(-InwardDegrees * side, transform.up);
                root.Copy.rotation = inward * lift * root.Real.rotation;
            }
        }

        // 원본이 꺼지면(파츠 교체·숨김) 팔도 같이 꺼진다. 원본이 사라졌으면 짝도 치운다.
        private void MirrorSourceState()
        {
            for (int i = _pairs.Count - 1; i >= 0; i--)
            {
                Pair pair = _pairs[i];
                if (pair.Source == null || pair.Arms == null)
                {
                    if (pair.Arms != null)
                    {
                        Destroy(pair.Arms.gameObject);
                    }
                    _pairs.RemoveAt(i);
                    continue;
                }
                bool on = pair.Source.enabled && pair.Source.gameObject.activeInHierarchy;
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
