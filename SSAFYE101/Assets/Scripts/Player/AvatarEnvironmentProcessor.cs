using Fusion.Addons.KCC;
using UnityEngine;

namespace GetOut.Player
{
    // <b>아바타 전용 KCC 환경 프로세서</b> — Fusion KCC 의 EnvironmentProcessor 에 이 게임의 이동 규칙을 얹는다.
    //
    // KCC 는 매 틱 프로세서 단계(PrepareData → SetDynamicVelocity → … → SetKinematicSpeed)를 돌려 속도를 정한다.
    // 기본 EnvironmentProcessor 는 속도·중력이 프리팹 상수라, 걷기·달리기·둔화·포박 기어가기처럼 <b>틱마다
    // 바뀌는 값</b>을 못 싣는다. 이 프로세서는 아바타 프리팹에 컴포넌트로 직접 붙어(인스턴스마다 하나) 같은
    // 오브젝트의 PlayerMovementController 가 이번 틱에 계산해 둔 값을 읽는다.
    //
    //  - KinematicSpeed: 걷기·달리기 × 둔화 배율 × 포박 배율. 행동 불가면 0.
    //  - 중력 정지: 천장 매달림(바운스)·차량 탑승 동안은 중력을 끄고 동적 속도를 0 으로 둔다 — 예전 계산기가
    //    vertical = 0 으로 두던 것과 같다.
    //
    // 넉백·발사·점프는 PlayerMovementController 가 KCC 의 외부 속도·점프 임펄스로 직접 넣는다(이 파일이 아니다).
    public sealed class AvatarEnvironmentProcessor : EnvironmentProcessor
    {
        private PlayerMovementController _owner;
        private bool _ownerResolved;

        // 중력을 "끌" 때 쓰는 값. EnvironmentProcessor 는 Gravity 가 (0,0,0) 이면 Physics.gravity 로 물러나므로
        // 진짜 0 은 못 넣는다 — 눈에 안 띄는 아주 작은 값으로 대신한다.
        private static readonly Vector3 SuspendedGravity = new Vector3(0f, -0.0001f, 0f);

        private PlayerMovementController Owner(KCC kcc)
        {
            if (!_ownerResolved)
            {
                _owner = kcc != null ? kcc.GetComponent<PlayerMovementController>() : null;
                _ownerResolved = true;
            }
            return _owner;
        }

        public override void Execute(PrepareData stage, KCC kcc, KCCData data)
        {
            PlayerMovementController owner = Owner(kcc);
            Vector3 baseGravity = Gravity;
            if (owner != null && owner.SuspendGravity)
            {
                Gravity = SuspendedGravity;
            }
            base.Execute(stage, kcc, data);
            Gravity = baseGravity;
        }

        public override void Execute(ISetDynamicVelocity stage, KCC kcc, KCCData data)
        {
            PlayerMovementController owner = Owner(kcc);
            if (owner != null && owner.SuspendGravity)
            {
                // 매달림·탑승 — 떨어지지도 튀지도 않는다. 밀어내는 힘(주먹 기계 등)은 이번 틱 외부 속도로만 남긴다.
                Vector3 pushed = data.ExternalVelocity + data.ExternalImpulse / kcc.Rigidbody.mass;
                pushed.y = 0f;
                data.DynamicVelocity = pushed;
                if (kcc.IsInFixedUpdate)
                {
                    data.JumpImpulse = default;
                    data.ExternalVelocity = default;
                    data.ExternalImpulse = default;
                }
                data.ExternalAcceleration = default;
                data.ExternalForce = default;
                SuppressOtherProcessors(kcc);
                return;
            }
            base.Execute(stage, kcc, data);
        }

        public override void Execute(ISetKinematicSpeed stage, KCC kcc, KCCData data)
        {
            PlayerMovementController owner = Owner(kcc);
            data.KinematicSpeed = owner != null ? owner.KinematicSpeed : KinematicSpeed;
            SuppressOtherProcessors(kcc);
        }
    }
}
