using System.Collections.Generic;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // <b>대상 모양 그대로 벽을 뚫고 비추는 공용 수법</b> — 함정 표시(TrapXrayHighlight)와 금고 표시
    // (SafeHighlightView)가 같은 방법으로 비춘다. 두 곳이 갈리면 한쪽은 네모가 뜨고 한쪽은 모양이
    // 뜨는 식으로 어긋난다(FloorTileVisual 을 공용으로 뺀 것과 같은 이유다).
    //
    // <b>상자를 크기만 맞춰 비추면 벽 뒤에서 무엇인지 알 수 없다</b>(사용자 지적 2026-09-21 "모양
    // 그대로 비춰줘야지"). 그래서 대상의 렌더러마다 <b>같은 메시를 하나 더</b> 세우고 벽을 뚫는
    // 재질(ZTest Always)만 입힌다.
    //
    // <b>원본 렌더러의 재질은 건드리지 않는다.</b> 뷰들이 렌더러를 켜고 끄며 연출하므로(붕괴의
    // 뚜껑, 바운스의 잔해) 재질 배열에 끼어들면 서로를 덮어쓴다. 복제는 <b>씬 뿌리</b>에 두고 원본
    // 자리만 따라간다 — 자식으로 달면 「렌더러가 있는 자식」을 훑는 연출 코드에 함께 걸린다.
    public sealed class XrayMirror
    {
        // 복제 조각 이름. 자기 복제를 다시 복제하지 않으려고 이름으로 거른다.
        public const string PieceName = "XrayMirrorPiece";

        private struct Piece
        {
            public Renderer Drawn;     // 우리가 세운 복제
            public Transform Source;   // 따라갈 원본
            public Mesh Baked;         // 스킨 메시를 구운 것(우리 것이라 지울 때 같이 지운다)
        }

        private readonly List<Piece> _pieces = new List<Piece>();

        public int Count => _pieces.Count;

        /// <summary>
        /// <paramref name="root"/> 아래의 보이는 메시를 모두 복제한다. 그릴 것이 없으면 빈 것을 준다.
        /// </summary>
        public static XrayMirror Build(Transform root, Material material, UnityEngine.SceneManagement.Scene scene)
        {
            var mirror = new XrayMirror();
            if (root == null || material == null)
            {
                return mirror;
            }
            // <b>스킨 메시도 비춘다</b>(사용자 지적 2026-09-21 "왜 바운스 패드만 적용 안 됐냐").
            //
            // MeshRenderer 만 훑고 있었는데, 바운스 패드의 아트는 <b>SkinnedMeshRenderer</b> 다
            // (실측: 다른 함정은 전부 MeshRenderer, 패드만 스킨). SkinnedMeshRenderer 는
            // MeshRenderer 를 상속하지 않으므로 그 훑기에 아예 안 걸려, 패드만 표시가 없었다.
            //
            // 스킨 메시는 sharedMesh 를 그대로 그리면 <b>바인드 포즈</b>라 자리가 어긋난다. 그래서
            // 지금 자세를 한 번 <b>구워</b>(BakeMesh) 정적 메시로 만든다. 구운 것은 우리 것이므로
            // 지울 때 함께 지운다. 표시는 실루엣이라 이후 변형을 따라가지 않아도 읽힌다.
            Renderer[] sources = root.GetComponentsInChildren<Renderer>(includeInactive: false);
            for (int i = 0; i < sources.Length; i++)
            {
                Renderer source = sources[i];
                if (source == null || source.name == PieceName)
                {
                    continue;
                }
                Mesh mesh = null;
                Mesh baked = null;
                if (source is MeshRenderer)
                {
                    MeshFilter filter = source.GetComponent<MeshFilter>();
                    mesh = filter != null ? filter.sharedMesh : null;
                }
                else if (source is SkinnedMeshRenderer skinned && skinned.sharedMesh != null)
                {
                    baked = new Mesh { name = PieceName + "_Baked" };
                    // useScale 는 <b>거짓</b>이다. 실측(2026-09-21 바운스 패드): 스킨 굽기는 본
                    // 행렬을 함께 구우므로 그것만으로 이미 세계 크기가 나온다(1.20 x 1.20 x 0.42).
                    // 참으로 주면 렌더러 트랜스폼의 배율(100)로 한 번 더 나눠 30분의 1 크기(0.04)가
                    // 됐다 — 「패드만 표시가 점만큼 작다」가 그것이었다. 그래서 배율은 1 로 둔다.
                    skinned.BakeMesh(baked, useScale: false);
                    mesh = baked;
                }
                if (mesh == null)
                {
                    if (baked != null)
                    {
                        Object.Destroy(baked);
                    }
                    continue;
                }
                var go = new GameObject(PieceName);
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
                go.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
                // 구운 메시는 배율이 이미 정점에 들어가 있다(useScale) — 여기서 또 곱하면 두 배가 된다.
                go.transform.localScale = baked != null ? Vector3.one : source.transform.lossyScale;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var drawn = go.AddComponent<MeshRenderer>();
                // 조각(서브메시)마다 재질이 필요하다 — 모자라면 유니티가 마지막 조각만 덧그린다.
                int parts = Mathf.Max(1, mesh.subMeshCount);
                var mats = new Material[parts];
                for (int m = 0; m < parts; m++)
                {
                    mats[m] = material;
                }
                drawn.sharedMaterials = mats;
                drawn.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                drawn.receiveShadows = false;
                drawn.enabled = false;
                mirror._pieces.Add(new Piece { Drawn = drawn, Source = source.transform, Baked = baked });
            }
            return mirror;
        }

        // 복제와 원본이 다 살아 있나 — 아트가 바뀌거나 대상이 사라졌으면 다시 세워야 한다.
        public bool IsAlive()
        {
            if (_pieces.Count == 0)
            {
                return false;
            }
            for (int i = 0; i < _pieces.Count; i++)
            {
                if (_pieces[i].Drawn == null || _pieces[i].Source == null)
                {
                    return false;
                }
            }
            return true;
        }

        // 원본 자리를 따라간다 — 주먹 기계처럼 <b>움직이는 아트</b>도 있어서 한 번 맞춰 두고 끝낼 수 없다.
        public void Follow()
        {
            for (int i = 0; i < _pieces.Count; i++)
            {
                Piece piece = _pieces[i];
                if (piece.Drawn == null || piece.Source == null)
                {
                    continue;
                }
                piece.Drawn.transform.SetPositionAndRotation(piece.Source.position, piece.Source.rotation);
                piece.Drawn.transform.localScale = piece.Baked != null ? Vector3.one : piece.Source.lossyScale;
            }
        }

        public void SetVisible(bool on)
        {
            for (int i = 0; i < _pieces.Count; i++)
            {
                Renderer drawn = _pieces[i].Drawn;
                if (drawn != null && drawn.enabled != on)
                {
                    drawn.enabled = on;
                }
            }
        }

        // 복제를 걷는다. 이름을 Destroy 로 두면 UnityEngine.Object.Destroy 와 헷갈린다.
        public void Clear()
        {
            for (int i = 0; i < _pieces.Count; i++)
            {
                if (_pieces[i].Drawn != null)
                {
                    Object.Destroy(_pieces[i].Drawn.gameObject);
                }
                if (_pieces[i].Baked != null)
                {
                    Object.Destroy(_pieces[i].Baked);   // 우리가 구운 메시 — 안 지우면 샌다
                }
            }
            _pieces.Clear();
        }
    }
}
