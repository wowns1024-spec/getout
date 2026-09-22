using GetOut.Core;
using NUnit.Framework;
using NUnit.Framework.Interfaces;
using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;

public class PlayerMovementCalculatorTests
{
    // A Test behaves as an ordinary method
    [Test]
    public void 앞으로_입력하면_walkSpeed만큼_이동한다()
    {
        // 준비
        var settings = ScriptableObject.CreateInstance<PlayerMovementSettings>();
        MoveState state = new MoveState { verticalVelocity = 0f, isGrounded = true };
        MoveIntent intent = new MoveIntent { moveX = 0f, moveZ = 1f };
        float dt = 0.1f;

        // 실행
        PlayerMovementCalculator.Calculate(state, intent, settings, dt,1f,false, out Vector3 displacement,out bool isRunning);

        // 검증
        Assert.AreEqual(settings.WalkSpeed * dt, displacement.z, 0.001f);
        Assert.AreEqual(0f, displacement.x, 0.001f);
    }

    [Test]
    public void 대각선_입력도_직선과_같은_속도로_이동한다()
    {
        var settings = ScriptableObject.CreateInstance<PlayerMovementSettings>();
        MoveState state = new MoveState { isGrounded = true, stamina = settings.MaxStamina };
        MoveIntent intent = new MoveIntent { moveX = 1f, moveZ = 1f };
        float dt = 0.1f;

        PlayerMovementCalculator.Calculate(state, intent, settings, dt, 1f, false,
            out Vector3 displacement, out bool isRunning);

        Vector2 horizontal = new Vector2(displacement.x, displacement.z);
        Assert.AreEqual(settings.WalkSpeed * dt, horizontal.magnitude, 0.0001f);
        Assert.AreEqual(horizontal.x, horizontal.y, 0.0001f);
    }

    [Test]
    public void 접지면_GroundedSnap이_적용된다()
    {
        var settings = ScriptableObject.CreateInstance<PlayerMovementSettings>();
        MoveState state = new MoveState { isGrounded = true, stamina = settings.MaxStamina };
        MoveIntent intent = default;
        float dt = 0.1f;

        MoveState next = PlayerMovementCalculator.Calculate(state, intent, settings, dt, 1f, false,
            out Vector3 displacement, out bool isRunning);

        Assert.AreEqual(settings.GroundedSnap, next.verticalVelocity, 0.0001f);
        Assert.AreEqual(settings.GroundedSnap * dt, displacement.y, 0.0001f);
    }

    [Test]
    public void 접지면에서_점프하면_JumpImpulse가_적용된다()
    {
        var settings = ScriptableObject.CreateInstance<PlayerMovementSettings>();
        MoveState state = new MoveState { isGrounded = true, stamina = settings.MaxStamina };
        MoveIntent intent = new MoveIntent { jumpPressed = true };
        float dt = 0.1f;

        MoveState next = PlayerMovementCalculator.Calculate(state, intent, settings, dt, 1f, false,
            out Vector3 displacement, out bool isRunning);

        Assert.AreEqual(settings.JumpImpulse, next.verticalVelocity, 0.0001f);
        Assert.AreEqual(settings.JumpImpulse * dt, displacement.y, 0.0001f);
    }
    [Test]
    public void 공중에서_수직속도가_중력만큼_증가한다()
    {
        //준비
        var settings = ScriptableObject.CreateInstance<PlayerMovementSettings>();
        MoveState state = new MoveState { verticalVelocity = 0f, isGrounded = false };
        MoveIntent intent = new MoveIntent { moveX = 0f, moveZ = 0f };
        float dt = 0.1f;

        //실행
        MoveState result = PlayerMovementCalculator.Calculate(state, intent, settings, dt,1f, false, out Vector3 displacement, out bool isRunning);

        //검증
        Assert.AreEqual(-9.81f * dt,result.verticalVelocity);   //기대값,실제값 순서
    }
    // A UnityTest behaves like a coroutine in Play Mode. In Edit Mode you can use
    // `yield return null;` to skip a frame.

    [Test]
    public void 달릴때_스태미나가_줄어든다()
    {
        //준비
        var settings = ScriptableObject.CreateInstance<PlayerMovementSettings>();
        MoveState state = new MoveState { verticalVelocity = 0f, isGrounded = true, stamina = 100f, timeSinceRun = 0f };
        MoveIntent intent = new MoveIntent { moveX = 0f, moveZ = 1f, jumpPressed = false, sprintHeld = true };
        float dt = 0.1f;

        //실행
        MoveState result = PlayerMovementCalculator.Calculate(state, intent, settings, dt,1f, false, out Vector3 displacement, out bool isRunning);

        //검증
        Assert.AreEqual(state.stamina - settings.StaminaDrainPerSecond * dt, result.stamina, 0.001f); //dt만큼 달린 후 남을 스태미나 계산결과와 테스트 결과값이 같은지
    }

    [Test]
    public void 스테미나가_0이면_달리기_입력이_있어도_달리지_못한다()
    {
        //준비
        var settings = ScriptableObject.CreateInstance<PlayerMovementSettings>();
        MoveState state = new MoveState { verticalVelocity = 0f, isGrounded = true, stamina = 0f, timeSinceRun = 0f };
        MoveIntent intent = new MoveIntent { moveX = 0f, moveZ = 1f, jumpPressed = false, sprintHeld = true };
        float dt = 0.1f;

        //실행
        MoveState result = PlayerMovementCalculator.Calculate(state, intent, settings, dt,1f, false, out Vector3 displacement, out bool isRunning);

        //검증
        Assert.AreEqual(settings.WalkSpeed * dt, displacement.z, 0.001f); //걷었을때 거리계산값과 테스트 거리가 같은지
        Assert.AreEqual(0f, result.stamina, 0.001f);
    }

    [Test]
    public void 공중에선_점프가_무시된다()
    {
        //준비
        var settings = ScriptableObject.CreateInstance<PlayerMovementSettings>();
        MoveState state = new MoveState { verticalVelocity = 0f, isGrounded = false, stamina = 0f, timeSinceRun = 0f };
        MoveIntent intent = new MoveIntent { moveX = 0f, moveZ = 0f, jumpPressed = true, sprintHeld = false };
        float dt = 0.1f;

        //실행
        MoveState result = PlayerMovementCalculator.Calculate(state, intent, settings, dt,1f, false, out Vector3 displacement, out bool isRunning);

        //검증
        Assert.AreEqual(settings.Gravity * dt, result.verticalVelocity, 0.001f);  //수직 속도가 jumpimpulse와 같지 않은지
    }
    // 공통 참고:
    //   MoveState state = default; 로 시작해서 필요한 필드만 채우면 된다
    //   MoveIntent intent = default; → 이동 없음, sprint/jump 전부 false
    //   호출 형태: PlayerMovementCalculator.Calculate(state, intent, settings, dt, out Vector3 _)
    //   displacement 가 필요 없는 테스트는 out Vector3 _ 로 버려도 된다

    [Test]
    public void 대기시간_달리지_않으면_deltaTime만큼_누적되는가()
    {
        // 준비
        // state — stamina 는 절반쯤 (settings.MaxStamina * 0.5f),
        //               timeSinceRun = 0f
        //       intent — default 그대로 (sprintHeld = false 가 핵심)
        //       dt — 0.02f 같은 상수를 지역 변수로
        var settings = ScriptableObject.CreateInstance<PlayerMovementSettings>();
        MoveState state = new MoveState { verticalVelocity = 0f, isGrounded = false, stamina = settings.MaxStamina * 0.5f, timeSinceRun = 0f };
        MoveIntent intent = new MoveIntent { moveX = 0f, moveZ = 0f, jumpPressed = false, sprintHeld = false };
        float dt = 0.02f;

        // 실행
        // Calculate 1회 호출
        MoveState next = PlayerMovementCalculator.Calculate(state, intent, settings, dt,1f, false, out Vector3 displacement, out bool isRunning);

        // 검증
        // Assert.AreEqual(dt, next.timeSinceRun, 0.0001f)
        Assert.AreEqual(dt, next.timeSinceRun, 0.0001f);
    }

    [Test]
    public void 회복_경계값_대기시간이_정확히_RecoverDelay일때_회복되는가()
    {
        // 준비
        // stamina 절반, timeSinceRun = settings.StaminaRecoverDelay
        //       (직접 대입 — 테스트 1이 누적을 이미 증명하므로)
        var settings = ScriptableObject.CreateInstance<PlayerMovementSettings>();
        MoveState state = new MoveState { verticalVelocity = 0f, isGrounded = false, stamina = settings.MaxStamina * 0.5f, timeSinceRun = settings.StaminaRecoverDelay };
        MoveIntent intent = new MoveIntent { moveX = 0f, moveZ = 0f, jumpPressed = false, sprintHeld = false };
        float dt = 0.02f;

        // 실행
        // Calculate 1회
        MoveState next = PlayerMovementCalculator.Calculate(state, intent, settings, dt,1f, false, out Vector3 displacement, out bool isRunning);

        // 검증
        // Assert.Greater(next.stamina, 시작값)
        //       — 정확한 양보다 "증가했다" 가 이 테스트의 관심사
        Assert.Greater(next.stamina, state.stamina);
    }

    [Test]
    public void 회복_상한_MaxStamina를_넘지_않는가()
    {
        // 준비
        // stamina = settings.MaxStamina 보다 아주 살짝 아래
        //       timeSinceRun = 회복 조건 충족값
        //       힌트: 회복량(RecoverPerSecond * dt)보다 부족분이 작아야
        //             Clamp 가 실제로 작동하는 상황이 된다
        var settings = ScriptableObject.CreateInstance<PlayerMovementSettings>();
        MoveState state = new MoveState { verticalVelocity = 0f, isGrounded = false, stamina = settings.MaxStamina - 0.01f, timeSinceRun = settings.StaminaRecoverDelay };
        MoveIntent intent = new MoveIntent { moveX = 0f, moveZ = 0f, jumpPressed = false, sprintHeld = false };
        float dt = 0.02f;

        // 실행
        // Calculate 1회
        MoveState next = PlayerMovementCalculator.Calculate(state, intent, settings, dt,1f, false, out Vector3 displacement, out bool isRunning);

        // 검증
        // Assert.AreEqual(settings.MaxStamina, next.stamina, 0.0001f)
        //       Assert.LessOrEqual 도 함께 걸면 이중 안전장치
        Assert.AreEqual(settings.MaxStamina, next.stamina, 0.0001f);
        Assert.LessOrEqual(next.stamina, settings.MaxStamina);

    }

    [Test]
    public void 리셋_달리는_동안_timeSinceRun이_0이_되는가()
    {
        // 준비
        // timeSinceRun 을 큰 값(예: RecoverDelay)으로 시작
        //       intent.sprintHeld = true, stamina > 0 이어야 isRunning 성립
        //       (Calculate 첫 줄 조건 확인해볼 것)
        var settings = ScriptableObject.CreateInstance<PlayerMovementSettings>();
        MoveState state = new MoveState { verticalVelocity = 0f, isGrounded = false, stamina = settings.MaxStamina, timeSinceRun = settings.StaminaRecoverDelay };
        MoveIntent intent = new MoveIntent { moveX = 0f, moveZ = 1f, jumpPressed = false, sprintHeld = true };
        float dt = 0.02f;

        // 실행
        // Calculate 1회
        MoveState next = PlayerMovementCalculator.Calculate(state, intent, settings, dt,1f, false, out Vector3 displacement, out bool isRunning);

        // 검증
        // next.timeSinceRun == 0f
        Assert.AreEqual(0f, next.timeSinceRun);
    }

    [Test]
    public void 둔화_배율이_수평_변위에_비례한다()
    {
        //준비
        var settings = ScriptableObject.CreateInstance<PlayerMovementSettings>();
        MoveState state = new MoveState { verticalVelocity = 0f, isGrounded = true, stamina = settings.MaxStamina, timeSinceRun = settings.StaminaRecoverDelay };
        MoveIntent intent = new MoveIntent { moveX = 1f, moveZ = 0f, jumpPressed = false, sprintHeld = false };
        float dt = 0.02f;
        float mul = 0.5f;
        //실행
        MoveState next = PlayerMovementCalculator.Calculate(state, intent, settings, dt, mul, false, out Vector3 displacement, out bool isRunning);

        //검증
        Assert.AreEqual(settings.WalkSpeed * mul * dt, displacement.x, 0.0001f);
    }
    [Test]
    public void 둔화_배율이_수직_속도에_영향_없다()
    {
        //준비
        var settings = ScriptableObject.CreateInstance<PlayerMovementSettings>();
        MoveState state = new MoveState { verticalVelocity = 0f, isGrounded = false, stamina = settings.MaxStamina, timeSinceRun = settings.StaminaRecoverDelay };
        MoveIntent intent = new MoveIntent { moveX = 0f, moveZ = 0f, jumpPressed = false, sprintHeld = true };
        float dt = 0.1f;

        //실행
        MoveState next = PlayerMovementCalculator.Calculate(state, intent, settings, dt, 0.5f, false, out Vector3 displacement, out bool isRunning);

        //검증
        Assert.AreEqual(settings.Gravity * dt, next.verticalVelocity);
    }
    [Test]
    public void 넉백_감쇠_한_틱에_잔존율만큼_줄어든다()
    {
        //준비
        var settings = ScriptableObject.CreateInstance<PlayerMovementSettings>();
        MoveState state = new MoveState { isGrounded = true };
        state.knockbackVelocity = new Vector3(10f, 0f, 0f);
        MoveIntent intent = default;          // 1·2번 테스트
        float dt = 0.1f;
        //실행
        MoveState next = PlayerMovementCalculator.Calculate(state, intent, settings, dt, 1f, false, out Vector3 displacement, out bool isRunning);

        //검증
        float expected = 10f * Mathf.Pow(settings.KnockbackDamping, dt);
        Assert.AreEqual(expected, next.knockbackVelocity.x, 0.0001f);
        Assert.AreEqual(0f, next.knockbackVelocity.y, 0.0001f);   // y·z 무오염
        Assert.AreEqual(0f, next.knockbackVelocity.z, 0.0001f);
    }

    [Test]
    public void 넉백_임계_미만이면_0으로_스냅된다()
    {
        //준비
        var settings = ScriptableObject.CreateInstance<PlayerMovementSettings>();
        MoveState state = new MoveState { isGrounded = true };
        
        state.knockbackVelocity = new Vector3(settings.KnockbackStopThreshold * 0.9f, 0f, 0f);
        MoveIntent intent = default;          // 1·2번 테스트
   
        float dt = 0.1f;
        //실행
        MoveState next = PlayerMovementCalculator.Calculate(state, intent, settings, dt, 1f, false, out Vector3 displacement, out bool isRunning);

        //검증
        Assert.AreEqual(0f, next.knockbackVelocity.magnitude, 0.0001f);
    }
    [Test]
    public void 넉백이_임계_이상이면_스냅되지_않고_살아남는다()
    {
        // 준비 — 역방향 케이스: 스냅이 과잉 작동해 큰 넉백까지 죽이지 않는지
        var settings = ScriptableObject.CreateInstance<PlayerMovementSettings>();
        MoveState state = new MoveState { isGrounded = true };
        state.knockbackVelocity = new Vector3(10f, 0f, 0f);   // threshold 대비 충분히 큼
        MoveIntent intent = default;
        float dt = 0.1f;

        // 실행
        MoveState next = PlayerMovementCalculator.Calculate(state, intent, settings, dt, 1f, false, out Vector3 displacement, out bool isRunning);

        // 검증
        Assert.Greater(next.knockbackVelocity.magnitude, settings.KnockbackStopThreshold);
    }
    [Test]
    public void 넉백이_입력_변위에_섞이지_않는다()
    {
        //준비
        var settings = ScriptableObject.CreateInstance<PlayerMovementSettings>();
        MoveState state = new MoveState { verticalVelocity = 0f, isGrounded = false, stamina = settings.MaxStamina, timeSinceRun = settings.StaminaRecoverDelay };
        state.knockbackVelocity = new Vector3(10f, 0f, 0f);
        MoveIntent intent = new MoveIntent { moveZ = 1f };
        float dt = 0.1f;
        //실행
        MoveState next = PlayerMovementCalculator.Calculate(state, intent, settings, dt, 1f, false, out Vector3 displacement, out bool isRunning);

        //검증
        Assert.AreEqual(0f, displacement.x, 0.0001f);
        Assert.AreEqual(settings.WalkSpeed * dt, displacement.z, 0.0001f);
    }
    // TODO: 행동불능이면_이동_변위가_0이_된다
    //   isGrounded=true, intent.moveZ=1f, movementBlocked=true
    //   기대: displacement.x·z 둘 다 0 (수직은 GroundedSnap이 들어가니 z만 보면 안 됨 — x,z만 검증)
    [Test]
    public void 행동불능이면_이동_변위가_0이_된다()
    {
        var settings = ScriptableObject.CreateInstance<PlayerMovementSettings>();
        MoveState state = new MoveState { isGrounded = true };
        MoveIntent intent = new MoveIntent { moveZ = 1f };
        bool movementBlocked = true;
        float dt = 0.1f;

        MoveState next = PlayerMovementCalculator.Calculate(state, intent, settings, dt, 1f, movementBlocked, out Vector3 displacement, out bool isRunning);

        Assert.AreEqual(0, displacement.x);
        Assert.AreEqual(0, displacement.z);
        
    }
    // TODO: 행동불능이어도_중력은_작동한다
    //   isGrounded=false, verticalVelocity=0f, intent=default, movementBlocked=true
    //   기대: next.verticalVelocity == settings.Gravity * dt (유도값!)
    [Test]
    public void 행동불능이어도_중력은_작동한다()
    {
        var settings= ScriptableObject.CreateInstance<PlayerMovementSettings>();
        MoveState state = new MoveState { verticalVelocity = 0f, isGrounded = false };
        MoveIntent intent = default;
        bool movementBlocked = true;
        float dt = 0.1f;

        MoveState next = PlayerMovementCalculator.Calculate(state, intent, settings, dt, 1f, movementBlocked, out Vector3 displacement, out bool isRunning);

        Assert.AreEqual(settings.Gravity * dt, next.verticalVelocity);

    }


    [Test]
    public void 장시간_낙하해도_수직속도가_종단속도_밑으로_안_내려간다()
    {
        var settings= ScriptableObject.CreateInstance<PlayerMovementSettings>();
        MoveState state = new MoveState { verticalVelocity = settings.TerminalVelocity + 0.01f, isGrounded = false };
        MoveIntent intent = default;
        float dt = 10f;

        MoveState next = PlayerMovementCalculator.Calculate(state, intent, settings, dt, 1f, false, out Vector3 displacement, out bool isRunning);

        Assert.AreEqual(settings.TerminalVelocity, next.verticalVelocity);
    }
    [Test]
    public void 종단속도보다_느리면_clamp가_개입하지_않는다()
    {
        var settings = ScriptableObject.CreateInstance<PlayerMovementSettings>();
        MoveState state = new MoveState { verticalVelocity = 0f, isGrounded = false };
        MoveIntent intent = default;
        float dt = 0.1f;

        MoveState next = PlayerMovementCalculator.Calculate(state, intent, settings, dt, 1f, false, out Vector3 displacement, out bool isRunning);

        Assert.AreEqual(settings.Gravity*dt, next.verticalVelocity,0.001f);
    }
    [Test]
    public void 런치는_접지_점프보다_우선한다()
    {
        var settings = ScriptableObject.CreateInstance<PlayerMovementSettings>();
        MoveState state = default;
        state.isGrounded = true;
        state.pendingLaunch = 12f;
        MoveIntent intent = default;
        intent.jumpPressed = true;   // 점프도 같이 눌렀다

        MoveState next = PlayerMovementCalculator.Calculate(state, intent, settings, 0.1f, 1f, false, out Vector3 displacement, out bool isRunning);

        Assert.AreEqual(12f, next.verticalVelocity, 0.01f);
        Assert.AreEqual(0f, next.pendingLaunch);
    }

    [Test]
    public void 런치가_공중에서도_작동한다()
    {
        var settings = ScriptableObject.CreateInstance<PlayerMovementSettings>();
        MoveState state = default;
        state.isGrounded = false;
        state.pendingLaunch = 12f;
        MoveIntent intent = default;
        

        MoveState next = PlayerMovementCalculator.Calculate(state, intent, settings, 0.1f, 1f, false, out Vector3 displacement, out bool isRunning);

        Assert.AreEqual(12f, next.verticalVelocity, 0.01f);

    }
    [Test]
    public void 행동불능이면_런치가_보류된다()
    {
        var settings = ScriptableObject.CreateInstance<PlayerMovementSettings>();
        MoveState state = default;
        state.isGrounded = true;
        state.pendingLaunch = 12f;

        MoveState next = PlayerMovementCalculator.Calculate(state, default, settings, 0.1f, 1f,
                                                            true,   // movementBlocked
                                                            out  _, out _);

        Assert.AreEqual(settings.GroundedSnap, next.verticalVelocity, 0.01f);
        Assert.AreEqual(12f, next.pendingLaunch, 0.01f);
    }
    [Test]
    public void 매달림이_점프보다_우선한다()
    {
        var settings = ScriptableObject.CreateInstance<PlayerMovementSettings>();
        MoveState state = default;
        state.stamina = settings.MaxStamina;
        state.isGrounded = true;
        state.hangRemaining = 1f;
        MoveIntent intent = default;
        intent.jumpPressed = true;   // 점프도 같이 눌렀다

        MoveState next = PlayerMovementCalculator.Calculate(state, intent, settings, 0.1f, 1f, false, out Vector3 displacement, out bool isRunning);

        Assert.AreEqual(0f, next.verticalVelocity, 0.01f);
    }

    [Test]
    public void 매달림이_런치보다_우선한다()
    {
        var settings = ScriptableObject.CreateInstance<PlayerMovementSettings>();
        MoveState state = default;
        state.stamina = settings.MaxStamina;
        state.hangRemaining = 1f;
        state.pendingLaunch = 12f;

        MoveState next = PlayerMovementCalculator.Calculate(state, default, settings, 0.1f, 1f, false, out _, out _);

        Assert.AreEqual(0f, next.verticalVelocity, 0.01f);
        Assert.AreEqual(12f, next.pendingLaunch, 0.01f);   // 소비되지 않고 그대로 남는다
    }

    [Test]
    public void 매달림은_매_틱_줄어든다()
    {
        var settings = ScriptableObject.CreateInstance<PlayerMovementSettings>();
        MoveState state = default;
        state.stamina = settings.MaxStamina;
        state.hangRemaining = 1f;
        float dt = 0.1f;

        MoveState next = PlayerMovementCalculator.Calculate(state, default, settings, dt, 1f, false, out _, out _);

        Assert.AreEqual(0.9f, next.hangRemaining, 0.001f);
    }

    [Test]
    public void 행동불능이어도_매달림은_작동한다()
    {
        var settings = ScriptableObject.CreateInstance<PlayerMovementSettings>();
        MoveState state = default;
        state.stamina = settings.MaxStamina;
        state.hangRemaining = 1f;

        MoveState next = PlayerMovementCalculator.Calculate(state, default, settings, 0.1f, 1f,
                                                            true,   // movementBlocked
                                                            out _, out _);

        Assert.AreEqual(0f, next.verticalVelocity, 0.01f);
    }
    [Test]
    public void 제자리에서_Shift만_누르면_달리지_않는다()
    {
        var settings = ScriptableObject.CreateInstance<PlayerMovementSettings>();
        MoveState state = default;
        MoveIntent intent = default;
        intent.sprintHeld = true;
        state.stamina = settings.MaxStamina;

        MoveState next = PlayerMovementCalculator.Calculate(state, intent, settings, 0.1f, 1f, false, out Vector3 displacement, out bool isRunning);

        Assert.IsFalse(isRunning);
        Assert.AreEqual(settings.MaxStamina, next.stamina, 0.01f);
    }

    [Test]
    public void 공중에서도_방향입력과_Shift면_달린다()
    {
        var settings = ScriptableObject.CreateInstance<PlayerMovementSettings>();
        MoveState state = default;
        state.stamina = settings.MaxStamina;
        state.isGrounded = false;
        MoveIntent intent = default;
        intent.moveZ = 1f;
        intent.sprintHeld = true;

        PlayerMovementCalculator.Calculate(state, intent, settings, 0.1f, 1f, false, out _, out bool isRunning);

        Assert.IsTrue(isRunning);
    }

    [Test]
    public void 속박_중_이동하면_기어가는_속도로_움직인다()
    {
        // 준비 — 속박은 무기한 KnockedOut이라 movementBlocked가 참인 채로 온다 (-494)
        var settings = ScriptableObject.CreateInstance<PlayerMovementSettings>();
        MoveState state = new MoveState { isGrounded = true, isRestrained = true };
        MoveIntent intent = new MoveIntent { moveZ = 1f };
        float dt = 0.1f;

        // 실행
        PlayerMovementCalculator.Calculate(state, intent, settings, dt, 1f, true,
            out Vector3 displacement, out bool isRunning);

        // 검증
        Assert.AreEqual(settings.WalkSpeed * settings.RestrainedSpeedMultiplier * dt, displacement.z, 0.0001f);
    }

    [Test]
    public void 속박_중_점프키를_눌러도_점프하지_않는다()
    {
        // 준비
        var settings = ScriptableObject.CreateInstance<PlayerMovementSettings>();
        MoveState state = new MoveState { isGrounded = true, isRestrained = true, stamina = settings.MaxStamina };
        MoveIntent intent = new MoveIntent { jumpPressed = true };
        float dt = 0.1f;

        // 실행
        MoveState next = PlayerMovementCalculator.Calculate(state, intent, settings, dt, 1f, true,
            out Vector3 displacement, out bool isRunning);

        // 검증 — 점프가 아니라 평소 접지 스냅이 들어간다
        Assert.AreNotEqual(settings.JumpImpulse, next.verticalVelocity);
        Assert.AreEqual(settings.GroundedSnap, next.verticalVelocity, 0.0001f);
    }

    [Test]
    public void 속박_중_스프린트를_눌러도_달리지_않고_스태미나가_안_준다()
    {
        // 준비
        var settings = ScriptableObject.CreateInstance<PlayerMovementSettings>();
        MoveState state = new MoveState { isGrounded = true, isRestrained = true, stamina = settings.MaxStamina };
        MoveIntent intent = new MoveIntent { moveZ = 1f, sprintHeld = true };
        float dt = 0.1f;

        // 실행
        MoveState next = PlayerMovementCalculator.Calculate(state, intent, settings, dt, 1f, true,
            out Vector3 displacement, out bool isRunning);

        // 검증 — RunSpeed(10)가 기어가기 속도보다 빠르므로 스프린트가 새면 바로 드러난다
        Assert.IsFalse(isRunning);
        Assert.AreEqual(settings.MaxStamina, next.stamina, 0.0001f);
        Assert.AreEqual(settings.WalkSpeed * settings.RestrainedSpeedMultiplier * dt, displacement.z, 0.0001f);
    }

    [Test]
    public void 속박이_아닌_기절은_기존대로_전혀_못_움직인다()
    {
        // 준비 — 같은 KnockedOut이라도 묶이지 않았으면 입력이 통째로 지워진다
        var settings = ScriptableObject.CreateInstance<PlayerMovementSettings>();
        MoveState state = new MoveState { isGrounded = true, isRestrained = false };
        MoveIntent intent = new MoveIntent { moveX = 1f, moveZ = 1f };
        float dt = 0.1f;

        // 실행
        PlayerMovementCalculator.Calculate(state, intent, settings, dt, 1f, true,
            out Vector3 displacement, out bool isRunning);

        // 검증
        Assert.AreEqual(0f, displacement.x, 0.0001f);
        Assert.AreEqual(0f, displacement.z, 0.0001f);
    }
}
