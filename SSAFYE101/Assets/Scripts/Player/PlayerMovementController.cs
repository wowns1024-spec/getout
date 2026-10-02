using System;
using Fusion;
using Fusion.Addons.KCC;
using GetOut.Core;
using GetOut.Network;
using UnityEngine;

namespace GetOut.Player
{
    // <b>KCC 판 이동 컨트롤러</b>(feat/kcc-trial, 2026-09-27).
    //
    // 예전에는 유니티 CharacterController 로 움직였다. CC 는 되감기(리심)를 모르는 컴포넌트라 스냅샷마다 껐다 켜서
    // 내부 위치를 맞춰야 했고, 경사·계단·접촉이 있는 자리에서 Host 와 클라 결과가 미세하게 어긋나 보정으로 돌아왔다.
    // Fusion KCC 는 위치·시선·접지를 복제 상태로 들고 결정적으로 움직이므로 같은 입력이면 같은 결과가 나온다.
    //
    // 역할 분담:
    //  - 이 컴포넌트: 입력 → 이동 방향·속도·점프·스태미나, 넉백·발사·매달림·탑승·낙사 복귀, 애니메이션 값, 발소리.
    //  - AvatarEnvironmentProcessor(같은 프리팹): 이번 틱 속도·중력 정지를 KCC 단계에 싣는다.
    //  - KCC: 충돌·경사·계단·접지·보간·예측 보정. 갱신은 수동(ManualFixedUpdate/ManualRenderUpdate)으로 이 컴포넌트가
    //    입력을 다 넣은 뒤 부른다 — 컴포넌트 순서에 기대지 않는다.
    //
    // 공개 API(ApplyKnockback·ApplyLaunch·ApplyHang·PlayHitReaction)는 예전과 같다 — PlayerHealthController 와
    // Interaction 이 그대로 부른다.
    [RequireComponent(typeof(KCC))]
    [RequireComponent(typeof(PlayerInputAdapter))]
    public class PlayerMovementController : NetworkBehaviour
    {
        [SerializeField] private PlayerMovementSettings settings;
        [Networked] private float Stamina { get; set; }
        [Networked] private float TimeSinceRun { get; set; }
        [Networked] private NetworkButtons PreviousButtons { get; set; }

        // <b>Host 가 넣고 다음 틱에 소비하는 외부 충격.</b> KCC 의 외부 속도는 복제되지 않아 Host 에서 바로 넣으면
        // 클라 예측이 그 힘을 모른다 — 복제값에 실어 두고 양쪽 FixedUpdateNetwork 가 같은 틱에 KCC 에 넣는다.
        // 되감기 때 값도 되돌아가므로 클라가 그 틱을 다시 돌리면 같은 충격이 다시 들어간다.
        [Networked] private Vector3 PendingKnockback { get; set; }
        [Networked] private float PendingLaunch { get; set; }   // 바운스 패드 수직 발사(-428)
        [Networked] private float HangRemaining { get; set; }   // 천장 매달림 잔여(-458)

        [Networked] private Vector2 AnimMoveDir { get; set; }
        [Networked] private NetworkBool AnimIsRunning { get; set; }
        [Networked] private NetworkBool AnimIsGrounded { get; set; }
        [Networked] private NetworkBool WasSeated { get; set; } // 지난 틱 탑승 여부 — 하차 전이에 하차 자리로 옮긴다

        // AvatarEnvironmentProcessor 가 읽는 이번 틱 값.
        public float KinematicSpeed { get; private set; }
        public bool SuspendGravity { get; private set; }

        private Vector3 LastGroundedPosition { get; set; }   // 낙하 복귀 지점. 접지 틱마다 갱신
        private Vector3 PreviousGroundedPosition { get; set; } // 그 직전 안전 지점 — 마지막 지점이 구멍 위였을 때의 대안
        private Vector3 SpawnGroundPosition { get; set; }      // 스폰 자리 — 마지막 보루
        private float GroundedStreak { get; set; }          // 연속 접지 시간
        private Vector3 CandidateGroundPos { get; set; }    // 이번 접지 구간의 시작 위치
        private bool lastOverGround;                        // 낙하 복귀(-93) 안전 지점 판정용

        private KCC kcc;
        private PlayerHealthController health;

        private Animator animator;
        private static readonly int HorId = Animator.StringToHash("Hor");
        private static readonly int VertId = Animator.StringToHash("Vert");
        private static readonly int StateId = Animator.StringToHash("State");
        private static readonly int IsJumpId = Animator.StringToHash("IsJump");
        private static readonly int VertSpeedId = Animator.StringToHash("VertSpeed");
        private static readonly int HitId = Animator.StringToHash("Hit");
        private static readonly int IsDownId = Animator.StringToHash("IsDown");
        private static readonly int AttackId = Animator.StringToHash("Attack");
        private static readonly int AttackSpeedId = Animator.StringToHash("AttackSpeed");
        private IInteractionStateQuery interaction;
        private byte lastAttackSequence;

        [Serializable]
        private struct FloorFootstep
        {
            public string tag;

            public AudioClip[] walkClips;
            public AudioClip[] runClips;   // 비워두면 walkClips를 쓴다
            public AudioClip[] landClips;  // 비워두면 runClips를 쓴다
        }

        [SerializeField] private FloorFootstep[] footsteps;
        [SerializeField] private float walkStepDistance = 2.2f;
        [SerializeField] private float runStepDistance = 3.0f;
        [SerializeField] private float landVelocityThreshold = 3f;   // 이보다 빠르게 떨어지다 닿아야 착지음 — 턱·계단은 거른다
        private bool _wasGroundedRender = true;   // 스폰 첫 프레임을 착지로 읽지 않게 접지로 시작
        private float _lastRenderVelY;            // 닿은 프레임의 속도는 이미 0 이라 직전 프레임 값을 본다

        [SerializeField] private AudioClip[] exhaustedClips;
        [SerializeField] private float exhaustedCooldown = 2f;   // 0 근처를 오가며 연달아 울리지 않게
        private bool _wasExhaustedRender;
        private float _lastExhaustedTime = float.NegativeInfinity;
        private float stepAccumulated;
        private Vector3 lastFootstepPosition;
        private string currentFloorTag;   // 마지막으로 밟은 바닥. 접지 중 발밑 광선이 채운다(CC 의 OnControllerColliderHit 대신)
        private static readonly RaycastHit[] FloorHits = new RaycastHit[8];

        private ChangeDetector _changeDetector;
        private int mySceneHandle;   // 파괴 후 gameObject 접근은 NRE (-306)
        private bool isLocalAvatar;  // Spawned에서 한 번 계산
        private float lastPublishedStamina;   // 게시 임계값 비교용 (-475 후속)
        [SerializeField] private AnimationClip attackSwingClip;

        [SerializeField] private AudioClip panSwingClip;
        [SerializeField] private AudioClip batSwingClip;

        [SerializeField] private AudioClip knockedOutClip;
        [SerializeField] private AudioClip asleepHitClip;     // 마취총 명중 — OnIncapacitated(Asleep)
        [SerializeField] private AudioClip disabledHitClip;   // 테이저 명중 — OnIncapacitated(Disabled). 함정 행동 불가도 같은 값이라 같이 난다

        [SerializeField] private AudioClip tranquilizerFireClip;
        [SerializeField] private AudioClip taserFireClip;

        [SerializeField] private AudioClip[] hitClips;

        private void Awake()
        {
            kcc = GetComponent<KCC>();
            animator = GetComponentInChildren<Animator>();
        }

        public override void Spawned()
        {
            if (settings == null)
            {
                Debug.LogError("[PlayerMovementController] settings 미배선 — 이동·스태미나 전부 죽는다", this);
                return;
            }
            if (kcc == null)
            {
                kcc = GetComponent<KCC>();
            }
            // KCC 갱신은 입력을 다 넣은 뒤 우리가 부른다(파일 머리 주석).
            kcc.SetManualUpdate(true);

            health = GetComponent<PlayerHealthController>();
            if (health != null) health.OnIncapacitated += OnIncapacitated;

            interaction = GetComponent<IInteractionStateQuery>();
            if (interaction == null)
                Debug.LogError("[Attack] IInteractionStateQuery 없음 — 공격 모션 불가", this);
            else lastAttackSequence = interaction.AttackSequence;

            if (HasStateAuthority)
            {
                Stamina = settings.MaxStamina;
                LastGroundedPosition = transform.position;
                PreviousGroundedPosition = transform.position;
                SpawnGroundPosition = transform.position;
            }

            lastFootstepPosition = transform.position;
            VerifyFootsteps();   // 배선 오타는 조용히 기본값으로 떨어지므로 스폰 때 검사한다 (-483)
            VerifyCombatClips(); // 미배선은 예외 없이 그 소리만 사라지므로 스폰 때 검사한다 (-496)

            _changeDetector = GetChangeDetector(ChangeDetector.Source.SimulationState);
            mySceneHandle = gameObject.scene.handle;
            isLocalAvatar = HasInputAuthority;

            if (isLocalAvatar)
                LocalPlayerStamina.Publish(mySceneHandle, this, Stamina, settings.MaxStamina);
            lastPublishedStamina = Stamina;

            if (Object.HasInputAuthority)
            {
                var adapter = GetComponent<PlayerInputAdapter>();
                NetworkServices.Instance.SetInputProvider(adapter.CollectInput);
                adapter.EnableActions();
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            UnsubscribeHealth();

            if (isLocalAvatar) LocalPlayerStamina.Clear(mySceneHandle, this);

            GetComponent<PlayerInputAdapter>()?.DisableActions();

            if (Object.HasInputAuthority)
                NetworkServices.Instance?.SetInputProvider(null);
        }

        private void OnDestroy()
        {
            UnsubscribeHealth();

            if (!isLocalAvatar) return;
            LocalPlayerStamina.Clear(mySceneHandle, this);
        }

        private void UnsubscribeHealth()
        {
            if (health == null) return;
            health.OnIncapacitated -= OnIncapacitated;
            health = null;
        }

        private void OnIncapacitated(IncapacitationKind kind)
        {
            AudioClip clip;
            switch (kind)
            {
                case IncapacitationKind.KnockedOut: clip = knockedOutClip; break;
                case IncapacitationKind.Asleep: clip = asleepHitClip; break;
                case IncapacitationKind.Disabled:
                    // Disabled 는 테이저(OwnerAttack)와 함정(Trap)이 공유하므로 테이저만 소리.
                    if (health == null || health.LastIncapacitationSource != DamageSourceKind.OwnerAttack) return;
                    clip = disabledHitClip;
                    break;
                default: return;
            }
            if (clip == null) return;

            if (!LocalSfx.TryGet(gameObject.scene.handle, out var sfx)) return;
            sfx.Play3D(clip, transform.position);
        }

        public void ApplyKnockback(Vector3 sourcePosition, float power)
        {
            if (!Object.HasStateAuthority) return;
            Vector3 dir = transform.position - sourcePosition;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;  // 같은 위치 폭발 — 방향 불능. 무시한다
            PendingKnockback += dir.normalized * power;   // += : 연속 피격 누적 (점프와 동일 선택)
        }

        public void ApplyLaunch(float upwardSpeed)
        {
            if (!Object.HasStateAuthority) return;
            if (upwardSpeed <= 0f) return;
            PendingLaunch = Mathf.Max(PendingLaunch, upwardSpeed);
        }

        public void ApplyHang(float seconds)
        {
            if (!Object.HasStateAuthority) return;
            if (seconds <= 0f) return;
            HangRemaining = seconds;
        }

        public override void FixedUpdateNetwork()
        {
            if (settings == null || kcc == null) return;

            if (HasStateAuthority && transform.position.y < settings.KillFloorY)
            {
                RecoverFromFall();
            }

            if (interaction != null && interaction.IsSeated)
            {
                TickSeated();
                return;
            }
            if (WasSeated)
            {
                // 하차한 그 틱 — 좌석은 이미 비었고 하차 자리는 Player 가 이 틱에 읽는다(IInteractionStateQuery 주석).
                kcc.SetPosition(interaction.SeatExitPosition, true);
                WasSeated = false;
            }

            MoveIntent intent = default; // 먼저 선언, 입력 없으면 전부 0/false
            if (GetInput(out PlayerInputData data))
            {
                intent = PlayerInputMapper.ToMoveIntent(data, PreviousButtons);
                PreviousButtons = data.Buttons;
            }

            bool jumpBlocked = interaction != null && interaction.IsOperatingSafe;
            if (jumpBlocked) intent.jumpPressed = false;

            float speedMultiplier = health != null ? health.CurrentSpeedMultiplier : 1f;
            bool movementBlocked = health != null
                && health.TryGetIncapacitation(out IncapacitationKind kind)
                && HealthRules.BlocksMovement(kind);
            bool restrained = interaction != null && interaction.IsRestrained;
            bool crawling = movementBlocked && restrained;
            if (crawling)
            {
                intent.sprintHeld = false;
                intent.jumpPressed = false;
            }
            else if (movementBlocked) intent = default;

            // 달리기·스태미나 — 예전 계산기(PlayerMovementCalculator)와 같은 규칙.
            float moveSqr = intent.moveX * intent.moveX + intent.moveZ * intent.moveZ;
            bool hasMoveInput = moveSqr > 0.0001f;   // 0.01 미만 입력은 정지로 본다 — 아날로그 스틱 드리프트 차단
            bool isRunning = intent.sprintHeld && hasMoveInput && Stamina > 0f;
            float speed = isRunning ? settings.RunSpeed : settings.WalkSpeed;
            if (crawling) speed *= settings.RestrainedSpeedMultiplier;
            speed *= speedMultiplier;

            if (isRunning)
            {
                Stamina -= settings.StaminaDrainPerSecond * Runner.DeltaTime;
                TimeSinceRun = 0f;
            }
            else
            {
                TimeSinceRun += Runner.DeltaTime;
                if (TimeSinceRun >= settings.StaminaRecoverDelay)
                    Stamina += settings.StaminaRecoverPerSecond * Runner.DeltaTime;
            }
            Stamina = Mathf.Clamp(Stamina, 0f, settings.MaxStamina);

            // 수평 — 몸(시선 yaw) 기준 입력을 세계 방향으로. 속도는 프로세서가 KinematicSpeed 로 읽는다.
            Vector2 moveInput = Vector2.ClampMagnitude(new Vector2(intent.moveX, intent.moveZ), 1f);
            KinematicSpeed = hasMoveInput ? speed : 0f;
            Vector3 worldDirection = kcc.FixedData.TransformRotation * new Vector3(moveInput.x, 0f, moveInput.y);
            kcc.SetInputDirection(worldDirection);

            // 수직 — 매달림 > 발사 > 점프 순(예전 계산기와 같은 우선순위).
            bool hanging = HangRemaining > 0f;
            SuspendGravity = hanging;
            if (hanging)
            {
                HangRemaining = Mathf.Max(0f, HangRemaining - Runner.DeltaTime);
            }
            else if (!movementBlocked && PendingLaunch > 0f)
            {
                kcc.Jump(Vector3.up * PendingLaunch);
                PendingLaunch = 0f;
            }
            else if (kcc.FixedData.IsGrounded && intent.jumpPressed && Stamina > settings.JumpStaminaCost)
            {
                kcc.Jump(Vector3.up * settings.JumpImpulse);
                Stamina -= settings.JumpStaminaCost;
            }

            // 넉백 — 복제값으로 들어온 충격을 이 틱에 KCC 외부 속도로 넣는다(PendingKnockback 주석).
            if (PendingKnockback != Vector3.zero)
            {
                kcc.AddExternalVelocity(PendingKnockback);
                PendingKnockback = Vector3.zero;
            }

            kcc.ManualFixedUpdate();

            bool grounded = kcc.FixedData.IsGrounded;
            lastOverGround = grounded && IsCenterOverGround();

            if (HasStateAuthority)
            {
                if (lastOverGround)
                {
                    if (GroundedStreak == 0f) CandidateGroundPos = transform.position;   // 구간 시작점 기록
                    GroundedStreak += Runner.DeltaTime;
                    if (GroundedStreak >= settings.SafeGroundConfirmSeconds)
                    {
                        if (LastGroundedPosition != CandidateGroundPos) PreviousGroundedPosition = LastGroundedPosition;
                        LastGroundedPosition = CandidateGroundPos;   // "1초 전에 서 있던 곳"이 안전 지점
                        GroundedStreak = 0f;                         // 다음 구간
                    }
                }
                else GroundedStreak = 0f;                            // 공중·모서리면 구간 리셋
            }
            AnimMoveDir = new Vector2(intent.moveX, intent.moveZ);  // 차단(movementBlocked)됐으면 intent가 default라 자동으로 0
            AnimIsRunning = isRunning;
            AnimIsGrounded = grounded;
        }

        // 탑승 중 — 좌석 자리에 고정한다. 차가 움직이므로 매 틱 다시 놓고, 중력·속도는 끈다.
        private void TickSeated()
        {
            WasSeated = true;
            KinematicSpeed = 0f;
            SuspendGravity = true;
            kcc.SetInputDirection(Vector3.zero);
            kcc.SetKinematicVelocity(Vector3.zero);
            kcc.SetDynamicVelocity(Vector3.zero);
            kcc.SetPosition(interaction.SeatPosition, true);
            PendingLaunch = 0f; HangRemaining = 0f; PendingKnockback = Vector3.zero;
            kcc.ManualFixedUpdate();
            AnimIsGrounded = true;
            AnimMoveDir = Vector2.zero;
            AnimIsRunning = false;
        }

        private bool IsCenterOverGround()
        {
            float half = kcc.Settings.Height * 0.5f;
            Vector3 origin = transform.position + Vector3.up * half;
            float length = half + 0.3f;
            return Runner.GetPhysicsScene().Raycast(origin, Vector3.down, length, ~0, QueryTriggerInteraction.Ignore);
        }

        // <b>복귀 지점 밑에 바닥이 있는지 본다.</b> 최하층 바닥붕괴는 떨어질 곳이 없어 killFloorY 에서 되돌리는데,
        // 마지막 안전 지점이 꺼진 타일 위(밟기 전 1초 이상 서 있던 자리)면 되돌아간 자리에서 다시 떨어져 회수 전까지
        // 영원히 추락했다(감사 2026-09-28). 마지막 지점 → 그 직전 지점 → 스폰 자리 순으로, 발밑 6m 안에 실체가 있는
        // 첫 자리로 간다. 꺼진 타일은 레이에 안 잡히므로 구멍은 저절로 걸러진다.
        private static readonly RaycastHit[] FallProbeHits = new RaycastHit[16];

        private bool HasFloorBelow(Vector3 point)
        {
            PhysicsScene physics = Runner.GetPhysicsScene();
            int count = physics.Raycast(point + Vector3.up * 0.6f, Vector3.down, FallProbeHits, 6f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider hit = FallProbeHits[i].collider;
                if (hit == null || !hit.enabled || hit.transform.IsChildOf(transform)) continue;
                return true;
            }
            return false;
        }

        private Vector3 PickRecoveryPoint()
        {
            if (HasFloorBelow(LastGroundedPosition)) return LastGroundedPosition;
            if (HasFloorBelow(PreviousGroundedPosition)) return PreviousGroundedPosition;
            return SpawnGroundPosition;
        }

        private void RecoverFromFall()
        {
            Vector3 target = PickRecoveryPoint() + Vector3.up * 0.5f;
            Debug.LogWarning($"[Fall] Y {transform.position.y:F1} 추락 — {target}로 복귀. 씬에 바닥/스폰 포인트 확인 필요");
            kcc.SetPosition(target, true);   // 순간이동 — 보간을 끊는다
            kcc.SetDynamicVelocity(Vector3.zero);
            kcc.SetKinematicVelocity(Vector3.zero);
            PendingKnockback = Vector3.zero; PendingLaunch = 0f; HangRemaining = 0f;
        }

        // <b>잡아당김 계측</b>(2026-09-28). 클라 로컬 아바타는 KCC 예측 오차(호스트 위치와의 차이)를, Host 는 입력 누락 틱 수를
        // 1초마다 로그에 적는다. 원인이 입력 누락(→ MinimumInputDelay)인지 물리 불일치(→ 코드)인지 로그로 가른다.
        private PlayerLookController look;
        private float _probeNextAt;
        private float _probeErrMax;
        private int _probeCorrections;     // 예측 오차 5cm 초과 프레임
        private int _probeFrames;
        private int _probeMissingBase;
        private int _probeHitches;        // 100ms 넘게 걸린 프레임
        private bool _probeStackTracesOff;
        private float _probeLongestFrame;

        private void TickNetProbe()
        {
            if (!isLocalAvatar || kcc == null || Runner == null) return;
            float err = kcc.PredictionError.magnitude;
            _probeErrMax = Mathf.Max(_probeErrMax, err);
            if (err > 0.05f) _probeCorrections++;
            _probeFrames++;
            if (!_probeStackTracesOff)
            {
                // 계측 로그가 많다 — Log 등급의 스택 추적을 꺼서 로그 자체가 끊김을 만들지 않게 한다(경고·오류는 그대로).
                Application.SetStackTraceLogType(UnityEngine.LogType.Log, UnityEngine.StackTraceLogType.None);
                _probeStackTracesOff = true;
            }
            if (Time.unscaledDeltaTime > 0.1f)
            {
                _probeHitches++;
                // 끊긴 프레임마다 한 줄 — 어느 틱·어느 상황(함정 든 채·설치 중)에서 멈췄는지 다른 로그와 맞춰 본다.
                Debug.Log(string.Format("[Hitch] {0:F0}ms tick={1} frame={2} pos={3}",
                    Time.unscaledDeltaTime * 1000f, Runner.Tick.Raw, Time.frameCount, transform.position.ToString("F1")));
            }
            _probeLongestFrame = Mathf.Max(_probeLongestFrame, Time.unscaledDeltaTime);
            if (Time.unscaledTime < _probeNextAt) return;
            _probeNextAt = Time.unscaledTime + 1f;
            int missing = GetOut.Network.LastInputCache.MissingTicks - _probeMissingBase;
            _probeMissingBase = GetOut.Network.LastInputCache.MissingTicks;
            double rtt = Runner.GetPlayerRtt(Runner.LocalPlayer);
            // 화면 yaw(ApplyRenderLook 이 몸에 놓은 각도) − 이동 yaw(KCC 가 이번 틱 이동에 쓴 각도). 돌리는 중엔 프레임과 틱 차이로
            // 몇 도 생기지만, 멈춰 있는데 0 이 아니면 카메라와 WASD 방향이 어긋난 것이다(2026-10-02 참가자 화면 스폰 각도 어긋남).
            float lookGap = Mathf.DeltaAngle(kcc.FixedData.TransformRotation.eulerAngles.y, transform.eulerAngles.y);
            Debug.Log(string.Format("[NetProbe] {0} tick={1} rtt={2:F0}ms errMax={3:F3}m corr>5cm={4}/{5}f missingTicks={6} hitches={7} longest={8:F0}ms pos={9} lookGap={10:F1}",
                HasStateAuthority ? "host" : "client", Runner.Tick.Raw, rtt * 1000.0, _probeErrMax, _probeCorrections, _probeFrames, missing,
                _probeHitches, _probeLongestFrame * 1000f, transform.position.ToString("F2"), lookGap));
            _probeErrMax = 0f; _probeCorrections = 0; _probeFrames = 0; _probeHitches = 0; _probeLongestFrame = 0f;
        }

        public override void Render()
        {
            if (kcc != null)
            {
                kcc.ManualRenderUpdate();   // 보간·예측 보정 — 애니메이션·발소리가 읽기 전에
            }
            if (look == null) look = GetComponent<PlayerLookController>();
            if (look != null) look.ApplyRenderLook();   // KCC 가 보간한 시선을 입력 각도로 덮는다(PlayerLookController 주석)
            TickNetProbe();

            if (isLocalAvatar)
            {
                foreach (var change in _changeDetector.DetectChanges(this))
                {
                    if (change != nameof(Stamina)) continue;
                    float delta = Mathf.Abs(Stamina - lastPublishedStamina);
                    bool atBoundary = (Stamina <= 0f || Stamina >= settings.MaxStamina)
                                      && !Mathf.Approximately(Stamina, lastPublishedStamina);
                    if (delta >= settings.MaxStamina * 0.01f || atBoundary)
                    {
                        LocalPlayerStamina.Publish(mySceneHandle, this, Stamina, settings.MaxStamina);
                        lastPublishedStamina = Stamina;
                    }
                }
            }

            if (animator == null) return;
            float verticalSpeed = kcc != null ? kcc.RenderData.RealVelocity.y : 0f;
            animator.SetFloat(HorId, AnimMoveDir.x, 0.1f, Time.deltaTime);
            animator.SetFloat(VertId, AnimMoveDir.y, 0.1f, Time.deltaTime);
            animator.SetFloat(StateId, AnimIsRunning ? 1f : 0f, 0.1f, Time.deltaTime);
            animator.SetBool(IsJumpId, !AnimIsGrounded);
            animator.SetFloat(VertSpeedId, verticalSpeed);
            bool isDown = health != null
                && health.TryGetIncapacitation(out IncapacitationKind kind)
                && HealthRules.BlocksMovement(kind);
            animator.SetLayerWeight(1, isDown ? 0f : 1f);
            animator.SetBool(IsDownId, isDown);

            PlayFootstepIfDue();
            PlayLandingIfDue();
            PlayExhaustedIfDue();

            if (interaction == null) return;
            byte now = interaction.AttackSequence;
            if (now != lastAttackSequence)
            {
                lastAttackSequence = now;
                PlayAttack(interaction.AttackWeapon, interaction.AttackRecoverySeconds);
            }
        }

        public void PlayHitReaction()
        {
            // 소리가 모션보다 먼저 — 애니메이터가 없어도 피격음은 난다. 소리 쪽은 return 하지 않는다(트리거를 막지 않게).
            if (hitClips != null && hitClips.Length > 0 && LocalSfx.TryGet(gameObject.scene.handle, out var sfx))
                sfx.Play3D(hitClips[UnityEngine.Random.Range(0, hitClips.Length)], transform.position);

            if (animator == null) return;
            animator.SetTrigger(HitId);
        }

        // 발밑 바닥의 태그 — CC 의 OnControllerColliderHit 을 대신한다. 접지 중에만 잰다.
        private void RefreshFloorTag()
        {
            if (Runner == null) return;
            Vector3 origin = transform.position + Vector3.up * 0.2f;
            int count = Runner.GetPhysicsScene().Raycast(origin, Vector3.down, FloorHits, 0.6f, ~0, QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                Collider hit = FloorHits[i].collider;
                if (hit == null || hit.transform.IsChildOf(transform)) continue;   // 제 몸(KCC 콜라이더)은 바닥이 아니다
                if (FloorHits[i].distance < nearest)
                {
                    nearest = FloorHits[i].distance;
                    currentFloorTag = hit.tag;
                }
            }
        }

        private void PlayFootstepIfDue()
        {
            if (!AnimIsGrounded) return;                               // 공중
            if (interaction != null && interaction.IsSeated) return;   // 탑승 중
            if (AnimMoveDir.sqrMagnitude < 0.01f) return;              // 정지

            Vector3 now = transform.position;
            Vector3 delta = now - lastFootstepPosition;
            delta.y = 0f;                                              // 수직 이동은 발소리와 무관
            stepAccumulated += delta.magnitude;
            lastFootstepPosition = now;

            float threshold = AnimIsRunning ? runStepDistance : walkStepDistance;
            if (stepAccumulated < threshold) return;
            stepAccumulated = 0f;

            RefreshFloorTag();
            AudioClip[] clips = ClipsFor(currentFloorTag);
            if (clips == null || clips.Length == 0) return;

            if (!LocalSfx.TryGet(gameObject.scene.handle, out var sfx)) return;
            sfx.Play3D(clips[UnityEngine.Random.Range(0, clips.Length)], now);
        }

        private AudioClip[] ClipsFor(string floorTag)
        {
            return TryFindEntry(floorTag, out FloorFootstep entry) ? ClipsOf(entry) : null;
        }

        // 바닥 tag 에 맞는 항목 — 발소리·착지음이 같이 쓴다. 없으면 빈 tag 항목(기본값)으로 물러난다.
        private bool TryFindEntry(string floorTag, out FloorFootstep entry)
        {
            entry = default;
            if (footsteps == null) return false;

            bool hasFallback = false;
            for (int i = 0; i < footsteps.Length; i++)
            {
                if (string.IsNullOrEmpty(footsteps[i].tag))
                {
                    if (!hasFallback) { entry = footsteps[i]; hasFallback = true; }   // 기본값도 먼저 배선된 것이 이긴다
                    continue;
                }
                if (footsteps[i].tag == floorTag) { entry = footsteps[i]; return true; }   // 같은 tag가 둘이면 먼저 것이 이긴다
            }
            return hasFallback;
        }

        // 공중 → 접지 전이 프레임에, 직전 프레임에 충분히 빠르게 떨어지고 있었으면 착지음. 이전 값 갱신은
        // 조건과 무관하게 매 프레임 끝에 한다 — 한 번 건너뛰면 다음 착지를 놓친다.
        private void PlayLandingIfDue()
        {
            bool landed = !_wasGroundedRender && AnimIsGrounded && _lastRenderVelY < -landVelocityThreshold
                          && !(interaction != null && interaction.IsSeated);   // 탑승·하차 순간 접지가 튀는 것 — 발소리와 같은 가드
            _wasGroundedRender = AnimIsGrounded;
            _lastRenderVelY = kcc != null ? kcc.RenderData.RealVelocity.y : 0f;
            if (!landed) return;

            RefreshFloorTag();
            AudioClip[] clips = LandClipsFor(currentFloorTag);
            if (clips == null || clips.Length == 0) return;

            if (!LocalSfx.TryGet(gameObject.scene.handle, out var sfx)) return;
            sfx.Play3D(clips[UnityEngine.Random.Range(0, clips.Length)], transform.position);
        }

        private AudioClip[] LandClipsFor(string floorTag)
        {
            return TryFindEntry(floorTag, out FloorFootstep entry) ? LandClipsOf(entry) : null;
        }

        private static AudioClip[] LandClipsOf(FloorFootstep entry)
        {
            return entry.landClips != null && entry.landClips.Length > 0 ? entry.landClips : entry.runClips;
        }

        // 스태미나가 0 이 되는 첫 프레임에만. 0 에 머무는 동안은 다시 울리지 않고, 회복 후 다시 고갈돼도
        // 쿨다운 안이면 건너뛴다.
        private void PlayExhaustedIfDue()
        {
            bool exhausted = Stamina <= 0f;
            bool justExhausted = exhausted && !_wasExhaustedRender;
            _wasExhaustedRender = exhausted;
            if (!justExhausted) return;
            if (Time.time - _lastExhaustedTime < exhaustedCooldown) return;
            if (exhaustedClips == null || exhaustedClips.Length == 0) return;

            if (!LocalSfx.TryGet(gameObject.scene.handle, out var sfx)) return;
            _lastExhaustedTime = Time.time;
            sfx.Play3D(exhaustedClips[UnityEngine.Random.Range(0, exhaustedClips.Length)], transform.position);
        }

        private AudioClip[] ClipsOf(FloorFootstep entry)
        {
            return (AnimIsRunning && entry.runClips != null && entry.runClips.Length > 0)
                ? entry.runClips
                : entry.walkClips;
        }

        private void VerifyFootsteps()
        {
            if (footsteps == null || footsteps.Length == 0)
            {
                Debug.LogError("[Footstep] footsteps 미배선 — 발소리가 전혀 나지 않는다", this);
                return;
            }

            bool hasDefault = false;
            for (int i = 0; i < footsteps.Length; i++)
            {
                string wiredTag = footsteps[i].tag;
                if (string.IsNullOrEmpty(wiredTag))
                {
                    hasDefault = true;
                    continue;
                }

                if (wiredTag != FloorTags.Wood && wiredTag != FloorTags.Grass
                    && wiredTag != FloorTags.Gravel && wiredTag != FloorTags.Concrete)
                    Debug.LogError($"[Footstep] footsteps[{i}] 태그 \"{wiredTag}\" — FloorTags에 없는 값이다. 이 항목은 영영 안 걸린다", this);
            }

            if (!hasDefault)
                Debug.LogError("[Footstep] 빈 tag 항목 없음 — 태그 없는 바닥(실내)에서 발소리가 안 난다", this);
        }

        private void VerifyCombatClips()
        {
            if (panSwingClip == null)
                Debug.LogError("[Attack] panSwingClip 미배선 — 프라이팬 스윙음이 나지 않는다", this);

            if (batSwingClip == null)
                Debug.LogError("[Attack] batSwingClip 미배선 — 야구방망이 스윙음이 나지 않는다", this);

            if (knockedOutClip == null)
                Debug.LogError("[Incapacitation] knockedOutClip 미배선 — 기절음이 나지 않는다", this);
        }

        private void PlayAttack(HeldItemKind weapon, float recoverySeconds)
        {
            // 원거리 — 발사음만. 휘두름 모션은 근접 전용이라 트리거하지 않는다.
            if (weapon == HeldItemKind.TranquilizerGun || weapon == HeldItemKind.TaserGun)
            {
                AudioClip fireClip = weapon == HeldItemKind.TranquilizerGun ? tranquilizerFireClip : taserFireClip;
                if (fireClip != null && LocalSfx.TryGet(gameObject.scene.handle, out var fireSfx))
                    fireSfx.Play3D(fireClip, transform.position);
                return;
            }

            if (weapon != HeldItemKind.FryingPan && weapon != HeldItemKind.BaseballBat) return;

            AudioClip swingClip = weapon == HeldItemKind.FryingPan ? panSwingClip : batSwingClip;
            if (swingClip != null && LocalSfx.TryGet(gameObject.scene.handle, out var sfx))
                sfx.Play3D(swingClip, transform.position);

            float speed = attackSwingClip != null && recoverySeconds > 0f
                ? Mathf.Max(1f, attackSwingClip.length / recoverySeconds)
                : 1f;

            animator.SetFloat(AttackSpeedId, speed);
            animator.SetTrigger(AttackId);
        }
    }
}
