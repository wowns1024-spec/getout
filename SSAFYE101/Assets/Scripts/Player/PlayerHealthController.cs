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

        // 집주인 최대 체력 (-432, -493). 인원이 많을수록 도둑이 많아지므로 같이 올린다.
        //
        // <b>도둑 1명 140 에서 1명당 20 씩, 4명 200</b>(기획 확정값 — 파일 주인 확인 2026-09-21).
        // 참가 인원 기준 식이라 기본 140 · 1명당 20 이고, 도둑 2·3·4 명이 160·180·200 이 된다.
        //
        // 한때 110 + 30/인(도둑 2·3·4 → 140·170·200)으로 바꿨다가 되돌렸다. 1대4 끝값은 200 으로
        // 같고 중간 구간만 낮은 안이었는데, 근거였던 승률 시뮬을 같이 보고 다시 판단하기로 했다.
        // 도둑은 settings.MaxHealth 그대로.
        [SerializeField] private float homeownerBaseHealth = 140f;
        [SerializeField] private float homeownerHealthPerExtraPlayer = 20f;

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

        // 마지막 ApplyIncapacitation 의 출처. Disabled 는 테이저(OwnerAttack)와 함정(Trap)이 같이 쓰므로
        // 연출이 둘을 가르려면 이 값이 Kind 와 같은 틱에 실려야 한다. 읽기는 전 피어, 쓰기는 Host 만.
        [Networked] public DamageSourceKind LastIncapacitationSource { get; private set; }

        // 확정 역할 (-432). PlayerSpawner가 onBeforeSpawned에서 채운다 — Player는 읽기만 한다.
        // 스폰 스냅샷에 실려 모든 피어의 Spawned()가 이 값을 가진 채 돈다(값이 늦게 오지 않는다).
        // 로비 아바타는 Unassigned로 온다: "아직 모른다"가 아니라 "이 오브젝트는 역할을 안 갖는다".
        [Networked] private FinalRole Role { get; set; }

        // 확정된 집주인 최대 체력 (-493). 0 이면 「아직 확정 전」이라는 뜻이다 —
        // 실제 확정치는 homeownerBaseHealth 아래로 내려가지 않으므로 0 과 겹치지 않는다.
        //
        // 왜 [Networked] 인가 — 피어마다 MatchParticipants 가 차는 시점이 다르다.
        // 각자 세면 같은 판에서 값이 갈린다(Host 는 200, 늦게 받은 피어는 140 식으로).
        // Host 가 한 번 정해 복제하면 전 피어가 같은 수를 읽는다.
        //
        // 왜 Spawned() 가 아닌가 — 그 시점엔 명부가 덜 차 있다. 클라이언트 쪽 명부는
        // 씬 로드 완료에 채워지므로, 스폰 때 세면 2인으로 보이는 일이 흔하다.
        //
        // 근본 해결은 인원수를 역할처럼 스폰 스냅샷에 싣는 것이다(Network, J1).
        // 이건 그때까지 Player 안에서 버티는 임시 해법이다.
        [Networked] private float HomeownerMax { get; set; }

        public float CurrentHealth => Health;
        public IncapacitationKind CurrentIncapacitation => Kind;

        // 이 아바타의 최대 체력. 집주인은 인원수에 따라 다르다 (-432).
        // 확정 전(HomeownerMax == 0)에는 잠정 계산으로 답한다 — 확정 시점까지 HUD 가
        // 빈 게이지를 그리지 않게. 확정된 뒤로는 모두 그 한 값을 읽는다 (-493).
        private float MaxHealthOfRole
            => Role != FinalRole.Homeowner ? settings.MaxHealth
             : HomeownerMax > 0f ? HomeownerMax
             : HomeownerMaxHealth();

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
                // 집주인은 잠정 최대치로 시작한다 — 준비 단계가 끝날 때
                // TryFixHomeownerMaxHealth 가 확정치로 다시 채운다 (-493).
                Health = MaxHealthOfRole;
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

            TryFixHomeownerMaxHealth();

            HealthState state = ReadState();
            // 역할별 최대치를 넘긴다 — 집주인 200 이 설정값 100 으로 잘리지 않게(MaxOf 주석).
            state = HealthCalculator.Tick(state, settings, Runner.DeltaTime, MaxHealthOfRole);
            WriteState(state);
        }

        // ── IDamageable — 계약 v2의 진입점 3개 ──
        public void ApplyDamage(in DamageRequest request)
        {

            if (!Object.HasStateAuthority) return;

            HealthState state = ReadState();

            bool knockbackImmune = HealthRules.IsKnockbackImmune(state.kind);
            state = HealthCalculator.ApplyDamage(state, request, settings, MaxHealthOfRole);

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
            HealthState next = HealthCalculator.ApplyIncapacitation(state, kind, seconds);

            // 계산기가 kind를 받아들였을 때만 출처를 기록한다. 우선순위 가드에 거부되면
            // 활성 상태의 출처를 그대로 둬야 Kind와 어긋나지 않는다.
            if (next.kind == kind) LastIncapacitationSource = source;

            WriteState(next);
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

        // 집주인 최대 체력을 한 번 확정한다 (-493). Host 에서만, 준비 국면을 벗어나는
        // 순간에 부른다.
        //
        // 왜 그 순간인가 — 준비가 끝날 무렵이면 명부가 다 차 있다. 그리고 준비 중에는
        // 집주인이 피해를 입지 않으므로(기획 확인 2026-09-21) 그때까지는 잠정값이어도 된다.
        //
        // 확정과 함께 Health 를 가득 채운다. 준비 중 입은 피해가 없으니 깎여 있을 리 없고,
        // 최대치만 올리고 현재치를 두면 「200 중 140」으로 시작하는 바로 그 버그가 된다.
        private void TryFixHomeownerMaxHealth()
        {
            if (Role != FinalRole.Homeowner) { return; }
            if (HomeownerMax > 0f) { return; }   // 이미 확정 — 한 판에 한 번뿐이다

            // <b>확정 전에는 잠정 최대치를 현재 체력도 따라가게 한다.</b>
            //
            // Spawned 가 그 순간의 잠정치로 Health 를 한 번 채우는데, 스폰 시점에는 명부가 비어
            // 있어 최소 인원(2)으로 계산된다 — 기본값 그대로인 110 이 그대로 굳는다. 명부는 곧
            // 차지만 Health 는 확정 순간(준비 종료)까지 안 올라가서, <b>준비 60초 내내 「200 중
            // 110」</b>으로 보였다(사용자 지적 2026-09-21 "최대체력은 늘었는데 왜 시작할 때 계속
            // 110이냐"). 준비 중에는 피해를 입지 않으므로 가득 찬 쪽이 진실이다.
            float provisional = HomeownerMaxHealth();
            if (Health < provisional)
            {
                Health = provisional;
            }

            // 국면은 스냅샷 하나로만 읽는다. CurrentMatchPhase · IsMatchPhaseReady 를
            // 따로 부르면 그 사이에 값이 바뀌어 찢어진 조합이 나온다 (MatchPhaseSnapshot 계약).
            var services = NetworkServices.Instance;
            if (services == null) { return; }    // Awake 전
            MatchPhaseSnapshot snapshot = services.CurrentMatchSnapshot;

            // 시계가 없으면 국면은 「아직 모름」이다 — 백엔드가 서기 전의 Preparation 은
            // 진짜 준비가 아니라 안전한 기본값일 뿐이다. 그 둘을 HasClock 으로 가른다.
            // 여기서 가르지 않으면 「모름」을 준비로 읽고 잠정값에 눌러앉는다.
            if (!snapshot.HasClock) { return; }

            // 준비를 벗어난 순간. 크기로 비교하지 않는다 — 국면 순서의 정본은
            // MatchPhaseRules.NextOf 이고, enum 값의 대소를 읽으면 그 정본과 갈린다.
            if (snapshot.Phase == MatchPhase.Preparation) { return; }

            HomeownerMax = HomeownerMaxHealth();
            Health = HomeownerMax;
        }

        // 인원수는 역할처럼 스냅샷에 실리지 않아 여기서 조회한다. 확정 전에만 쓰는 잠정
        // 계산이다 — 스폰 시점엔 명부가 아직 안 찼을 수 있어(클라이언트는 씬 로드 완료에
        // 채워진다) 2 미만이면 2로 본다. 실제 값은 TryFixHomeownerMaxHealth 가 정한다 (-493).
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
