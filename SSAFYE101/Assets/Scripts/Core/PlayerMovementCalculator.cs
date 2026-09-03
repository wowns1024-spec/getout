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
            float deltaTime,float speedMultiplier,  //신규, 1f값이 정상
            out Vector3 displacement)
            {

                // TODO: 수평 속도 결정 지점(walkSpeed/runSpeed 선택 직후)에 speedMultiplier 곱하기
                // TODO: 결정 — 수직(중력·점프)에는 곱하지 않는다. 둔화는 "이동속도" 배율(계약 v2 문언)
                //       점프까지 느려지면 낙하 물리가 깨짐. 이 결정을 주석으로 남길 것

                bool isRunning = intent.sprintHeld && state.stamina > 0f;   //달리기 키 눌러져있고 스태미나가 남아있다면
                bool isJumping = intent.jumpPressed && state.stamina > settings.JumpStaminaCost;  //점프 키 눌러져있고 스테미나 남아있다면
                float speed = isRunning ? settings.RunSpeed : settings.WalkSpeed;   //달리기속도 혹은 걷는 속도

                float horizontalX=intent.moveX * speed;
                horizontalX *= speedMultiplier;
                float horizontalZ = intent.moveZ * speed;// 1. 수평: 입력 방향 × speed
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
                   
                
                //수직 속도값 결정 + 점프포함
                if(state.isGrounded && isJumping)
                {
                    vertical = settings.JumpImpulse;
                    state.stamina -= settings.JumpStaminaCost;
                }
                else if (state.isGrounded)
                    vertical = settings.GroundedSnap;
                else
                    vertical = state.verticalVelocity + settings.Gravity * deltaTime;// 2. 수직: 접지면 groundedSnap, 아니면 gravity 누적

                state.stamina = Mathf.Clamp(state.stamina, 0f, settings.MaxStamina);    //1번값이 2번-3번 범위를 넘어가면 자르기

                displacement = new Vector3(horizontalX, vertical, horizontalZ) * deltaTime;// 3. displacement = (수평, 수직, 수평) × deltaTime
                state.verticalVelocity = vertical;

                return state;// 4. 갱신된 state 반환
            }
    }
    
}
