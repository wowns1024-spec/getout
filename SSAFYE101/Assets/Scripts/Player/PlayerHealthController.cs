// PlayerHealthController.cs — Assets/Scripts/Player/
using System;
using Fusion;
using GetOut.Core;
using GetOut.Network;

using UnityEngine;

namespace GetOut.Player
{
    public class PlayerHealthController : NetworkBehaviour, IDamageable, IIncapacitationQuery, ILaunchHang, ISpawnRoleReceiver
    {
        // 역할별 외형 (-432). 파트별로 "이 렌더러에 이 메시"를 인스펙터에서 짝지어 둔다.
        // 프리팹 기본값이 도둑이므로 집주인 것만 채운다. mesh가 비어 있으면 그 파트를 지운다
        // (마스크·선글라스처럼 집주인이 벗는 것).
        [Serializable]
        private struct RolePart
        {
            public SkinnedMeshRenderer target;
            public Mesh mesh;
        }

        [SerializeField] private HealthSettings settings;

        [SerializeField] private RolePart[] homeownerParts;

        // 집주인 최대 체력 (-432). 인원이 많을수록 도둑이 많아지므로 같이 올린다.
        // 2인 120에서 1명당 10씩, 5인 150. 도둑은 settings.MaxHealth 그대로.
        [SerializeField] private float homeownerBaseHealth = 120f;
        [SerializeField] private float homeownerHealthPerExtraPlayer = 10f;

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

        // 확정 역할 (-432). PlayerSpawner가 onBeforeSpawned에서 채운다 — Player는 읽기만 한다.
        // 스폰 스냅샷에 실려 모든 피어의 Spawned()가 이 값을 가진 채 돈다(값이 늦게 오지 않는다).
        // 로비 아바타는 Unassigned로 온다: "아직 모른다"가 아니라 "이 오브젝트는 역할을 안 갖는다".
        [Networked] private FinalRole Role { get; set; }

        public float CurrentHealth => Health;
        public IncapacitationKind CurrentIncapacitation => Kind;

        // 이 아바타의 최대 체력. 집주인은 인원수에 따라 다르다 (-432).
        private float MaxHealthOfRole
            => Role == FinalRole.Homeowner ? HomeownerMaxHealth() : settings.MaxHealth;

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

            // 역할은 스폰 스냅샷에 실려 이미 도착해 있다. Unassigned(로비 아바타)면 기본값 그대로.
            bool isHomeowner = Role == FinalRole.Homeowner;

            if (Object.HasStateAuthority)
            {
                Health = isHomeowner ? HomeownerMaxHealth() : settings.MaxHealth;
                SpeedMultiplier = 1f;
            }

            if (isHomeowner) ApplyHomeownerAppearance();

            mySceneHandle = gameObject.scene.handle;
            isLocalAvatar = HasInputAuthority;

            if (isLocalAvatar)
                LocalPlayerHealth.Publish(mySceneHandle, this, Health, MaxHealthOfRole);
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
        // 천장 매달리기(-458). Health는 통로일 뿐 — 실제 적용은 이동 계산기.
        public void ApplyHang(float seconds)
        {
            if (!Object.HasStateAuthority) return;
            if (movement != null) movement.ApplyHang(seconds);
        }

        // ISpawnRoleReceiver — 스폰 직전에 한 번 불린다. Network가 선언하고 여기가 구현한다.
        public void ApplySpawnRole(FinalRole role) => Role = role;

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
                                LocalPlayerHealth.Publish(mySceneHandle, this, curr, MaxHealthOfRole);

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
        /// 현재 이동속도 배율 (1 = 정상). MovementController가 매 틱 읽는다.
        public float CurrentSpeedMultiplier => SpeedMultiplier;

        public override void Despawned(NetworkRunner runner, bool hasState)
        {

            if (isLocalAvatar) LocalPlayerHealth.Clear(mySceneHandle, this);
            base.Despawned(runner, hasState);
        }

        // 인원수는 역할처럼 스냅샷에 실리지 않아 여기서 조회한다. 스폰 시점에 명부가
        // 아직 안 찼을 수 있어(클라이언트는 씬 로드 완료에 채워진다) 2 미만이면 2로 본다
        // — 값이 틀려도 한 판의 밸런스일 뿐이라 감수한다. 자주 어긋나면 스냅샷에 싣는 쪽으로 옮긴다.
        private float HomeownerMaxHealth()
        {
            int count = NetworkServices.Instance != null
                ? NetworkServices.Instance.MatchParticipants.Count
                : 0;
            if (count < 2) { count = 2; }
            return homeownerBaseHealth + (count - 2) * homeownerHealthPerExtraPlayer;
        }

        // 프리팹 기본값이 도둑이므로 집주인만 갈아끼운다. mesh가 null이면 그 파트를 지운다.
        private void ApplyHomeownerAppearance()
        {
            if (homeownerParts == null) { return; }

            for (int i = 0; i < homeownerParts.Length; i++)
            {
                var part = homeownerParts[i];
                if (part.target == null) { continue; }
                part.target.sharedMesh = part.mesh;   // null 허용 — 벗는 파트
            }
        }

        private void OnDestroy()
        {

            if (!isLocalAvatar) return;
            LocalPlayerHealth.Clear(mySceneHandle, this);
        }

    }
}
