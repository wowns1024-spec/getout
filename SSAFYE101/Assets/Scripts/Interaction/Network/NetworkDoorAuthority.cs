using Fusion;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 문 여닫기 네트워크 어댑터 — 즉시형 기믹 1호. 문 오브젝트(NetworkObject)에 붙는다.
    //
    // 판정은 DoorLedger(코어)가 하고, 이 클래스는 등록·스냅샷 운반·개폐 상태 복제만 한다.
    // 문 실물의 회전·애니메이션은 IsOpen을 구독하는 뷰의 몫이다(판정과 분리된 연출).
    public sealed class NetworkDoorAuthority : NetworkBehaviour, IHostInteractable
    {
        [SerializeField] private InteractionLedgerContext _context;
        [SerializeField] private LayerMask _sightBlockingLayers;
        [SerializeField] private float _sightProbeHeight = 1f;

        // 복제 상태 — 클라이언트 표시용. 확정은 Host의 장부가 한다.
        [Networked] public NetworkBool IsOpen { get; private set; }
        // 마지막으로 문을 연 배우의 발 위치. 뷰가 "여는 사람 반대쪽으로 밀려 열리는" 방향을 이 값으로
        // 정한다(사용자 확정 2026-09-04). 복제되므로 전 피어가 같은 쪽으로 젖힌다.
        [Networked] public Vector3 OpenerPosition { get; private set; }

        public PlayerRef InputAuthority => Object != null ? Object.InputAuthority : PlayerRef.None;

        private int DoorId => unchecked((int)Object.Id.Raw);

        // 같은 틱의 두 번째 요청이 첫 요청의 결과를 뒤집지 않게, 목표 상태는 "이 틱 시작
        // 시점 상태"의 반대로 만든다 — 두 번째는 이미 도달한 상태를 만나 코어의
        // AlreadyOpen/Closed로 떨어진다(동시 조작 선점 문법을 어댑터가 지킨다).
        private int _tickStateSeenAt = -1;
        private bool _tickStartOpen;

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
                Debug.LogWarning("[NetworkDoorAuthority] 장부 컨텍스트가 씬에 없다 — 문이 등록되지 않는다(배선 필요)");
                return;
            }
            _context.Doors.Register(DoorId);
            _context.RegisterInteractable(this);
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (_context != null)
            {
                _context.UnregisterInteractable(this);
            }
        }

        public void HostInteractPressed(PlayerRef requester)
        {
            if (!HasStateAuthority || _context == null)
            {
                return;
            }

            int tick = Runner.Tick;
            if (tick != _tickStateSeenAt)
            {
                _tickStateSeenAt = tick;
                _tickStartOpen = _context.Doors.IsOpen(DoorId);
            }
            bool wantOpen = !_tickStartOpen;

            // 스냅샷 구성 실패 = 역할 미확정 — 요청 거부(무응답).
            if (!ActorSnapshotProbe.TryBuild(Runner, _context, requester, transform.position, transform,
                    InteractionLayers.Resolve(_sightBlockingLayers), _sightProbeHeight, _context.MatchElapsedSeconds, out ActorSnapshot snapshot))
            {
                return;
            }

            DoorOperationResult result = _context.Doors.TryOperate(in snapshot, DoorId, wantOpen);
            if (result.Allowed)
            {
                if (result.IsOpenNow && Runner.TryGetPlayerObject(requester, out NetworkObject opener) && opener != null)
                {
                    OpenerPosition = opener.transform.position;
                }
                IsOpen = result.IsOpenNow;
                return;
            }
            _context.NotifyDenied(requester, InteractionDenial.DoorOperation(result.Reason));
        }

        public void HostInteractReleased(PlayerRef requester)
        {
            // 즉시형 — 키를 떼는 것은 사건이 아니다.
        }
    }
}
