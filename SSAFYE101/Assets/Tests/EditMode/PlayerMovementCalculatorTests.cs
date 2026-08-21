using GetOut.Core;
using NUnit.Framework;
using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;

public class NewTestScript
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

}
