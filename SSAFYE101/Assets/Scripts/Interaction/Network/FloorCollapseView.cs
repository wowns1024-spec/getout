using Fusion;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 바닥 붕괴 표시 — 발동하면 딛고 있던 타일을 끈다.
    //
    // 판정은 NetworkPlacedTrapAuthority가 하고 여기는 읽기만 한다(PunchMachineView와 같은 문법).
    // 발동은 복제된 IsRevealed의 상승 에지로 안다 — 그 값이 "한 번이라도 터졌다"의 한 방향
    // 래치라 복제할 것을 늘리지 않는다.
    //
    // <b>어느 타일인지는 각 피어가 스스로 찾는다.</b> 함정 자리에서 아래로 재면 딛고 있는
    // 타일이 잡히고, 씬 지오메트리는 모든 피어에서 같으므로 같은 타일이 나온다. 타일을
    // 식별자로 실어 보내려면 맵 오브젝트마다 안정된 id가 필요한데, 그것은 맵 층에 새 계약을
    // 만드는 일이고 여기서 얻을 것이 없다.
    //
    // 끄는 것은 콜라이더와 렌더러 둘뿐이다. 오브젝트 자체를 끄면 그 타일에 붙은 다른 것
    // (TrapSurface·다른 함정의 부모)까지 같이 죽는다.
    [RequireComponent(typeof(NetworkPlacedTrapAuthority))]
    public sealed class FloorCollapseView : NetworkBehaviour
    {
        // 잔해 — 꺼진 타일 자리에 남는 부서진 널빤지. 비워두면 표시 없이 구멍만 남는다.
        [SerializeField] private GameObject _debris;

        // 아래로 재는 사거리·시작 여유. 함정이 타일 위에 놓이므로 짧게 잡아도 잡힌다.
        [SerializeField] private float _probeRange = 1.5f;
        [SerializeField] private float _probeClearance = 0.05f;

        private NetworkPlacedTrapAuthority _trap;
        private bool _applied;
        private Collider _tileCollider;
        private Renderer[] _tileRenderers;

        public override void Spawned()
        {
            _trap = GetComponent<NetworkPlacedTrapAuthority>();
            if (_debris != null)
            {
                _debris.SetActive(false);
            }
            // 스폰 시점에 이미 발동한 상태로 들어올 수 있다(늦게 합류한 피어) — 그 경우
            // 에지를 기다리지 않고 지금 적용한다.
            if (_trap.IsRevealed)
            {
                Collapse();
            }
        }

        public override void Render()
        {
            if (_applied || _trap == null || !_trap.IsRevealed)
            {
                return;
            }
            Collapse();
        }

        private void Collapse()
        {
            _applied = true;
            if (!TryFindTile(out _tileCollider))
            {
                Debug.LogWarning("[FloorCollapseView] 아래에서 타일을 못 찾았다 — 구멍이 뚫리지 않는다");
                ShowDebris();
                return;
            }
            _tileCollider.enabled = false;
            _tileRenderers = _tileCollider.GetComponentsInChildren<Renderer>(includeInactive: false);
            for (int i = 0; i < _tileRenderers.Length; i++)
            {
                _tileRenderers[i].enabled = false;
            }
            ShowDebris();
        }

        private void ShowDebris()
        {
            if (_debris == null)
            {
                return;
            }
            HideFallenPieces();
            FitRimToTile();
            _debris.SetActive(true);
        }

        // <b>아래층에 쌓이는 잔해는 쓰지 않는다(팀 결정 2026-09-13).</b> 아트는 낙차 3m를
        // 가정해 떨어진 판자·잔해를 로컬 y = -3 에 두었는데, 층고는 자리마다 다르고(실측
        // 0.1~4.6m) 아래층에 물건이 생기는 것 자체를 원하지 않는다. 구멍 테두리에 남는
        // 부러진 판자(경첩, y=0)만 보여 준다.
        private void HideFallenPieces()
        {
            foreach (Transform piece in _debris.transform)
            {
                if (piece.localPosition.y < -1f)
                {
                    piece.gameObject.SetActive(false);
                }
            }
        }

        // 테두리 아트를 <b>실제로 꺼진 타일 크기</b>에 맞춘다.
        //
        // 아트는 2m 각 타일을 가정해 경첩을 ±1m 에 박아 두었다. 맵의 바닥 타일은 3.45~4.05m
        // 라(실측 2026-09-11) 그대로 두면 구멍이 아트보다 커서 테두리가 안쪽에 동동 뜬다 —
        // "에셋 크기보다 떨어지는 범위가 더 크다"가 이것이다. 타일의 가로·세로에 맞춰 늘린다.
        private void FitRimToTile()
        {
            if (_tileCollider == null)
            {
                return;
            }
            Vector3 tile = _tileCollider.bounds.size;
            float scaleX = Mathf.Clamp(tile.x / ArtTileMeters, 0.5f, 3f);
            float scaleZ = Mathf.Clamp(tile.z / ArtTileMeters, 0.5f, 3f);
            _debris.transform.localScale = new Vector3(scaleX, 1f, scaleZ);
        }

        // 아트가 가정한 타일 한 변(m).
        private const float ArtTileMeters = 2f;

        // 함정 바로 아래의 타일. 자기 트리거는 세지 않는다(Ignore).
        private bool TryFindTile(out Collider tile)
        {
            Vector3 origin = transform.position + Vector3.up * _probeClearance;
            // 러너의 물리 씬 — 전역 Physics 는 러너가 여럿인 구성에서 다른 씬을 본다(FlourFallColumn 과 같은 자리).
            if (Runner.GetPhysicsScene().Raycast(origin, Vector3.down, out RaycastHit hit, _probeRange, ~0, QueryTriggerInteraction.Ignore))
            {
                tile = hit.collider;
                return tile != null;
            }
            tile = null;
            return false;
        }

        // 함정이 회수되거나 판이 끝나 실물이 사라지면 타일을 되돌린다 — 구멍은 함정이
        // 있는 동안의 상태다. 되돌리지 않으면 다음 판에 바닥이 없는 집이 남는다
        // (같은 세션에서 경기를 여러 번 돌린다).
        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (!_applied)
            {
                return;
            }
            if (_tileCollider != null)
            {
                _tileCollider.enabled = true;
            }
            if (_tileRenderers != null)
            {
                for (int i = 0; i < _tileRenderers.Length; i++)
                {
                    if (_tileRenderers[i] != null)
                    {
                        _tileRenderers[i].enabled = true;
                    }
                }
            }
        }
    }
}
