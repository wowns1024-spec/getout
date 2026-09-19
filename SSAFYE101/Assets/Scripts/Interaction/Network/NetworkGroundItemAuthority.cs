using Fusion;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 바닥 장비 실물의 어댑터 — 매니저가 스폰하는 프리팹에 붙는다. E = 획득.
    //
    // 실물은 장부 기록(ItemId)과 짝이다 — 같은 ItemId로 이어져야 "드롭·재획득을 지나도
    // 쿨다운·탄약이 인스턴스에 남는다"가 성립한다. 판정(역할 제한·상태 차단·거리·시야·
    // 재획득 금지·자동 교환)은 전부 코어가 한다.
    public sealed class NetworkGroundItemAuthority : NetworkBehaviour, IHostInteractable
    {
        [SerializeField] private InteractionLedgerContext _context;
        [SerializeField] private LayerMask _sightBlockingLayers;
        [SerializeField] private float _sightProbeHeight = 1f;

        // 복제 상태 — 클라이언트 표시용(외형 선택).
        [Networked] public int ItemId { get; private set; }
        [Networked] public byte KindState { get; private set; }

        public EquipmentKind Kind => (EquipmentKind)KindState;

        public PlayerRef InputAuthority => Object != null ? Object.InputAuthority : PlayerRef.None;

        public InteractableKind Interactable => InteractableKind.GroundEquipment;
        public int InteractableId => ItemId;
        // 역할 전용 장비는 상대 역할에게 후보가 아니다(역할 분리 2026-09-06) — 가위·빠루·락픽은 도둑, 케이블타이는
        // 집주인, 근접 무기·맵 총은 양쪽. 기준은 획득 판정과 같은 표(EquipmentInventory.IsRoleAllowed) 한 곳이다.
        public bool IsCandidateFor(PlayerRef requester, PlayerRole requesterRole) =>
            EquipmentInventory.IsRoleAllowed(Kind, requesterRole);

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
            if (_context != null)
            {
                _context.RegisterInteractable(this);
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (_context != null)
            {
                _context.UnregisterInteractable(this);
            }
        }

        // 매니저가 스폰 직후 부른다 — 장부 기록과 실물을 잇는 끈.
        public void HostInitialize(int itemId, EquipmentKind kind)
        {
            ItemId = itemId;
            KindState = (byte)kind;
        }

        public void HostInteractPressed(PlayerRef requester)
        {
            if (!HasStateAuthority || _context == null || ItemId == 0)
            {
                return;
            }
            if (!ActorSnapshotProbe.TryBuild(Runner, _context, requester, transform.position, transform,
                    InteractionLayers.Resolve(_sightBlockingLayers), _sightProbeHeight, _context.MatchElapsedSeconds, out ActorSnapshot snapshot))
            {
                return;
            }
            // [테스트전용] 유효 표면(자동 교환 드롭 지점) 측정은 맵 층 대기 — 통과값.
            // 교환으로 떨어지는 기존 장비는 주운 실물의 자리에 나오므로 그 자리가 곧 유효 표면이다.
            EquipmentPickupResult result = _context.Equipment.TryPickUp(in snapshot, ItemId, hasValidDropSurface: true);
            if (!result.Allowed)
            {
                _context.NotifyDenied(requester, InteractionDenial.EquipmentPickup(result.Reason));
                return;
            }

            // 자동 교환 — "기존 일반 장비를 자동으로 떨어뜨리고": 같은 인스턴스가 이 자리에 나온다.
            if (result.ExchangedItemId != 0
                && _context.Equipment.TryGetGroundItem(result.ExchangedItemId, out EquipmentItem exchanged)
                && _context.EquipmentManager != null)
            {
                _context.EquipmentManager.HostSpawnGroundItem(in exchanged, transform.position);
            }

            // 내 실물 소멸 — 매핑 정리는 매니저가 한다. 매니저가 없으면(배선 전) 스스로 진다.
            if (_context.EquipmentManager != null)
            {
                _context.EquipmentManager.HostNotifyPickedUp(ItemId);
            }
            else
            {
                Runner.Despawn(Object);
            }
        }

        public void HostInteractReleased(PlayerRef requester)
        {
            // 즉시형 — 키를 떼는 것은 사건이 아니다.
        }
    }
}
