using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 홀드형 어댑터 공통 생명주기 — 시작 판정 → 매 틱 재검증 → 진행도 복제 → 완료/취소.
    // 하수구 수직 관통(티켓-62)으로 검증된 사슬을 그대로 들어올려, 기믹별 어댑터는
    // 두 가지만 답하면 된다: 어떤 규칙으로 판정하는가(CreateRule), 완료 시 무엇을
    // 커밋하는가(OnHoldCompleted).
    //
    // 완료 커밋을 추상 훅으로 강제하는 이유: 커밋 호출(TryMarkDeparted·TryCompleteRestrain
    // 등)은 관례 의존이라, 어댑터가 Completed만 보고 커밋을 빼먹으면 유령 방지가
    // 우회된다 — 빼먹을 수 없는 자리를 구조로 만든다.
    public abstract class NetworkHoldAuthorityBase : NetworkBehaviour, IHostInteractable
    {
        [SerializeField] private InteractionLedgerContext _context;
        [SerializeField] private LayerMask _sightBlockingLayers;
        [SerializeField] private float _sightProbeHeight = 1f;

        // 복제 상태 — 클라이언트 표시용. 확정은 Host만 한다.
        [Networked] public PlayerRef Holder { get; private set; }
        [Networked] public float ReplicatedElapsedSeconds { get; private set; }

        // 홀드 한 번의 총 시간 — 진행률의 분모다. 시작 시점에 한 번 쓴다.
        //
        // 복제하는 이유: 시간을 아는 것은 규칙 인스턴스인데 그것은 Host 전용이라 클라이언트가 못 읽는다.
        // 분자만 보내면 게이지를 못 그린다. 설정을 UI 가 사본으로 들게 하지 않는다는 것이 표면의 전제다.
        //
        // 끝날 때 되돌리지 않는다. 읽는 쪽은 Holder 가 비었는지를 먼저 보므로 남은 값을 안 본다 —
        // 굳이 0 으로 되돌리면 회수처럼 <b>완료가 대상을 디스폰하는</b> 기믹에서 사라진 오브젝트에
        // 쓰게 된다(418 에서 같은 자리를 고쳤다).
        [Networked] public float ReplicatedTotalSeconds { get; private set; }

        // 지금 붙들린 시도의 번호(421) — 진행률과 결과를 잇는 끈이다. 붙들고 있지 않으면 마지막 값이 남지만
        // 읽는 쪽은 Holder 를 먼저 보므로 상관없다(분모와 같은 이유로 되돌리지 않는다 — 418 자리를 다시 만들지 않는다).
        [Networked] public int AttemptId { get; private set; }

        // 시도 번호 발급기 — 경기(러너) 안에서 1부터 단조 증가. 러너로 가르는 것은 하네스가 한 프로세스에
        // 러너를 여럿 띄우기 때문이다. 배우별이 아니라 러너별인 이유: UI 는 「내 시도끼리 구분」만 하면 되는데
        // 러너 전역이면 그것이 저절로 성립하고, 배우별로 두면 남의 번호와 같은 값이 내 화면에 올 수 있다.
        private static readonly Dictionary<NetworkRunner, int> NextAttemptByRunner = new Dictionary<NetworkRunner, int>();

        private int IssueAttemptId()
        {
            NetworkRunner runner = Runner;
            if (runner == null)
            {
                return 0;
            }
            int next = (NextAttemptByRunner.TryGetValue(runner, out int last) ? last : 0) + 1;
            NextAttemptByRunner[runner] = next;
            return next;
        }

        // 결과를 요청자에게 되돌린다. 대상 종류·식별값은 <b>부르기 전에</b> 담아 둬야 한다 —
        // 완료 커밋이 대상을 디스폰하면(함정 회수) Object 가 사라져 InteractableId 를 못 읽는다.
        private void ReportResult(PlayerRef requester, int attemptId, InteractableKind target, int targetId,
            HoldOutcome outcome, HoldDenyReason denyReason, HoldCancelReason cancelReason)
        {
            if (Context == null || attemptId <= 0 || requester == PlayerRef.None)
            {
                return;
            }
            Context.NotifyHoldResult(requester,
                new InteractionHoldResult(attemptId, target, targetId, outcome, denyReason, cancelReason));
        }

        public bool HasHolder => Holder != PlayerRef.None;

        public PlayerRef InputAuthority => Object != null ? Object.InputAuthority : PlayerRef.None;

        // 십자선 이름표 — 종류는 구현체가, 식별값은 의미 있는 번호가 있으면 구현체가 답한다.
        public abstract InteractableKind Interactable { get; }

        // 기본값은 <b>네트워크 오브젝트 번호</b>다. 예전엔 0 이었다.
        //
        // 0 이면 금고·하수구·자동차처럼 자기 번호가 없는 종류는 <b>서로 구분이 안 된다</b> — 금고가
        // 둘이면 둘 다 「Safe #0」이라 진행율이나 결과를 어느 것에 붙일지 읽는 쪽이 모른다(UI 지적 2026-09-16).
        // 읽는 쪽이 임의로 번호를 지어내게 하면 그것이 계약이 된다 — 공급하는 쪽이 답할 일이다.
        //
        // 네트워크 번호를 쓰는 이유: 모든 피어에서 같고, 경기 동안 변하지 않고, 이미 이 클래스가
        // 홀드 예약을 가를 때 쓰는 값이다(TargetId) — 식별값 체계를 새로 만들지 않는다.
        // 의미 있는 번호가 따로 있는 종류는 그것을 덮어쓴다 — 함정은 설치 번호, 속박은 대상 배우 번호.
        public virtual int InteractableId => Object != null ? TargetId : 0;
        // 역할별 후보 자격 — 추상이라 어댑터마다 반드시 답한다(완료 커밋 훅과 같은 이유: 관례에 맡기면 빠뜨린
        // 어댑터가 반대 역할의 E를 가로챈다). 하수구·자동차·금고는 도둑, 설치된 함정은 설치자, 속박은 대상 상태.
        public abstract bool IsCandidateFor(PlayerRef requester, PlayerRole requesterRole);

        // Host 전용 코어. 클라이언트에서는 만들지 않는다 — 판정 코드가 두 곳에서 도는 것을 막는다.
        private LocalHoldAuthority _reservations;
        private HoldInteractionTracker _tracker;
        private IHoldInteractionRule _rule;

        // 진행 중 홀드가 쓰는 규칙 — 시작 시점에 ResolveRule이 고른 것. 완료 커밋이
        // 규칙별로 갈리는 어댑터(속박: 가위/케이블타이)가 이걸 보고 분기한다.
        protected IHoldInteractionRule ActiveRule { get; private set; }

        // 컨텍스트는 <b>쓰기 직전에도 다시 찾는다.</b>
        //
        // Spawned 한 번으로 끝내면, 마침 그 프레임에 씬이 아직 안 선 어댑터는 판이 끝날 때까지 죽은 채로
        // 남는다 — 규칙이 안 붙어 홀드가 안 먹고, 등록도 못 해 금고 미니게임 입력이 제 금고를 못 찾는다.
        // 신호는 경고 한 줄뿐이라 아무도 모른다.
        //
        // 그 프레임이 <b>실제로 매 세션 두 번씩</b> 생긴다(실측 2026-09-16: 속박 어댑터가 세션마다 두 번
        // 경고를 냈다. 그때 걸린 것들은 아바타라 곧 디스폰돼 티가 안 났을 뿐이고, 세계 오브젝트였으면
        // 그대로 물렸다). 같은 성질의 사고가 역할 공급자에서 한 번 있었고 — "한 번 침묵하면 그 아바타는
        // 판 끝까지 묶이지 않던 구멍" — 그때는 규칙만 재시도하게 고쳤다. 컨텍스트도 같게 만든다.
        //
        // 찾기가 씬을 훑는 일이라(FindObjectsByType) <b>null 인 동안에만</b>, 그것도 간격을 두고 다시 본다.
        // 한 번 잡히면 그 뒤로는 값을 치르지 않는다.
        private const float ContextProbeSeconds = 0.5f;
        private float _nextContextProbe;

        protected InteractionLedgerContext Context => ResolveContext();

        private InteractionLedgerContext ResolveContext()
        {
            if (_context != null)
            {
                return _context;
            }
            if (Time.unscaledTime < _nextContextProbe)
            {
                return null;
            }
            _nextContextProbe = Time.unscaledTime + ContextProbeSeconds;
            _context = InteractionLedgerContext.FindInScene(gameObject.scene);
            if (_context != null)
            {
                WireToContext();
            }
            return _context;
        }

        // 컨텍스트가 늦게 잡혔을 때 Spawned 가 못 걸었던 배선을 마저 건다. 예약자·추적기는 컨텍스트와
        // 무관하게 Spawned 에서 이미 섰으므로 여기서는 등록과 규칙 둘뿐이다.
        private void WireToContext()
        {
            if (!HasStateAuthority)
            {
                return;
            }
            _context.RegisterInteractable(this);
            // 규칙은 예약자·추적기가 선 뒤에만 만든다. Spawned 한복판에서 불려 온 경우에는 아직 없고,
            // 그때는 Spawned 가 제 차례에 만든다 — 만드는 순서를 예전과 똑같이 유지한다.
            if (_rule == null && _tracker != null)
            {
                _rule = CreateRule();
            }
        }
        protected int TargetId => unchecked((int)Object.Id.Raw);

        public override void Spawned()
        {
            // 등록은 <b>모든 피어</b>에서 한다 — 진행률을 읽어 게이지를 그리는 쪽은 입력 권한자 클라이언트다.
            // Host 전용으로 두면 내 화면에서 내 홀드를 못 찾는다.
            Register(this);
            // 설치 금지 구역 링(금고·하수구·자동차) — 함정을 든 집주인에게만 보인다(TrapExclusionZoneRingView 주석).
            if (this is ITrapExclusionZone zone)
            {
                TrapExclusionZoneRingView.Attach(this, zone.TrapExclusionMargin);
            }
            // 장부 컨텍스트도 <b>모든 피어</b>에서 찾는다. 스폰형 프리팹은 씬 오브젝트를 담아 둘 수 없어
            // 이 줄이 유일한 연결이고, Host 뒤에 두면 클라이언트에서는 영영 null 이다.
            //
            // 그러면 <b>클라이언트 십자선이 틀린 답을 낸다.</b> 후보 자격을 컨텍스트에 물어야 하는 대상이
            // 있는데(열린 금고는 "안에 손 타지 않은 돈이 남았나"를 묻는다) 클라에서는 그 질문이 늘 거짓이
            // 되어 이름표가 안 뜬다 — 그런데 E 는 Host 가 다시 골라서 먹히니, 화면에만 아무 안내가 없는
            // 가장 헷갈리는 형태가 된다(하네스 K6b 2026-09-16).
            //
            // <b>십자선만의 문제가 아니었다.</b> 설치된 함정의 클라이언트 표시가 같은 컨텍스트를 거친다 —
            // 은닉(도둑에게는 준비된 함정을 안 보인다)은 역할표를 묻고, 무장 게이지의 분모는 함정 정의를
            // 묻는다. 컨텍스트가 없으면 둘 다 조용히 기본값으로 떨어진다. 고치기 전후를 같은 검사로 재 봤다.
            //
            //   전  FAIL  R3c ... #1 Lego Arming arm=1.00(0.80/0.0s)   ← 분모 0 이라 게이지가 처음부터 가득
            //       FAIL  R3d ... 목록 1개, 새어 나온 것 #1 Lego Armed  ← 도둑 화면에 은닉 함정이 남는다
            //   후  PASS  R3c ... #1 Lego Arming arm=0.23(0.77/1.0s)
            //       PASS  R3d ... 목록 0개
            //
            // 읽기만 하는 것이라 안전하다. 판정·장부 쓰기는 아래 Host 가드 뒤에 그대로 남는다.
            ResolveContext();
            if (!HasStateAuthority)
            {
                return;
            }
            _reservations = new LocalHoldAuthority();
            _tracker = new HoldInteractionTracker(_reservations);
            // 컨텍스트가 이미 잡혔으면 ResolveContext 가 등록까지 끝냈지만, 그때는 예약자·추적기가
            // 아직 없어서 규칙을 못 만들었다. 여기서 마저 만든다.
            if (_context != null && _rule == null)
            {
                _context.RegisterInteractable(this);
                _rule = CreateRule();
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            Unregister(runner, this);
            if (_context != null)
            {
                _context.UnregisterInteractable(this);
            }
        }

        // --- 지금 붙들려 있는 홀드 찾기(모든 피어) ---
        //
        // 매 프레임 신을 뒤지지 않게 러너별 등록부를 둔다. 멀티피어 하네스는 한 프로세스에
        // 러너가 여럿이라 러너로 가른다 — 안 가르면 내 게이지에 남의 피어 값이 뚜다.
        // 설치된 함정은 이것과 별도로 자기 목록을 더 든다 — 그쪽은 「씬의 설치된 함정 전부」라 질문이 다르다.
        private static readonly Dictionary<NetworkRunner, List<NetworkHoldAuthorityBase>> ActiveByRunner =
            new Dictionary<NetworkRunner, List<NetworkHoldAuthorityBase>>();

        private static void Register(NetworkHoldAuthorityBase authority)
        {
            NetworkRunner runner = authority.Runner;
            if (runner == null)
            {
                return;
            }
            if (!ActiveByRunner.TryGetValue(runner, out List<NetworkHoldAuthorityBase> holds))
            {
                holds = new List<NetworkHoldAuthorityBase>();
                ActiveByRunner[runner] = holds;
            }
            holds.Add(authority);
        }

        private static void Unregister(NetworkRunner runner, NetworkHoldAuthorityBase authority)
        {
            if (runner != null && ActiveByRunner.TryGetValue(runner, out List<NetworkHoldAuthorityBase> holds))
            {
                holds.Remove(authority);
            }
        }

        // 이 사람이 지금 붙들고 있는 홀드. 없으면 null.
        //
        // 한 사람은 한 번에 하나만 붙든다 — 심판이 선점으로 한 명만 받고(TargetBusy), 릴레이가
        // E 한 번에 대상 하나에만 배달한다. 그래서 첫 것을 돌려도 모호하지 않다.
        public static NetworkHoldAuthorityBase FindHeldBy(NetworkRunner runner, PlayerRef holder)
        {
            if (runner == null || holder == PlayerRef.None
                || !ActiveByRunner.TryGetValue(runner, out List<NetworkHoldAuthorityBase> holds))
            {
                return null;
            }
            for (int i = 0; i < holds.Count; i++)
            {
                if (holds[i] != null && holds[i].Holder == holder)
                {
                    return holds[i];
                }
            }
            return null;
        }

        // 기믹별 규칙 생성. Spawned(Host, 컨텍스트 확보 후)에서 한 번 불린다.
        // 컨텍스트가 필요한 규칙(공유 장부 참조)은 null 반환으로 미배선을 알린다 —
        // 규칙 없는 어댑터는 모든 요청을 무시한다.
        protected abstract IHoldInteractionRule CreateRule();

        // 완료 커밋 — 이 틱의 스냅샷과 함께 불린다. 소진 마킹·장부 확정이 여기 들어간다.
        protected abstract void OnHoldCompleted(in ActorSnapshot snapshot);

        // 시작 시점 규칙 선택 — 기본은 CreateRule이 만든 규칙 하나. 요청자에 따라 행위가
        // 갈리는 어댑터(속박: 집주인=케이블타이·도둑=가위 구조)가 재정의한다.
        protected virtual IHoldInteractionRule ResolveRule(in ActorSnapshot requesterSnapshot) => _rule;

        // 릴레이 공통 창구 — 홀드형 기본: 누름=시작, 뗌=취소. 즉시형이 섞인 어댑터(자동차
        // 탑승 등)는 재정의로 분기한다.
        public virtual void HostInteractPressed(PlayerRef requester)
        {
            HostRequestBeginHold(requester);
        }

        public virtual void HostInteractReleased(PlayerRef requester)
        {
            HostRequestCancelHold(requester);
        }

        // Host 전용 진입점. 클라이언트의 홀드 의사는 RPC가 아니라 Fusion 입력으로 전달되고
        // (InteractionInputRelay), Host 측에서 입력 틱마다 이 메서드가 불리는 구조다.
        // 거부 사유는 요청자에게 되돌아간다(컨텍스트 NotifyDenied → 릴레이 RPC) — 판정은
        // 여기서 끝나고, 문구로 바꾸는 것은 UI 몫이다.
        public void HostRequestBeginHold(PlayerRef requester)
        {
            if (!HasStateAuthority || _tracker == null)
            {
                return;
            }
            // 번호는 <b>요청을 받은 순간</b> 발급한다 — 시작이 거부돼도 「어느 요청의 결과인지」가 있어야 한다.
            int attempt = IssueAttemptId();
            InteractableKind targetKind = Interactable;
            int targetId = InteractableId;

            // 선점 규칙: 먼저 유효하게 시작한 한 명만 예약을 가진다.
            if (_tracker.State == HoldState.Holding)
            {
                Context.NotifyDenied(requester, InteractionDenial.HoldBegin(HoldDenyReason.TargetBusy));
                ReportResult(requester, attempt, targetKind, targetId, HoldOutcome.Denied,
                    HoldDenyReason.TargetBusy, HoldCancelReason.InputReleased);
                return;
            }

            // 스냅샷 구성 실패 = 역할 미확정·명부 부재 — 요청 거부(무응답: 알릴 사유가 규칙 밖이다).
            if (!TryBuildSnapshot(requester, out ActorSnapshot snapshot))
            {
                return;
            }
            IHoldInteractionRule rule = ResolveRule(in snapshot);
            if (rule == null)
            {
                return;
            }
            HoldRuleVerdict verdict = rule.CanBegin(in snapshot);
            if (!verdict.Allowed)
            {
                Context.NotifyDenied(requester, InteractionDenial.HoldBegin(verdict.Reason));
                OnHoldBeginDenied(requester, verdict.Reason);
                ReportResult(requester, attempt, targetKind, targetId, HoldOutcome.Denied,
                    verdict.Reason, HoldCancelReason.InputReleased);
                return;
            }

            if (!_tracker.TryStart(new HoldRequest(ActorIds.From(requester), TargetId), rule.HoldSeconds))
            {
                Context.NotifyDenied(requester, InteractionDenial.HoldBegin(HoldDenyReason.TargetBusy));
                ReportResult(requester, attempt, targetKind, targetId, HoldOutcome.Denied,
                    HoldDenyReason.TargetBusy, HoldCancelReason.InputReleased);
                return;
            }

            ActiveRule = rule;
            Holder = requester;
            ReplicatedElapsedSeconds = 0f;
            ReplicatedTotalSeconds = rule.HoldSeconds;
            AttemptId = attempt;
        }

        // 바깥 사건에 의한 취소. 예약자가 아닌 요청은 무시한다 (멱등).
        //
        // 사유를 받는 이유: 상태이상 셋(수면·행동 불가·기절)은 매 틱 스냅샷 재검증이
        // 걸러내지만 피해·넉백은 순간 사건이라 다음 틱에는 이미 지나간 일이다 —
        // "피해, 넉백, ... 중 하나가 발생하면 취소한다"(GAME_RULES 자동차·하수구 절)를
        // 지키려면 밀어 넣는 입구가 사유까지 실어야 한다. 사유를 고정하면 피격 취소가
        // "키를 뗐다"로 통지된다.
        //
        // 기본값이 InputReleased인 것은 릴레이의 키 뗌이 가장 흔한 호출자이기 때문이다.
        public void HostRequestCancelHold(PlayerRef requester, HoldCancelReason reason = HoldCancelReason.InputReleased)
        {
            if (!HasStateAuthority || _tracker == null || requester != Holder)
            {
                return;
            }
            CancelHold(reason);
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || _tracker == null || ActiveRule == null || _tracker.State != HoldState.Holding)
            {
                return;
            }

            // GAME_RULES: 시작 후에도 거리 이탈·상태이상이면 취소 — 매 틱 재검증.
            // 역할은 세션 중 불변 전제라 여기서 실패할 일이 없지만, 생기면 자격 상실로 끊는다.
            if (!TryBuildSnapshot(Holder, out ActorSnapshot snapshot))
            {
                CancelHold(HoldCancelReason.EligibilityLost);
                return;
            }
            HoldRuleVerdict verdict = ActiveRule.CanContinue(in snapshot);
            if (!verdict.Allowed)
            {
                CancelHold(HoldReasonMapping.ToCancelReason(verdict.Reason, snapshot.Incapacitation));
                return;
            }

            HoldState state = _tracker.Tick(Runner.DeltaTime);
            ReplicatedElapsedSeconds = _tracker.ElapsedSeconds;

            if (state == HoldState.Completed)
            {
                // 커밋 <b>전에</b> 담는다 — 회수처럼 완료가 대상을 디스폰하면 그 뒤로는 못 읽는다.
                PlayerRef holder = Holder;
                int attempt = AttemptId;
                InteractableKind targetKind = Interactable;
                int targetId = InteractableId;
                OnHoldCompleted(in snapshot);
                ReportResult(holder, attempt, targetKind, targetId, HoldOutcome.Completed,
                    HoldDenyReason.None, HoldCancelReason.InputReleased);
                ClearHolder();
            }
            else if (state == HoldState.Canceled)
            {
                ClearHolder();
            }
        }

        protected void CancelHold(HoldCancelReason reason)
        {
            _tracker.Cancel(reason);
            // 취소 사유도 되돌린다 — 키를 뗀 것(InputReleased)까지 포함해 전부 보낸다. 무엇을
            // 보여줄지는 UI가 고른다(진행 게이지를 지우는 신호로도 쓸 수 있다).
            if (Context != null && Holder != PlayerRef.None)
            {
                Context.NotifyDenied(Holder, InteractionDenial.HoldCanceled(reason));
                OnHoldCanceled(Holder, reason);
                ReportResult(Holder, AttemptId, Interactable, InteractableId, HoldOutcome.Canceled,
                    HoldDenyReason.None, reason);
            }
            ClearHolder();
        }

        // 구현체가 자기 UI 통로(함정 회수 결과 등)로 거부·취소를 더 알리고 싶을 때 — 기본은 아무것도 안 한다.
        protected virtual void OnHoldBeginDenied(PlayerRef requester, HoldDenyReason reason) { }
        protected virtual void OnHoldCanceled(PlayerRef holder, HoldCancelReason reason) { }

        // 완료 커밋이 <b>대상 자신을 디스폰</b>할 수 있다 — 함정 회수가 그렇다(실물은 기록과 함께 사라진다).
        // 그러면 이 뒤의 복제 쓰기는 사라진 오브젝트를 건드려 예외가 난다(UI 보고 2026-09-16).
        // 닫히는 것은 이 한 줄이지만 터지는 자리는 Fusion 의 디스폰 콜백이라, 같은 오브젝트의 다른
        // 정리까지 멈춘다 — 유효할 때만 쓴다. 로컬 필드는 상관없으니 먼저 지운다.
        private void ClearHolder()
        {
            ActiveRule = null;
            if (Object == null || !Object.IsValid)
            {
                return;
            }
            Holder = PlayerRef.None;
            ReplicatedElapsedSeconds = 0f;
        }

        // 거짓 반환 = 역할 미확정·명부 부재. 구성은 어댑터 공통 프로브 한 곳을 지난다.
        // 회수 시야 대상점을 올릴 방향 — 기본은 월드 up(바닥 원점 대상). 천장·벽에 붙는 대상(설치된 함정)은 재정의한다.
        protected virtual Vector3 SightTargetNormal => Vector3.up;

        // 거리를 눈에서 재는가. 기본은 아바타 원점(발밑) — 문·금고처럼 바닥에 선 대상은 차이가 작다.
        // 천장·벽에 붙는 대상은 눈 기준이어야 조준과 판정이 어긋나지 않는다(설치가 이미 그렇다).
        protected virtual bool MeasureDistanceFromEye => false;

        // 시야·거리를 재는 대상점. 기본은 자기 위치다. 조준이 맞는 자리와 판정하는 자리가 다른
        // 대상(바닥붕괴 — 뿌리는 밟은 타일 중심, 집는 자리는 치우친 구멍 위 상자)만 재정의한다.
        protected virtual Vector3 SightTargetPosition => transform.position;

        protected bool TryBuildSnapshot(PlayerRef player, out ActorSnapshot snapshot)
        {
            InteractionLedgerContext context = Context;
            if (context == null)
            {
                snapshot = default;
                return false;
            }
            return ActorSnapshotProbe.TryBuild(Runner, context, player, SightTargetPosition, transform,
                InteractionLayers.Resolve(_sightBlockingLayers), _sightProbeHeight, context.MatchElapsedSeconds, out snapshot,
                SightTargetNormal, distanceFromEye: MeasureDistanceFromEye);
        }
    }
}
