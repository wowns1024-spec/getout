using Fusion;
using GetOut.Core;
using GetOut.Network;

using UnityEngine;

namespace GetOut.Player
{
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PlayerInputAdapter))]  //GameObject에 PlayerInputAdapter가 없을시 자동으로 붙여줌+adapter만 벗겨내는것도 막아줌
                                                    //->Spawned()의 GetComponent<PlayerInputAdapter>()가 null을 반환할 경로가 에디터 수준에서 차단

    public class PlayerMovementController : NetworkBehaviour
    {
        [SerializeField] private PlayerMovementSettings settings;
        // inputAdapter 필드 삭제 — 입력은 GetInput 으로 받는다
        // [SerializeField] MoveState state 삭제 — 아래 [Networked] 로 분해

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
        private PlayerHealthController health;   // 필드로 — 같은 어셈블리라 구체 타입 OK (아까 답)

        [Networked] private Vector2 AnimMoveDir { get; set; }
        [Networked] private NetworkBool AnimIsRunning{ get; set; }
        [Networked] private NetworkBool AnimIsGrounded { get; set; }

        private Animator animator;
        private static readonly int HorId = Animator.StringToHash("Hor");
        private static readonly int VertId = Animator.StringToHash("Vert");
        private static readonly int StateId = Animator.StringToHash("State");
        private static readonly int IsJumpId = Animator.StringToHash("IsJump");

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
               
            }

        }

        //Despawned 추가
        //         public override void Despawned(NetworkRunner runner, bool hasState)
        //         내 아바타였다면 SetInputProvider(null) 로 해제
        public override void Despawned(NetworkRunner runner, bool hasState)
        {
                if (Object.HasInputAuthority)
                    NetworkServices.Instance?.SetInputProvider(null);
        }
        public void ApplyKnockback(Vector3 sourcePosition, float power)
        {
            if (!Object.HasStateAuthority) return;   // 쓰기 — 가드 (오늘의 그 비대칭)
            Vector3 dir = transform.position - sourcePosition;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;  // TODO: 같은 위치 폭발 — 방향 불능. 무시할지 임의 방향일지 결정·주석
            KnockbackVelocity += dir.normalized * power;   // += : 연속 피격 누적 (점프와 동일 선택)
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

            if(GetInput(out PlayerInputData data))
            {
                NetworkButtons pressed = data.Buttons.GetPressed(PreviousButtons);

                // MoveIntent 조립 (입력이 있을 때만)
                //         data.MoveDirection.x  → moveX
                //         data.MoveDirection.y  → moveZ   (2D y = 3D z)
                //         data.Buttons.IsSet((int)PlayerInputButton.Sprint) → sprintHeld
                //         점프는 아래 참고
                intent.moveX = data.MoveDirection.x;
                intent.moveZ = data.MoveDirection.y;
                // 점프 판정
                //         data.Buttons.GetPressed(previousButtons) 로
                //         "이번에 새로 눌린 것" 만 골라낸다
                //         previousButtons 를 어디에 보관할지 생각해볼 것
                intent.sprintHeld = data.Buttons.IsSet((int)PlayerInputButton.Sprint);
                intent.jumpPressed = pressed.IsSet((int)PlayerInputButton.Jump);
                // 다음 틱 비교용으로 저장
                PreviousButtons = data.Buttons;

            }

            // MoveState 조립
            //         new MoveState(...) — 필드 순서 확인 필요
            //         isGrounded 는 controller.isGrounded 를 그대로
            MoveState state = default;

            state.stamina = Stamina;
            state.verticalVelocity = VerticalVelocity;
            state.isGrounded = controller.isGrounded;
            state.timeSinceRun = TimeSinceRun;
            state.knockbackVelocity = KnockbackVelocity;
             
            float speedMultiplier = health != null ? health.CurrentSpeedMultiplier : 1f;
            // 행동불능 판정 — -92의 조회 계약을 자가 소비. health 없는 프리팹에서도 이동은 살아야 하므로 null이면 false
            bool movementBlocked = health != null
                && health.TryGetIncapacitation(out IncapacitationKind kind)
                && HealthRules.BlocksMovement(kind);

            // Calculator 호출
            //         Time.fixedDeltaTime → Runner.DeltaTime
            state = PlayerMovementCalculator.Calculate(state, intent, settings, Runner.DeltaTime,
                                                       speedMultiplier, movementBlocked, out Vector3 displacement,out bool isRunning);            // 결과를 [Networked] 에 되돌려 담기
            //         Stamina, VerticalVelocity
            Stamina = state.stamina;
            VerticalVelocity = state.verticalVelocity;
            TimeSinceRun = state.timeSinceRun;
            KnockbackVelocity = state.knockbackVelocity;


            controller.Move(transform.TransformDirection(displacement)
                + state.knockbackVelocity * Runner.DeltaTime);
            lastOverGround = controller.isGrounded && IsCenterOverGround();
            // FUN, Move 다음 — 기존 한 줄 교체
            if (HasStateAuthority)
            {
                if (lastOverGround)
                {
                    if (GroundedStreak == 0f) CandidateGroundPos = transform.position;   // 구간 시작점 기록
                    GroundedStreak += Runner.DeltaTime;
                    if (GroundedStreak >= settings.SafeGroundConfirmSeconds)              // Settings에 1f 추가
                    {
                        LastGroundedPosition = CandidateGroundPos;   // "1초 전에 서 있던 곳"이 안전 지점
                        GroundedStreak = 0f;                         // 다음 구간
                    }
                }
                else GroundedStreak = 0f;                            // 공중·모서리면 구간 리셋
            }
            AnimMoveDir = new Vector2(intent.moveX, intent.moveZ);  // ← 차단(movementBlocked)됐으면 intent가 default라 자동으로 0
            AnimIsRunning = isRunning;    //← isRunning은 Calculator 안 지역변수. 어떻게 밖으로 꺼낼까? (예측 질문 ↓)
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
            VerticalVelocity = 0f; KnockbackVelocity = Vector3.zero;
        }
        public override void Render()
        {
            if (animator == null) return;
            // TODO: SetFloat(HorId, AnimMoveDir.x, 0.1f, Time.deltaTime)  ← 4번째·5번째 인자 = 댐핑. 갑작스런 0→1을 0.1초에 걸쳐 부드럽게
            animator.SetFloat(HorId, AnimMoveDir.x, 0.1f, Time.deltaTime);
            // TODO: Vert 동일
            animator.SetFloat(VertId, AnimMoveDir.y, 0.1f, Time.deltaTime);
            // TODO: SetFloat(StateId, AnimIsRunning ? 1f : 0f, 0.1f, Time.deltaTime)
            animator.SetFloat(StateId, AnimIsRunning ? 1f : 0f, 0.1f, Time.deltaTime);
            // TODO: SetBool(IsJumpId, !AnimIsGrounded)   ← 규약: IsJump = 공중
            animator.SetBool(IsJumpId, !AnimIsGrounded);
        }
        private void OnGUI()
        {
            // 내 아바타일 때만 표시
            //          Object.HasInputAuthority 체크
            //          Object 가 null 일 수 있으니 주의 (스폰 전)
            if (Object == null || !Object.HasInputAuthority)
                return;

            float x = Screen.width - 320f;   // 오른쪽 정렬 — 로비 UI(왼쪽)와 겹치지 않게
            GUI.Label(new Rect(x, 10, 300, 20), $"스태미나: {Stamina:F1}");
            GUI.Label(new Rect(x, 30, 300, 20), $"접지: {controller.isGrounded}");
            GUI.Label(new Rect(x, 50, 300, 20), $"수직속도: {VerticalVelocity:F2}");
            GUI.Label(new Rect(x, 70, 400, 20), $"streak: {GroundedStreak:F2}  overGround: {lastOverGround}");
            GUI.Label(new Rect(x, 90, 400, 20), $"safe: {LastGroundedPosition}");
            GUI.Label(new Rect(x, 110, 400, 20), $"pos: {transform.position}");
            GUI.Label(new Rect(x, 130, 300, 20), $"UI focus: {InputFocus.IsUiFocused(gameObject.scene.handle)}");
        }
    }
}