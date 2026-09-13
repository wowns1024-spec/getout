using System.Collections.Generic;
using Fusion;
using GetOut.Core;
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
    // 발동 효과의 실체는 Player 층 몫이다 — 여기는 정의값(TrapEffect)을 피해자 아바타의
    // IDamageable로 전달만 한다. 경보음(비명)은 Sound 층 몫으로 남아 있다.
    public sealed class NetworkPlacedTrapAuthority : NetworkHoldAuthorityBase
    {
        // 복제 상태 — 클라이언트 표시용(외형·준비 상태). 확정은 Host의 장부가 한다.
        [Networked] public int PlacementId { get; private set; }
        [Networked] public byte KindState { get; private set; }
        [Networked] public NetworkBool IsArmed { get; private set; }
        // 한 번이라도 발동했는가 — 은닉 뷰가 읽는다. 팀 결정(2026-09-04): 발동해도 함정은 남고
        // 은닉만 풀린다(도둑에게도 다시 보인다). 한 방향 래치.
        [Networked] public NetworkBool IsRevealed { get; private set; }
        // 앞 국면이 몇 번 열렸는가. 연출이 매번 다시 재생돼야 하는 함정(밀가루)이 읽는다.
        // IsRevealed는 한 방향 래치라 두 번째 발동을 구분하지 못한다 — 세는 값이 따로 필요하다.
        // 뒤 국면은 세지 않는다: 구름을 지나는 것은 새 사건이 아니다.
        [Networked] public int TriggerCount { get; private set; }
        // 설치자 — 후보 자격(설치자만 회수)이 모든 피어에서 같은 답을 내야 해서 복제한다(십자선 2026-09-07). 0 = 미초기화.
        [Networked] public int OwnerActorId { get; private set; }

        public TrapKind Kind => (TrapKind)KindState;

        private TrapRetrieveRule _retrieveRule;
        private float _armingRemaining = -1f;
        // 남는 함정의 경계 발동용 — 감지 범위 안에서 이미 터뜨린 도둑. 나가면 지운다(OnTriggerExit).
        //
        // <b>배우가 아니라 콜라이더를 센다.</b> 사람 아바타는 몸에 콜라이더를 둘 달고 있어
        // (CapsuleCollider + CharacterController) 하나가 범위를 벗어나는 순간 OnTriggerExit 가
        // 온다. 배우 단위로 지우면 나머지 하나가 아직 겹쳐 있는데도 "이 배우에게 처음"으로
        // 되돌아가 앞 국면이 다시 열린다 — 2026-09-14 플레이에서 레고를 한 번 밟고 멈칫이
        // 두 번 왔다. 마지막 하나가 빠질 때 지운다.
        //
        // 함정 단위 재무장으로도 막히기는 하지만 그쪽은 <b>배우를 가리지 않아</b> 그 사이에
        // 들어온 다른 도둑까지 막는다. 한 사람의 몸이 둘로 세어지는 문제는 그 사람 쪽에서 닫는다.
        private readonly Dictionary<PlayerRef, HashSet<Collider>> _triggeredInside =
            new Dictionary<PlayerRef, HashSet<Collider>>();

        // 아직 닿지 않은 명중. 밀가루처럼 발동과 명중 사이에 시간이 있는 함정만 쌓인다.
        private struct PendingImpact
        {
            public PlayerRef Victim;
            public TrapEffect Effect;
            public float Remaining;
        }
        private readonly List<PendingImpact> _pendingImpacts = new List<PendingImpact>();
        // 소모가 예약됐지만 아직 닿지 않은 명중이 남아 기다리는 중. 큐가 비면 소멸시킨다.
        private bool _despawnWhenImpactsLand;
        private ITrapImpactDelay _impactDelay;
        private bool _impactDelayResolved;

        // 부품이 없는 것도 답이므로 한 번만 찾고 결과를 기억한다.
        private ITrapImpactDelay ImpactDelay
        {
            get
            {
                if (!_impactDelayResolved)
                {
                    _impactDelay = GetComponent<ITrapImpactDelay>();
                    _impactDelayResolved = true;
                }
                return _impactDelay;
            }
        }

        // 회수 규칙은 여기서 만들지 않는다 — placementId가 HostInitialize로 온다.
        protected override IHoldInteractionRule CreateRule() => null;

        // 설치자만 후보다(역할 분리 2026-09-06). 도둑에게 후보였다면 은닉된 함정이 문·돈보따리보다 가까울 때
        // E를 가로채고(문이 안 열린다) 회수 거부 사유로 "여기 함정이 있다"가 새어 나갔다. 회수는 어차피
        // 설치자만 할 수 있다(NotTrapOwner)라 잃는 판정이 없다. 장부가 아니라 복제된 설치자로 답한다 — 클라이언트
        // 십자선이 같은 질문을 하기 때문이고, Host의 값도 장부에서 온 것이라 답이 같다.
        public override bool IsCandidateFor(PlayerRef requester, PlayerRole requesterRole)
        {
            return requesterRole == PlayerRole.Homeowner
                && OwnerActorId != 0
                && OwnerActorId == ActorIds.From(requester);
        }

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
            OwnerActorId = placement.OwnerId;
            _retrieveRule = new TrapRetrieveRule(
                Context.TrapPlacements, Context.TrapInventory, placementId, Context.TrapPlacementSettings);
            // "설치가 완료된 함정은 1초 동안 작동 준비 상태를 거친 뒤 활성화된다."
            _armingRemaining = Context.TrapCatalog.Get(placement.Kind).ArmingSeconds;
        }

        public override void FixedUpdateNetwork()
        {
            base.FixedUpdateNetwork(); // 회수 홀드 생명주기
            TickArming();
            TickPendingImpacts();
            PruneInside();
        }

        // 체류 집합에서 <b>말없이 사라진 콜라이더</b>를 걷어낸다.
        //
        // OnTriggerExit 에만 기대면 안 된다 — 컴포넌트가 꺼지거나 오브젝트가 소멸하면 그
        // 메시지가 오지 않는다. 아바타 이동이 CharacterController 를 껐다 켜는 순간이 그 경우다
        // (순간이동·리심 복구). 걷어내지 않으면 그 배우는 영영 "안에 있는" 상태로 남아 다시는
        // 앞 국면을 못 연다 — 나갔다 들어와도 안 터지는 함정이 된다(2026-09-14 실측).
        private void PruneInside()
        {
            if (!HasStateAuthority || _triggeredInside.Count == 0)
            {
                return;
            }
            _leaving.Clear();
            foreach (KeyValuePair<PlayerRef, HashSet<Collider>> entry in _triggeredInside)
            {
                entry.Value.RemoveWhere(IsGone);
                if (entry.Value.Count == 0)
                {
                    _leaving.Add(entry.Key);
                }
            }
            for (int i = 0; i < _leaving.Count; i++)
            {
                _triggeredInside.Remove(_leaving[i]);
            }
        }

        // 순회 중에 지우지 않으려고 쓰는 자리. 매 틱 새로 만들지 않는다.
        private readonly List<PlayerRef> _leaving = new List<PlayerRef>();

        // 떨어지는 중인 명중을 익힌다. 남은 시간을 깎는 것은 작동 준비(TickArming)와 같은
        // 문법이다 — 규칙 층의 재무장이 시각 하나를 쓰는 것과 달리, 이쪽은 함정 하나의
        // 수명 안에서만 살고 늦게 합류한 피어가 이어받을 것이 없다.
        private void TickPendingImpacts()
        {
            if (!HasStateAuthority || _pendingImpacts.Count == 0)
            {
                return;
            }
            for (int i = _pendingImpacts.Count - 1; i >= 0; i--)
            {
                PendingImpact pending = _pendingImpacts[i];
                pending.Remaining -= Runner.DeltaTime;
                if (pending.Remaining > 0f)
                {
                    _pendingImpacts[i] = pending;
                    continue;
                }
                _pendingImpacts.RemoveAt(i);
                HostApplyImpact(pending.Victim, in pending.Effect);
            }
            // 미뤄 뒀던 소멸을 이제 치른다 — 마지막 명중까지 닿은 뒤다.
            if (_despawnWhenImpactsLand && _pendingImpacts.Count == 0)
            {
                _despawnWhenImpactsLand = false;
                Runner.Despawn(Object);
            }
        }

        // 돈보따리를 옮긴다. <b>미루지 않는다.</b>
        //
        // 한 번 착탄까지 미뤘다가 되돌렸다. 원문이 "함정에 걸리면 기절 여부와 관계없이
        // 즉시 떨어뜨린다"로 못박았고, 구현도 이미 발동 시점에 떨어진다 — 장부의 ForceDrop은
        // TrapActivationRule 안에서 판정과 같은 틱에 일어나고, 행동 불가가 걸리는 순간
        // 돈보따리 권한의 매 틱 감시도 같은 답을 낸다. 미룰 수 있었던 것은 실물 좌표뿐이라,
        // 미루면 손에서는 빠졌는데 실물만 0.5초 뒤에 순간이동한다.
        private void HostDropMoneyBag(PlayerRef victim, in TrapEffect effect)
        {
            if (Context == null || Context.MoneyBagAuthority == null)
            {
                return;
            }
            Context.MoneyBagAuthority.transform.position =
                ResolveMoneyBagDrop(victim, effect.MoneyBagDropSpot);
            Context.MoneyBagAuthority.HostSyncReplicatedState();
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
            HostHandleTriggerOverlap(other);
        }

        // 자식 트리거(예: 밀가루의 낙하 기둥)가 중계해 부르는 입구.
        //
        // 합성 콜라이더의 메시지가 루트로 올라오는지에 기대지 않는다 — 조용히 안 터지는
        // 실패는 진단이 어렵다. 자식 쪽에 TrapTriggerRelay를 붙여 여기로 명시적으로
        // 넘긴다. 양쪽에서 들어와도 해가 없다(체류 집합과 재무장이 중복을 거른다).
        public void HostHandleTriggerOverlap(Collider other)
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
            // 부착면 반대편의 몸은 안 센다. 트리거 구가 표면을 넘어가 있어서(레고는 0.24m,
            // 슬라임은 1.08m) 천장에 붙인 함정이 윗층에서, 바닥에 붙인 함정이 아래층에서 잡혔다.
            // 표면 지점은 설치 지점(이 트랜스폼), 법선은 설치 자세의 위쪽이다.
            if (!TrapSurfaceSide.IsInFront(transform.position, transform.up, other.bounds))
            {
                return;
            }
            HostReportOverlap(overlapped.InputAuthority, other);
        }

        private void OnTriggerExit(Collider other)
        {
            if (!HasStateAuthority || _triggeredInside.Count == 0)
            {
                return;
            }
            NetworkObject left = other.GetComponentInParent<NetworkObject>();
            if (left == null || left.InputAuthority == PlayerRef.None)
            {
                return;
            }
            if (!_triggeredInside.TryGetValue(left.InputAuthority, out HashSet<Collider> inside))
            {
                return;
            }
            inside.Remove(other);
            inside.RemoveWhere(IsGone);
            if (inside.Count == 0)
            {
                _triggeredInside.Remove(left.InputAuthority);
            }
        }

        private void NoteInside(PlayerRef victim, Collider overlapping)
        {
            if (!_triggeredInside.TryGetValue(victim, out HashSet<Collider> inside))
            {
                inside = new HashSet<Collider>();
                _triggeredInside[victim] = inside;
            }
            if (overlapping != null)
            {
                inside.Add(overlapping);
            }
        }

        // 나갔다는 보고 없이 사라지는 콜라이더가 있다 — 아바타가 소멸하거나 컴포넌트가 꺼지면
        // OnTriggerExit 가 오지 않는다. 그것을 안 걸러내면 그 배우는 영영 "안에 있는" 상태로
        // 남아 다시는 앞 국면을 못 연다.
        private static bool IsGone(Collider collider) => collider == null || !collider.enabled
            || !collider.gameObject.activeInHierarchy;

        // overlapping 은 이번에 겹친 그 콜라이더다. 한 배우가 몸에 콜라이더를 여럿 달고 있어서
        // 몇 개가 들어와 있는지를 세야 한다 — 없이 부르면(테스트·수동 보고) 세지 않고 배우만 남긴다.
        public void HostReportOverlap(PlayerRef victim, Collider overlapping = null)
        {
            if (!HasStateAuthority || Context == null || !IsArmed)
            {
                return;
            }
            // 이 배우에게 처음인가 — 그것이 곧 국면이다. 뒤 국면이 없는 함정이면 규칙이
            // NoLingeringPhase로 거른다(예전에는 여기서 카탈로그를 뒤져 불리언을 봤다).
            bool lingering = _triggeredInside.ContainsKey(victim);
            TrapPhase phase = lingering ? TrapPhase.Linger : TrapPhase.Trigger;
            if (!TryBuildSnapshot(victim, out ActorSnapshot snapshot))
            {
                return;
            }
            TrapActivationResult result = Context.TrapActivation.TryTrigger(PlacementId, in snapshot, phase);
            if (!result.Triggered)
            {
                return;
            }
            // 발동 — 은닉이 풀리고(전원 표시) 이 도둑은 나갈 때까지 앞 국면으로 다시 세지 않는다.
            IsRevealed = true;
            // <b>규칙이 내린 국면을 쓴다.</b> 여기서 센 phase 는 "이 배우에게 처음인가"일 뿐이고,
            // 재무장이 남아 있으면 규칙이 뒤 국면으로 내린다. 그 사실을 안 받으면 재무장 중에도
            // 발동 횟수가 오르고 연출이 다시 돈다(2026-09-13: 밀가루가 2~3초마다 다시 떨어졌다).
            if (result.Phase == TrapPhase.Trigger)
            {
                TriggerCount++;
            }
            NoteInside(victim, overlapping);
            // 명중이 닿기까지 시간이 걸리는 함정이 있다 — 밀가루는 자루가 떨어져야 맞는다.
            // 부품이 붙어 있으면 그 시간만큼 미루고, 없으면 곧바로 닿는다. 권한은 함정
            // 종류를 묻지 않는다.
            //
            // <b>피해자는 여기서 확정된다.</b> 닿을 때 다시 누가 있는지 보지 않는다 —
            // "아래를 지나가면 발동한다"가 규칙이고(사용자 확정 2026-09-12), 떨어지는
            // 동안 비켜서 무효가 되면 그 규칙이 아니게 된다.
            //
            // <b>상태 축과 돈보따리는 미루지 않는다.</b> 둔화·행동 불가의 원인은 함정에
            // 걸렸다는 사실 자체고, 보따리는 원문이 "걸리면 즉시"로 못박았다. 밀가루에서는
            // 이것이 그대로 규칙이 된다 — 아래를 지나는 순간 묶여 떨어지는 자루를 피할 수 없다.
            HostApplyStatus(victim, in result.Effect);
            if (result.MoneyBagDropped)
            {
                HostDropMoneyBag(victim, in result.Effect);
            }
            ITrapImpactDelay impactDelay = ImpactDelay;
            float delay = (result.Phase == TrapPhase.Trigger && impactDelay != null)
                ? impactDelay.ImpactDelaySeconds
                : 0f;
            if (delay > 0f)
            {
                _pendingImpacts.Add(new PendingImpact
                {
                    Victim = victim,
                    Effect = result.Effect,
                    Remaining = delay,
                });
            }
            else
            {
                HostApplyImpact(victim, in result.Effect);
            }
            // 소모는 앞 국면에만 — 규칙도 같은 조건으로 장부에서 지운다. 두 곳이 어긋나면
            // 장부에는 남은 함정이 실물만 사라지거나 그 반대가 된다.
            //
            // <b>아직 닿지 않은 명중이 있으면 소멸을 미룬다.</b> 대기 큐는 이 컴포넌트의
            // FixedUpdateNetwork에서 익는데, 여기서 바로 Despawn하면 컴포넌트가 죽어 큐가
            // 통째로 사라진다 — 밟았는데 피해도 넉백도 안 들어간다. 지금은 지연을 가진
            // 종류가 소모되지 않아 드러나지 않지만, ITrapImpactDelay는 종류를 묻지 않는
            // 부품 계약이라 소모형에 붙는 순간 조용히 아무 일도 일어나지 않게 된다.
            //
            // 그림으로도 이쪽이 맞다 — 떨어지는 물건이 닿아 터진 뒤에 함정이 사라진다.
            if (result.Phase == TrapPhase.Trigger && result.Effect.ConsumedOnTrigger)
            {
                if (_pendingImpacts.Count > 0)
                {
                    _despawnWhenImpactsLand = true;
                }
                else
                {
                    Runner.Despawn(Object);
                }
            }
        }

        // 정의가 고른 자리의 좌표를 낸다. 월드를 아는 것은 어댑터뿐이라 계산이 여기 있다.
        //
        // 예전에는 함정 실물 위치에 그냥 놓았다. 바닥 함정 셋만 있던 동안은 그것이 곧
        // 바닥이라 맞았지만, 벽(주먹)·천장(밀가루)·꺼진 바닥(붕괴)이 생기면서 전부
        // 허공에 떴다 — 보따리는 함정에 붙는 것이 아니라 사람에게서 떨어진다.
        private Vector3 ResolveMoneyBagDrop(PlayerRef victim, TrapMoneyBagDropSpot spot)
        {
            if (spot == TrapMoneyBagDropSpot.HoleEdge && TryFindHoleEdge(out Vector3 edge))
            {
                return edge;
            }
            // 기본값이자 테두리를 못 찾았을 때의 후퇴값 — 맞은 사람 발밑.
            if (Runner.TryGetPlayerObject(victim, out NetworkObject avatar) && avatar != null)
            {
                return Context.MoneyBagAuthority.HostFloorBelow(avatar.transform.position, VictimFloorRange);
            }
            return transform.position;
        }

        // 꺼질 타일 바깥의, 아직 살아 있는 바닥. 함정 자리에서 여덟 방향으로 점점 넓게
        // 훑어 가장 먼저 닿는 바닥을 쓴다.
        //
        // <b>타일 바깥만 본다</b>는 것이 중요하다. 판정 시점에는 타일 콜라이더가 아직
        // 살아 있고(표시 층이 렌더에서 끈다) 그 위를 재면 곧 사라질 바닥에 놓게 된다.
        // 바깥을 재면 순서에 기대지 않는다.
        private bool TryFindHoleEdge(out Vector3 edge)
        {
            edge = default;
            PhysicsScene physics = Runner.GetPhysicsScene();
            Collider doomed = null;
            if (physics.Raycast(transform.position + Vector3.up * 0.1f, Vector3.down,
                    out RaycastHit under, 1.5f, ~0, QueryTriggerInteraction.Ignore))
            {
                doomed = under.collider;
            }
            for (int r = 0; r < EdgeRadii.Length; r++)
            {
                for (int i = 0; i < EdgeDirections; i++)
                {
                    float angle = i * (Mathf.PI * 2f / EdgeDirections);
                    Vector3 probe = transform.position
                        + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * EdgeRadii[r]
                        + Vector3.up * EdgeProbeHeight;
                    if (!physics.Raycast(probe, Vector3.down, out RaycastHit hit,
                            EdgeProbeHeight + EdgeProbeDepth, ~0, QueryTriggerInteraction.Ignore))
                    {
                        continue;
                    }
                    if (hit.collider == doomed)
                    {
                        continue;   // 아직 꺼질 타일 위다
                    }
                    edge = hit.point;
                    return true;
                }
            }
            return false;
        }

        // 서 있는 사람 발밑이라 짧게 잡아도 닿는다. 길게 잡으면 계단 너머 아래층을 잡는다.
        private const float VictimFloorRange = 3f;
        // 타일이 2~4m라 한 바퀴로는 못 넘는다 — 넓혀 가며 훑는다.
        private static readonly float[] EdgeRadii = { 1.3f, 2.1f, 2.9f };
        private const int EdgeDirections = 8;
        private const float EdgeProbeHeight = 0.6f;
        private const float EdgeProbeDepth = 0.9f;

        // 발동 효과 전달 — 이동·행동·피해 축을 피해자 아바타의 IDamageable(Player 계약)로 넘긴다.
        // 배율 갱신·중첩 금지·기절 타이머·체력은 전부 Player가 관리하고 우리는 정의값만 준다.
        // 체류형(슬라임)은 겹쳐 있는 동안 매 틱 다시 들어오므로 지속시간 갱신이 여기서 성립한다.
        // 아바타가 없으면(판정과 디스폰 사이) 건너뛴다 — 바깥 사건이 원인이면 건너뛴다.
        // 정의가 고른 방식으로 넉백 원점을 낸다. Player 는 피해자 위치에서 이 좌표를 빼
        // 방향을 내므로, 원점을 어디에 두느냐가 곧 미는 방향이다.
        private Vector3 ResolveKnockbackOrigin(Transform victim, TrapKnockbackOrigin origin)
        {
            if (origin == TrapKnockbackOrigin.TrapPosition)
            {
                // 벽에 붙은 종류 — 함정 자리에서 바깥으로. 벽 법선을 따로 받지 않아도
                // 함정이 벽에 박혀 있으므로 그 방향이 곧 법선 쪽이다.
                return transform.position;
            }
            return VictimMotionOrigin(victim);
        }

        // 피해자의 이동 방향 반대편 1m 지점. 서 있으면 바라보는 방향의 반대편.
        private static Vector3 VictimMotionOrigin(Transform victim)
        {
            CharacterController controller = victim.GetComponent<CharacterController>();
            Vector3 move = controller != null ? controller.velocity : Vector3.zero;
            move.y = 0f;
            if (move.sqrMagnitude < 0.01f)
            {
                move = victim.forward;
                move.y = 0f;
            }
            return victim.position - move.normalized;
        }

        private bool TryGetVictim(PlayerRef victim, out NetworkObject avatar, out IDamageable damageable)
        {
            damageable = null;
            if (!Runner.TryGetPlayerObject(victim, out avatar) || avatar == null)
            {
                return false;
            }
            damageable = avatar.GetComponent<IDamageable>();
            if (damageable == null)
            {
                // 아바타 프리팹에 Player의 체력 컴포넌트가 아직 안 붙었다 — 부착은 Player 파트 몫.
                Debug.LogWarning("[NetworkPlacedTrapAuthority] 아바타에 IDamageable이 없다 — 함정 효과가 적용되지 않는다");
                return false;
            }
            return true;
        }

        // <b>상태 축 — 걸리는 순간 곧바로 건다.</b>
        //
        // 둔화와 행동 불가의 원인은 함정에 걸렸다는 사실 자체지 물건이 닿은 충격이 아니다.
        // 그래서 명중이 늦는 함정에서도 이쪽은 기다리지 않는다.
        //
        // 밀가루에서 이 구분이 그대로 규칙이 된다. 아래를 지나는 순간 1초 동안 못 움직이고,
        // 그 사이에 자루가 떨어져(층고에 따라 0.74~1.00초) 그대로 맞는다 — <b>행동 불가의
        // 길이가 낙하 시간에서 나온 값</b>이라, 걸린 사람이 빠져나갈 수 없다는 것이 연출이
        // 아니라 수치로 보장된다.
        private void HostApplyStatus(PlayerRef victim, in TrapEffect effect)
        {
            if (!TryGetVictim(victim, out NetworkObject avatar, out IDamageable damageable))
            {
                return;
            }
            // 이동 축. 중립 배수 1은 보내지 않는다 — 보내면 진행 중인 다른 둔화를 1로 덮어 지운다.
            if (effect.MoveSpeedMultiplier < 1f && effect.EffectSeconds > 0f)
            {
                damageable.ApplyMoveSpeedModifier(effect.MoveSpeedMultiplier, effect.EffectSeconds);
                // 돈보따리 운반 둔화(10%)가 이 값을 덮지 않게 알린다 — 운반자만 함정이 안 먹는 구멍 방지.
                if (Context.MoneyBagAuthority != null)
                {
                    Context.MoneyBagAuthority.HostNoteExternalSlow(ActorIds.From(victim), effect.MoveSpeedMultiplier, effect.EffectSeconds);
                }
            }
            // 행동 축. 지속시간은 정의가 따로 적은 값을 쓴다 — 안 적었으면 이동 축과 같다
            // (무기 경로가 이미 쓰는 문법: InteractionInputRelay 의 effect.IncapacitationSeconds).
            if (effect.IncapacitationOnTrigger != IncapacitationKind.None)
            {
                damageable.ApplyIncapacitation(effect.IncapacitationOnTrigger, effect.IncapacitationSeconds, DamageSourceKind.Trap);
                // 상태이상은 진행 중이던 행위를 끊는다 — 매 틱 재검증이 못 잡는 축이다
                // (GAME_RULES 298행, 금고 절). 둔화만 있는 함정(슬라임)은 끊지 않는다.
                Context.HostCancelActorActions(victim,
                    HoldReasonMapping.ToCancelReason(HoldDenyReason.ActorIncapacitated, effect.IncapacitationOnTrigger));
            }
        }

        // <b>충격 축 — 물건이 닿아야 생긴다.</b>
        //
        // 피해와 넉백은 맞아서 생기는 것이라, 자루가 아직 공중에 있는 동안에는 일어날 수
        // 없다. 지연이 없는 함정에서는 상태 축과 같은 틱에 지나간다.
        private void HostApplyImpact(PlayerRef victim, in TrapEffect effect)
        {
            if (!TryGetVictim(victim, out NetworkObject avatar, out IDamageable damageable))
            {
                return;
            }
            // 피해·넉백 축. 둘 다 0이면 요청을 보내지 않는다 — 체력이 0인 대상에게 0 피해를 보내면
            // Player 계산기가 기절을 새로 걸어 타이머가 되돌아간다. 넉백 세기는 Player가 초기 속도로
            // 읽으므로 정의의 거리(m)를 여기서 속도로 바꿔 보낸다(계수는 컨텍스트, 감쇠 설정의 사본).
            if (effect.Damage > 0f || effect.KnockbackDistanceMeters > 0f)
            {
                float knockbackPower = effect.KnockbackDistanceMeters * Context.KnockbackSpeedPerMeter;
                // 원점을 어디에 두느냐가 곧 미는 방향이고, 그것은 정의가 고른다.
                // 바나나(VictimMotion)는 피해자 뒤쪽이다 — 함정 중심을 쓰면 감지 반경 가장자리에서
                // 터질 때 피해자가 다가온 쪽에 있어 왔던 길로 되밀린다. "밟고 앞으로 미끄러진다"가
                // 맞다(사용자 확정 2026-09-04). 벽에 붙은 종류는 TrapPosition 을 쓴다.
                damageable.ApplyDamage(new DamageRequest(
                    effect.Damage,
                    ResolveKnockbackOrigin(avatar.transform, effect.KnockbackOrigin),
                    DamageSourceKind.Trap,
                    knockbackPower));
            }
            // 맞은 것도 진행 중이던 행위를 끊는다. 상태 축이 이미 끊었으면 여기서는 잡을
            // 홀드가 남아 있지 않아 아무 일도 일어나지 않는다 — 다만 명중이 늦는 함정에서는
            // 떨어지는 동안 새로 시작한 행위가 있을 수 있어 여기서도 물어야 한다.
            HoldCancelReason cancel = HoldCancelReason.None;
            if (effect.KnockbackDistanceMeters > 0f)
            {
                cancel = HoldCancelReason.Knockback;
            }
            else if (effect.Damage > 0f)
            {
                cancel = HoldCancelReason.Damaged;
            }
            if (cancel != HoldCancelReason.None)
            {
                Context.HostCancelActorActions(victim, cancel);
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
