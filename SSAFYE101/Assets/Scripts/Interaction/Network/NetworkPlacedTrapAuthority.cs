using Fusion;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 설치된 함정 실물의 어댑터 — 설치 완료 시 스폰되는 프리팹에 붙는다.
    //
    // 세 가지를 맡는다: 작동 준비 1초 타이머(끝나면 MarkArmed), 집주인의 회수 E 홀드
    // (베이스 재사용), 그리고 도둑 겹침의 감지·보고(체류 감지 — 활성화 순간 겹쳐 있으면
    // 다음 물리 스텝의 Stay가 발동시킨다). 발동 판정 자체는 코어(TrapActivationRule)가
    // 하고, 여기는 보고와 실물 정리만 한다 — 감지와 판정의 분리.
    //
    // 발동 효과(둔화·경보음)의 적용은 Player·Sound 층 몫 — 통보 경로는 RPC 수신 후 후속.
    public sealed class NetworkPlacedTrapAuthority : NetworkHoldAuthorityBase
    {
        // 복제 상태 — 클라이언트 표시용(외형·준비 상태). 확정은 Host의 장부가 한다.
        [Networked] public int PlacementId { get; private set; }
        [Networked] public byte KindState { get; private set; }
        [Networked] public NetworkBool IsArmed { get; private set; }

        public TrapKind Kind => (TrapKind)KindState;

        private TrapRetrieveRule _retrieveRule;
        private float _armingRemaining = -1f;

        // 회수 규칙은 여기서 만들지 않는다 — placementId가 HostInitialize로 온다.
        protected override IHoldInteractionRule CreateRule() => null;

        protected override IHoldInteractionRule ResolveRule(in ActorSnapshot requesterSnapshot) => _retrieveRule;

        // 설치 완료 흐름이 스폰 직후 부른다 — 장부 기록과 실물을 잇는 끈.
        public void HostInitialize(int placementId)
        {
            if (!HasStateAuthority || Context == null)
            {
                return;
            }
            if (!Context.TrapPlacements.TryGet(placementId, out TrapPlacement placement))
            {
                Debug.LogWarning("[NetworkPlacedTrapAuthority] 장부에 없는 설치 기록 — 스폰 배선이 어긋났다");
                return;
            }
            PlacementId = placementId;
            KindState = (byte)placement.Kind;
            _retrieveRule = new TrapRetrieveRule(
                Context.TrapPlacements, Context.TrapInventory, placementId, Context.TrapPlacementSettings);
            // "설치가 완료된 함정은 1초 동안 작동 준비 상태를 거친 뒤 활성화된다."
            _armingRemaining = Context.TrapCatalog.Get(placement.Kind).ArmingSeconds;
        }

        public override void FixedUpdateNetwork()
        {
            base.FixedUpdateNetwork(); // 회수 홀드 생명주기
            TickArming();
        }

        private void TickArming()
        {
            if (!HasStateAuthority || IsArmed || _armingRemaining < 0f || Context == null)
            {
                return;
            }
            _armingRemaining -= Runner.DeltaTime;
            if (_armingRemaining <= 0f)
            {
                Context.TrapPlacements.MarkArmed(PlacementId);
                IsArmed = true;
            }
        }

        // 감지 층 — 트리거 콜라이더의 체류 겹침을 actorId로 해석해 보고한다.
        // 도둑인지·활성인지·이미 소모됐는지는 코어가 재검증한다(마지막 방어선).
        private void OnTriggerStay(Collider other)
        {
            if (!HasStateAuthority || !IsArmed || Context == null)
            {
                return;
            }
            NetworkObject overlapped = other.GetComponentInParent<NetworkObject>();
            if (overlapped == null || overlapped.InputAuthority == PlayerRef.None)
            {
                // "떨어진 일반 장비, 돈보따리, 물리 오브젝트로는 발동하지 않으며" —
                // 입력 권한자가 없는 오브젝트는 플레이어 캐릭터가 아니다.
                return;
            }
            HostReportOverlap(overlapped.InputAuthority);
        }

        public void HostReportOverlap(PlayerRef victim)
        {
            if (!HasStateAuthority || Context == null || !IsArmed)
            {
                return;
            }
            if (!TryBuildSnapshot(victim, out ActorSnapshot snapshot))
            {
                return;
            }
            TrapActivationResult result = Context.TrapActivation.TryTrigger(PlacementId, in snapshot);
            if (!result.Triggered)
            {
                return;
            }
            // 발동 — 장부는 코어가 지웠다(소모형). 돈보따리가 떨어졌으면 실물을 함정 자리로.
            if (result.MoneyBagDropped && Context.MoneyBagAuthority != null)
            {
                Context.MoneyBagAuthority.transform.position = transform.position;
                Context.MoneyBagAuthority.HostSyncReplicatedState();
            }
            if (result.Effect.ConsumedOnTrigger)
            {
                Runner.Despawn(Object);
            }
        }

        protected override void OnHoldCompleted(in ActorSnapshot snapshot)
        {
            // 회수 완료 커밋 — 인벤토리 복귀는 규칙이 한다("회수한 함정은 보유 수량으로
            // 되돌아간다"). 실물은 기록과 함께 사라진다.
            if (_retrieveRule.TryCompleteRetrieve(in snapshot))
            {
                Runner.Despawn(Object);
            }
        }
    }
}
