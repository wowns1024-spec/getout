using System.Collections.Generic;
using Fusion;
using Fusion.Addons.KCC;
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

        // 발동음 — 종류마다 프리팹에 하나(바나나 미끄러짐, 블록 밟는 소리 등). 비워 두면 소리 없이 지나간다.
        // 피해자 쪽 「당했다」 소리는 Player 층이 따로 낸다 — 이것은 함정 자리에서 나는 함정 자신의 소리다.
        [SerializeField] private AudioClip _triggerClip;
        private int _seenTriggerCount;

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

        // 바운스 패드가 같은 사람을 다시 쏘기까지의 유예(초) — 비행 약 3초 + 여유 1초.
        private const float BounceVictimGraceSeconds = 4f;
        private readonly Dictionary<PlayerRef, int> _bounceLastTrigger = new Dictionary<PlayerRef, int>();

        // <b>한 번 매달린 사람은 같은 기계에 한 대만 맞는다.</b>
        //
        // 주먹 기계의 땅 위 규칙은 「나갔다 들어와야 다시 맞는다」다 — 체류 중에는 뒤 국면이 없어
        // 규칙이 거른다(정의의 주석). 그 규칙이 <b>매달린 머리에서는 지켜지지 않는다.</b> 매달린 몸은
        // 완전히 정지해 유니티가 겹침 콜백을 보내지 않고, 대신 매 틱 물리 질의로 훑는데(TickStationaryOverlap)
        // 그 질의가 <b>한두 틱만 놓치면</b> 체류 유예(2틱)가 끊겨 다음 보고가 새 발동이 된다. 재무장은
        // 0.9초뿐이라 매달림(1.2초) 안에 이미 열려 있다 — 그래서 한 대에 팔이 두 번 나갔다
        // (사용자 지적 2026-09-21 "주먹질이 2번이 나가네").
        //
        // 놓치는 이유는 구멍이 뚫린 뒤 그 자리에 잔해 널빤지 실물이 수십 개 서기 때문이기도 하다
        // (버퍼 32개가 잘린다). 버퍼도 키웠지만, 근본은 <b>한 번의 비행은 한 사건</b>이라는 것이다.
        // 이 기계가 이미 때린 사람은 <b>그 비행이 끝날 때까지</b> 다시 세지 않는다. 매달림만 보면
        // 모자랐다 — 매달림이 끝난 뒤 구멍으로 떨어지는 길이 이 기계 앞을 다시 지나가서 한 방을 더
        // 맞았다(사용자 실기 2026-09-21 "50 에서 주먹 두 방 맞고 15"). 그래서 장부의 <b>비행 창</b>을
        // 함께 본다. 연쇄는 <b>다른</b> 기계가 잇는다(밀기 권한이 같은 뜻이다 — 한 번에 한 대만 민다).
        private const float PunchHangOnceSeconds = 3f;
        private readonly Dictionary<PlayerRef, int> _punchLastTrigger = new Dictionary<PlayerRef, int>();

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
        // <b>마지막 발동의 뒤 국면이 끝날 시각</b>(본게임 경과 초, 음수면 대기 없음).
        //
        // 사용 한도로 사라지는 함정이 그 자리에서 즉시 디스폰되면 <b>제 연출을 끊는다</b> —
        // 밀가루는 구름(15초)이 이 오브젝트의 자식이라 세 번째로 터뜨린 사람만 시야가 안 가려지고,
        // 바운스는 아직 날고 있는 사람의 천장 처리가 주인을 잃는다. 장부에서는 이미 지워졌으므로
        // (TrapGone) 기다리는 동안 다시 터지지는 않는다 — 연출만 마치고 사라지는 시체다.
        private float _despawnAtMatchSeconds = -1f;
        // 마지막 발동 뒤 최소한 남는 시간 — 그 발동의 TriggerCount 가 클라이언트에 닿을 만큼(발동음).
        private const float LastTriggerReplicateSeconds = 0.5f;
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

        // <b>회수 거리도 설치와 같은 눈 기준으로 잰다</b>(실측 2026-09-20).
        // 발밑 기준이면 1층 천장(4.44m)에 붙인 밀가루가 4.32m 로 잡혀 유효 거리 4m 를 넘겼다 —
        // 눈에서 조준해 후보로 고른 함정이 「너무 멀다」로 거부되는 구간이 생긴다. 설치는 이미 눈에서 잰다.
        protected override bool MeasureDistanceFromEye => true;

        // <b>집는 자리가 따로 있으면 그 자리로 재다</b>(사용자 실기 2026-09-22: 테라스 소품 사이의 바닥붕괴가
        // 프롬프트는 뜨는데 회수가 시작되지 않았다 — 소품 없는 바닥에서는 됐다).
        //
        // 바닥붕괴는 뿌리(밟은 타일 중심)의 감지 구를 재우고 구멍 위에 발자국 상자(TrapPickupVolume)를
        // 따로 두어 조준은 그 상자에 맞는다. 그런데 시야·거리는 뿌리로 쟀다 — 상자는 눈앞인데 뿌리는
        // 1~2m 옆이라 그 사이 소품에 시야 레이가 막혀 NoLineOfSight 로 거부됐다. 조준한 자리와 판정하는
        // 자리를 같게 한다. 상자는 설치 뒤 뷰가 만들므로 매번 찾되, 한 번 찾으면 붙잡아 둔다.
        protected override Vector3 SightTargetPosition
        {
            get
            {
                if (_pickupVolume == null)
                {
                    _pickupVolume = GetComponentInChildren<TrapPickupVolume>();
                }
                if (_pickupVolume == null)
                {
                    return transform.position;
                }
                Collider volume = _pickupVolume.GetComponent<Collider>();
                return volume != null ? volume.bounds.center : _pickupVolume.transform.position;
            }
        }
        private TrapPickupVolume _pickupVolume;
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
            // <b>매달려 있던 사람을 두고 사라지면 안 된다.</b> 통과 플래그는 복제 상태고 끄는 주체는
            // 이 감시뿐이라, 회수·소멸로 함정이 먼저 사라지면 그 사람은 <b>영원히 천장을 통과한다</b>
            // — 바닥을 뚫고 떨어지거나 함정을 지나치는 몸이 된다(누수 점검 2026-09-21).
            for (int i = 0; i < _pendingLaunchStuns.Count; i++)
            {
                PendingLaunchStun pending = _pendingLaunchStuns[i];
                SetCollision(in pending, true);
                if (hasState && runner != null && runner.TryGetPlayerObject(pending.Victim, out NetworkObject avatar))
                {
                    SetCeilingPassing(avatar, false);
                }
                Context?.LaunchHang.End(ActorIds.From(pending.Victim));
            }
            _pendingLaunchStuns.Clear();
            // PlacementId 는 복제 상태다 — 세션 종료(hasState 거짓)에는 못 읽는다. 그때는 러너 씬이 통째로 죽으니 목록도 같이 간다.
            if (hasState)
            {
                PlacedTrapsFeed.Remove(gameObject.scene.handle, PlacementId);
            }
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
            PlayTriggerSoundOnRise();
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

        // 발동음(모든 피어). 발동은 Host 만 세므로(HostReportOverlap) 거기서 울리면 Host 에서만 들린다 —
        // 연출 뷰들처럼 복제된 TriggerCount 가 <b>오른 것만</b> 센다. 한 프레임 옛 값으로 흔들려 1 → 0 → 1 을
        // 오가도 다시 울리지 않는다(PunchMachineView 주석). 한 프레임에 둘이 올라도 한 번만 운다.
        private void PlayTriggerSoundOnRise()
        {
            int count = TriggerCount;
            if (count <= _seenTriggerCount)
            {
                return;
            }
            _seenTriggerCount = count;
            if (_triggerClip != null && LocalSfx.TryGet(gameObject.scene.handle, out ISfxPlayer sfx))
            {
                sfx.Play3D(_triggerClip, transform.position);
            }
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
            TickDeferredDespawn();
            TickPendingLaunchStuns();
            TickStationaryOverlap();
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
            public Collider Tile;       // ①에서 충돌을 끈 천장 타일(지금 머리가 지나는 칸)
            public Collider[] Body;     // 충돌을 끈 아바타 콜라이더들
            public List<Collider> Ignored;  // 매달린 동안 충돌을 끈 천장 것들 — 타일과 구멍 테두리 널빤지
            public Vector3 LastHole;    // 마지막으로 뚫은 자리 — 이만큼 옆으로 밀리면 다음 칸을 뚫는다
            public float GroundHeadY;   // 밟은 순간의 머리 높이 — 이보다 올라오면 실제로 떠오른 것이다
            public bool Launched;       // 떠오른 것을 관측했나 — 그 틱부터 창을 세고 행동 불가를 건다
            public float TriggerStun;   // 떠오른 순간에 걸 행동 불가(초)
            public Vector3[] Path;      // 미리 계산한 밀림 길(칸 중심들). null = 아직 안 맞았다
            public int PathIndex;       // 지금 향하는 칸
            public float PushTakenAt;   // 마지막으로 소비한 밀기 시각
            public int HangStartTick;   // 매달림이 시작된 틱 — 박힌 그림을 한 박자 보여 준 뒤에 민다
        }

        private readonly List<PendingLaunchStun> _pendingLaunchStuns = new List<PendingLaunchStun>();

        private const float CeilingContactMeters = 0.35f;    // ② 접촉 판정 — 캡슐 꼭대기에서 이만큼 안에 타일 아랫면
        private const float CeilingApproachMeters = 0.6f;    // ① 충돌을 끄기 시작하는 거리
        // ① 캡슐 꼭대기가 위층 바닥 윗면을 이만큼 넘으면 매달린다.
        //
        // <b>눈높이에서 역산한 값이다.</b> 카메라는 캡슐 꼭대기보다 0.80m 아래에 있어서(실측), 0.25 로는
        // 매달린 순간 눈이 바닥 윗면보다 0.32m 아래에 머문다 — 도둑 화면에는 위층이 아니라 천장 높이에서
        // 내려다본 아래층이 보였다(2026-09-20 실측 사진). 눈이 바닥면을 넘으려면 꼭대기가 0.80m 이상
        // 나와야 하고, 한 틱 더 오르는 몫(약 0.4m)을 감안해도 눈이 바닥에 붙는 선이 이 값이다.
        private const float HeadAboveFloorMeters = 1.2f;
        private const float MarkBelowCeilingMeters = 0.3f;   // 자국 지점 — 타일 아랫면 아래 이만큼(각 피어가 위로 재어 타일을 찾는다)
        private const float RestoreGraceSeconds = 2f;        // 매달린 뒤 충돌 복구 한도(머리가 안 내려와도 이때 되살린다)
        private const float CeilingTileMaxSpan = 6f;
        // 패드 자리에서 위로 이만큼 안의 천장을 그 패드의 짝으로 삼는다(층고보다 넉넉히).
        private const float PairedCeilingReach = 8f;
        // 떠오른 뒤 천장을 찾는 창(초) — 정의의 LaunchStunWindowSeconds 를 대신한다(그 값은 밟은 시각 기준이었다).
        private const float LaunchWatchSeconds = 3f;
        // 밟고 이만큼 안에 떠오르지 않으면 버린다.
        private const float LaunchWaitSeconds = 3f;
        // 콤보(-466) — 매달린 머리가 이만큼 옆으로 밀리면 그 칸 천장도 뚫고 매달림을 갱신한다.
        // 타일이 2m 격자이므로 한 칸의 절반보다 조금 더 — 칸을 넘어선 것이 확실해지는 선이다.
        private const float ComboOpenStepMeters = 1.2f;
        // 머리 주변 이 반경의 천장 것들과 충돌을 끈다. 끄는 대상이 타일 하나뿐이면 옆 칸 타일과
        // 구멍 테두리 널빤지(바닥 면 위 0.2m 까지 서 있다)에 걸려 옆으로 못 넘어간다.
        // 주먹 넉백이 41 m/s(6m x 6.91)라 한 틱에 0.7m 를 간다 — 반경 1.8 이면 빠른 미끄러짐이
        // 갱신을 앞질러 도착 칸의 테두리 널빤지를 스치고 방향이 꺾였다(실측 2026-09-21).
        // 네 틱 몫(약 2.8m)을 덮는다. 끄는 대상은 슬래브 높이 띠의 천장 것들뿐이라 벽·난간은 그대로다.
        private const float CeilingIgnoreRadius = 3f;
        // (남겨 둔 값) 매달린 사람의 넉백 배율 — 지금은 쓰지 않는다. 길 길이와 함정 정의값 중 짧은
        // 쪽을 그대로 보내므로(평소 세기), 다시 약하게 만들 필요가 생기면 여기서 곱한다.
        private const float HangingPunchPowerScale = 1f;
        // 먼저 민 기계가 권한을 쥐는 시간(초). 이 시간이 지나면 다음 기계가 이어받아 연쇄가 계속된다.
        private const float HangingPushLockSeconds = 0.5f;
        // 매달림이 끝난 뒤 구멍으로 내려오기를 기다리는 안전판(초). 이때까지 안 내려오면 되살린다.
        private const float FallThroughGraceSeconds = 3f;
        // 미리 계산하는 길의 최대 칸 수(사용자 결정 2026-09-21 "최대 4칸").
        private const int ComboPathMaxCells = 4;
        // <b>박히고 나서 민다.</b> 매달린 직후 이 시간 동안은 밀기를 미룬다 — 박히는 순간과 밀림이
        // 겹치면 「폭 박혔다」가 읽히기 전에 끌려가 지저분했다(사용자 결정 2026-09-21 "박히고 밀게
        // 하면 좀 깔끔하려나"). 주먹이 그 사이에 쳐도 기록은 장부에 남아 있어 밀림은 사라지지 않는다.
        //
        // 세는 기준은 <b>박히는 순간</b>이다. 주먹이 그보다 늦게 치면 기다리지 않고 맞는 즉시 민다 —
        // 늦는 것은 「박힘과 거의 동시에 맞은」 경우뿐이고, 그때 벌어지는 간격이 이 값이다. 0.3초는
        // 주먹 팔이 닿는 시각(팔 나가고 0.16초)보다 한참 뒤라 「맞고 나중에 밀린다」로 보였다 —
        // 0.2초면 박힘도 보이고 간격도 거의 안 느껴진다(사용자 결정 2026-09-21).
        private const float ComboSettleSeconds = 0.2f;
        // 칸 중심에 이만큼 들어오면 그 칸을 뚫는다. 미끄러지는 중에 지나가므로 여유를 준다.
        private const float ComboPathArriveMeters = 0.6f;
        // 천장 주변 물리 질의용 버퍼. <b>32 개로는 잘린다</b> — 구멍 한 칸마다 테두리 널빤지 실물이
        // 스무 개 가까이 서고(BounceCeilingView.SpawnPlankColliders) 칸이 이어지면 그만큼 늘어난다.
        // 잘리면 사람 몸이 결과에 안 들어와 「멈춘 몸 훑기」가 사람을 놓치고(발동이 두 번 나갔다),
        // 충돌 끄기도 널빤지를 놓쳐 밀려 나가다 걸린다.
        private static readonly Collider[] CeilingScratch = new Collider[256];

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
                    SetCollision(in pending, true);   // 대상이 없으니 복제 플래그는 그 아바타와 함께 사라졌다
                    _pendingLaunchStuns.RemoveAt(i);   // 대상이 없다 — 기절 없음
                    continue;
                }
                Vector3 head = HeadOf(avatar);
                if (pending.Phase == LaunchPhase.PokedThrough)
                {
                    // 머리가 타일 아래로 내려왔거나 한도가 지났으면 충돌을 되살리고 끝.
                    // <b>머리가 천장 아래로 내려온 뒤에 충돌을 되살린다.</b>
                    //
                    // 한도(EndTick)만 보고 되살리면, 밀려 나가 <b>멀쩡한 칸 위</b>에 있을 때 바닥이 되살아나
                    // 그 자리에 <b>올라선다</b> — "쳐맞으면 2층으로 올라가서 순간이동한 느낌"이 그것이다
                    // (2026-09-21). 매달림이 끝나면 떨어지는 것이 규칙이니, 내려올 때까지는 끈 채로 둔다.
                    // 한도는 안전판으로만 남긴다(그때까지 안 내려오면 무언가 걸린 것이다).
                    // <b>매달린 칸이 꺼졌으면 놓아준다.</b> 위층 바닥에 깔린 바닥붕괴가 그 타일을 끌 수
                    // 있다(FloorCollapseView 는 콜라이더를 끈다). 꺼진 콜라이더의 bounds 는 <b>크기 0</b>
                    // 이어서(실측 2026-09-21) 그것으로 재는 모든 것이 쓰레기값이 된다 — 통과 밴드가
                    // 한 점으로 줄고, 구멍 자리·미는 길·내려왔는지 판정이 다 틀어진다. 천장이 없어진
                    // 것이니 매달림도 끝이다: 충돌을 되살리고 떨어지게 둔다.
                    if (pending.Tile != null && !pending.Tile.enabled)
                    {
                        SetCeilingPassing(avatar, false);
                        SetCollision(in pending, true);
                        Context.LaunchHang.End(ActorIds.From(pending.Victim));
                        _pendingLaunchStuns.RemoveAt(i);
                        continue;
                    }
                    bool descended = pending.Tile == null || head.y < pending.Tile.bounds.min.y - 0.02f;
                    bool safetyOver = Runner.Tick > pending.EndTick + Mathf.RoundToInt(FallThroughGraceSeconds * Runner.TickRate);
                    if (descended || safetyOver)
                    {
                        SetCeilingPassing(avatar, false);
                        SetCollision(in pending, true);
                        Context.LaunchHang.End(ActorIds.From(pending.Victim));
                        _pendingLaunchStuns.RemoveAt(i);
                        continue;
                    }
                    // 아직 매달려 있다 — 밀려 다니는 동안 천장 것들과 함정 몸통의 충돌을 계속 끈다.
                    RefreshCeilingIgnores(ref pending, head);
                    IgnoreTrapBodiesNear(ref pending, avatar, head);
                    TickComboPath(ref pending, avatar, damageable, head);
                    _pendingLaunchStuns[i] = pending;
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
                // <b>떠오른 것을 관측한 뒤부터 창을 센다</b>(2026-09-20 실측으로 갈아 낸 자리).
                //
                // 예전에는 밟은 시각부터 셌고 「못 움직이는 동안은 창도 미룬다」로 보정했다. 그런데 발사는
                // 밟은 틱과 같은 틱에 일어나지 않는다 — 밟는 즉시 행동 불가를 걸도록 바뀌자 그 보정이
                // 영원한 정지가 됐고, 걷어내자 창이 발사보다 먼저 닫혀 <b>충돌 끄기가 아예 안 걸렸다</b>
                // (캡슐이 슬래브에 박히고 천장이 부서진 모습으로 바뀌지도 않았다).
                //
                // 추측을 그만두고 사실을 본다 — 머리가 밟은 자리보다 0.4m 올라온 틱이 곧 발사 시각이다.
                // 그 틱부터 창을 세고 행동 불가도 그때 건다(뜨는 동안 조작을 막는다는 뜻은 그대로다).
                if (!pending.Launched)
                {
                    if (head.y > pending.GroundHeadY + 0.4f)
                    {
                        pending.Launched = true;
                        pending.StartTick = Runner.Tick;
                        // <b>함정 몸통은 떠오르는 그 틱부터 끈다.</b> 예전에는 천장을 찾은 뒤에야 껐는데
                        // (머리와 천장 사이 0.6m), 주먹 기계가 낮은 벽에 붙어 있으면 그 전에 이미 막혔다
                        // — "주먹 콜라이더 때문에 올라가지도 못한다"(2026-09-21).
                        pending.Body = BodyCollidersOf(avatar);
                        pending.Ignored = new List<Collider>();
                        IgnoreTrapBodiesNear(ref pending, avatar, head);
                        SetCeilingPassing(avatar, true);   // 밟는 순간부터 켜져 있다 — 재확인
                        pending.EndTick = Runner.Tick + Mathf.Max(1, Mathf.RoundToInt(LaunchWatchSeconds * Runner.TickRate));
                        if (pending.TriggerStun > 0f
                            && Context.AcceptsStatus(ActorIds.From(pending.Victim), IncapacitationKind.Disabled))
                        {
                            damageable.ApplyIncapacitation(IncapacitationKind.Disabled, pending.TriggerStun, DamageSourceKind.Trap);
                            Context.IncapacitationCauses.NoteApplied(ActorIds.From(pending.Victim),
                                IncapacitationKind.Disabled, IncapacitationCause.Trap);
                        }
                        _pendingLaunchStuns[i] = pending;
                    }
                    else if (Runner.Tick - pending.StartTick > Mathf.RoundToInt(LaunchWaitSeconds * Runner.TickRate))
                    {
                        SetCeilingPassing(avatar, false);   // 안 떠올랐으니 통과도 접는다
                        SetCollision(in pending, true);
                        _pendingLaunchStuns.RemoveAt(i);
                    }
                    continue;
                }
                if (Runner.Tick > pending.EndTick)
                {
                    SetCeilingPassing(avatar, false);
                    SetCollision(in pending, true);
                    _pendingLaunchStuns.RemoveAt(i);
                    continue;
                }
                PhysicsScene physics = Runner.GetPhysicsScene();
                if (damageable is ILaunchHang hang)
                {
                    // 꺼진 칸은 없는 칸으로 본다 — 오르는 도중에 위층 바닥이 붕괴하면 그 타일이 꺼진다.
                    if (pending.Tile == null || !pending.Tile.enabled)
                    {
                        // 머리 위를 재서 찾는다(원래 방식으로 되돌림 2026-09-21). 패드 위 칸을 미리
                        // 짝지어 쓰게 해 봤더니 접근 판정이 흔들려 <b>아예 안 뚫리는</b> 경우가 났다.
                        // 구멍 자리는 이미 패드 기준으로 찍으므로 정렬은 그대로 유지된다.
                        if (!BounceCeilingView.TryFindCeilingTile(physics, head, CeilingApproachMeters,
                                CeilingTileMaxSpan, out Collider tile, out _))
                        {
                            // 타일은 없는데 머리가 천장 물건(램프·샹들리에)에 닿았다 — 박치기로 끝. 기절·피해는 주고
                            // 구멍·매달림은 없다(사용자 확정 2026-09-22). 통과 플래그는 밟는 순간 켜 두었으니 여기서 접는다.
                            if (TryFindCeilingPropContact(physics, head, out Vector3 bump))
                            {
                                SetCeilingPassing(avatar, false);
                                SetCollision(in pending, true);
                                _pendingLaunchStuns.RemoveAt(i);
                                ApplyLaunchStun(pending.Victim, damageable, pending.Seconds, pending.Damage, bump);
                                continue;
                            }
                            continue;   // 짝이 없거나(야외·뚫린 홀) 아직 멀다
                        }
                        pending.Tile = tile;
                        if (pending.Body == null)
                        {
                            pending.Body = BodyCollidersOf(avatar);
                        }
                        if (pending.Ignored == null)
                        {
                            pending.Ignored = new List<Collider>();
                        }
                        SetCollisionWith(in pending, tile, false);   // 머리가 타일을 뚫고 오르게
                        pending.Ignored.Add(tile);
                        SetPassBand(avatar, tile);   // 피어들이 통과시킬 높이를 이 슬래브로 좁힌다
                        IgnoreTrapBodiesNear(ref pending, avatar, head);
                        // <b>오르는 동안에도 머리 주변을 계속 훑는다.</b> 타일 하나만 끄면 캡슐(반지름 0.5m)이
                        // 타일 경계나 옆 칸 모서리에 걸려 튕기고, 구멍에 반쯤 걸친 자세로 멈춘다. 주변까지
                        // 끄면 몸이 제 자리 그대로 구멍으로 박힌다(사용자 요청 2026-09-20).
                        RefreshCeilingIgnores(ref pending, head);
                        _pendingLaunchStuns[i] = pending;
                        continue;
                    }
                    RefreshCeilingIgnores(ref pending, head);
                    IgnoreTrapBodiesNear(ref pending, avatar, head);
                    if (head.y < pending.Tile.bounds.max.y + HeadAboveFloorMeters)
                    {
                        _pendingLaunchStuns[i] = pending;
                        continue;   // 뚫는 중
                    }
                    // <b>기준 칸을 먼저 정하고, 그 칸 한가운데로 박는다.</b>
                    //
                    // 뚫고 오를 때까지는 <b>머리 위</b>를 재서 칸을 찾는다 — 몸이 어디에 있든 뚫리기
                    // 시작해야 하기 때문이다. 그런데 그 칸은 몸이 칸 경계에 걸쳐 있으면 <b>옆 칸</b>일
                    // 수 있다. 그래서 매달리는 순간 기준을 <b>패드 위 칸</b>으로 갈아 준다 — 찍는
                    // 자리·미는 길·통과 밴드가 한 칸을 보게 되어 「이 패드는 이 구멍과 짝」이 된다.
                    // 뚫는 판정에는 손대지 않으므로 안 뚫리는 병(2026-09-21 되돌림)은 돌아오지 않는다.
                    if (BounceCeilingView.TryFindCeilingTile(physics,
                            new Vector3(transform.position.x,
                                pending.Tile.bounds.min.y - MarkBelowCeilingMeters, transform.position.z),
                            MarkBelowCeilingMeters * 2f, CeilingTileMaxSpan, out Collider padCell, out _)
                        && padCell != null
                        // <b>짝은 붙어 있을 때만.</b> 달리다 밟으면 수평 속도가 남아 있어서, 머리가
                        // 천장에 닿을 때는 이미 패드에서 몇 미터 비껴 있을 수 있다. 그때 패드 칸을
                        // 기준으로 삼으면 <b>그만큼을 되끌어 당기는 순간이동</b>이 된다 — 짝을 지은
                        // 뜻이 「같은 자리」인데 오히려 자리를 옮기는 꼴이다. 몸이 그 칸을 벗어났으면
                        // <b>실제로 뚫은 칸</b>이 기준이다(구멍도 거기 뚫린다).
                        && WithinCell(avatar.transform.position, padCell))
                    {
                        pending.Tile = padCell;
                        SetPassBand(avatar, padCell);
                    }
                    // <b>칸 한가운데로 박는다</b>(사용자 결정 2026-09-21 "그냥 딱 중앙으로 박게 하고").
                    //
                    // 패드 자리로 옮기던 것을 되돌린다. 패드는 칸 가장자리에 깔려 있을 수 있어서 그
                    // 자리에 매달리면 구멍(2m) 안이긴 해도 테두리에 반쯤 걸친 그림이 된다. 칸 중심이면
                    // 언제나 구멍 한가운데고, 미는 길도 칸 중심에서 칸 중심으로 이어져 <b>한 칸이 정확히
                    // 한 걸음</b>이 된다. 모서리로 튕기던 병은 옮긴 자리에서 충돌 무시를 <b>다시 훑는</b>
                    // 것으로 막는다(바로 아래) — 그것이 없어서 한 번 되돌렸던 것이다.
                    //
                    // 옮기는 방법은 Player 가 낙하 복귀에서 쓰는 것과 같다: 컨트롤러를 끄고 네트워크
                    // 트랜스폼으로 순간이동한 뒤 되살린다(그냥 대입하면 보간이 되돌린다). 높이는
                    // 건드리지 않는다 — 뚫고 오르는 중의 높이가 곧 매달릴 높이다.
                    SnapToCellCenter(avatar, pending.Tile);
                    // 스냅이 컨트롤러를 껐다 켜서 되돌아간 무시 짝을 장부대로 다시 끈다(ReapplyIgnores 주석).
                    // 천장 통과 목록(릴레이)도 같은 이유로 다시 끈다.
                    ReapplyIgnores(in pending);
                    InteractionInputRelay snappedRelay = avatar.GetComponent<InteractionInputRelay>();
                    if (snappedRelay != null)
                    {
                        snappedRelay.ReapplyCeilingPassIgnores();
                    }
                    // <b>옮긴 뒤에 다시 훑는다.</b> 스냅 전 자리에서 끈 것만으로는 새 자리의 테두리·주먹
                    // 몸통이 살아 있어 그것들에 밀려 모서리로 나갔다("가운데로 박힐 때도 주먹 콜라이더를
                    // 무시하게 해야겠다").
                    Vector3 snapped = new Vector3(avatar.transform.position.x, head.y, avatar.transform.position.z);
                    RefreshCeilingIgnores(ref pending, snapped);
                    IgnoreTrapBodiesNear(ref pending, avatar, snapped);
                    hang.ApplyHang(pending.Seconds);
                    // <b>찍는 자리·박히는 자리·길의 기준이 모두 칸 한가운데</b>다. 하나라도 다른 기준을
                    // 쓰면 「첫 칸의 나갈 변을 열어라」가 옆 칸으로 가서 아무 변도 안 열린다(사용자 지적
                    // 2026-09-21 "맞는 순간 나갈 변이 안 뚫린다").
                    pending.LastHole = HoleMarkOf(pending.Tile);
                    // 매달린 동안에는 넉백을 받지 않는다 — 옆으로 밀리면 머리가 위층 바닥을 가로지르고,
                    // 충돌을 되살릴 때 다른 타일과 겹쳐 튕겨 나온다(LaunchHangLedger 주석).
                    Context.LaunchHang.Begin(ActorIds.From(pending.Victim),
                        Context.MatchElapsedSeconds + pending.Seconds);
                    // <b>첫 구멍은 패드 기준으로 뚫는다</b>(사용자 지적 2026-09-20 "구멍 생기는 게 안 맞는다").
                    //
                    // 머리 기준이면 몸이 칸 경계를 넘어 서 있을 때 <b>옆 칸</b>이 열려 패드와 어긋나 보인다
                    // (구멍은 타일 격자 2m 로 확장되므로 한 칸이 곧 최대 어긋남이다). 밟은 자리 위 칸이
                    // 열리는 것이 사람이 기대하는 그림이고, 몸은 주변 충돌을 함께 꺼 두어 그대로 통과한다.
                    // <b>기절은 매달림보다 짧으면 안 된다.</b> 매달린 채 조작이 돌아오면 제 발로 걸어
                    // 나간다(사용자 지적 2026-09-21 "천장 박히고 움직여진다"). 떠오를 때 건 값(TriggerStun)과
                    // 매달림 길이 중 <b>긴 쪽</b>으로 다시 건다 — 같은 종류로 다시 걸면 시간만 늘어난다.
                    ApplyLaunchStun(pending.Victim, damageable, Mathf.Max(pending.Seconds, pending.TriggerStun),
                        pending.Damage, HoleMarkOf(pending.Tile));
                    pending.HangStartTick = Runner.Tick;
                    pending.Phase = LaunchPhase.PokedThrough;
                    pending.EndTick = Runner.Tick + Mathf.RoundToInt((pending.Seconds + RestoreGraceSeconds) * Runner.TickRate);
                    _pendingLaunchStuns[i] = pending;
                    continue;
                }
                // ② 매달리기 지원 없음 — 아랫면에 닿는 순간 기절.
                // 접촉만은 천장 물건(램프·샹들리에)도 받는다 — 머리를 찧으면 기절·피해는 그대로다. 구멍·매달림은
                // 타일이 있을 때만 생기므로(접근 단계·HostRecordHole 은 기본 답을 쓴다) 물건에는 박치기로 끝난다.
                if (!BounceCeilingView.TryFindCeilingTile(physics, head, CeilingContactMeters, CeilingTileMaxSpan, out _, out _,
                        acceptCeilingProps: true))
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
            // 기절보다 낮은 단계는 체력 층이 버리므로 원인·취소도 같이 건너뛴다(Context.AcceptsStatus 주석).
            if (Context.AcceptsStatus(ActorIds.From(victim), IncapacitationKind.Disabled))
            {
                damageable.ApplyIncapacitation(IncapacitationKind.Disabled, seconds, DamageSourceKind.Trap);
                // 원인은 「바운스 천장 박치기」다 — Kind 로 적는다. 여기 오는 종류는 Bounce 하나뿐이지만
                // 값을 손으로 쓰지 않는 쪽이 대응표를 한 자리(TrapCauseMapping)로 지킨다.
                Context.IncapacitationCauses.NoteApplied(ActorIds.From(victim), IncapacitationKind.Disabled,
                    TrapCauseMapping.CauseOf(Kind));
                Context.HostCancelActorActions(victim,
                    HoldReasonMapping.ToCancelReason(HoldDenyReason.ActorIncapacitated, IncapacitationKind.Disabled));
            }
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
        // 머리 지점 — <b>x·z 는 몸 중심, y 는 캡슐 꼭대기</b>다.
        //
        // 예전에는 x·z 를 카메라에서 따왔다. 카메라는 아바타 앞으로 0.25m 나가 있어서(프리팹 실측)
        // 뚫리는 구멍이 그만큼 앞으로 밀렸고, 구멍은 타일 격자(2m)로 확장되므로 경계 근처에서는
        // <b>옆 칸이 뚫렸다</b> — "위에서 박살나는 구멍이 밑의 패드와 안 맞는다"가 그것이다(2026-09-20).
        // 몸이 뚫고 오르는 것이니 기준도 몸 중심이어야 한다.
        // <b>밀림은 미리 계산한 길로만 간다 — 옮기는 것은 Player 다.</b>
        //
        // 주먹이 장부에 적어 둔 방향을 읽어, 그 방향으로 <b>갈 수 있는 칸만</b> 최대 네 칸까지 모은다.
        // 칸마다 ① 같은 높이의 천장 타일이 있는가 ② 머리 높이로 가로막는 것이 없는가 를 검증하므로
        // 벽을 뚫거나 엉뚱한 방향으로 새지 않는다.
        //
        // <b>움직이는 방법은 다른 함정과 같다</b>(사용자 지적 2026-09-21 "바나나는 어떻게 처리했는지
        // 봐라, 왜 텔레포트지?"). 아바타를 우리가 옮기지 않는다 — 넉백을 <b>한 번</b> 보내고 Player 가
        // 제 컨트롤러로 미끄러진다. 거리를 속도로 바꾸는 계수는 컨텍스트가 들고 있다
        // (KnockbackSpeedPerMeter, 감쇠 설정의 사본) — 길 길이를 그대로 넘기면 그만큼 가서 멈춘다.
        private void TickComboPath(ref PendingLaunchStun pending, NetworkObject avatar, IDamageable damageable,
            Vector3 head)
        {
            if (Context == null || pending.Tile == null)
            {
                return;
            }
            int actorId = ActorIds.From(pending.Victim);
            bool settled = pending.HangStartTick != 0
                && Runner.Tick - pending.HangStartTick >= Mathf.RoundToInt(ComboSettleSeconds * Runner.TickRate);
            if (settled && Context.LaunchHang.TryTakePush(actorId, pending.PushTakenAt, out Vector3 dir, out float at,
                    out float pushMeters))
            {
                pending.PushTakenAt = at;
                pending.Path = BuildComboPath(pending.Tile, dir, head.y);
                pending.PathIndex = 0;
                if (pending.Path.Length == 0 && pushMeters > 0.1f)
                {
                    // <b>갈 수 있는 칸이 없으면 평소처럼 민다.</b> 길 검증이 막혔다고 아무 일도 안 나면
                    // 「촤악 밀리지도 않는다」가 된다 — 그때는 물리에 맡긴다(벽에 부딪혀 멈추는 것도
                    // 그림이 된다). 검증은 구멍을 뚫을 칸을 고르는 데 쓰는 것이고, 밀림 자체를 막는
                    // 장치가 아니다(사용자 지적 2026-09-21).
                    Vector3 fallbackOrigin = avatar.transform.position - dir.normalized;
                    damageable.ApplyDamage(new DamageRequest(0f, fallbackOrigin, DamageSourceKind.Trap,
                        pushMeters * Context.KnockbackSpeedPerMeter));
                }
                if (pending.Path.Length > 0)
                {
                    // <b>첫 칸의 나갈 쪽을 그 자리에서 연다.</b> 도착할 때 열면 늦다 — 밀려 나가는
                    // 동안 첫 구멍은 사방이 막힌 채로 보였다(사용자 지적 2026-09-21 "처음은 왜 4군데
                    // 다 있는 거지"). 맞은 순간 나갈 길이 뚫려 있어야 밀린 방향이 그림으로 읽힌다.
                    BounceCeilingView firstView = GetComponent<BounceCeilingView>();
                    if (firstView != null)
                    {
                        Vector3 firstStep = pending.Path[0] - avatar.transform.position;
                        firstStep.y = 0f;
                        firstView.HostRecordHole(pending.LastHole, BounceCeilingView.WallBitOf(firstStep));
                    }
                    // 길 길이만큼 한 번 민다. 방향은 「피해자 자리에서 길 방향만큼 물러선 점」을 원점으로
                    // 주는 것으로 표현한다 — 벽 법선 넉백과 같은 문법이다(TrapKnockbackGeometry).
                    Vector3 last = pending.Path[pending.Path.Length - 1];
                    Vector3 flat = new Vector3(last.x - avatar.transform.position.x, 0f,
                        last.z - avatar.transform.position.z);
                    // <b>평소 그 함정이 미는 세기로 민다.</b> 매달렸다고 약하게 밀지 않는다 — 다만
                    // 갈 수 있는 길보다 멀리 보내지는 않는다(벽 앞 칸에서 멈추게). 둘 중 짧은 쪽이다.
                    float meters = pushMeters > 0.1f ? Mathf.Min(flat.magnitude, pushMeters) : flat.magnitude;
                    if (meters > 0.1f)
                    {
                        Vector3 origin = avatar.transform.position - flat.normalized;
                        damageable.ApplyDamage(new DamageRequest(0f, origin, DamageSourceKind.Trap,
                            meters * Context.KnockbackSpeedPerMeter));
                    }
                }
            }
            if (pending.Path == null || pending.PathIndex >= pending.Path.Length)
            {
                return;
            }
            // 이제는 <b>지켜보기만</b> 한다 — 칸에 들어서면 그 칸을 뚫고 매달림·기절을 갱신한다.
            Vector3 target = pending.Path[pending.PathIndex];
            Vector3 now = avatar.transform.position;
            if (Vector2.Distance(new Vector2(now.x, now.z), new Vector2(target.x, target.z))
                <= ComboPathArriveMeters)
            {
                OpenChainCell(ref pending, avatar, damageable, target, head);
                pending.PathIndex++;
            }
        }

        // 갈 수 있는 칸만 모은다. 첫 칸부터 막히면 빈 길(길이 0)을 돌려준다 — 그 자리에서 멈춘다.
        private Vector3[] BuildComboPath(Collider startTile, Vector3 flatDirection, float headY)
        {
            flatDirection.y = 0f;
            if (flatDirection.sqrMagnitude < 0.0001f)
            {
                return new Vector3[0];
            }
            Vector3 dir = flatDirection.normalized;
            // 격자에 맞춰 축 하나로 정렬한다 — 타일은 언제나 축 정렬이고, 대각선으로 밀면 칸이 어긋난다.
            dir = Mathf.Abs(dir.x) >= Mathf.Abs(dir.z)
                ? new Vector3(Mathf.Sign(dir.x), 0f, 0f)
                : new Vector3(0f, 0f, Mathf.Sign(dir.z));
            Bounds start = startTile.bounds;
            float stepX = Mathf.Max(0.5f, start.size.x);
            float stepZ = Mathf.Max(0.5f, start.size.z);
            float step = Mathf.Abs(dir.x) > 0f ? stepX : stepZ;
            PhysicsScene physics = Runner.GetPhysicsScene();
            var cells = new List<Vector3>();
            Vector3 cursor = new Vector3(start.center.x, start.center.y, start.center.z);
            for (int i = 0; i < ComboPathMaxCells; i++)
            {
                Vector3 next = cursor + dir * step;
                // ① 그 자리에 같은 높이의 천장이 있는가 — 아래에서 위로 재어 본다.
                if (!BounceCeilingView.TryFindCeilingTile(physics,
                        new Vector3(next.x, start.min.y - 0.25f, next.z), 0.6f, CeilingTileMaxSpan,
                        out Collider nextTile, out _)
                    || Mathf.Abs(nextTile.bounds.max.y - start.max.y) > 0.2f)
                {
                    break;
                }
                // ② 머리 높이로 가로막는 것이 없는가 — 벽·난간이면 여기서 끝난다.
                Vector3 from = new Vector3(cursor.x, headY - 0.2f, cursor.z);
                Vector3 to = new Vector3(next.x, headY - 0.2f, next.z);
                if (physics.Raycast(from, (to - from).normalized, out RaycastHit block, step, ~0,
                        QueryTriggerInteraction.Ignore)
                    && block.collider != null
                    && block.collider.GetComponentInParent<NetworkPlacedTrapAuthority>() == null
                    && Mathf.Abs(block.normal.y) < 0.5f)
                {
                    break;
                }
                cells.Add(new Vector3(nextTile.bounds.center.x, nextTile.bounds.center.y, nextTile.bounds.center.z));
                cursor = next;
            }
            return cells.ToArray();
        }

        // 길 위의 칸에 닿았다 — 그 칸을 뚫고 매달림·기절을 갱신한다.
        private void OpenChainCell(ref PendingLaunchStun pending, NetworkObject avatar, IDamageable damageable,
            Vector3 cellCenter, Vector3 head)
        {
            BounceCeilingView ceiling = GetComponent<BounceCeilingView>();
            Vector3 mark = new Vector3(cellCenter.x, pending.Tile.bounds.min.y - MarkBelowCeilingMeters, cellCenter.z);
            if (ceiling != null)
            {
                Vector3 moved = mark - pending.LastHole;
                moved.y = 0f;
                // <b>반 칸도 안 갔으면 넘어간 것이 아니다.</b> 같은 칸에 「나간 쪽」과 그 반대쪽을
                // 함께 찍으면 한 칸의 좌우가 같이 뚫린다(사용자 지적 2026-09-21).
                float halfCell = Mathf.Max(pending.Tile.bounds.size.x, pending.Tile.bounds.size.z) * 0.5f;
                if (moved.magnitude >= halfCell)
                {
                    byte wentOut = BounceCeilingView.WallBitOf(moved);
                    ceiling.HostRecordHole(pending.LastHole, wentOut);                          // 지나온 칸의 나간 쪽
                    ceiling.HostRecordHole(mark, BounceCeilingView.OppositeWall(wentOut));      // 도착 칸의 들어온 쪽
                }
            }
            pending.LastHole = mark;
            if (damageable is ILaunchHang chained)
            {
                chained.ApplyHang(pending.Seconds);
                if (Context.AcceptsStatus(ActorIds.From(pending.Victim), IncapacitationKind.Disabled))
                {
                    damageable.ApplyIncapacitation(IncapacitationKind.Disabled,
                        Mathf.Max(pending.Seconds, pending.TriggerStun), DamageSourceKind.Trap);
                }
                Context.LaunchHang.Begin(ActorIds.From(pending.Victim),
                    Context.MatchElapsedSeconds + pending.Seconds);
                pending.EndTick = Runner.Tick
                    + Mathf.RoundToInt((pending.Seconds + RestoreGraceSeconds) * Runner.TickRate);
            }
            // 기준 타일을 지금 칸으로 갈아 준다 — 종료 판정이 이 칸의 아랫면을 본다.
            if (BounceCeilingView.TryFindCeilingTile(Runner.GetPhysicsScene(),
                    new Vector3(cellCenter.x, pending.Tile.bounds.min.y - 0.1f, cellCenter.z),
                    CeilingApproachMeters, CeilingTileMaxSpan, out Collider nowTile, out _)
                && nowTile != null)
            {
                pending.Tile = nowTile;
                SetPassBand(avatar, nowTile);
            }
        }


        // 매달리는 자리를 칸 한가운데로 옮긴다. x·z 만 옮기고 높이는 그대로 둔다.
        // 몸이 그 칸 위에 있나 — 칸 반지름에 여유를 조금 더한 범위로 본다(발이 칸에 걸친 것도 안으로).
        private const float CellHoldSlackMeters = 0.5f;

        private static bool WithinCell(Vector3 at, Collider cell)
        {
            Bounds b = cell.bounds;
            return Mathf.Abs(at.x - b.center.x) <= b.extents.x + CellHoldSlackMeters
                && Mathf.Abs(at.z - b.center.z) <= b.extents.z + CellHoldSlackMeters;
        }

        // 구멍을 찍을 자리 — <b>칸 한가운데</b>에서 타일 아랫면 아래로 조금 내린 점.
        // (각 피어가 이 점에서 위로 재어 타일을 찾으므로 아랫면보다 아래여야 한다.)
        private static Vector3 HoleMarkOf(Collider cell)
        {
            Bounds b = cell.bounds;
            return new Vector3(b.center.x, b.min.y - MarkBelowCeilingMeters, b.center.z);
        }

        private static void SnapToCellCenter(NetworkObject avatar, Collider cell)
        {
            if (avatar == null || cell == null)
            {
                return;
            }
            Vector3 now = avatar.transform.position;
            Vector3 target = new Vector3(cell.bounds.center.x, now.y, cell.bounds.center.z);
            // KCC 아바타(feat/kcc-trial) — 순간이동은 KCC 가 제 복제 상태·보간까지 함께 옮긴다. 껐다 켤 컨트롤러가 없다.
            KCC kcc = avatar.GetComponent<KCC>();
            if (kcc != null)
            {
                kcc.SetPosition(target, true);
                return;
            }
            CharacterController controller = avatar.GetComponent<CharacterController>();
            NetworkTransform networkTransform = avatar.GetComponent<NetworkTransform>();
            bool wasEnabled = controller != null && controller.enabled;
            if (controller != null)
            {
                controller.enabled = false;
            }
            if (networkTransform != null)
            {
                networkTransform.Teleport(target);
            }
            else
            {
                avatar.transform.position = target;
            }
            if (controller != null && wasEnabled)
            {
                controller.enabled = true;
            }
        }

        // 천장 통과 사실을 그 아바타의 릴레이에 적는다(복제 상태). 적용은 피어마다 스스로 한다.
        private static void SetCeilingPassing(NetworkObject avatar, bool passing)
        {
            if (avatar == null)
            {
                return;
            }
            InteractionInputRelay relay = avatar.GetComponent<InteractionInputRelay>();
            if (relay != null)
            {
                relay.CeilingPassing = passing;
                if (!passing)
                {
                    relay.PassBandMinY = 0f;
                    relay.PassBandMaxY = 0f;
                }
            }
        }

        // 통과시킬 높이 띠를 적는다 — 뚫는 슬래브 두께에 위아래 여유를 조금 준다.
        // 띠가 비어 있으면(0,0) 릴레이는 허리 위 전부를 후보로 보므로, 타일을 찾은 그 순간 채운다.
        // 머리 주변에 천장 물건(램프·샹들리에)이 닿아 있는가 — 중심선 한 줄로는 갓의 비스듬한 면을 놓친다
        // (경사면 법선이 아랫면 기준을 간신히 넘거나 못 넘는다). 접촉 반경 안의 겹침으로 잡는다.
        private static bool TryFindCeilingPropContact(PhysicsScene physics, Vector3 head, out Vector3 point)
        {
            int count = PhysicsBufferWatch.Check(physics.OverlapSphere(head, CeilingContactMeters, CeilingScratch, ~0,
                QueryTriggerInteraction.Ignore), 256, "머리 위 천장 물건 접촉");
            for (int i = 0; i < count; i++)
            {
                Collider found = CeilingScratch[i];
                if (!BounceCeilingView.IsCeilingProp(found))
                {
                    continue;
                }
                point = head;   // 오목 메시는 ClosestPoint 를 지원하지 않는다 — 머리 자리를 접촉점으로 쓴다
                return true;
            }
            point = head;
            return false;
        }

        private static void SetPassBand(NetworkObject avatar, Collider tile)
        {
            if (avatar == null || tile == null)
            {
                return;
            }
            InteractionInputRelay relay = avatar.GetComponent<InteractionInputRelay>();
            if (relay == null)
            {
                return;
            }
            relay.PassBandMinY = tile.bounds.min.y - 0.35f;
            relay.PassBandMaxY = tile.bounds.max.y + 0.7f;   // 테두리 널빤지(바닥 위 0.2m)까지 덮는다
        }

        // <b>이 패드가 뚫을 칸은 하나로 정해 둔다</b>(사용자 결정 2026-09-21 "짝을 지어 — 이 바운스
        // 패드는 여기 구멍이랑 맞닿는다").
        //
        // 예전에는 매달릴 때마다 <b>머리 위를 다시 재서</b> 칸을 찾았다. 그래서 몸이 조금 비껴 있으면
        // 옆 칸이 잡히고, 뚫는 자리와 가운데로 옮기는 자리가 판마다 흔들렸다. 패드 자리는 고정이니
        // 그 위 칸도 고정이어야 한다 — 처음 한 번 재고 그 결과를 계속 쓴다.
        private Collider _pairedCeiling;

        private Collider PairedCeiling()
        {
            if (_pairedCeiling != null)
            {
                return _pairedCeiling;
            }
            if (Runner == null)
            {
                return null;
            }
            if (BounceCeilingView.TryFindCeilingTile(Runner.GetPhysicsScene(),
                    transform.position + Vector3.up * 0.3f, PairedCeilingReach, CeilingTileMaxSpan,
                    out Collider tile, out _))
            {
                _pairedCeiling = tile;
            }
            return _pairedCeiling;
        }

        private static Vector3 HeadOf(NetworkObject avatar)
        {
            Collider body = avatar.GetComponentInChildren<Collider>();   // KCC 아바타는 몸 콜라이더가 자식(KCCCollider)이다
            float top = body != null ? body.bounds.max.y : avatar.transform.position.y + 2f;
            Vector3 anchor = avatar.transform.position;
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
            if (pending.Body == null)
            {
                return;
            }
            if (pending.Ignored != null)
            {
                for (int i = 0; i < pending.Ignored.Count; i++)
                {
                    SetCollisionWith(in pending, pending.Ignored[i], enabled);
                }
                if (enabled)
                {
                    pending.Ignored.Clear();
                }
                return;
            }
            SetCollisionWith(in pending, pending.Tile, enabled);
        }

        // 꺼진 콜라이더는 Physics.IgnoreCollision 만 건너뛴다 — 유니티는 꺼진 짝에 부르면 오류를 내고("Both colliders
        // need to be activated"), 어차피 꺼질 때 무시 짝도 함께 지운다. 매달린 사람의 타일을 바닥붕괴가 껐거나 회수·
        // 소멸로 이 함정이 먼저 사라질 때 그 자리로 들어온다.
        //
        // <b>KCC 무시 목록은 그 성질이 없다.</b> 콜라이더가 꺼져도 목록에 남고, 다시 켜지면 그대로 통과된다. 예전에는
        // 꺼진 콜라이더를 통째로 건너뛰어 지우지 못했다 — 매달린 천장 타일을 바닥붕괴가 껐다가 회수로 되살리면 호스트의
        // 그 사람만 바닥을 통과했다(감사 2026-09-28). 목록 정리는 켜짐 여부와 무관하게 먼저 한다.
        private static void SetCollisionWith(in PendingLaunchStun pending, Collider other, bool enabled)
        {
            if (other == null || pending.Body == null)
            {
                return;
            }
            // KCC 아바타(feat/kcc-trial) — KCC 는 제 질의로 움직여 Physics.IgnoreCollision 을 안 본다. 제 무시 목록에
            // 넣어야 천장 타일·널빤지·함정 몸통을 통과한다. 몸 콜라이더(KCCCollider)의 부모가 KCC 다.
            KCC kcc = pending.Body.Length > 0 && pending.Body[0] != null ? pending.Body[0].GetComponentInParent<KCC>() : null;
            if (kcc != null)
            {
                if (enabled)
                {
                    kcc.Data.Ignores.Remove(other);
                }
                else if (other.enabled && other.gameObject.activeInHierarchy)
                {
                    kcc.Data.Ignores.Add(kcc.Runner, other.GetComponentInParent<NetworkObject>(), other, true);
                }
            }
            if (!other.enabled || !other.gameObject.activeInHierarchy)
            {
                return;
            }
            for (int i = 0; i < pending.Body.Length; i++)
            {
                if (pending.Body[i] != null && pending.Body[i].enabled)
                {
                    Physics.IgnoreCollision(pending.Body[i], other, !enabled);
                }
            }
        }

        // 칸 중심 스냅(SnapToCellCenter)이 CharacterController 를 껐다 켜면 유니티는 그 콜라이더의 충돌 무시 짝을
        // 전부 되돌린다. 장부(pending.Ignored)는 그대로라 스냅 뒤 재훑기가 "이미 껐다"며 건너뛰고, 사람은 새 자리에서
        // 타일·널빤지에 다시 걸린다. 장부대로 한 번 더 끈다 — 같은 짝을 다시 끄는 것은 해가 없다.
        private static void ReapplyIgnores(in PendingLaunchStun pending)
        {
            if (pending.Body == null || pending.Ignored == null)
            {
                return;
            }
            for (int k = 0; k < pending.Ignored.Count; k++)
            {
                SetCollisionWith(in pending, pending.Ignored[k], false);
            }
        }

        // <b>머리 주변 천장 것들과 충돌을 끈다 — 매 틱 새로 훑는다.</b>
        //
        // 매달린 사람은 주먹 기계에 밀려 옆 칸으로 넘어간다(-466). 끈 대상이 처음 찾은 타일 하나뿐이면
        // 옆 칸 타일과 구멍 테두리 널빤지(위층 바닥 면 위 0.2m 까지 서 있다)에 걸려 그 자리에서 멈춘다.
        // 그래서 슬래브 높이 띠 안에서 머리 주변을 훑어 새로 만난 것마다 끈다. 사람 몸은 건드리지 않는다.
        // <b>뜨는 동안에는 함정 몸통도 통과한다</b>(사용자 지적 2026-09-21 "주먹 콜라이더 때문에
        // 올라가지도 못한다").
        //
        // 주먹 기계는 벽에서 0.7m 튀어나온 <b>단단한 상자</b>(Body)를 가진다. 패드가 그 아래·옆에 깔리면
        // 솟아오르는 캡슐이 그 상자에 막혀 천장까지 못 간다 — 콜라이더를 없앨 수는 없다(밀 때 필요한 실물이다).
        // 그래서 천장 것들과 같은 처방을 쓴다: 올라가는 그 사람에게만, 그 구간에만 충돌을 끈다.
        // 함정은 집의 구조물이 아니라 놓인 물건이라 뚫고 지나가도 그림이 깨지지 않는다.
        private void IgnoreTrapBodiesNear(ref PendingLaunchStun pending, NetworkObject avatar, Vector3 head)
        {
            if (pending.Body == null || pending.Ignored == null || avatar == null)
            {
                return;
            }
            Vector3 feet = avatar.transform.position;
            Vector3 center = new Vector3(head.x, (feet.y + head.y) * 0.5f + 1f, head.z);
            Vector3 half = new Vector3(1.2f, Mathf.Max(1.5f, (head.y - feet.y) * 0.5f + 1.5f), 1.2f);
            int count = PhysicsBufferWatch.Check(Runner.GetPhysicsScene().OverlapBox(center, half, CeilingScratch, Quaternion.identity, ~0,
                QueryTriggerInteraction.Ignore), 256, "매달림 주변 천장 훑기");
            for (int i = 0; i < count; i++)
            {
                Collider found = CeilingScratch[i];
                if (found == null || pending.Ignored.Contains(found))
                {
                    continue;
                }
                if (found.GetComponentInParent<NetworkPlacedTrapAuthority>() == null)
                {
                    continue;   // 함정 실물이 아니면 그대로 막는다 — 벽·난간은 살아 있어야 한다
                }
                SetCollisionWith(in pending, found, false);
                pending.Ignored.Add(found);
            }
        }

        private void RefreshCeilingIgnores(ref PendingLaunchStun pending, Vector3 head)
        {
            if (pending.Body == null || pending.Ignored == null || pending.Tile == null)
            {
                return;
            }
            Bounds tile = pending.Tile.bounds;
            Vector3 center = new Vector3(head.x, tile.center.y + 0.2f, head.z);
            Vector3 half = new Vector3(CeilingIgnoreRadius, tile.extents.y + 0.6f, CeilingIgnoreRadius);
            int count = PhysicsBufferWatch.Check(Runner.GetPhysicsScene().OverlapBox(center, half, CeilingScratch, Quaternion.identity, ~0,
                QueryTriggerInteraction.Ignore), 256, "매달림 주변 천장 훑기");
            for (int i = 0; i < count; i++)
            {
                Collider found = CeilingScratch[i];
                if (found == null || pending.Ignored.Contains(found))
                {
                    continue;
                }
                NetworkObject owner = found.GetComponentInParent<NetworkObject>();
                if (owner != null && owner.InputAuthority != PlayerRef.None)
                {
                    continue;   // 사람 몸 — 여기서 끌 대상이 아니다
                }
                SetCollisionWith(in pending, found, false);
                pending.Ignored.Add(found);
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
        }

        // <b>미뤄 둔 소멸</b> — 마지막 명중이 닿고, 뒤 국면(구름·비행)의 수명도 끝난 뒤에 사라진다.
        //
        // TickPendingImpacts 안에 두면 안 된다: 그쪽은 큐가 비면 곧바로 돌아가므로(위) 명중이
        // 없는 종류나 이미 다 닿은 뒤에는 이 검사가 <b>한 번도 돌지 않는다</b>.
        private void TickDeferredDespawn()
        {
            if (!HasStateAuthority || Object == null || !Object.IsValid)
            {
                return;
            }
            if (_pendingImpacts.Count > 0)
            {
                return;   // 아직 닿을 명중이 남았다
            }
            // <b>비행 중인 사람이 있으면 기다린다.</b> 마지막 발동(사용 한도)의 박치기까지 이 감시가
            // 끝내야 한다 — 재무장 3초만 기다리면 떠오르기(최대 3초)·상승(최대 3초)이 그보다 길어
            // 천장에 닿기 전에 사라지고, Despawned 가 감시를 걷으면서 박치기 피해·기절·천장 자국이
            // 전부 빠진다(사용자 지적 2026-09-22 "2번 박치기까지 진행되고 사라지게"). 감시는 천장
            // 접촉·시간 초과 어느 쪽으로든 스스로 비므로 영영 기다리지는 않는다 — 천장이 없는 자리도
            // 시간 초과로 비고 소멸이 이어진다(사용 횟수는 발동 시점에 장부가 이미 셌다).
            if (_pendingLaunchStuns.Count > 0)
            {
                return;
            }
            if (_despawnAtMatchSeconds >= 0f)
            {
                if (Context == null || Context.MatchElapsedSeconds < _despawnAtMatchSeconds)
                {
                    return;   // 뒤 국면이 아직 살아 있다
                }
                _despawnAtMatchSeconds = -1f;
                _despawnWhenImpactsLand = false;
                Runner.Despawn(Object);
                return;
            }
            if (_despawnWhenImpactsLand)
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

        // <b>살아 있는 설치 함정 명부.</b>
        //
        // 함정을 물리 질의로 찾으면 안 된다. <c>OverlapBox</c> 는 버퍼가 꽉 차면 <b>말없이 잘라내는데</b>,
        // 방 안은 바닥 타일·슬래브·소품이 빽빽해 64칸이 그것들로 먼저 찬다 — 실측(2026-09-20)
        // <c>hits=64 trapCols=0</c> 이 반복됐고, 우연히 62개만 걸린 순간에만 함정 4개가 보였다. 그래서
        // 같은 자리에 겹쳐 깔리기도 하고 멀쩡한 자리가 막히기도 했다. <b>운에 따라 갈렸다.</b>
        //
        // 버퍼를 키우는 것은 미봉이다(방이 더 빽빽해지면 다시 같은 일이 난다). 함정은 스스로 명부에
        // 이름을 올리면 되고, 그러면 <b>몇 개가 있든 전부</b> 정확히 보인다.
        //
        // 씬으로 가른다 — 멀티피어에서 러너마다 씬이 다르다(피드들과 같은 이유).
        private static readonly List<NetworkPlacedTrapAuthority> LiveTraps = new List<NetworkPlacedTrapAuthority>();

        public static IReadOnlyList<NetworkPlacedTrapAuthority> Live => LiveTraps;

        // Fusion 생명주기가 아니라 유니티 것을 쓴다 — 스폰 경로가 어떻든, 파괴가 어떻게 오든
        // 짝이 맞는다(Despawned 가 안 오는 경로에서도 명부에 유령이 남지 않는다).
        // <b>회수 조준 대상은 몸통 크기의 상자다 — 감지 구가 아니다.</b>
        //
        // 주먹 기계 말고는 프리팹에 회수 상자(TrapPickupVolume)가 없어서, 뿌리에 붙은 감지 트리거 구가 그대로 회수
        // 조준 대상이 됐다. 슬라임(반지름 1.38)·밀가루(1.15) 같은 큰 구는 함정 옆에 서기만 해도 시선이 통과해,
        // 천장의 밀가루를 겨눴는데 발밑 슬라임이 잡혔다(사용자 실기 2026-09-27). 스폰 때 렌더러 경계에 맞춘 트리거
        // 상자를 자식으로 만들어 두고, 조준 판정(InteractionInputRelay.CandidateOf)은 이 상자만 회수 대상으로 본다.
        // 바닥붕괴는 FloorCollapseView 가 발자국 상자에 같은 표식을 달므로 여기서는 만들지 않는다.
        private const float PickupVolumeMinMeters = 0.35f;

        public override void Spawned()
        {
            base.Spawned();
            EnsurePickupVolume();
            // 늦게 들어온 피어가 이미 지난 발동의 소리를 몰아서 듣지 않게 지금 값에서 시작한다.
            _seenTriggerCount = TriggerCount;
        }

        private void EnsurePickupVolume()
        {
            if (GetComponentInChildren<TrapPickupVolume>(true) != null || GetComponentInChildren<FloorCollapseView>(true) != null)
            {
                return;
            }
            Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
            bool any = false;
            Bounds bounds = new Bounds(transform.position, Vector3.zero);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null || renderers[i] is ParticleSystemRenderer)
                {
                    continue;
                }
                if (!any) { bounds = renderers[i].bounds; any = true; }
                else { bounds.Encapsulate(renderers[i].bounds); }
            }
            if (!any)
            {
                bounds = new Bounds(transform.position, Vector3.one * PickupVolumeMinMeters);
            }
            Vector3 size = Vector3.Max(bounds.size, Vector3.one * PickupVolumeMinMeters);
            var go = new GameObject("PickupVolume");
            go.layer = gameObject.layer;
            go.transform.SetParent(transform, false);
            go.transform.SetPositionAndRotation(bounds.center, Quaternion.identity);
            Vector3 scale = transform.lossyScale;
            go.transform.localScale = new Vector3(
                scale.x != 0f ? 1f / scale.x : 1f, scale.y != 0f ? 1f / scale.y : 1f, scale.z != 0f ? 1f / scale.z : 1f);
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;
            go.AddComponent<TrapPickupVolume>();
        }

        private void OnEnable()
        {
            if (!LiveTraps.Contains(this))
            {
                LiveTraps.Add(this);
            }
        }

        private void OnDisable()
        {
            LiveTraps.Remove(this);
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
            // <b>바닥붕괴는 최초 발동 한 번뿐이다.</b> "처음 걸릴 때는 데미지 주고, 이미 붕괴된 바닥은 그냥 바닥
            // 떨어지는 거니 데미지 안 주는 거"(사용자 확정 2026-09-21). 꺼진 뒤에도 구멍 위 발자국 상자
            // (FloorCollapseView.FitTriggerToHole)가 겹침을 계속 중계하고, 떨어지는 동안 들어옴·나감이 오가면
            // 매번 새 발동으로 읽혀 25 가 거듭 들어갔다(사용자 보고 2026-09-22 "떨어지는 내내 25"). 뿌리 구를
            // 재우는 것만으로는 부족했다 — 상자가 감지도 겸하기 때문이다. 한 번 터진 붕괴는 여기서 끝낸다.
            if (Kind == TrapKind.Collapse && TriggerCount > 0)
            {
                return;
            }
            // 감지 범위는 <b>원래대로</b> 트리거 겹침 그대로다(사용자 결정 2026-09-21 "고치기 전 초기로
            // 되돌려"). 중심부만 세는 갈래를 넣었더니 밟기가 너무 까다로웠다. 아래 재발동 유예는 남긴다 —
            // 그것이 없으면 착지 자리가 곧 판이라 영원히 못 움직이는 사람이 된다.
            // <b>비행 중에는 매달린 그 순간에만, 그리고 한 번만 때린다</b>(위 _punchLastTrigger 주석).
            // 땅 위에서는 손대지 않는다 — 서 있는 사람을 0.9초마다 때리지 않는 것은 규칙 층이 지킨다.
            if (Kind == TrapKind.Punch && Context != null)
            {
                int flyer = ActorIds.From(overlapped.InputAuthority);
                bool hanging = Context.LaunchHang.IsHanging(flyer, Context.MatchElapsedSeconds);
                bool inFlight = Context.LaunchHang.IsInFlight(flyer, Context.MatchElapsedSeconds);
                // <b>올라가는 중·떨어지는 중에는 안 때린다.</b>
                //
                // 이것이 「한 번만」의 핵심이다. 머리가 천장을 뚫기 <b>전에</b> 감지되면 그 명중은
                // 매달림 전이라 밀기 기록(NotePush)이 아니라 <b>평소 넉백</b>으로 나간다 — 공중에서
                // 받는 넉백은 거의 아무 일도 하지 않고, 그 한 대가 이 비행의 「한 대」를 써 버려서
                // 정작 매달린 순간에는 <b>한 번도 안 밀렸다</b>(실기 2026-09-21 "이번엔 전혀 안 밀린다").
                // 때릴 순간은 매달린 그때다. 낙하도 같은 이유로 막는다 — 이미 쓴 사건이다.
                if (inFlight && !hanging)
                {
                    return;
                }
                // 비행이 아니면 기록을 놓는다 — 땅에서 맞은 한 대가 <b>다음 비행</b>의 한 대를
                // 잡아먹지 않게(3초 창이 비행 사이로 새는 것을 막는다).
                if (!inFlight)
                {
                    _punchLastTrigger.Remove(overlapped.InputAuthority);
                }
                if (hanging
                    && _punchLastTrigger.TryGetValue(overlapped.InputAuthority, out int punchedAt)
                    && Runner.Tick - punchedAt < Mathf.RoundToInt(PunchHangOnceSeconds * Runner.TickRate))
                {
                    return;   // 이 비행에서는 이미 때렸다
                }
            }
            if (Kind == TrapKind.Bounce && Context != null)
            {
                // <b>같은 사람은 한 번 뜨고 내려온 뒤 잠시 쉰다</b>(실측 2026-09-20).
                //
                // 수평 이동이 없으니 착지 자리가 곧 판 중심이다. 재무장(3초)이 끝나는 순간 다시 밟혀
                // 밟는 즉시 걸리는 행동 불가가 이어지고, 결과는 <b>영원히 못 움직이는 사람</b>이었다.
                // 비행 시간(상승·매달림·낙하 약 3초)에 여유 1초를 더한 만큼은 같은 사람에게 안 걸린다.
                int grace = Mathf.RoundToInt(BounceVictimGraceSeconds * Runner.TickRate);
                if (_bounceLastTrigger.TryGetValue(overlapped.InputAuthority, out int last)
                    && Runner.Tick - last < grace)
                {
                    return;
                }
                _bounceLastTrigger[overlapped.InputAuthority] = Runner.Tick;
            }
            HostReportOverlap(overlapped.InputAuthority);
        }

        // <b>멈춘 몸은 트리거가 알려 주지 않는다 — 직접 잰다.</b>
        //
        // 매달린 사람은 수직 0, 수평 0 으로 <b>완전히 정지</b>한다. 그 상태의 겹침에는 유니티가
        // OnTriggerStay 를 계속 보내지 않아서, 주먹 기계가 눈앞에 뜬 머리를 <b>못 보고 지나쳤다</b>
        // (실기 2026-09-21 "안 밀려났다"). 이 파일 49행이 걱정해 둔 바로 그 성질이다.
        //
        // 그래서 주먹 기계만 매 틱 자기 트리거 상자를 물리 질의로 훑는다. 반복 명중은 기존 규칙이
        // 그대로 거른다 — 체류 집합(_lastSeenInside)과 재무장이 "나갔다 들어와야 다시 맞는다"를 지킨다.
        // 바닥·벽 함정 전체로 넓히지 않는다: 밟고 지나가는 종류는 움직이는 몸이라 콜백이 잘 온다.
        private void TickStationaryOverlap()
        {
            if (!HasStateAuthority || !IsArmed || Kind != TrapKind.Punch || Context == null)
            {
                return;
            }
            Collider[] mine = GetComponentsInChildren<Collider>(false);
            PhysicsScene physics = Runner.GetPhysicsScene();
            for (int i = 0; i < mine.Length; i++)
            {
                Collider zone = mine[i];
                if (zone == null || !zone.isTrigger)
                {
                    continue;   // 타격 구역은 트리거다. 몸통(실체)은 재지 않는다
                }
                Bounds b = zone.bounds;
                int count = PhysicsBufferWatch.Check(physics.OverlapBox(b.center, b.extents, CeilingScratch, Quaternion.identity, ~0,
                    QueryTriggerInteraction.Ignore), 256, "매달림 주변 천장 훑기");
                for (int h = 0; h < count; h++)
                {
                    Collider found = CeilingScratch[h];
                    if (found == null || found.transform.IsChildOf(transform))
                    {
                        continue;
                    }
                    HostHandleTriggerOverlap(found);
                }
            }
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
                if (Kind == TrapKind.Punch)
                {
                    _punchLastTrigger[victim] = Runner.Tick;   // 매달린 사람에게 두 번 나가지 않게
                }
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
            // <b>소멸은 장부가 정한다.</b> 소모형의 첫 발동이든 재사용형의 마지막 사용이든,
            // 규칙이 기록을 지웠으면(result.Removed) 실물도 따라 사라진다 — 어느 쪽인지 여기서
            // 다시 판단하지 않는다(사용 한도는 TrapDefinition.MaxActivations 주석).
            if (result.Phase == TrapPhase.Trigger && result.Removed)
            {
                // 뒤 국면의 수명만큼 기다렸다 사라진다(_despawnAtMatchSeconds 주석). 재무장 시간이
                // 곧 그 수명이다 — 밀가루는 구름 15초, 바운스는 비행 3초, 주먹은 팔 0.9초.
                float linger = Context != null && Context.TrapCatalog.TryGet(Kind, out TrapDefinition def)
                    ? def.RearmSeconds
                    : 0f;
                // 재무장이 없는 종류(블록·바나나·슬라임)도 잠깐은 남는다. 같은 틱에 사라지면 올린
                // TriggerCount 가 어느 피어의 Render 에도 닿지 못해 <b>마지막 발동의 소리가 빠진다</b>
                // (사용 한도 2 라 두 번 중 한 번이다). 장부에서는 이미 지워져 그동안 다시 터지지 않는다.
                linger = Mathf.Max(linger, LastTriggerReplicateSeconds);
                if (linger > 0f && Context != null)
                {
                    _despawnAtMatchSeconds = Context.MatchElapsedSeconds + linger;
                }
                // 비행 감시도 명중과 같이 기다린다(TickDeferredDespawn 주석) — 마지막 발동의 박치기가 빠지지 않게.
                if (_pendingImpacts.Count > 0 || _pendingLaunchStuns.Count > 0)
                {
                    _despawnWhenImpactsLand = true;
                }
                else if (_despawnAtMatchSeconds < 0f)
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
            KCC kcc = victim.GetComponent<KCC>();
            Vector3 velocity = controller != null ? controller.velocity : (kcc != null ? kcc.Data.RealVelocity : Vector3.zero);
            return TrapKnockbackGeometry.ResolveOrigin(
                origin,
                victim.position,
                velocity,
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
            // 기절보다 낮은 단계는 체력 층이 버리므로 원인·취소도 같이 건너뛴다(Context.AcceptsStatus 주석).
            if (effect.IncapacitationOnTrigger != IncapacitationKind.None
                && Context.AcceptsStatus(ActorIds.From(victim), effect.IncapacitationOnTrigger))
            {
                damageable.ApplyIncapacitation(effect.IncapacitationOnTrigger, effect.IncapacitationSeconds, DamageSourceKind.Trap);
                // 무엇에 당했는지 적어 둔다 — 개인 상태 표시가 읽는다(-452). 종류(Disabled)만으로는
                // 테이저와 구분되지 않고, 함정끼리도 갈리지 않는다. <b>어느 함정인지까지 적는다</b>
                // (사용자 요청 2026-09-21) — 이 자리가 Kind 를 아는 유일한 층이다.
                Context.IncapacitationCauses.NoteApplied(ActorIds.From(victim), effect.IncapacitationOnTrigger,
                    TrapCauseMapping.CauseOf(Kind));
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
                // <b>매달린 사람은 살짝만 민다</b> — 한 칸(타일 2m)씩 넘어가는 그림이 되도록.
                //
                // 땅에서 맞는 세기(6m 환산 = 41 m/s)를 그대로 쓰면 한 번에 3~6m 를 날아가 위층 벽·난간에
                // 부딪히며 사선으로 미끄러졌다 — 천장에 긴 자국이 남고 "옆 칸으로 밀린다"로 안 읽혔다
                // (실기 2026-09-21). 매달림은 공중이라 발로 버틸 것이 없으니 같은 세기일 이유도 없다.
                if (hanging && pushesHanging)
                {
                    // <b>매달린 사람은 넉백으로 밀지 않는다 — 길을 적어 준다.</b>
                    //
                    // 물리로 밀면 세기·감쇠·벽·여러 대의 합산이 전부 변수라 방향이 틀어지거나 안 밀렸다.
                    // 대신 「어느 쪽으로 맞았다」만 장부에 적고, 바운스 감시가 그 방향으로 <b>갈 수 있는
                    // 칸을 미리 검증해 길을 만든 뒤</b> 그 길로 부드럽게 옮긴다(사용자 결정 2026-09-21).
                    knockbackPower = 0f;
                    if (Context.LaunchHang.TryClaimPusher(ActorIds.From(victim), PlacementId,
                            Context.MatchElapsedSeconds, HangingPushLockSeconds))
                    {
                        Vector3 pushDir = avatar.transform.position
                            - ResolveKnockbackOrigin(avatar.transform, effect.KnockbackOrigin);
                        Context.LaunchHang.NotePush(ActorIds.From(victim), pushDir, Context.MatchElapsedSeconds,
                            effect.KnockbackDistanceMeters);
                    }
                }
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
            // 기절·수면 중에는 쏘아 올리지 않는다(Context.IsKnockbackImmune 주석) — Player 는 발사를 버리지 않고
            // 보류했다가 회복 첫 틱에 쏘므로, 여기서 걸러야 「일어나자마자 천장에 박힘」이 안 생긴다.
            if (effect.Launches && !Context.IsKnockbackImmune(ActorIds.From(victim)))
            {
                damageable.ApplyLaunch(effect.LaunchUpwardSpeed);
                // <b>비행이 시작됐다</b>고 장부에 적는다 — 상승·매달림·낙하가 한 사건이라는 사실.
                // 위층의 주먹 기계가 이것을 보고 한 번만 때린다(_punchLastTrigger 주석).
                Context.LaunchHang.BeginFlight(ActorIds.From(victim),
                    Context.MatchElapsedSeconds + BounceVictimGraceSeconds);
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
                        // <b>밟은 순간의 머리 높이.</b> 이보다 0.4m 올라온 틱이 곧 발사 시각이다 —
                        // 이 값이 비어 있으면(0) 첫 틱에 곧바로 「떠올랐다」로 판정해서 창과 행동 불가가
                        // 밟는 순간에 걸리고, 그러면 발사가 보류돼 천장이 안 뚫린다(2026-09-21 실기).
                        GroundHeadY = HeadOf(avatar).y,
                        TriggerStun = effect.IncapacitationSeconds,
                    });
                    // <b>통과는 밟는 순간부터 켠다.</b> 떠오른 뒤에 켜면 늦다 — 주먹 몸통은 바닥 근처
                    // (벽에서 0.7m, 높이 0.8m)라 서 있는 캡슐이 이미 닿아 있고, 막혀서 0.4m 를 못 오르면
                    // 통과가 영원히 안 켜졌다("주먹에 그대로 박치기한다"). 창·행동 불가는 그대로 관측 뒤다.
                    SetCeilingPassing(avatar, true);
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
