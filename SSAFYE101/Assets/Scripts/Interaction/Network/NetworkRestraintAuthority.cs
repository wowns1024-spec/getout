using Fusion;
using GetOut.Core;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 속박 어댑터 — 대상이 오브젝트가 아니라 사람인 첫 홀드 어댑터. 플레이어 아바타
    // 프리팹에 붙고, "이 사람을 대상으로 하는" 두 홀드를 한 창구로 받는다:
    //   집주인의 E = 케이블타이 적용(기절 중인 도둑에게) / 도둑의 E = 가위 구조(묶인 도둑에게).
    //
    // 요청자 역할이 행위를 가른다(ResolveRule) — 같은 대상에 두 행위가 동시에 성립할 수
    // 없는 것은 코어가 보장한다(묶인 도둑에겐 케이블타이 불가, 안 묶인 도둑에겐 구조 불가).
    // 규칙 인스턴스는 대상별이다 — 코어 문법(ScissorsRescueRule 첫 플레이어-대상 기믹) 그대로.
    //
    // 자기 자신은 대상이 될 수 없다 — 릴레이가 요청자 소유(InputAuthority 일치) 후보를
    // 건너뛰므로 자기 아바타의 이 컴포넌트에는 자기 입력이 도달하지 않는다.
    public sealed class NetworkRestraintAuthority : NetworkHoldAuthorityBase
    {
        // [테스트전용] 실값 미정. GAME_RULES: 적용·구조 모두 "정확히 3초" / 유효 거리.
        [SerializeField] private float _rescueHoldSeconds = 3f;
        [SerializeField] private float _restrainHoldSeconds = 3f;
        [SerializeField] private float _maxInteractDistance = 3f;

        // 복제 상태 — 클라이언트 표시용(묶임 아이콘 등). 확정은 Host의 속박 장부가 한다.
        [Networked] public NetworkBool IsRestrained { get; private set; }

        private ScissorsRescueRule _rescueRule;
        // 전 피어 — 속박 복제 변경을 관전 대상 변경으로 알리기 위한 것(기본 클래스의 Context는 Host 전용).
        private ChangeDetector _changeDetector;
        private InteractionLedgerContext _sceneContext;
        private CableTieRestrainRule _restrainRule;

        private int TargetActorId => ActorIds.From(Object.InputAuthority);

        public override void Spawned()
        {
            base.Spawned();
            _sceneContext = InteractionLedgerContext.FindInScene(gameObject.scene);
            _changeDetector = GetChangeDetector(ChangeDetector.Source.SimulationState);
        }

        // 속박·해제 복제가 바뀌면 관전 대상 집합이 달라진다(속박된 도둑은 대상이 아니다 — Network 216 계약).
        public override void Render()
        {
            if (_changeDetector == null || _sceneContext == null)
            {
                return;
            }
            foreach (string change in _changeDetector.DetectChanges(this))
            {
                if (change == nameof(IsRestrained))
                {
                    _sceneContext.NotifySpectatorTargetsChanged();
                    return;
                }
            }
        }

        protected override IHoldInteractionRule CreateRule()
        {
            if (Context == null)
            {
                Debug.LogWarning("[NetworkRestraintAuthority] 장부 컨텍스트가 씬에 없다 — 속박이 배선되지 않는다");
                return null;
            }
            // 역할 공급자가 아직 안 꽂혔을 수 있다 — 아바타 스폰(씬 로드 콜백)이 RoleSourceInstaller.Start보다
            // 먼저 도는 프레임이 있다. 지금 못 만들면 첫 요청 때 다시 시도한다(ResolveRule·IsCandidateFor).
            // 한 번 침묵하면 그 아바타는 판 끝까지 묶이지 않던 구멍.
            TryCreateRules();
            return _rescueRule; // 기본값 자리 — 실제 선택은 ResolveRule이 한다.
        }

        // 대상 역할은 세션 중 불변 전제 — 확인되는 첫 순간에 1회만 만든다. 미확정이면 거짓(어댑터 침묵).
        // "케이블타이는 기절 중인 도둑에게만" / 구조 대상도 묶인 도둑 — 집주인 아바타의 이 컴포넌트는
        // 규칙 없이 침묵한다(집주인은 속박 대상이 아니다).
        private bool TryCreateRules()
        {
            if (_restrainRule != null)
            {
                return true;
            }
            if (Context == null)
            {
                return false;
            }
            int targetId = TargetActorId;
            if (!Context.TryGetRole(targetId, out PlayerRole targetRole) || targetRole != PlayerRole.Thief)
            {
                return false;
            }
            _rescueRule = new ScissorsRescueRule(
                Context.Restraints, targetId,
                new ScissorsRescueSettings(_rescueHoldSeconds, _maxInteractDistance));
            _restrainRule = new CableTieRestrainRule(
                Context.Restraints, Context.KnockoutSource, targetId, PlayerRole.Thief,
                new CableTieSettings(_restrainHoldSeconds, _maxInteractDistance));
            return true;
        }

        public override InteractableKind Interactable => InteractableKind.RestrainedPlayer;

        // 누구를 대상으로 하는 홀드인가 — 십자선과 홀드 표면(419)이 「누구를」를 그리는 자리다.
        // 안 덮어쓰면 0 이라 함정은 「PlacedTrap #실물번호」로 나오는데 속박만 「RestrainedPlayer #0」이 된다
        // (하네스 D3b 실측). 대상 아바타의 배우 번호다 — 비어 있던 자리를 메우는 것이라 얻는 옆에 잃는 것이 없다.
        // 스폰 전에 읽힐 수 있어 Object 를 먼저 본다.
        public override int InteractableId => Object != null ? TargetActorId : 0;
        // 요청자 역할로 성립하는 행위가 있는 대상만 후보다(역할 분리 2026-09-06) — 집주인에게는 "묶이지 않은
        // 기절 도둑"(케이블타이), 도둑에게는 "묶인 도둑"(가위 구조). 그 밖의 아바타에게는 어떤 행위도 성립하지
        // 않으므로 최근접 경쟁에서 뺀다(동료가 금고 앞에 서 있으면 E가 동료에게 가서 TargetNotRestrained만
        // 돌아오던 구멍). 역할 미확정(규칙 없음)이나 집주인 아바타도 후보가 아니다.
        public override bool IsCandidateFor(PlayerRef requester, PlayerRole requesterRole)
        {
            int targetId = TargetActorId;
            if (HasStateAuthority)
            {
                if (!TryCreateRules())
                {
                    return false;
                }
                bool restrained = Context.Restraints.IsRestrained(targetId);
                return requesterRole == PlayerRole.Homeowner
                    ? !restrained && Context.KnockoutSource.TryGetKnockoutRemaining(targetId, out _)
                    : restrained;
            }
            // 클라이언트(십자선 2026-09-07) — 장부 대신 복제 상태와 전 피어 공급자로 같은 답: 대상 역할은 씬 컨텍스트
            // (명부 폴백), 속박은 이 어댑터의 복제값, 기절 잔여는 Player 복제 상태를 읽는 공급자.
            if (_sceneContext == null
                || !_sceneContext.TryGetRole(targetId, out PlayerRole targetRole) || targetRole != PlayerRole.Thief)
            {
                return false;
            }
            bool replicatedRestrained = IsRestrained;
            return requesterRole == PlayerRole.Homeowner
                ? !replicatedRestrained && _sceneContext.KnockoutSource.TryGetKnockoutRemaining(targetId, out _)
                : replicatedRestrained;
        }

        protected override IHoldInteractionRule ResolveRule(in ActorSnapshot requesterSnapshot)
        {
            if (!TryCreateRules())
            {
                return null;
            }
            // 요청자 역할이 행위를 가른다. 역할별 자격(가위 보유·케이블타이 보유 등)은
            // 각 규칙의 CanBegin이 판정한다 — 여기는 어느 심판에게 보낼지만 고른다.
            return requesterSnapshot.Role == PlayerRole.Homeowner
                ? (IHoldInteractionRule)_restrainRule
                : _rescueRule;
        }

        protected override void OnHoldCompleted(in ActorSnapshot snapshot)
        {
            if (ActiveRule == _restrainRule)
            {
                // 완료 커밋(장부 쓰기) — "케이블타이 적용을 완료하면 보유 수량 1개를 소모한다":
                // 소모 통보는 완료 확정 시만.
                if (_restrainRule.TryCompleteRestrain(in snapshot))
                {
                    if (!Context.Equipment.TryConsume(snapshot.ActorId, EquipmentKind.CableTie))
                    {
                        Debug.LogWarning("[NetworkRestraintAuthority] 케이블타이 소모 실패 — 보유 배선이 어긋났다");
                    }
                    // 묶이면 기절이 끝나지 않는다 — "속박된 도둑은 기절 시간이 지나도 자동 복귀하지
                    // 않으며", "제자리에서 완전히 움직일 수 없다". 이동 차단은 Player 가 체력 층의
                    // 행동 제한(IncapacitationKind)으로만 하고 속박 장부는 읽지 않으므로, 여기서
                    // 기절을 무기한으로 바꿔야 그 문장이 성립한다. 안 바꾸면 남은 기절 시간이 끝나는
                    // 순간 체력 층이 기절을 풀고 체력 50% 로 되살려 묶인 도둑이 일어나 걷는다.
                    //
                    // 기절이 유지되는 동안 추가 피해·넉백·수면·행동 불가 면역도 체력 층에서 같이
                    // 성립한다(기절보다 낮은 상태는 덮어쓰지 못한다). 카메라 회전은 기절에서 허용이라
                    // "속박 중 주변을 둘러볼 수 있다"도 그대로다.
                    KeepTargetKnockedOut(HealthRules.InfiniteDuration);
                }
            }
            else if (ActiveRule == _rescueRule)
            {
                // 완료 커밋(장부 해제) — "가위는 사용해도 소모되지 않는다": 소모 통보 없음.
                if (_rescueRule.TryCompleteRescue(in snapshot))
                {
                    // 풀리면 무기한 기절을 만료시킨다. 남은 시간 0 은 다음 틱에 체력 층이 기절을
                    // 걷고 최대 체력의 50% 로 되살리는 경로다 — "가위로 풀려나면 최대 체력의 50%로
                    // 복귀하며 별도의 무적은 적용하지 않는다"가 그 경로 그대로다.
                    KeepTargetKnockedOut(0f);
                }
            }
            IsRestrained = Context.Restraints.IsRestrained(TargetActorId);
            // 속박 적용·해제 직후 종료 판정 — "남은 도둑 전원이 속박되면 즉시 종료"의 입구.
            NetworkMatchAuthority match = Context.MatchAuthority;
            if (match != null && match.IsMatchReady)
            {
                match.HostEvaluateEnd();
            }
        }

        // 대상(이 아바타)의 기절 잔여 시간을 덮어쓴다. 기절 자체는 케이블타이 적용 조건이라
        // 완료 시점에 반드시 걸려 있고, 같은 등급(KnockedOut)으로 다시 걸면 시간만 바뀐다.
        // 체력 층 계약(IDamageable)은 Player 것이라 그쪽 코드는 손대지 않는다.
        private void KeepTargetKnockedOut(float seconds)
        {
            IDamageable damageable = GetComponent<IDamageable>();
            if (damageable == null)
            {
                Debug.LogWarning("[NetworkRestraintAuthority] 대상 아바타에 IDamageable 이 없다 — 속박이 이동을 못 막는다", this);
                return;
            }
            damageable.ApplyIncapacitation(IncapacitationKind.KnockedOut, seconds, DamageSourceKind.OwnerAttack);
            // 원인을 적어 둔다 — 같은 기절이라도 속박과 체력 소진은 다른 화면이다(-452).
            Context.IncapacitationCauses.NoteApplied(TargetActorId, IncapacitationKind.KnockedOut, IncapacitationCause.CableTie);
        }
    }
}
