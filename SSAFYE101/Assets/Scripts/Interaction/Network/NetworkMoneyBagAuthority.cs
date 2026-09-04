using System.Collections.Generic;
using Fusion;
using GetOut.Core;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 돈보따리 네트워크 어댑터 — 한 판에 하나뿐인 실물 오브젝트에 붙는다.
    //
    // 판정은 MoneyBagLedger(코어)가 하고, 이 클래스는 입구 배달과 위치 상태 복제만 한다.
    // 실물의 표시(금고 안 숨김·바닥 노출·운반자 따라다니기·반짝임)는 복제 상태를 구독하는
    // 뷰의 몫이다(판정과 분리). 위치 이동 자체의 복제는 프리팹의 NetworkTransform이 맡는다.
    //
    // 입구가 넷인 이유 — 획득만 플레이어 입력(E)이고 나머지는 다른 사건의 결과다:
    //   금고 해방 = 금고 개방 확정(금고 어댑터), 자발 드롭 = 드롭 입력(버튼 미배정 — 착륙 대기),
    //   강제 드롭 = 피격·수면·기절·속박·함정(각 사건의 어댑터). 반출(TryExtract*)은 여기 없다 —
    //   탈출 확정 경로(종료 판정 어댑터)가 장부를 직접 부른다.
    public sealed class NetworkMoneyBagAuthority : NetworkBehaviour, IHostInteractable
    {
        [SerializeField] private InteractionLedgerContext _context;
        [SerializeField] private LayerMask _sightBlockingLayers;
        [SerializeField] private float _sightProbeHeight = 1f;
        // "돈보따리를 든 캐릭터는 이동속도 10% 감소"(GAME_RULES 131행). Player의 배율 슬롯은 하나뿐이라
        // (마지막 값이 덮는다) 무기한으로 한 번 보내지 않고 Host 틱마다 짧은 창으로 갱신한다 —
        // 놓으면 창이 끝나 저절로 회복되고, 중립값 1을 보내 다른 둔화를 지울 일이 없다.
        [SerializeField] private float _carrySpeedMultiplier = 0.9f;
        [SerializeField] private float _carrySpeedRefreshSeconds = 0.25f;

        // 운반자에게 우리보다 센 둔화(함정)가 걸려 있는 동안은 갱신을 멈춘다 — 갱신하면 0.9가
        // 함정의 0.5를 덮어 운반자만 함정이 안 먹는다. 함정 어댑터가 적용 직후 알려 준다.
        private readonly Dictionary<int, float> _strongerSlowUntil = new Dictionary<int, float>();

        // 복제 상태 — 클라이언트 표시용. 확정은 Host의 장부가 한다.
        [Networked] public byte LocationState { get; private set; }   // MoneyBagLocation
        [Networked] public int CarrierActorId { get; private set; }   // 0 = 운반자 없음
        // 한 번이라도 운반된 적이 있는가 — 표시 전용. 금고에서 갓 해방된 돈은 "금고 안의 돈"
        // 형태로, 누군가 들었다 놓은 뒤부터는 보따리 형태로 보인다. 장부에는 이 구분이 없다
        // (판정은 위치만 본다)라 어댑터가 복제 상태로 든다. 한 방향 래치 — 되돌리지 않는다.
        [Networked] public NetworkBool HasBeenCarried { get; private set; }

        public MoneyBagLocation Location => (MoneyBagLocation)LocationState;

        public PlayerRef InputAuthority => Object != null ? Object.InputAuthority : PlayerRef.None;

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
                Debug.LogWarning("[NetworkMoneyBagAuthority] 장부 컨텍스트가 씬에 없다 — 돈보따리가 배선되지 않는다");
                return;
            }
            _context.RegisterInteractable(this);
            // 함정 발동 등 다른 어댑터가 강제 드롭 후 실물 동기화를 부를 수 있게 자기 등록.
            _context.MoneyBagAuthority = this;
            SyncReplicatedState();
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || _context == null || _carrySpeedMultiplier >= 1f
                || _context.MoneyBag.Location != MoneyBagLocation.Carried)
            {
                return;
            }
            int carrierId = _context.MoneyBag.CarrierId;
            if (_strongerSlowUntil.TryGetValue(carrierId, out float until))
            {
                if (Runner.SimulationTime < until)
                {
                    return;
                }
                _strongerSlowUntil.Remove(carrierId);
            }
            if (!Runner.TryGetPlayerObject(PlayerRef.FromRaw(carrierId), out NetworkObject avatar) || avatar == null)
            {
                return;
            }
            IDamageable damageable = avatar.GetComponent<IDamageable>();
            if (damageable != null)
            {
                damageable.ApplyMoveSpeedModifier(_carrySpeedMultiplier, _carrySpeedRefreshSeconds);
            }
        }

        // 함정 어댑터가 둔화를 적용한 직후 부른다 — 우리 배수보다 센 것만 기억한다(약한 것은 어차피
        // 우리가 덮어도 손해가 없다). 운반자가 아니어도 기록해 둔다 — 둔화 중에 주울 수 있다.
        public void HostNoteExternalSlow(int actorId, float multiplier, float seconds)
        {
            if (!HasStateAuthority || multiplier >= _carrySpeedMultiplier || seconds <= 0f)
            {
                return;
            }
            float until = Runner.SimulationTime + seconds;
            if (!_strongerSlowUntil.TryGetValue(actorId, out float existing) || existing < until)
            {
                _strongerSlowUntil[actorId] = until;
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (_context != null)
            {
                _context.UnregisterInteractable(this);
            }
        }

        // E = 획득. 금고 안·운반 중·반출 뒤의 요청은 코어가 사유로 거부한다 — 여기서
        // 상태를 미리 거르지 않는다(거부 사유가 코어 한 곳에서 나오는 문법).
        public void HostInteractPressed(PlayerRef requester)
        {
            if (!HasStateAuthority || _context == null)
            {
                return;
            }
            if (!ActorSnapshotProbe.TryBuild(Runner, _context, requester, transform.position, transform,
                    InteractionLayers.Resolve(_sightBlockingLayers), _sightProbeHeight, _context.MatchElapsedSeconds, out ActorSnapshot snapshot))
            {
                return;
            }
            MoneyBagPickupResult result = _context.MoneyBag.TryPickUp(in snapshot);
            if (result.Allowed)
            {
                SyncReplicatedState();
                return;
            }
            _context.NotifyDenied(requester, InteractionDenial.MoneyBagPickup(result.Reason));
        }

        public void HostInteractReleased(PlayerRef requester)
        {
            // 즉시형 — 키를 떼는 것은 사건이 아니다.
        }

        // 금고 개방 확정 시 금고 어댑터가 부른다. dropPosition = 금고 앞 실물이 나올 자리(맵 층 사실).
        public bool HostReleaseFromSafe(Vector3 dropPosition)
        {
            if (!HasStateAuthority || _context == null)
            {
                return false;
            }
            bool released = _context.MoneyBag.ReleaseFromSafe();
            if (released)
            {
                transform.position = dropPosition;
                SyncReplicatedState();
            }
            return released;
        }

        // 자발 드롭. 입력 버튼이 미배정이라 입력 연결은 버튼 착륙 후 — Host 입구만 먼저 연다.
        // hasValidGroundSpot·dropPosition은 맵 층이 잰 사실(전방 우선, 막히면 발밑 폴백).
        public bool HostRequestDropVoluntarily(PlayerRef requester, bool hasValidGroundSpot, Vector3 dropPosition)
        {
            if (!HasStateAuthority || _context == null)
            {
                return false;
            }
            if (!ActorSnapshotProbe.TryBuild(Runner, _context, requester, transform.position, transform,
                    InteractionLayers.Resolve(_sightBlockingLayers), _sightProbeHeight, _context.MatchElapsedSeconds, out ActorSnapshot snapshot))
            {
                return false;
            }
            MoneyBagDropResult result = _context.MoneyBag.TryDropVoluntarily(in snapshot, hasValidGroundSpot);
            if (result.Allowed)
            {
                transform.position = dropPosition;
                SyncReplicatedState();
                return true;
            }
            _context.NotifyDenied(requester, InteractionDenial.MoneyBagDrop(result.Reason));
            return false;
        }

        // 강제 드롭 — 피격·수면·기절·속박·함정 사건의 어댑터가 부른다. 운반자가 아니면
        // 장부가 거짓을 돌려준다(호출 쪽이 운반 여부를 미리 알 필요 없음 — 멱등).
        public bool HostForceDrop(int actorId, MoneyBagDropCause cause, Vector3 dropPosition)
        {
            if (!HasStateAuthority || _context == null)
            {
                return false;
            }
            bool dropped = _context.MoneyBag.ForceDrop(actorId, cause);
            if (dropped)
            {
                transform.position = dropPosition;
                SyncReplicatedState();
            }
            return dropped;
        }

        // 반출 등 장부를 직접 지나간 변경도 이 호출로 복제에 반영한다(종료 판정 어댑터가
        // TryExtract* 뒤에 부른다).
        public void HostSyncReplicatedState()
        {
            if (!HasStateAuthority || _context == null)
            {
                return;
            }
            SyncReplicatedState();
        }

        private void SyncReplicatedState()
        {
            LocationState = (byte)_context.MoneyBag.Location;
            CarrierActorId = _context.MoneyBag.CarrierId;
            if (_context.MoneyBag.Location == MoneyBagLocation.Carried)
            {
                HasBeenCarried = true;
            }
        }
    }
}
