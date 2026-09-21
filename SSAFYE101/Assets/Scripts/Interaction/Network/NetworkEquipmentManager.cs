using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 장비 실물 수명의 매니저 — 씬에 하나. 판정은 전부 코어(EquipmentInventory)가 하고,
    // 여기는 바닥 실물의 스폰·디스폰과 장부 밖 사건의 Host 입구만 맡는다.
    //
    // 실물이 여럿(바닥 장비)인 첫 어댑터라 수명을 한 곳에 모은다 — 돈보따리(한 판에
    // 하나 = 상태만 바뀜)와 달리 장비는 생기고 사라지는 실물이 장부 기록과 짝을 이룬다.
    // ItemId ↔ 실물 매핑이 그 짝의 끈이다.
    public sealed class NetworkEquipmentManager : NetworkBehaviour
    {
        [SerializeField] private InteractionLedgerContext _context;
        [SerializeField] private NetworkGroundItemAuthority _groundItemPrefab;
        [SerializeField] private LayerMask _sightBlockingLayers;
        [SerializeField] private float _sightProbeHeight = 1f;

        // 종류별 외형을 빌려 쓰는 곳이 하나 더 있다 — 손에 든 것 3인칭 표시(HeldItemHandView, -416).
        // 바닥에 떨어진 프라이팬과 손에 든 프라이팬은 같은 물건이라 모형도 한 곳에서 나와야 한다.
        // 이 컴포넌트는 컨텍스트와 같은 오브젝트(InteractionSystems)라 모든 피어가 들고 있다 —
        // Host 전용인 Context.EquipmentManager 와 달리 클라에서도 읽힌다.
        public GameObject GroundItemModelSource =>
            _groundItemPrefab != null ? _groundItemPrefab.gameObject : null;

        private readonly Dictionary<int, NetworkGroundItemAuthority> _groundItems =
            new Dictionary<int, NetworkGroundItemAuthority>();

        public override void Spawned()
        {
            if (!HasStateAuthority)
            {
                return;
            }
            if (_context == null)
            {
                _context = InteractionLedgerContext.FindInScene(gameObject.scene);
            }
            if (_context == null)
            {
                Debug.LogWarning("[NetworkEquipmentManager] 장부 컨텍스트가 씬에 없다 — 장비가 배선되지 않는다");
                return;
            }
            _context.EquipmentManager = this;
        }

        // --- 경기 시작 배선(담당은 NetworkMatchSpawner) ---
        //
        // 역할별 기본 무기 지급 입구는 여기 없다. 담당이 정해지기 전 뚫어 둔 HostGrantBasicWeapon
        // 이 있었으나 스포너가 코어를 직접 부르면서 호출자가 0이 됐고, 검증이 붙은 쪽을 아무도
        // 안 쓰는 상태가 되어 지웠다 — 지급은 NetworkMatchSpawner 한 곳에서만 일어난다.

        // 맵 배치 스폰(케이블타이 4·빠루 1~3·근접 무기 최소 1 보장) — 지점 선정은 Level 몫.
        public void HostCreateGroundItem(EquipmentKind kind, Vector3 position)
        {
            if (!HasStateAuthority || _context == null)
            {
                return;
            }
            EquipmentItem item = _context.Equipment.CreateGroundItem(kind);
            HostSpawnGroundItem(item, position);
        }

        // --- 입력 미배정 선개방 입구 ---

        // 일반 장비 자발 드롭(드롭 키 미배정). 유효 지점·포즈는 맵 층 측정 —
        // 전방 우선·발밑 폴백 정책은 측정자 쪽에 있다.
        public bool HostDropEquipment(PlayerRef requester, EquipmentKind kind, bool hasValidGroundSpot, Vector3 dropPosition)
        {
            if (!HasStateAuthority || _context == null)
            {
                return false;
            }
            if (!TryBuildSnapshot(requester, dropPosition, out ActorSnapshot snapshot))
            {
                Debug.Log(string.Format("[드롭] 스냅샷 실패 — 종류={0} 자리={1}", kind, dropPosition.ToString("F2")));
                return false;
            }
            EquipmentDropResult result = _context.Equipment.TryDrop(in snapshot, kind, hasValidGroundSpot);
            if (!result.Allowed)
            {
                Debug.Log(string.Format("[드롭] 거부 종류={0} 사유={1} 바닥있음={2}", kind, result.Reason, hasValidGroundSpot));
                _context.NotifyDenied(requester, InteractionDenial.EquipmentDrop(result.Reason));
                return false;
            }
            Debug.Log(string.Format("[드롭] 허가 종류={0} id={1} 자리={2}", kind, result.DroppedItemId, dropPosition.ToString("F2")));
            if (_context.Equipment.TryGetGroundItem(result.DroppedItemId, out EquipmentItem dropped))
            {
                HostSpawnGroundItem(dropped, dropPosition);
            }
            return true;
        }

        // 가위 전달(전달 키 미배정). "받는 쪽까지의 거리는 주는 쪽 스냅샷의 DistanceToTarget"
        // — 대상이 플레이어인 기믹의 공통 계약이라 주는 쪽 타깃을 받는 쪽 위치로 잰다.
        public bool HostTransferScissors(PlayerRef giver, PlayerRef receiver)
        {
            if (!HasStateAuthority || _context == null)
            {
                return false;
            }
            Vector3 receiverPosition = transform.position;
            if (Runner.TryGetPlayerObject(receiver, out NetworkObject receiverAvatar) && receiverAvatar != null)
            {
                receiverPosition = receiverAvatar.transform.position;
            }
            if (!TryBuildSnapshot(giver, receiverPosition, out ActorSnapshot giverSnapshot))
            {
                return false;
            }
            if (!TryBuildSnapshot(receiver, receiverPosition, out ActorSnapshot receiverSnapshot))
            {
                return false;
            }
            return _context.Equipment.TryTransferScissors(in giverSnapshot, in receiverSnapshot).Allowed;
        }

        // --- 이탈 정리(PlayerLeft 배선용) ---

        // 기본 무기 제외 전 장비가 이탈 위치에 떨어진다(개정 방향 — 팀 확인 대기).
        // 겹침 방지로 약간씩 흩뿌린다 — 지점 정밀도는 맵 층이 정할 일이라 임시 배치다.
        public void HostRemoveActor(PlayerRef player, Vector3 dropPosition)
        {
            if (!HasStateAuthority || _context == null)
            {
                return;
            }
            List<EquipmentItem> dropped = _context.Equipment.RemoveActor(ActorIds.From(player));
            for (int i = 0; i < dropped.Count; i++)
            {
                Vector3 offset = new Vector3((i % 3) * 0.4f, 0f, (i / 3) * 0.4f);
                HostSpawnGroundItem(dropped[i], dropPosition + offset);
            }
        }

        // 위치를 모르는 이탈 — 아바타가 이미 사라져 마지막 위치를 읽지 못한 경우다.
        // 이탈 시점은 네트워크가 정하는 바깥 사건이므로 드롭을 건너뛰고 장비를 소멸시킨다.
        // 원점(Vector3.zero) 같은 임의 좌표에 실물을 쏟는 것보다 낫다.
        public void HostRemoveActor(PlayerRef player)
        {
            if (!HasStateAuthority || _context == null)
            {
                return;
            }
            _context.Equipment.RemoveActor(ActorIds.From(player), dropToGround: false);
        }

        // --- 실물 수명 ---

        public void HostSpawnGroundItem(in EquipmentItem item, Vector3 position)
        {
            if (!HasStateAuthority)
            {
                return;
            }
            if (_groundItemPrefab == null)
            {
                Debug.LogWarning("[NetworkEquipmentManager] 바닥 실물 프리팹이 비어 있다 — 장부에만 기록됐다(배선 필요)");
                return;
            }
            NetworkObject spawned = Runner.Spawn(
                _groundItemPrefab.GetComponent<NetworkObject>(), position, Quaternion.identity);
            // <b>스폰이 실패하면 물건이 증발한다.</b> 장부에는 바닥에 있다고 적혀 있는데 실물이 없어
            // "주웠다 버리니 사라졌다"가 된다. 예전에는 여기서 곧장 NRE 가 나 원인이 묻혔다.
            if (spawned == null)
            {
                Debug.LogError(string.Format(
                    "[NetworkEquipmentManager] 바닥 실물 스폰 실패 — id={0} 종류={1} 자리={2}. 프리팹이 Fusion 에 등록됐는지 본다.",
                    item.ItemId, item.Kind, position));
                return;
            }
            NetworkGroundItemAuthority authority = spawned.GetComponent<NetworkGroundItemAuthority>();
            if (authority == null)
            {
                Debug.LogError("[NetworkEquipmentManager] 바닥 실물에 어댑터가 없다 — 프리팹 배선 오류");
                Runner.Despawn(spawned);
                return;
            }
            authority.HostInitialize(item.ItemId, item.Kind);
            _groundItems[item.ItemId] = authority;
            Debug.Log(string.Format("[바닥실물] 세움 id={0} 종류={1} 자리={2}", item.ItemId, item.Kind, position.ToString("F2")));
        }

        // 획득 확정 후 바닥 실물 어댑터가 부른다 — 매핑 정리와 디스폰을 한 곳에서.
        public void HostNotifyPickedUp(int itemId)
        {
            if (!HasStateAuthority)
            {
                return;
            }
            if (_groundItems.TryGetValue(itemId, out NetworkGroundItemAuthority authority))
            {
                _groundItems.Remove(itemId);
                if (authority != null && authority.Object != null)
                {
                    Runner.Despawn(authority.Object);
                }
            }
        }

        private bool TryBuildSnapshot(PlayerRef player, Vector3 targetPosition, out ActorSnapshot snapshot)
        {
            return ActorSnapshotProbe.TryBuild(Runner, _context, player, targetPosition, null,
                InteractionLayers.Resolve(_sightBlockingLayers), _sightProbeHeight, _context.MatchElapsedSeconds, out snapshot);
        }
    }
}
