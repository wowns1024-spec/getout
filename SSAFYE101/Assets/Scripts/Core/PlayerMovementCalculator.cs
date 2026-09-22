using UnityEngine;

namespace GetOut.Core
{
    [System.Serializable]
    public struct MoveState
    {
        public float verticalVelocity;  //낙하속도
        public bool isGrounded; //땅접지 판단
        public float stamina;   //스태미나 양    
        public float timeSinceRun;  //달리기 이후 시간지연 계산 변수
        public Vector3 knockbackVelocity;   //수평 넉백 잔여 속도 (y=0 유지)
        public float pendingLaunch;   // 외부 수직 임펄스(바운스 패드 -428). 0 = 없음. 계산기가 소비하고 0으로 되돌린다
        public float hangRemaining;   // 천장 매달리기 잔여 시간(-458). 0 = 없음. 매 틱 감소한다(pendingLaunch처럼 한 번 소비하고 끝이 아니다)
        // 케이블타이에 묶였는가 (-494). 속박은 무기한 KnockedOut으로 오므로
        // movementBlocked가 참인데, 묶인 도둑은 기어갈 수 있어야 한다.
        // 이 값이 참이면 계산기가 차단을 풀고 대신 걷기 속도를 크게 낮춘다.
        public bool isRestrained;
    }
    public struct MoveIntent
    {
        public float moveX; //좌우 이동
        public float moveZ; //앞뒤 이동
        public bool sprintHeld; //달리기키 판단
        public bool jumpPressed;    //점프키 판단
    }

    public static class PlayerMovementCalculator
    {
        public static MoveState Calculate(
            MoveState state,
            MoveIntent intent,
            PlayerMovementSettings settings,
            float deltaTime,
            float speedMultiplier,  //신규, 1f값이 정상
            bool movementBlocked,   //true면 이동 의도 무효(행동불능)
            out Vector3 displacement,
            out bool isRunning  //애니메이션 용 - 이번 틱 달리기 판정(상태x, 계산 결과)
            )
            {
            // 행동불능이면 이동 의도 전체를 무효화 — 이동·점프·스프린트 동시 차단 (GAME_RULES, -199).
            // 중력·넉백은 죽이지 않는다: 공중에서 기절하면 떨어져야 하고, 넉백은 intent를 거치지 않는다.
            //
            // 속박만 예외다 (-494). 속박은 무기한 KnockedOut으로 와서 movementBlocked에 걸리지만,
            // 묶인 도둑은 기어갈 수 있어야 한다. 그래서 방향 입력은 살리고 스프린트·점프만 끈 뒤
            // 아래 speed에서 RestrainedSpeedMultiplier를 곱한다.
            // ⚠️ 스프린트를 반드시 꺼야 한다: RunSpeed(10)가 기어가기 속도(0.25 × WalkSpeed = 1.5)보다
            //    빨라, 살려 두면 묶인 쪽이 오히려 빨라진다.
            // 스태미나는 따로 손대지 않는다 — isRunning이 sprintHeld를 보므로 여기서 끄면 저절로
            // 거짓이 되고, 달리기 갈래를 안 타니 소모도 회복 지연도 평소 걷기와 같다.
            bool crawling = movementBlocked && state.isRestrained;
            if (crawling)
            {
                intent.sprintHeld = false;
                intent.jumpPressed = false;
            }
            else if (movementBlocked) intent = default;

            float moveSqr = intent.moveX * intent.moveX + intent.moveZ * intent.moveZ;
            bool hasMoveInput = moveSqr > 0.0001f;   // 0.01 미만 입력은 정지로 본다 — 아날로그 스틱 드리프트 차단
            isRunning = intent.sprintHeld && hasMoveInput && state.stamina > 0f;

            bool isJumping = intent.jumpPressed && state.stamina > settings.JumpStaminaCost;  //점프 키 눌러져있고 스테미나 남아있다면
                float speed = isRunning ? settings.RunSpeed : settings.WalkSpeed;   //달리기속도 혹은 걷는 속도
                // 속박 중에는 걷기 속도를 크게 낮춘다 (-494). 위에서 sprintHeld를 껐으므로
                // isRunning은 이미 거짓이고, 여기 speed는 반드시 WalkSpeed다.
                if (crawling) speed *= settings.RestrainedSpeedMultiplier;

                // 대각선 입력에서도 축 하나를 누를 때와 같은 최대 이동 속도를 유지한다.
                // ClampMagnitude는 아날로그 입력의 작은 크기는 보존하면서 대각선·초과 입력만 제한한다.
                Vector2 moveInput = Vector2.ClampMagnitude(new Vector2(intent.moveX, intent.moveZ), 1f);
                float horizontalX = moveInput.x * speed;
                horizontalX *= speedMultiplier;
                float horizontalZ = moveInput.y * speed;// 1. 수평: 입력 방향 × speed
                horizontalZ *= speedMultiplier;    
                float vertical;

                //스태미나 값 결정
                if (isRunning)  //달리는 중이라면
                {
                    state.stamina -= settings.StaminaDrainPerSecond * deltaTime;    //스태미나값 초당 감소속도*dt값 으로 감소
                    state.timeSinceRun = 0f;    //지연 시간 없음
                }
                else  //달리지 않게되면
                {
                    state.timeSinceRun += deltaTime;    //지연시간 에 dt씩 더해가며 지연시작
                    if (state.timeSinceRun >= settings.StaminaRecoverDelay) //지연시간이 회복시작 지연시간을 넘는다면
                        state.stamina += settings.StaminaRecoverPerSecond * deltaTime;  //스테미나 초당 회복속도*dt값으로 회복
                }

            // 천장 매달리기(-458, J3 바운스 패드 천장 박치기). 수직 속도 0으로 붙들어 둔다.
            // ⚠️ 바로 아래 pendingLaunch와 달리 movementBlocked를 보지 않는다 — Interaction이 매달리는
            // 같은 틱에 ApplyIncapacitation(Disabled, 1초)를 걸기 때문이다. pendingLaunch처럼 보류하면
            // 중력이 그대로 먹어 머리를 내민 채 즉시 떨어지고 연출이 통째로 안 난다.
            if (state.hangRemaining > 0f)
            {
                vertical = 0f;
                state.hangRemaining -= deltaTime;
            }
            else if (!movementBlocked && state.pendingLaunch > 0f)
            {
                vertical = state.pendingLaunch;
                state.pendingLaunch = 0f;
            }
            //수직 속도값 결정 + 점프포함
            else if (state.isGrounded && isJumping)
            {
                vertical = settings.JumpImpulse;
                state.stamina -= settings.JumpStaminaCost;
            }
            else if (state.isGrounded)
                vertical = settings.GroundedSnap;
            else
            {
                vertical = state.verticalVelocity + settings.Gravity * deltaTime;// 2. 수직: 접지면 groundedSnap, 아니면 gravity 누적
                vertical = Mathf.Max(vertical, settings.TerminalVelocity);//  Max인 이유: 둘 다 음수라 "더 작은(더 빠른 낙하) 쪽을 잘라 올린다" — Min으로 쓰면 반대로 동작.
            }

                state.stamina = Mathf.Clamp(state.stamina, 0f, settings.MaxStamina);    //1번값이 2번-3번 범위를 넘어가면 자르기

                // 넉백 감쇠 — Pow(damping, dt) 형태라 틱레이트가 바뀌어도 초당 감쇠 체감이 동일
                // (damping = "1초 후 잔존율". 매 틱 고정 곱이면 틱레이트 변경 시 감쇠 속도가 변함)
                state.knockbackVelocity *= Mathf.Pow(settings.KnockbackDamping, deltaTime);
                if (state.knockbackVelocity.sqrMagnitude
                     < settings.KnockbackStopThreshold * settings.KnockbackStopThreshold)
                    state.knockbackVelocity = Vector3.zero;   // 미세 미끄러짐 방지 스냅  

                displacement = new Vector3(horizontalX, vertical, horizontalZ) * deltaTime;// 3. displacement = (수평, 수직, 수평) × deltaTime
                state.verticalVelocity = vertical;

                return state;// 4. 갱신된 state 반환
            }
    }
    
}
