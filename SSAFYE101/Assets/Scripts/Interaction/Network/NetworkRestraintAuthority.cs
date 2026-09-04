using Fusion;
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
            int targetId = TargetActorId;
            // 대상 역할은 세션 중 불변 전제 — 생성 시점 1회 조회. 미확정이면 어댑터 침묵
            // (역할이 확정된 판에서만 속박이 의미 있다).
            if (!Context.TryGetRole(targetId, out PlayerRole targetRole))
            {
                return null;
            }
            // "케이블타이는 기절 중인 도둑에게만" / 구조 대상도 묶인 도둑 — 집주인 아바타의
            // 이 컴포넌트는 규칙 없이 침묵한다(집주인은 속박 대상이 아니다).
            if (targetRole != PlayerRole.Thief)
            {
                return null;
            }

            _rescueRule = new ScissorsRescueRule(
                Context.Restraints, targetId,
                new ScissorsRescueSettings(_rescueHoldSeconds, _maxInteractDistance));
            _restrainRule = new CableTieRestrainRule(
                Context.Restraints, Context.KnockoutSource, targetId, PlayerRole.Thief,
                new CableTieSettings(_restrainHoldSeconds, _maxInteractDistance));
            return _rescueRule; // 기본값 자리 — 실제 선택은 ResolveRule이 한다.
        }

        protected override IHoldInteractionRule ResolveRule(in ActorSnapshot requesterSnapshot)
        {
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
                }
            }
            else if (ActiveRule == _rescueRule)
            {
                // 완료 커밋(장부 해제) — "가위는 사용해도 소모되지 않는다": 소모 통보 없음.
                _rescueRule.TryCompleteRescue(in snapshot);
            }
            IsRestrained = Context.Restraints.IsRestrained(TargetActorId);
            // 속박 적용·해제 직후 종료 판정 — "남은 도둑 전원이 속박되면 즉시 종료"의 입구.
            NetworkMatchAuthority match = Context.MatchAuthority;
            if (match != null && match.IsMatchReady)
            {
                match.HostEvaluateEnd();
            }
        }
    }
}
