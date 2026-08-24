using GetOut.Core;
using NUnit.Framework;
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
        PlayerMovementCalculator.Calculate(state, intent, settings, dt, out Vector3 displacement);

        // 검증
        Assert.AreEqual(0.4f, displacement.z, 0.001f);
        Assert.AreEqual(0f, displacement.x, 0.001f);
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
        MoveState result = PlayerMovementCalculator.Calculate(state, intent, settings, dt, out Vector3 displacement);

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
        MoveState result = PlayerMovementCalculator.Calculate(state, intent, settings, dt, out Vector3 displacement);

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
        MoveState result = PlayerMovementCalculator.Calculate(state, intent, settings, dt, out Vector3 displacement);

        //검증
        Assert.AreEqual(settings.WalkSpeed * dt, displacement.z, 0.001f); //걷었을때 거리계산값과 테스트 거리가 같은지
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
        MoveState result = PlayerMovementCalculator.Calculate(state, intent, settings, dt, out Vector3 displacement);

        //검증
        Assert.AreEqual(settings.Gravity * dt, result.verticalVelocity, 0.001f);  //수직 속도가 jumpimpulse와 같지 않은지
    }
}
