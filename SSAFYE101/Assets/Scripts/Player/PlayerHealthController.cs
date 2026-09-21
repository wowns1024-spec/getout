// PlayerHealthController.cs — Assets/Scripts/Player/
using Fusion;
using GetOut.Core;

using UnityEngine;

namespace GetOut.Player
{
    public class PlayerHealthController : NetworkBehaviour, IDamageable, IIncapacitationQuery
    {
        [SerializeField] private HealthSettings settings;

        // ── 이벤트 3종 — 모든 피어에서 발화 (변경 감지 기반, 연출용) ──
        public event System.Action<float, float> OnDamaged;        // (이전 체력, 현재 체력)
        public event System.Action<IncapacitationKind> OnIncapacitated;
        public event System.Action<IncapacitationKind> OnRecovered; // 뭐에서 풀렸는지

        private ChangeDetector _changeDetector;
        private PlayerMovementController movement;




        [Networked] private float Health { get; set; }
        [Networked] private IncapacitationKind Kind { get; set; }
        [Networked] private float CcDuration { get; set; }
        [Networked] private float TimeSinceCc { get; set; }
        [Networked] private float SpeedMultiplier { get; set; }
        [Networked] private float ModifierDuration { get; set; }
        [Networked] private float TimeSinceModifier { get; set; }

        public float CurrentHealth => Health;
        public IncapacitationKind CurrentIncapacitation => Kind;

        private int mySceneHandle;   // 파괴 후 gameObject 접근은 NRE (-306)
        private bool isLocalAvatar;  // Spawned에서 한 번 계산

        // [Networked] 7필드 ↔ HealthState 왕복 — 필드 대응 실수를 이 두 곳에 격리
        private HealthState ReadState() => new HealthState
        {
            health = Health,
            kind = Kind,
            ccDuration = CcDuration,
            timeSinceCc = TimeSinceCc,
            speedMultiplier = SpeedMultiplier,
            modifierDuration = ModifierDuration,
            timeSinceModifier = TimeSinceModifier
        };

        private void WriteState(in HealthState s)
        {
            Health = s.health;
            Kind = s.kind;
            CcDuration = s.ccDuration;
            TimeSinceCc = s.timeSinceCc;
            SpeedMultiplier = s.speedMultiplier;
            ModifierDuration = s.modifierDuration;
            TimeSinceModifier = s.timeSinceModifier;
        }
        public override void Spawned()
        {

            _changeDetector = GetChangeDetector(ChangeDetector.Source.SimulationState);
            movement = GetComponent<PlayerMovementController>();

            if (Object.HasStateAuthority)
            {
                Health = settings.MaxHealth;
                SpeedMultiplier = 1f;
            }
            mySceneHandle = gameObject.scene.handle;
            isLocalAvatar = HasInputAuthority;

            if (isLocalAvatar)
                LocalPlayerHealth.Publish(mySceneHandle, this, Health, settings.MaxHealth);
        }

        public override void FixedUpdateNetwork()
        {

            if (!Object.HasStateAuthority) return;

            HealthState state = ReadState();
            state = HealthCalculator.Tick(state, settings, Runner.DeltaTime);
            WriteState(state);
        }

        // ── IDamageable — 계약 v2의 진입점 3개 ──
        public void ApplyDamage(in DamageRequest request)
        {

            if (!Object.HasStateAuthority) return;

            HealthState state = ReadState();

            bool knockbackImmune = HealthRules.IsKnockbackImmune(state.kind);
            state = HealthCalculator.ApplyDamage(state, request, settings);

            WriteState(state);

            if (request.KnockbackPower > 0f && movement != null && !knockbackImmune)
                movement.ApplyKnockback(request.SourcePosition, request.KnockbackPower);
            // 체력 반영 후 넉백 — 기절 전이가 일어나도 밀림은 유지 (의도)
        }

        public void ApplyIncapacitation(IncapacitationKind kind, float seconds,
                                        DamageSourceKind source)
        {

            if (!Object.HasStateAuthority) return;

            HealthState state = ReadState();
            state = HealthCalculator.ApplyIncapacitation(state, kind, seconds);
            WriteState(state);
        }

        public void ApplyMoveSpeedModifier(float multiplier, float seconds)
        {

            if (!Object.HasStateAuthority) return;

            HealthState state = ReadState();
            state = HealthCalculator.ApplyMoveSpeedModifier(state, multiplier, seconds);
            WriteState(state);
        }
        // 바운스 패드 수직 임펄스(-428). Health는 통로일 뿐 — 실제 적용은 이동 계산기.
        // 넉백과 달리 여기서 행동불능 면역을 보지 않는다: 기절 중이면 계산기가 분기를 건너뛰되
        // pendingLaunch를 남겨두어 회복 첫 틱에 발동한다(J3·기획 확인 필요 항목).
        public void ApplyLaunch(float upwardSpeed)
        {
            if (!Object.HasStateAuthority) return;
            if (movement != null) movement.ApplyLaunch(upwardSpeed);
        }

        // ── 이벤트 3종은 다음 단계(④)에서 ──
        public override void Render()
        {
            foreach (var change in _changeDetector.DetectChanges(this,
                         out var previousBuffer, out var currentBuffer))
            {
                switch (change)
                {
                    case nameof(Health):
                        {
                            var reader = GetPropertyReader<float>(nameof(Health));
                            var (prev, curr) = reader.Read(previousBuffer, currentBuffer);

                            if (curr < prev)   // 줄었을 때만 — 부활 회복은 제외
                            {
                                OnDamaged?.Invoke(prev, curr);
                                movement?.PlayHitReaction();
                            }

                            // 게시는 감소 조건 밖 — 부활 회복도 HUD에 반영돼야 한다
                            if (isLocalAvatar)
                                LocalPlayerHealth.Publish(mySceneHandle, this, curr, settings.MaxHealth);

                            break;
                        }


                    case nameof(Kind):
                        {
                            var reader = GetPropertyReader<IncapacitationKind>(nameof(Kind));
                            var (prev, curr) = reader.Read(previousBuffer, currentBuffer);
                            if (prev == IncapacitationKind.None && curr != IncapacitationKind.None)
                                OnIncapacitated?.Invoke(curr);
                            else if (prev != IncapacitationKind.None && curr == IncapacitationKind.None)
                                OnRecovered?.Invoke(prev);        // "뭐에서" 풀렸는지 = 이전 값
                            else if (curr > prev)                 // 상태이상 중 더 심한 것으로 상승
                                OnIncapacitated?.Invoke(curr);
                            break;
                        }
                }
            }
        }
        public bool TryGetIncapacitation(out IncapacitationKind kind)
        {
            // TODO: [Networked] 상태에서 kind 읽기 — 가드 없음 (오늘 결론: 읽기는 전 피어 허용)
            kind = ReadState().kind;
            // TODO: None이면 false + kind = None
            if (kind == IncapacitationKind.None)
            {
                kind = IncapacitationKind.None;
                return false;
            }
            return true;
        }

        public bool TryGetKnockoutRemaining(out float remainingSeconds)
        {
            HealthState state = ReadState();

            if (state.kind != IncapacitationKind.KnockedOut)
            {
                remainingSeconds = 0f;
                return false;
            }

            // sentinel은 산술 전에 원본에서 검사 — 뺄셈에 들어간 -1은 복구 불가
            remainingSeconds = state.ccDuration == HealthRules.InfiniteDuration
                ? float.PositiveInfinity
                : state.ccDuration - state.timeSinceCc;

            return true;
        }

        /// <summary>
        /// 종류를 가리지 않는 남은 시간 — 개인 상태 알약의 타이머가 읽는다.
        ///
        /// <para>
        /// <b>위의 TryGetKnockoutRemaining 을 넓히지 않고 새로 낸 이유가 있다.</b> 그쪽은 케이블타이
        /// 규칙의 「기절했는가」 판정식이라(CableTieRestrainRule 69·94행, NetworkRestraintAuthority
        /// 122·134행), 수면·행동 불가에도 참을 주면 <b>테이저 맞은 도둑을 포박</b>할 수 있게 된다.
        /// </para>
        ///
        /// <para>
        /// 시간 자체는 종류와 무관하게 이미 재고 있다 — HealthCalculator.ApplyIncapacitation 이
        /// 모든 종류에 ccDuration·timeSinceCc 를 적는다. 막혀 있던 것은 내주는 입구뿐이었다.
        /// </para>
        /// </summary>
        public bool TryGetIncapacitationRemaining(out float remainingSeconds)
        {
            HealthState state = ReadState();

            if (state.kind == IncapacitationKind.None)
            {
                remainingSeconds = 0f;
                return false;
            }

            // sentinel은 산술 전에 원본에서 검사 — 뺄셈에 들어간 -1은 복구 불가
            remainingSeconds = state.ccDuration == HealthRules.InfiniteDuration
                ? float.PositiveInfinity
                : state.ccDuration - state.timeSinceCc;

            return true;
        }
        /// 현재 이동속도 배율 (1 = 정상). MovementController가 매 틱 읽는다.
        public float CurrentSpeedMultiplier => SpeedMultiplier;

        public override void Despawned(NetworkRunner runner, bool hasState)
        {

            if (isLocalAvatar) LocalPlayerHealth.Clear(mySceneHandle, this);
            base.Despawned(runner, hasState);
        }

        private void OnDestroy()
        {

            if (!isLocalAvatar) return;
            LocalPlayerHealth.Clear(mySceneHandle, this);
        }

    }
}
