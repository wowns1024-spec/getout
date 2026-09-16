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

        private readonly List<Pair> _pairs = new List<Pair>();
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
            // <b>뼈를 그대로 꽂는다.</b> 구운 메시가 원본의 bones 순서·bindposes 를 지키고 있어서
            // 이 한 줄로 실제 팔을 따라간다.
            renderer.bones = source.bones;
            renderer.rootBone = source.rootBone;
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
