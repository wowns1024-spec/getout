using System;
using UnityEngine;

namespace GetOut.Core
{
    [CreateAssetMenu(fileName = "PlayerMovementSettings", menuName = "GetOut/Player Movement Settings")]
    public class PlayerMovementSettings : ScriptableObject
    {
        [SerializeField] private float walkSpeed = 4f;  //테스트 전 임시값
        //[SerializeField] private double gravity = 9.8;   //중력 임시값 맞나모르겠음
        //[SerializeField] private bool isGrounded = true; //지면 스냅
        [SerializeField] private float gravity = -9.81f;    // 아래 방향이라 음수
        [SerializeField] private float groundedSnap = -2f;

        /*        public float GetwalkSpeed()
                {
                    return walkSpeed;
                }
                public double GetGravity()
                {
                    return gravity;
                }
                public bool GetIsGrounded()
                {
                    return isGrounded;
                }*/
        public float WalkSpeed => walkSpeed;
        public float Gravity => gravity;
        public float GroundedSnap => groundedSnap;  //이게 C#접근자 국룰
    }
}
