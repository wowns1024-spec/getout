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
        // 준비 남은 초(Host 매 틱) — UI 의 준비 링이 읽는다(PlacedTrapsFeed). 준비가 끝나면 0.
        [Networked] public float ArmingRemainingState { get; private set; }

        public TrapKind Kind => (TrapKind)KindState;

        private TrapRetrieveRule _retrieveRule;
        private float _armingRemaining = -1f;
        // 남는 함정의 경계 발동용 — 감지 범위 안에서 이미 터뜨린 도둑.
        //
        // <b>나갔다는 보고가 아니라 들어와 있다는 보고로 센다.</b> OnTriggerExit 에 기대면 두 가지가
        // 깨진다. 하나, 사람 아바타는 같은 오브젝트에 콜라이더를 둘 달고 있어(CapsuleCollider +
        // CharacterController, 설치 판정이 ClosestPoint 를 쓰려고 요구한 배치) 하나만 경계를 넘어도
        // 나간 것으로 읽혀 앞 국면이 다시 열린다 — 한 번 밟고 멈칫이 두 번 왔다. 둘, 콤포넌트가
        // 꺼지거나 순간이동으로 자리가 바뀌면 그 메시지가 아예 오지 않아 영영 "안에 있는" 상태로
        // 남는다 — 나갔다 들어와도 안 터진다(하네스 J19d).
        //
        // 그렇다고 겹침 보고만으로도 안 된다. <b>가만히 서 있으면 유니티가 물리를 재워
        // OnTriggerStay 를 끊는다</b> — 그것만 보면 안 움직이는 사람이 나간 것으로 읽혀 앞 국면이
        // 다시 열린다(하네스 J19c: 슬라임 위에서 보따리를 다시 줍자 또 떨어졌다).
        //
        // 그래서 둘을 같이 쓴다 — <b>나갔다는 보고를 믿되, 겹침 보고가 그것을 되돌린다.</b>
        // 콜라이더 하나가 빠져도 다른 하나의 겹침 보고가 뒤이어 오면 여전히 안에 있고, 정말로
        // 나가면 그 뒤로 겹침 보고가 없어 몇 틱 뒤 확정된다. 재우는 것은 나가는 것과 달리
        // OnTriggerExit 를 만들지 않으므로 서 있는 사람은 그대로 안에 남는다.
        private readonly Dictionary<PlayerRef, InsideMark> _lastSeenInside = new Dictionary<PlayerRef, InsideMark>();

        private struct InsideMark
        {
            public int Seen;   // 마지막 겹침 보고 틱
            public int Left;   // 마지막 이탈 보고 틱 (없으면 int.MinValue)
        }

        // 이탈 보고 뒤 이 틱 수 안에 겹침 보고가 없으면 나간 것으로 확정한다. 한 틱은 짧다 —
        // 콜라이더 둘의 보고가 같은 틱에 오지 않는 프레임이 있다.
        private const int InsideGraceTicks = 2;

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

        public override InteractableKind Interactable => InteractableKind.PlacedTrap;
        public override int InteractableId => PlacementId;

        // 회수 시야는 부착면 법선 쪽으로 목표를 올린다 — 천장 함정은 아래(방)로, 벽 함정은 벽 바깥으로. 월드 up 이면
        // 천장 함정의 목표점이 천장 위로 나가 회수 시야가 영영 막힌다(집주인이 자기 천장 함정을 못 걷는 결함, 2026-09-15).
        protected override Vector3 SightTargetNormal => transform.up;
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
            ArmingRemainingState = _armingRemaining;
        }

        // 내가 예약한 실물 — 기반 클래스의 등록부에서 찾아 우리 종류만 걸러낸다(419).
        //
        // 예전엔 이 클래스가 같은 목록을 따로 들었다. 419 가 모든 홀드를 담는 등록부를 기반에
        // 두면서 둘이 됐고, 목록을 둘 두면 둘이 <b>다른 답</b>을 할 수 있다 — 등록 시점이
        // 한 쪽만 어긋나면 그렇다. 「씬의 설치된 함정 전부」는 여전히 PlacedTrapsFeed 가 답한다.
        public static new NetworkPlacedTrapAuthority FindHeldBy(NetworkRunner runner, PlayerRef holder) =>
            NetworkHoldAuthorityBase.FindHeldBy(runner, holder) as NetworkPlacedTrapAuthority;

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            PlacedTrapsFeed.Remove(gameObject.scene.handle, PlacementId);
            base.Despawned(runner, hasState);
        }

        // 목록 갱신(모든 피어, 매 프레임). 은닉 규칙을 그대로 적용한다 — 도둑 피어에서 준비된 미발동 함정은 목록에 없다
        // (PlacedTrapConcealmentView 와 같은 조건). 설치자·다른 집주인은 늘 본다.
        public override void Render()
        {
            if (PlacementId == 0 || Runner == null)
            {
                return;
            }
            int scene = gameObject.scene.handle;
            int localActor = ActorIds.From(Runner.LocalPlayer);
            bool localIsThief = Context != null && Context.TryGetRole(localActor, out PlayerRole role) && role == PlayerRole.Thief;
            if (IsArmed && !IsRevealed && localIsThief)
            {
                PlacedTrapsFeed.Remove(scene, PlacementId);
                return;
            }
            PlacedTrapState state = IsRevealed ? PlacedTrapState.Revealed : IsArmed ? PlacedTrapState.Armed : PlacedTrapState.Arming;
            float total = Context != null && Context.TrapCatalog.TryGet(Kind, out TrapDefinition definition) ? definition.ArmingSeconds : 0f;
            PlacedTrapsFeed.Set(scene, new PlacedTrapView(PlacementId, Kind, transform.position, transform.rotation, state,
                ArmingRemainingState, total, OwnerActorId != 0 && OwnerActorId == localActor));
        }

        // --- 회수 결과(TrapWorkFeed) ---

        protected override void OnHoldBeginDenied(PlayerRef requester, HoldDenyReason reason)
        {
            Context?.NotifyTrapWork(requester, TrapWorkKind.Retrieving, Kind, PlacementId, TrapWorkOutcome.Denied, reason, HoldCancelReason.None);
        }

        protected override void OnHoldCanceled(PlayerRef holder, HoldCancelReason reason)
        {
            Context?.NotifyTrapWork(holder, TrapWorkKind.Retrieving, Kind, PlacementId, TrapWorkOutcome.Canceled, HoldDenyReason.None, reason);
        }

        public override void FixedUpdateNetwork()
        {
            base.FixedUpdateNetwork(); // 회수 홀드 생명주기
            TickArming();
            TickPendingImpacts();
            TickPendingLaunchStuns();
            PruneInside();
        }

        // 발사 뒤 <b>천장 박치기</b> 감시(바운스 패드). Host 로컬 — 복제하지 않는다(한 번 걸면 끝인 예약이고,
        // Host 가 바뀌는 구성이 아니다). 대상이 사라졌으면(디스폰·탈출) 조용히 버리되 끈 충돌은 되살린다.
        //
        // 두 갈래다(사용자 확정 2026-09-17: "머리는 위층, 몸통은 아래").
        //  ① Player 가 매달리기(ILaunchHang)를 지원하면 — 머리가 천장에 가까워질 때 <b>그 타일과의 충돌을 끄고</b>
        //     눈이 위층 바닥 윗면을 넘어선 틱에 매달리기 + 행동 불가 + 자국. 머리만 위층에 내민 채 멈췄다가 중력으로
        //     떨어지고, 머리가 타일 아래로 내려오면 충돌을 되살린다. 위층 바닥은 그대로라 남이 떨어질 구멍이 아니다.
        //  ② 지원이 없으면 — 머리가 타일 아랫면에 닿는 순간 행동 불가 + 자국(천장 아래서 멈춘다).
        // 창이 지나도록 천장이 없으면(야외·뚫린 홀) 기절 없이 그냥 내려온다.
        //
        // 발사 틱 자신은 건너뛴다(StartTick + 1 부터) — 아직 바닥에 서 있는 머리 위를 재면 낮은 문틀을 천장으로 본다.
        private enum LaunchPhase { Rising, PokedThrough }

        private struct PendingLaunchStun
        {
            public PlayerRef Victim;
            public int StartTick;
            public int EndTick;
            public float Seconds;
            public float Damage;        // 천장에 닿는 순간의 피해 — 닿지 못하면 쓰이지 않는다
            public LaunchPhase Phase;
            public Collider Tile;       // ①에서 충돌을 끈 천장 타일
            public Collider[] Body;     // 그 타일과 충돌을 끈 아바타 콜라이더들
        }

        private readonly List<PendingLaunchStun> _pendingLaunchStuns = new List<PendingLaunchStun>();

        private const float CeilingContactMeters = 0.35f;    // ② 접촉 판정 — 캡슐 꼭대기에서 이만큼 안에 타일 아랫면
        private const float CeilingApproachMeters = 0.6f;    // ① 충돌을 끄기 시작하는 거리
        private const float HeadAboveFloorMeters = 0.25f;    // ① 캡슐 꼭대기가 위층 바닥 윗면을 이만큼 넘으면 매달린다
        private const float MarkBelowCeilingMeters = 0.3f;   // 자국 지점 — 타일 아랫면 아래 이만큼(각 피어가 위로 재어 타일을 찾는다)
        private const float RestoreGraceSeconds = 2f;        // 매달린 뒤 충돌 복구 한도(머리가 안 내려와도 이때 되살린다)
        private const float CeilingTileMaxSpan = 6f;

        private void TickPendingLaunchStuns()
        {
            if (!HasStateAuthority || _pendingLaunchStuns.Count == 0)
            {
                return;
            }
            for (int i = _pendingLaunchStuns.Count - 1; i >= 0; i--)
            {
                PendingLaunchStun pending = _pendingLaunchStuns[i];
                if (Runner.Tick <= pending.StartTick)
                {
                    continue;
                }
                if (Context == null || !TryGetVictim(pending.Victim, out NetworkObject avatar, out IDamageable damageable))
                {
                    SetCollision(in pending, true);
                    _pendingLaunchStuns.RemoveAt(i);   // 대상이 없다 — 기절 없음
                    continue;
                }
                Vector3 head = HeadOf(avatar);
                if (pending.Phase == LaunchPhase.PokedThrough)
                {
                    // 머리가 타일 아래로 내려왔거나 한도가 지났으면 충돌을 되살리고 끝.
                    if (pending.Tile == null || head.y < pending.Tile.bounds.min.y - 0.02f || Runner.Tick > pending.EndTick)
                    {
                        SetCollision(in pending, true);
                        Context.LaunchHang.End(ActorIds.From(pending.Victim));
                        _pendingLaunchStuns.RemoveAt(i);
                    }
                    continue;
                }
                // <b>못 움직이는 동안에는 창의 시계를 멈춘다</b>(사용자 결정 2026-09-18).
                //
                // 발사는 Player 가 「움직일 수 있을 때」만 소비한다 — 기절·수면·행동 불가 중이면 그 값이
                // 그대로 남아 있다가 깨어나는 순간 튀어 오른다. 그런데 이 창은 <b>발동 시각</b>부터 재고
                // 있어서, 기절이 창보다 길면 항목이 먼저 지워지고 뒤늦게 날아올라 천장을 박아도 기절도
                // 구멍도 안 생겼다. 발사가 언제 일어났는지를 우리가 알 방법은 없다 — 소비를 알려 주는
                // 계약이 없다. 그래서 거꾸로 <b>발사가 미뤄지는 만큼 창도 함께 미룬다.</b>
                //
                // 매달린 뒤(PokedThrough)에는 이 갈래를 타지 않는다. 그때는 우리가 건 행동 불가라
                // 여기서 멈추면 충돌을 되살릴 시각이 영영 오지 않는다.
                if (IsMovementBlocked(avatar))
                {
                    pending.StartTick++;
                    pending.EndTick++;
                    _pendingLaunchStuns[i] = pending;
                    continue;
                }
                if (Runner.Tick > pending.EndTick)
                {
                    SetCollision(in pending, true);
                    _pendingLaunchStuns.RemoveAt(i);   // 창이 지났다 — 천장 없음, 기절 없음
                    continue;
                }
                PhysicsScene physics = Runner.GetPhysicsScene();
                if (damageable is ILaunchHang hang)
                {
                    if (pending.Tile == null)
                    {
                        if (!BounceCeilingView.TryFindCeilingTile(physics, head, CeilingApproachMeters, CeilingTileMaxSpan, out Collider tile, out _))
                        {
                            continue;   // 아직 천장이 멀다
                        }
                        pending.Tile = tile;
                        pending.Body = BodyCollidersOf(avatar);
                        SetCollision(in pending, false);   // 머리가 타일을 뚫고 오르게
                        _pendingLaunchStuns[i] = pending;
                        continue;
                    }
                    if (head.y < pending.Tile.bounds.max.y + HeadAboveFloorMeters)
                    {
                        continue;   // 뚫는 중
                    }
                    hang.ApplyHang(pending.Seconds);
                    // 매달린 동안에는 넉백을 받지 않는다 — 옆으로 밀리면 머리가 위층 바닥을 가로지르고,
                    // 충돌을 되살릴 때 다른 타일과 겹쳐 튕겨 나온다(LaunchHangLedger 주석).
                    Context.LaunchHang.Begin(ActorIds.From(pending.Victim),
                        Context.MatchElapsedSeconds + pending.Seconds);
                    ApplyLaunchStun(pending.Victim, damageable, pending.Seconds, pending.Damage,
                        new Vector3(head.x, pending.Tile.bounds.min.y - MarkBelowCeilingMeters, head.z));
                    pending.Phase = LaunchPhase.PokedThrough;
                    pending.EndTick = Runner.Tick + Mathf.RoundToInt((pending.Seconds + RestoreGraceSeconds) * Runner.TickRate);
                    _pendingLaunchStuns[i] = pending;
                    continue;
                }
                // ② 매달리기 지원 없음 — 아랫면에 닿는 순간 기절.
                if (!BounceCeilingView.TryFindCeilingTile(physics, head, CeilingContactMeters, CeilingTileMaxSpan, out _, out _))
                {
                    continue;   // 아직 올라가는 중
                }
                _pendingLaunchStuns.RemoveAt(i);
                ApplyLaunchStun(pending.Victim, damageable, pending.Seconds, pending.Damage, head);
            }
        }

        // 행동 불가 + 진행 중 행위 취소 + 천장 자국. markPoint 는 타일 <b>아래</b>의 점이어야 한다(각 피어가 위로 재어 타일을 찾는다).
        private void ApplyLaunchStun(PlayerRef victim, IDamageable damageable, float seconds, float damage, Vector3 markPoint)
        {
            damageable.ApplyIncapacitation(IncapacitationKind.Disabled, seconds, DamageSourceKind.Trap);
            Context.IncapacitationCauses.NoteApplied(ActorIds.From(victim), IncapacitationKind.Disabled, IncapacitationCause.Trap);
            Context.HostCancelActorActions(victim,
                HoldReasonMapping.ToCancelReason(HoldDenyReason.ActorIncapacitated, IncapacitationKind.Disabled));
            // <b>박치기 피해는 여기에서만 난다.</b> 이 함수는 천장 접촉을 확인한 뒤에만 불리므로,
            // 위가 뚫려 있으면 도달하지 않는다 — 「천장이 없으면 피해도 없다」가 구조로 지켜진다.
            //
            // 넉백은 0 이다. 머리를 찧은 것이라 미는 방향이 없고, 공중에서 밀면 발사 포물선이 깨진다.
            // 0 피해는 보내지 않는다 — 체력이 0 인 대상에게 0 을 보내면 Player 계산기가 기절을
            // 새로 걸어 타이머가 되돌아간다(무기 경로가 같은 이유로 거른다).
            if (damage > 0f)
            {
                damageable.ApplyDamage(new DamageRequest(damage, markPoint, DamageSourceKind.Trap, 0f));
            }
            BounceCeilingView ceiling = GetComponent<BounceCeilingView>();
            if (ceiling != null)
            {
                ceiling.HostRecordHole(markPoint);
            }
        }

        // 지금 못 움직이는가 — 발사가 미뤄지는 조건과 같은 값이다(Player 의 이동 계산기가 같은 질문을 한다).
        // 조회 계약이 없는 아바타는 움직일 수 있는 것으로 본다 — 없는 판정 때문에 창을 무한정 늘리지 않는다.
        private static bool IsMovementBlocked(NetworkObject avatar)
        {
            IIncapacitationQuery query = avatar.GetComponent<IIncapacitationQuery>();
            return query != null
                && query.TryGetIncapacitation(out IncapacitationKind kind)
                && HealthRules.BlocksMovement(kind);
        }

        // 캡슐 꼭대기(머리 끝) — 콜라이더가 없으면 발밑 + 2m.
        // x·z 는 눈(카메라)이 있으면 눈 자리 — 자국이 "내가 본 바로 위"에 나게. 카메라는 프리팹 자식이라 모든 피어에 같은
        // 오프셋으로 있고(꺼져 있어도 위치는 따라온다), 없으면 아바타 중심. 아바타 중심은 눈보다 0.25m 뒤라 자국이 살짝 뒤에 났다.
        private static Vector3 HeadOf(NetworkObject avatar)
        {
            Collider body = avatar.GetComponent<Collider>();
            float top = body != null ? body.bounds.max.y : avatar.transform.position.y + 2f;
            Camera eye = avatar.GetComponentInChildren<Camera>(true);
            Vector3 anchor = eye != null ? eye.transform.position : avatar.transform.position;
            return new Vector3(anchor.x, top, anchor.z);
        }

        // 아바타의 실체 콜라이더들(트리거 제외) — 천장 타일과 충돌을 끄고 켤 대상.
        private static Collider[] BodyCollidersOf(NetworkObject avatar)
        {
            Collider[] all = avatar.GetComponentsInChildren<Collider>(false);
            var kept = new List<Collider>(all.Length);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && !all[i].isTrigger)
                {
                    kept.Add(all[i]);
                }
            }
            return kept.ToArray();
        }

        private static void SetCollision(in PendingLaunchStun pending, bool enabled)
        {
            if (pending.Tile == null || pending.Body == null)
            {
                return;
            }
            for (int i = 0; i < pending.Body.Length; i++)
            {
                if (pending.Body[i] != null)
                {
                    Physics.IgnoreCollision(pending.Body[i], pending.Tile, !enabled);
                }
            }
        }

        // 나간 것이 확정된 배우를 걷어낸다 — 안 지우면 사전이 판이 끝날 때까지 자란다.
        private void PruneInside()
        {
            if (!HasStateAuthority || _lastSeenInside.Count == 0)
            {
                return;
            }
            _leaving.Clear();
            foreach (KeyValuePair<PlayerRef, InsideMark> entry in _lastSeenInside)
            {
                InsideMark mark = entry.Value;
                if (mark.Left > mark.Seen && Runner.Tick - mark.Left > InsideGraceTicks)
                {
                    _leaving.Add(entry.Key);
                }
            }
            for (int i = 0; i < _leaving.Count; i++)
            {
                _lastSeenInside.Remove(_leaving[i]);
            }
        }

        // 이탈 보고 — 콜라이더 하나가 빠졌다. 배우를 바로 지우지 않는다(몸에 콜라이더가 여럿이다).
        private void OnTriggerExit(Collider other)
        {
            if (!HasStateAuthority || _lastSeenInside.Count == 0)
            {
                return;
            }
            NetworkObject left = other.GetComponentInParent<NetworkObject>();
            if (left == null || left.InputAuthority == PlayerRef.None)
            {
                return;
            }
            if (!_lastSeenInside.TryGetValue(left.InputAuthority, out InsideMark mark))
            {
                return;
            }
            mark.Left = Runner.Tick;
            _lastSeenInside[left.InputAuthority] = mark;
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
            ArmingRemainingState = _armingRemaining > 0f ? _armingRemaining : 0f;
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
            HostReportOverlap(overlapped.InputAuthority);
        }

        private bool IsInside(PlayerRef victim)
        {
            if (!_lastSeenInside.TryGetValue(victim, out InsideMark mark))
            {
                return false;
            }
            // 나갔다는 보고가 더 최근이고, 그 뒤로 유예가 지났으면 나간 것이다.
            return mark.Seen >= mark.Left || Runner.Tick - mark.Left <= InsideGraceTicks;
        }

        public void HostReportOverlap(PlayerRef victim)
        {
            if (!HasStateAuthority || Context == null || !IsArmed)
            {
                return;
            }
            // 이 배우에게 처음인가 — 그것이 곧 국면이다. 뒤 국면이 없는 함정이면 규칙이
            // NoLingeringPhase로 거른다(예전에는 여기서 카탈로그를 뒤져 불리언을 봤다).
            bool lingering = IsInside(victim);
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
            _lastSeenInside.TryGetValue(victim, out InsideMark mark);
            mark.Seen = Runner.Tick;
            if (mark.Left == 0) { mark.Left = int.MinValue; }
            _lastSeenInside[victim] = mark;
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
            // 계산은 코어(TrapKnockbackGeometry)가 한다 — 여기서는 트랜스폼에서 실측값만 읽는다.
            // 설치면 법선은 로컬 위쪽이다: 설치 자세가 그렇게 맞춘다(TrapSiteProbe.SurfaceRotation).
            CharacterController controller = victim.GetComponent<CharacterController>();
            return TrapKnockbackGeometry.ResolveOrigin(
                origin,
                victim.position,
                controller != null ? controller.velocity : Vector3.zero,
                victim.forward,
                transform.position,
                transform.up);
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
                // 무엇에 당했는지 적어 둔다 — 개인 상태 표시가 읽는다(-452). 종류(Disabled)만으로는
                // 테이저와 구분되지 않는다.
                Context.IncapacitationCauses.NoteApplied(ActorIds.From(victim), effect.IncapacitationOnTrigger, IncapacitationCause.Trap);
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
            // <b>착탄 시각에 속박을 다시 본다</b> — 「케이블타이에 묶인 도둑은 추가 피해, 넉백, 테이저건
            // 행동 불가, 마취총 수면 효과에 면역이다」.
            //
            // 발동 판정이 이미 같은 검사를 하지만 그것은 <b>밟은 시각</b>의 사실이다. 명중이 늦는 함정은
            // 자루가 공중에 떠 있는 동안 몇 틱이 지나고, 그 사이에 묶이면 발동 때 자유였던 사람에게 피해와
            // 넉백이 그대로 들어갔다. 면역은 맞는 순간의 사실이어야 한다.
            //
            // 발동 자체를 되돌리지는 않는다 — 소모·경보는 밟은 순간에 이미 일어난 일이다. 여기서 막는 것은
            // 충격 축(피해·넉백·발사)뿐이고, 그것이 곧 원문이 면역이라 적은 목록이다.
            if (Context != null && Context.Restraints.IsRestrained(ActorIds.From(victim)))
            {
                return;
            }
            // 피해·넉백 축. 둘 다 0이면 요청을 보내지 않는다 — 체력이 0인 대상에게 0 피해를 보내면
            // Player 계산기가 기절을 새로 걸어 타이머가 되돌아간다. 넉백 세기는 Player가 초기 속도로
            // 읽으므로 정의의 거리(m)를 여기서 속도로 바꿔 보낸다(계수는 컨텍스트, 감쇠 설정의 사본).
            if (effect.Damage > 0f || effect.KnockbackDistanceMeters > 0f)
            {
                // <b>천장에 매달린 동안에는 주먹 기계만 민다</b>(사용자 결정 2026-09-18).
                //
                // 원래는 매달린 동안 넉백을 통째로 막았다 — 옆으로 밀리면 머리가 위층 바닥을 가로지르고,
                // 충돌을 되살릴 때 다른 타일과 겹쳐 튀었기 때문이다(LaunchHangLedger 주석).
                //
                // 그런데 주먹 기계에 밀려 옆 칸으로 연쇄되는 것이 바운스 패드의 그림이 됐다. 그래서
                // 주먹 기계 하나만 연다. 방망이·다른 함정까지 열면 매달린 사람이 사방으로 튀어
                // 감당이 안 된다 — 여는 문은 하나면 충분하다.
                //
                // ⚠️ 아직 <b>매달림 자체가 일어나지 않는다.</b> ILaunchHang 구현체가 없어 지금은 천장
                // 아랫면에서 멈추는 갈래로 돈다(Player 요청 문서 참고). 그것이 붙기 전까지 이 갈래는
                // 켜지지 않으므로, 여기서는 결정만 코드에 적어 둔다.
                bool hanging = Context.LaunchHang.IsHanging(ActorIds.From(victim), Context.MatchElapsedSeconds);
                bool pushesHanging = Kind == TrapKind.Punch;
                float knockbackPower = hanging && !pushesHanging
                    ? 0f
                    : effect.KnockbackDistanceMeters * Context.KnockbackSpeedPerMeter;
                // 원점을 어디에 두느냐가 곧 미는 방향이고, 그것은 정의가 고른다.
                // 바나나(VictimMotion)는 피해자 뒤쪽이다 — 함정 중심을 쓰면 감지 반경 가장자리에서
                // 터질 때 피해자가 다가온 쪽에 있어 왔던 길로 되밀린다. "밟고 앞으로 미끄러진다"가
                // 맞다(사용자 확정 2026-09-04). 벽에 붙은 종류는 SurfaceNormal 을 쓴다.
                // 준비 시간에는 피해만 0 으로 보낸다 — 무기와 같은 규칙이다(팀 요청 2026-09-18).
                // 원문 "준비 시간에는 양측의 공격과 피해 판정을 비활성화한다" 중 <b>피해 판정 쪽</b>을
                // 지키는 자리다. 넉백·둔화·기절은 그대로 간다 — 밟아 보는 것이 연습의 전부라,
                // 아무 일도 안 일어나면 발동을 연 뜻이 없다. 체력만 지킨다.
                float damage = Context.MatchElapsedSeconds < 0f ? 0f : effect.Damage;
                damageable.ApplyDamage(new DamageRequest(
                    damage,
                    ResolveKnockbackOrigin(avatar.transform, effect.KnockbackOrigin),
                    DamageSourceKind.Trap,
                    knockbackPower));
            }
            // 발사 축(바운스 패드) — 수직 초기 속도를 Player 에 넘긴다(넉백과 다른 통로: 넉백은 지수 감쇠라 포물선이
            // 안 나온다). 기절·수면·행동 불가 중이면 Player 가 버린다. 행동 불가는 지금 걸지 않고 정점 시각에 건다 —
            // 같은 틱에 걸면 Player 가 "행동 불가 중 발사"로 보고 버린다(TrapEffect.LaunchStunWindowSeconds 주석).
            if (effect.Launches)
            {
                damageable.ApplyLaunch(effect.LaunchUpwardSpeed);
                if (effect.LaunchStunSeconds > 0f && effect.LaunchStunWindowSeconds > 0f)
                {
                    _pendingLaunchStuns.Add(new PendingLaunchStun
                    {
                        Victim = victim,
                        StartTick = Runner.Tick,
                        EndTick = Runner.Tick + Mathf.Max(1, Mathf.RoundToInt(effect.LaunchStunWindowSeconds * Runner.TickRate)),
                        Seconds = effect.LaunchStunSeconds,
                        // 박치기 피해는 여기에 실어 둔다 — 접촉은 몇 틱 뒤에 일어나고 그때는
                        // 정의(effect)를 다시 읽지 않는다.
                        Damage = effect.LaunchStunDamage,
                    });
                }
            }
            // 맞은 것도 진행 중이던 행위를 끊는다. 상태 축이 이미 끊었으면 여기서는 잡을
            // 홀드가 남아 있지 않아 아무 일도 일어나지 않는다 — 다만 명중이 늦는 함정에서는
            // 떨어지는 동안 새로 시작한 행위가 있을 수 있어 여기서도 물어야 한다.
            HoldCancelReason cancel = HoldCancelReason.None;
            if (effect.KnockbackDistanceMeters > 0f || effect.Launches)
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
                // 회수 성공의 기준 = 장부 삭제·보유 수량 복귀(코어) 까지 끝난 시점. 실물은 곧 사라진다.
                Context?.NotifyTrapWork(Holder, TrapWorkKind.Retrieving, Kind, PlacementId, TrapWorkOutcome.Completed,
                    HoldDenyReason.None, HoldCancelReason.None);
                Runner.Despawn(Object);
            }
            else
            {
                Context?.NotifyTrapWork(Holder, TrapWorkKind.Retrieving, Kind, PlacementId, TrapWorkOutcome.Canceled,
                    HoldDenyReason.None, HoldCancelReason.EligibilityLost);
            }
        }
    }
}
