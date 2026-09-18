using Fusion;
using GetOut.Core;
using GetOut.Network;
using UnityEngine;

namespace GetOut.Player
{
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PlayerInputAdapter))]  //GameObject에 PlayerInputAdapter가 없을시 자동으로 붙여줌+adapter만 벗겨내는것도 막아줌
                                                    //->Spawned()의 GetComponent<PlayerInputAdapter>()가 null을 반환할 경로가 에디터 수준에서 차단

    public class PlayerMovementController : NetworkBehaviour, IBeforeAllTicks
    {
        [SerializeField] private PlayerMovementSettings settings;
        //[Networked] 프로퍼티 두 개
        //         Stamina, VerticalVelocity
        //         isGrounded 는 매 틱 재조회하므로 제외
        [Networked] private float Stamina { get; set; }
        [Networked] private float VerticalVelocity { get; set; }
        [Networked] private float TimeSinceRun { get; set; }
        [Networked] private NetworkButtons PreviousButtons { get; set; }

        [Networked] private Vector3 KnockbackVelocity { get; set; }   // 신규 — 틱을 넘는 속도이므로 필수

        private Vector3 LastGroundedPosition { get; set; }   // 낙하 복귀 지점. 접지 틱마다 갱신
        private float GroundedStreak { get; set; }          // 연속 접지 시간
        private Vector3 CandidateGroundPos { get; set; }    // 이번 접지 구간의 시작 위치


        private CharacterController controller;
        private NetworkTransform networkTransform;   // 낙하 복귀 텔레포트용 — Spawned에서 캐싱
        private bool lastOverGround;                 // OnGUI 표시용 — FUN에서 갱신 (OnGUI는 프레임당 여러 번 돌아 레이캐스트 금지)
        private PlayerHealthController health;

        [Networked] private Vector2 AnimMoveDir { get; set; }
        [Networked] private NetworkBool AnimIsRunning { get; set; }
        [Networked] private NetworkBool AnimIsGrounded { get; set; }
        [Networked] private float PendingLaunch { get; set; }   // 틱을 넘는 값 — KnockbackVelocity와 같은 이유

        private Animator animator;
        private static readonly int HorId = Animator.StringToHash("Hor");
        private static readonly int VertId = Animator.StringToHash("Vert");
        private static readonly int StateId = Animator.StringToHash("State");
        private static readonly int IsJumpId = Animator.StringToHash("IsJump");
        private static readonly int IsSeatedId = Animator.StringToHash("IsSeated");
<<<<<<< ours
=======

        /// <summary>
        /// 탑승 중 모델 축척 — <b>캐릭터가 차보다 크다.</b>
        ///
        /// <para>
        /// 앉은 몸이 원점에서 1.576m(모자 포함)인데 차 실내는 좌석면 0.90 ~ 지붕 2.00 으로 1.1m 다.
        /// 앉은 상체(1.576 - 0.41 = 1.166m)가 실내보다 크므로, <b>좌석을 아무리 내려도 머리가
        /// 지붕을 뚫는다</b> — 엉덩이를 좌석면에 맞추면 꼭대기가 2.066 으로 7cm 초과였다.
        /// 모자를 빼도 1.562 라 모자 탓이 아니다.
        /// </para>
        ///
        /// <para>
        /// 0.85 면 꼭대기 1.891 로 지붕 아래 10cm 여유이고 엉덩이는 0.90 그대로다(실측 계산).
        /// 0.90 은 1.949 로 아슬아슬해 흔들리면 다시 걸린다.
        /// </para>
        ///
        /// <para>
        /// ⚠️ <b>모델만 줄인다.</b> 카메라는 모델의 형제라(Capsule / Main Camera · Base_Model)
        /// 이 축척에 딸려가지 않는다 — 탄 사람의 1인칭 시점 높이는 그대로다.
        /// 콜라이더(CharacterController)도 루트에 있어 건드리지 않는다.
        /// </para>
        /// </summary>
        private const float SeatedModelScale = 0.85f;

        // 프리팹이 정한 본래 축척(Base_Model 은 1.2 배로 들어와 있다). 첫 Render 에서 기록한다 —
        // 여기에 곱해야 「원래대로」가 1 로 고정되지 않는다.
        private Vector3 _modelScaleBase;
        private bool _modelScaleCaptured;

        private void ApplySeatedScale(bool seated)
        {
            if (animator == null)
            {
                return;
            }
            Transform model = animator.transform;
            if (!_modelScaleCaptured)
            {
                _modelScaleBase = model.localScale;
                _modelScaleCaptured = true;
            }
            Vector3 target = _modelScaleBase * (seated ? SeatedModelScale : 1f);
            if (model.localScale != target)
            {
                model.localScale = target;
            }
        }
>>>>>>> theirs
        private static readonly int VertSpeedId = Animator.StringToHash("VertSpeed");
        private static readonly int HitId = Animator.StringToHash("Hit");
        private static readonly int IsDownId = Animator.StringToHash("IsDown");
        private static readonly int AttackId = Animator.StringToHash("Attack");
        private static readonly int AttackSpeedId = Animator.StringToHash("AttackSpeed");
        // 공격 승인 신호(-412). 같은 오브젝트의 Interaction 컴포넌트가 구현한다.
        // 남의 컴포넌트라 ChangeDetector가 못 보므로 Render에서 직접 비교한다 (-414)
        private IInteractionStateQuery interaction;
        private byte lastAttackSequence;
        // 배속 계산용. 상수 대신 클립에서 길이를 읽는다 — 클립을 갈아도 코드가 안 바뀌게
        [SerializeField] private AnimationClip attackSwingClip;


        private void Awake()
        {
            // controller 캐싱은 여기 남겨도 된다.
            // 네트워크와 무관한 로컬 컴포넌트 참조이기 때문.
            controller = GetComponent<CharacterController>();
            animator = GetComponentInChildren<Animator>();
        }

        public override void Spawned()
        {
            health = GetComponent<PlayerHealthController>();
            interaction = GetComponent<IInteractionStateQuery>();
            if (interaction == null)
                Debug.LogError("[Attack] IInteractionStateQuery 없음 — 공격 모션 불가", this);
            else lastAttackSequence = interaction.AttackSequence;

            networkTransform = GetComponent<NetworkTransform>();
            if (networkTransform == null)
                Debug.LogError("[Fall] NetworkTransform 없음 — 낙하 복귀 텔레포트 불가", this);

            if (HasStateAuthority)
            {
                Stamina = settings.MaxStamina;
                LastGroundedPosition = transform.position;
            }

            //내 아바타일 때만 입력 제공자로 등록
            //         Object.HasInputAuthority 검사 필수
            //         GetComponent<PlayerInputAdapter>() 로 어댑터를 찾고
            //         NetworkServices.Instance.SetInputProvider(adapter.CollectInput)
            if (Object.HasInputAuthority)
            {
                var adapter = GetComponent<PlayerInputAdapter>();
                NetworkServices.Instance.SetInputProvider(adapter.CollectInput);
                adapter.EnableActions();

            }
            if (!HasStateAuthority)
            {
                // CharacterController는 생성 시점(프리팹 기본 좌표 -3.5, 0, -10) 위치를 내부 캐시한다.
                // Client 복제 스폰은 NetworkTransform이 그 캐시가 생긴 "뒤에" transform을 옮기므로,
                // 첫 Move()가 캐시 기준으로 계산해 스폰 위치를 덮어씀 — 계측: Move 직후 (-2.42, 0.00, -10.00).
                // 껐다 켜서 현재 transform으로 재초기화. 죽은 코드 아님 — 지우면 Client 아바타가 다시 낙하한다.
                // Host는 제외(!HasStateAuthority): onBeforeSpawned(PlayerSpawner.ApplySpawnPose)가 Awake보다
                // 앞이라 CC가 처음부터 맞는 위치를 캐시 — 같은 기법이 그쪽에 이미 있다.
                controller.enabled = false;
                controller.enabled = true;
            }
        }

        //Despawned 추가
        //         public override void Despawned(NetworkRunner runner, bool hasState)
        //         내 아바타였다면 SetInputProvider(null) 로 해제
        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            // 권한 조건 밖: 파괴 순서에 따라 Object 접근이 실패할 수 있고,
            // 어댑터의 actionsEnabled 가드가 남의 액션을 건드리지 않음을 보장한다(-306)
            GetComponent<PlayerInputAdapter>()?.DisableActions();

            if (Object.HasInputAuthority)
                NetworkServices.Instance?.SetInputProvider(null);
        }
        public void ApplyKnockback(Vector3 sourcePosition, float power)
        {
            if (!Object.HasStateAuthority) return;
            Vector3 dir = transform.position - sourcePosition;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;  // TODO: 같은 위치 폭발 — 방향 불능. 무시할지 임의 방향일지 결정·주석
            KnockbackVelocity += dir.normalized * power;   // += : 연속 피격 누적 (점프와 동일 선택)
        }
        // 외부 수직 임펄스 요청 (-428, J3 바운스 패드).
        // 세기는 호출자(Interaction)가 정한다 — ApplyKnockback의 power와 같은 태도로 상한 클램프 없음.
        // 참고: JumpImpulse 4.5f가 일반 점프. 60Hz에서 upwardSpeed 50이면 틱당 약 0.83m 변위라
        //       얇은 콜라이더는 통과할 수 있다(천장 관통 기믹이면 의도, 벽이면 버그) — 실기에서 J3와 값 조율.
        // 넉백과 달리 Max: 겹친 패드는 가장 센 것 하나만 먹는다(누적하면 두 배로 날아감).
        public void ApplyLaunch(float upwardSpeed)
        {
            if (!Object.HasStateAuthority) return;
            if (upwardSpeed <= 0f) return;
            PendingLaunch = Mathf.Max(PendingLaunch, upwardSpeed);

        }
        // 리심(되감기) 구간이 시작되기 전 한 번 불린다.
        // [Networked] 상태와 transform은 롤백되지만 CharacterController 내부 위치는 복제 대상이 아니라
        // 롤백되지 않는다 — 되돌린 좌표에서 Move를 부르면 CC가 기억하는 지난 자리에서 스윕이 시작돼
        // 차이가 매 정정마다 누적된다(J1 실측: 틱당 최대 32.8m, 정상 상한 0.156m의 210배 — -307).
        // 껐다 켜서 현재 transform으로 재초기화. Photon의 NetworkCharacterController도 같은 지점에서
        // 같은 처리를 한다. -295(스폰 시 CC 캐시)와 같은 원인의 상시 버전.
        public void BeforeAllTicks(bool resimulation, int tickCount)
        {
            if (!resimulation) return;


            controller.enabled = false;
            controller.enabled = true;
        }
        public override void FixedUpdateNetwork()
        {

            // 낙하 복귀는 틱의 첫 행동 — 같은 틱에 Move를 돌리지 않는다 (텔레포트 위치를 스윕이 흔들지 않게)
            if (HasStateAuthority && transform.position.y < settings.KillFloorY)
            {
                RecoverFromFall();
                return;
            }
            // 입력 수신
            //         if (GetInput(out PlayerInputData data)) { ... }
            //         실패하면 입력 없이 진행 — 아래 참고
            MoveIntent intent = default; // 먼저 선언, 입력 없으면 전부 0/false

            if (GetInput(out PlayerInputData data))
            {
                // 2D 입력축과 버튼 에지 판정은 순수 변환 함수에서 일관되게 처리한다.
                intent = PlayerInputMapper.ToMoveIntent(data, PreviousButtons);
                // 다음 틱 비교용으로 저장
                PreviousButtons = data.Buttons;

            }

            // 금고 조작 중엔 점프 의도만 지운다 (-417). Jump 비트는 Host 금고 미니게임이 읽어야 하므로
            // 어댑터에서 지우지 않고 소비자인 여기서 가린다. FUN 안이라 리심 틱에서도 그 틱의 값으로 판정된다.
            // interaction 없으면 원래대로 점프 — health null과 같은 원칙.
            bool jumpBlocked = interaction != null
                && interaction.IsOperatingSafe;
            if (jumpBlocked) intent.jumpPressed = false;

            // MoveState 조립
            //         new MoveState(...) — 필드 순서 확인 필요
            //         isGrounded 는 controller.isGrounded 를 그대로
            MoveState state = default;

            state.stamina = Stamina;
            state.verticalVelocity = VerticalVelocity;
            state.isGrounded = controller.isGrounded;
            state.timeSinceRun = TimeSinceRun;
            state.knockbackVelocity = KnockbackVelocity;
            state.pendingLaunch = PendingLaunch;

            float speedMultiplier = health != null ? health.CurrentSpeedMultiplier : 1f;
            // 행동불능 판정 — -92의 조회 계약을 자가 소비. health 없는 프리팹에서도 이동은 살아야 하므로 null이면 false
            bool movementBlocked = health != null
                && health.TryGetIncapacitation(out IncapacitationKind kind)
                && HealthRules.BlocksMovement(kind);

            // Calculator 호출
            state = PlayerMovementCalculator.Calculate(state, intent, settings, Runner.DeltaTime,
                                                       speedMultiplier, movementBlocked, out Vector3 displacement, out bool isRunning);            // 결과를 [Networked] 에 되돌려 담기
            Stamina = state.stamina;
            VerticalVelocity = state.verticalVelocity;
            TimeSinceRun = state.timeSinceRun;
            KnockbackVelocity = state.knockbackVelocity;
            PendingLaunch = state.pendingLaunch;

            controller.Move(transform.TransformDirection(displacement)
                + state.knockbackVelocity * Runner.DeltaTime);

            lastOverGround = controller.isGrounded && IsCenterOverGround();

            if (HasStateAuthority)
            {
                if (lastOverGround)
                {
                    if (GroundedStreak == 0f) CandidateGroundPos = transform.position;   // 구간 시작점 기록
                    GroundedStreak += Runner.DeltaTime;
                    if (GroundedStreak >= settings.SafeGroundConfirmSeconds)
                    {
                        LastGroundedPosition = CandidateGroundPos;   // "1초 전에 서 있던 곳"이 안전 지점
                        GroundedStreak = 0f;                         // 다음 구간
                    }
                }
                else GroundedStreak = 0f;                            // 공중·모서리면 구간 리셋
            }
            AnimMoveDir = new Vector2(intent.moveX, intent.moveZ);  // ← 차단(movementBlocked)됐으면 intent가 default라 자동으로 0
            AnimIsRunning = isRunning;
            AnimIsGrounded = controller.isGrounded;
        }
        private bool IsCenterOverGround()
        {
            Vector3 origin = transform.position + controller.center;
            float length = controller.height * 0.5f + 0.3f;
            // Multi-Peer: 아바타는 런너의 물리 씬에 있다. Physics.Raycast(기본 씬)는 아무것도 못 맞힘 (-55)
            return Runner.GetPhysicsScene().Raycast(origin, Vector3.down, length, ~0, QueryTriggerInteraction.Ignore);
        }
        private void RecoverFromFall()
        {
            if (networkTransform == null) return;   // Spawned에서 이미 에러 로그 — 여기서 매 틱 예외 방지
            Vector3 target = LastGroundedPosition + Vector3.up * 0.5f;
            Debug.LogWarning($"[Fall] Y {transform.position.y:F1} 추락 — {target}로 복귀. 씬에 바닥/스폰 포인트 확인 필요");
            controller.enabled = false;
            networkTransform.Teleport(target);   // 보간 끊고 스냅 — transform 대입은 클라·렌더 보간이 되돌림
            controller.enabled = true;
            VerticalVelocity = 0f; KnockbackVelocity = Vector3.zero; PendingLaunch = 0f;
        }
        public override void Render()
        {
            if (animator == null) return;
            animator.SetFloat(HorId, AnimMoveDir.x, 0.1f, Time.deltaTime);
            animator.SetFloat(VertId, AnimMoveDir.y, 0.1f, Time.deltaTime);
            animator.SetFloat(StateId, AnimIsRunning ? 1f : 0f, 0.1f, Time.deltaTime);
            animator.SetBool(IsJumpId, !AnimIsGrounded);
            animator.SetFloat(VertSpeedId, VerticalVelocity);
            // 탑승 중이면 앉은 자세로 (-429 의 좌석 고정 위에 올리는 표시).
            //
            // 좌석에 고정만 하고 자세를 안 바꾸니 선 채로 차에 실려 갔다(사용자 지적 2026-09-18).
            // 위치는 위에서 이미 좌석으로 덮고 있었고, 남은 것이 자세였다.
            //
            // <b>Render 에서 건다 — 모든 피어에서 돈다.</b> 남이 탄 모습도 같이 앉아야 한다.
            // 값의 출처(IsSeated)가 복제 상태라 피어마다 갈리지 않는다.
            //
            // 클립은 Kevin Iglesias 팩의 SitMedium01(의자 높이)이다. 우리 캐릭터 팩
            // (Cute_Characters)에는 앉기가 없지만 양쪽 다 Humanoid 라 리타게팅으로 실린다.
            // 조수석과 트렁크를 같은 자세로 둔다 — 좌석 계약이 IsSeated 한 칸이라 어디에 앉았는지는
            // 아직 구분할 수 없다(나누려면 Interaction 쪽 계약에 칸이 하나 더 필요하다).
<<<<<<< ours
            animator.SetBool(IsSeatedId, interaction != null && interaction.IsSeated);
=======
            bool seated = interaction != null && interaction.IsSeated;
            animator.SetBool(IsSeatedId, seated);
            ApplySeatedScale(seated);
>>>>>>> theirs
            //       damping 없이 그대로 — 부호가 바뀌는 순간이 중요하므로 보간하면 전환이 늦는다
            bool isDown = health != null
                && health.TryGetIncapacitation(out IncapacitationKind kind)
                && HealthRules.BlocksMovement(kind);
            animator.SetLayerWeight(1, isDown ? 0f : 1f);
            animator.SetBool(IsDownId, isDown);

            // 공격 승인 순번 비교(-414). Interaction 컴포넌트의 값이라 ChangeDetector 범위 밖 — 직접 비교.
            // 한 프레임에 여러 번 올라도 한 번만 재생한다.
            if (interaction == null) return;
            byte now = interaction.AttackSequence;
            if (now != lastAttackSequence)
            {
                lastAttackSequence = now;
                PlayAttack(interaction.AttackWeapon, interaction.AttackRecoverySeconds);
            }

        }
        private void OnGUI()
        {

            if (Object == null || !Object.HasInputAuthority) return;

            float x = Screen.width - 320f;   // 오른쪽 정렬 — 로비 UI(왼쪽)와 겹치지 않게
            GUI.Label(new Rect(x, 10, 300, 20), $"체력: {(health != null ? health.CurrentHealth : 0f):F0}");
            GUI.Label(new Rect(x, 30, 300, 20), $"상태: {(health != null ? health.CurrentIncapacitation : IncapacitationKind.None)}");
            GUI.Label(new Rect(x, 50, 300, 20), $"스태미나: {Stamina:F1}");
            GUI.Label(new Rect(x, 70, 300, 20), $"UI focus: {InputFocus.IsUiFocused(gameObject.scene.handle)}");

        }
        /// 피격 연출 — HealthController가 값 변경을 감지했을 때 호출
        public void PlayHitReaction()
        {
            // TODO: animator null 가드 후 SetTrigger
            if (animator == null) return;
            animator.SetTrigger(HitId);
        }
        private void PlayAttack(HeldItemKind weapon, float recoverySeconds)
        {
            // 근접만 재생. 원거리(마취총·테이저건)는 발사 클립이 없어 이번 범위 밖 (-414)
            if (weapon != HeldItemKind.FryingPan && weapon != HeldItemKind.BaseballBat) return;

            // 클립이 쿨다운보다 길면 배속으로 맞춘다. 짧으면 1×로 두고 남는 시간은 idle (J3 합의, 하한 1×)
            // 팬 0.35s → 2.19×, 방망이 1.2s → 1× (Punch 0.767s 기준)
            float speed = attackSwingClip != null && recoverySeconds > 0f
                ? Mathf.Max(1f, attackSwingClip.length / recoverySeconds)
                : 1f;

            // 전이 프레임에 배속이 이미 들어가 있어야 하므로 Trigger를 마지막에
            animator.SetFloat(AttackSpeedId, speed);
            animator.SetTrigger(AttackId);
        }
    }
}
