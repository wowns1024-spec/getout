using Fusion;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // <b>대기방 축구공</b> — 몸으로 밀고, 근접 무기로 때린다(사용자 요청 2026-09-21 "루시우볼마냥").
    //
    // <b>Rigidbody 를 쓰지 않는다.</b> 이 프로젝트에는 Fusion 의 네트워크 물리 애드온이 없어서
    // PhysX 강체는 피어마다 제각각 굴러간다. 대신 속도를 [Networked] 로 들고 Host 가 직접 적분하고,
    // 위치는 다른 실물과 같은 관례(NetworkTransform)로 복제한다 — 바닥 실물·차와 같은 문법이다.
    //
    // <b>대기방 전용이다.</b> 본게임 씬에는 이 컴포넌트가 없으므로 ActiveCount 가 0 이고,
    // 때리기 훅은 그 수를 먼저 보고 빠져나간다 — 경기 중에는 물리 질의가 한 번도 늘지 않는다.
    public sealed class LobbyBall : NetworkBehaviour
    {
        // 씬에 살아 있는 공의 수. 때리기 훅이 이것만 보고 즉시 돌아설 수 있게 static 으로 둔다.
        public static int ActiveCount { get; private set; }

        [SerializeField, Min(0.05f)] private float _radius = 0.45f;

        // 중력은 실제보다 세게 쓴다 — 약하면 공이 붕 떠서 느리게 내려오고, 좁은 대기 시간에
        // 주고받는 맛이 죽는다.
        [SerializeField] private float _gravity = -26f;

        // 땅에 부딪힐 때 남기는 수직 속도 비율.
        //
        // <b>낮게 잡는다</b>(사용자 요청 2026-09-21 "땅에 딱 붙어서 굴러가는 느낌"). 0.55 는
        // 농구공이라 계속 통통 튀어 떠 보인다. 잔디 위 축구공은 거의 안 튀고 바로 구른다.
        [SerializeField, Range(0f, 0.95f)] private float _bounce = 0.32f;

        // 구를 때의 감속(m/s²). 이것이 0 이면 한 번 찬 공이 안 멈춘다.
        [SerializeField, Min(0f)] private float _rollFriction = 3f;

        // 땅에 닿아 있을 때 이 속도보다 느린 수직 운동은 지운다. 미세한 튐이 남으면
        // 공이 바닥에서 파르르 떨며 떠 있는 것처럼 보인다.
        [SerializeField, Min(0f)] private float _restVerticalSpeed = 2f;

        // 벽에 부딪힐 때 남기는 속도 비율.
        [SerializeField, Range(0f, 0.95f)] private float _wallBounce = 0.6f;

        [SerializeField, Min(1f)] private float _maxSpeed = 28f;

        // --- 몸으로 밀기 ---

        // 아바타 몸통 반경. 캡슐 반지름과 같게 두면 공이 발밑에 낀다.
        [SerializeField, Min(0.1f)] private float _bodyRadius = 0.55f;

        // 몸이 닿았을 때 공이 받는 속도. 걷는 속도보다 조금 빨라야 앞으로 몰고 갈 수 있다.
        [SerializeField, Min(0f)] private float _pushSpeed = 9f;

        // --- 무기로 때리기 ---

        [SerializeField, Min(0f)] private float _kickSpeedBat = 22f;
        [SerializeField, Min(0f)] private float _kickSpeedPan = 15f;

        // 때릴 때 섞어 주는 상승 성분. 0 이면 바닥으로만 굴러 심심하다.
        //
        // <b>낮게 잡는다.</b> 0.35 면 칠 때마다 공이 떠서 날아다닌다 — 축구공은 낮게 깔려
        // 굴러가야 쫓아가는 맛이 난다. 띄우려면 이 값만 올리면 된다.
        [SerializeField, Range(0f, 1f)] private float _kickLift = 0.15f;

        // 조준선에서 이만큼 안에 있으면 맞는다.
        //
        // <b>넉넉하게 잡는다</b>(사용자 지적 2026-09-21 "뭐 맞지도 않는 느낌"). 사람을 때리는
        // 판정과 달리 공은 맞히는 것 자체가 재미라, 빗나가는 편보다 후하게 맞는 편이 낫다.
        // 공이 커진 만큼(반지름 1.2m) 시선이 공 가장자리를 스쳐도 들어가야 한다.
        [SerializeField, Min(0.1f)] private float _kickCastRadius = 1.5f;
        [SerializeField, Min(0.5f)] private float _kickRange = 5.5f;

        // --- 복귀 ---

        // 이 높이 아래로 떨어지면 경기장 밖이다.
        [SerializeField] private float _fallResetY = -20f;

        // 제자리에 오래 서 있으면 돌려놓는다 — 구석에 박혀 아무도 못 찾는 것을 막는다.
        [SerializeField, Min(0f)] private float _idleResetSeconds = 60f;
        [SerializeField, Min(0f)] private float _idleSpeed = 0.2f;

        // 복귀 지점에서 이 거리 안이면 가만히 있어도 돌려놓지 않는다.
        [SerializeField, Min(0f)] private float _idleHomeRadius = 6f;

        [Networked] private Vector3 Velocity { get; set; }
        [Networked] private float IdleSeconds { get; set; }

        // <b>구르는 회전도 복제한다.</b> 각 피어가 제 속도로 굴리면 무늬가 제각각 돌아가
        // 같은 공으로 안 보인다. 회전은 Host 가 적분하고 NetworkTransform 이 나른다.
        [Networked] private Quaternion Spin { get; set; }

        private Vector3 _home;

        // 스윕 반지름을 실제보다 이만큼 줄인다. 공은 땅에 <b>정확히 닿은 채</b> 쉬는데, 같은
        // 반지름으로 쓸면 그 접촉이 매 틱 거리 0 충돌로 잡혀 제자리에서 떤다.
        private const float SweepSkin = 0.03f;
        private static readonly RaycastHit[] Hits = new RaycastHit[8];
        private static readonly Collider[] Overlaps = new Collider[16];

        public float Radius => _radius;

        public override void Spawned()
        {
            ActiveCount++;
            // 시작 자리가 곧 복귀 자리다. 씬에 놓인 위치를 그대로 쓰므로 표식을 따로 두지 않는다.
            _home = transform.position;
            if (!HasStateAuthority)
            {
                return;
            }
            Velocity = Vector3.zero;
            IdleSeconds = 0f;
            Spin = transform.rotation;
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            ActiveCount--;
            if (ActiveCount < 0)
            {
                ActiveCount = 0;
            }
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority)
            {
                return;   // 공의 진실은 Host 것이다
            }
            float dt = Runner.DeltaTime;
            if (dt <= 0f)
            {
                return;
            }
            PhysicsScene physics = Runner.GetPhysicsScene();
            Vector3 position = transform.position;
            Vector3 velocity = Velocity;

            PushByBodies(ref velocity, position);
            velocity.y += _gravity * dt;
            Move(physics, ref position, ref velocity, dt);
            Settle(physics, ref position, ref velocity, dt);

            if (velocity.magnitude > _maxSpeed)
            {
                velocity = velocity.normalized * _maxSpeed;
            }
            if (position.y < _fallResetY || ShouldReturnHome(position, velocity, dt))
            {
                position = _home;
                velocity = Vector3.zero;
                IdleSeconds = 0f;
            }
            Roll(velocity, dt);
            transform.position = position;
            transform.rotation = Spin;
            Velocity = velocity;
        }

        // <b>굴린다.</b> 미끄러지지 않고 구르는 공은 「접지점 속도 = 0」이라, 각속도가
        // 속도 ÷ 반지름이고 축은 <b>진행 방향과 위쪽의 외적</b>이다. 그래서 오른쪽으로
        // 가면 앞으로 넘어가듯 돈다 — 공식대로 두면 눈이 알아서 자연스럽다고 읽는다.
        //
        // 수직 속도는 빼고 잰다. 튀어 오르는 동안 위아래 성분까지 넣으면 공이 제자리에서
        // 뒤집히는 것처럼 보인다.
        private void Roll(Vector3 velocity, float dt)
        {
            Vector3 flat = new Vector3(velocity.x, 0f, velocity.z);
            float speed = flat.magnitude;
            if (speed < 0.01f || _radius <= 0.0001f)
            {
                return;   // 서 있으면 돌지 않는다
            }
            Vector3 axis = Vector3.Cross(Vector3.up, flat / speed);
            float degrees = (speed / _radius) * Mathf.Rad2Deg * dt;
            Spin = Quaternion.AngleAxis(degrees, axis) * Spin;
        }

        // <b>몸이 닿으면 밀려난다.</b> 아바타는 CharacterController 라 강체를 밀지 못하므로
        // 공 쪽에서 사람을 찾는다. 사람의 속도는 읽지 않는다 — 닿기만 하면 일정한 속도로
        // 튀어 나가는 편이 몰고 다니기 쉽다.
        private void PushByBodies(ref Vector3 velocity, Vector3 position)
        {
            float reach = _radius + _bodyRadius;
            foreach (PlayerRef player in Runner.ActivePlayers)
            {
                if (!Runner.TryGetPlayerObject(player, out NetworkObject avatar) || avatar == null)
                {
                    continue;
                }
                Vector3 away = position - avatar.transform.position;
                away.y = 0f;
                float distance = away.magnitude;
                if (distance >= reach || distance < 0.0001f)
                {
                    continue;
                }
                Vector3 direction = away / distance;
                // 이미 그 방향으로 더 빠르면 건드리지 않는다 — 찬 공을 쫓아가다 느려지면 이상하다.
                float along = Vector3.Dot(new Vector3(velocity.x, 0f, velocity.z), direction);
                if (along >= _pushSpeed)
                {
                    continue;
                }
                Vector3 horizontal = new Vector3(velocity.x, 0f, velocity.z) + direction * (_pushSpeed - along);
                velocity = new Vector3(horizontal.x, velocity.y, horizontal.z);
            }
        }

        // 구 스윕으로 옮긴다. 부딪히면 반사하고 남은 거리를 마저 간다(한 틱에 두 번까지).
        private void Move(PhysicsScene physics, ref Vector3 position, ref Vector3 velocity, float dt)
        {
            float remaining = velocity.magnitude * dt;
            for (int step = 0; step < 2 && remaining > 0.0001f; step++)
            {
                Vector3 direction = velocity.normalized;
                int count = physics.SphereCast(position, _radius - SweepSkin, direction, Hits, remaining + SweepSkin, ~0,
                    QueryTriggerInteraction.Ignore);
                int nearest = NearestSolid(count);
                if (nearest < 0)
                {
                    position += direction * remaining;
                    return;
                }
                float travelled = Mathf.Min(remaining, Mathf.Max(0f, Hits[nearest].distance - SweepSkin));
                position += direction * travelled;
                remaining -= travelled;

                Vector3 normal = Hits[nearest].normal;
                velocity = Vector3.Reflect(velocity, normal);
                // 땅이면 수직 반발, 벽이면 수평 반발을 쓴다.
                velocity *= normal.y > 0.7f ? _bounce : _wallBounce;
                remaining *= _wallBounce;
            }
        }

        // <b>바닥에 닿아 있으면 굴러가는 것으로 본다.</b> 접지 높이에 딱 앉히고, 남은 미세한
        // 수직 운동을 지우고, 수평 속도에 마찰을 건다. 이 세 가지가 "떠 있는 느낌"을 없앤다.
        private void Settle(PhysicsScene physics, ref Vector3 position, ref Vector3 velocity, float dt)
        {
            // 반지름보다 조금 더 내려다본다 — 한 틱에 살짝 뜬 상태도 접지로 본다.
            if (!physics.Raycast(position, Vector3.down, out RaycastHit ground, _radius + 0.3f, ~0,
                    QueryTriggerInteraction.Ignore))
            {
                return;   // 허공이다
            }
            float rest = ground.point.y + _radius;
            if (position.y > rest + 0.05f)
            {
                return;   // 아직 떠 있다 — 중력에 맡긴다
            }

            position.y = rest;   // 접지 높이에 딱 앉힌다

            // 위로든 아래로든, 남은 수직 운동이 작으면 지운다. Move 가 이미 반사해 둔 위쪽
            // 성분도 여기서 함께 죽는다 — 그러지 않으면 작은 튐이 끝없이 이어진다.
            if (Mathf.Abs(velocity.y) < _restVerticalSpeed)
            {
                velocity.y = 0f;
            }
            else if (velocity.y < 0f)
            {
                velocity.y = -velocity.y * _bounce;
            }

            Vector3 horizontal = new Vector3(velocity.x, 0f, velocity.z);
            float speed = horizontal.magnitude;
            if (speed <= 0.0001f)
            {
                return;
            }
            float slowed = Mathf.Max(0f, speed - _rollFriction * dt);
            horizontal = horizontal * (slowed / speed);
            velocity = new Vector3(horizontal.x, velocity.y, horizontal.z);
        }

        private bool ShouldReturnHome(Vector3 position, Vector3 velocity, float dt)
        {
            if (_idleResetSeconds <= 0f)
            {
                return false;
            }
            Vector3 fromHome = position - _home;
            fromHome.y = 0f;
            if (velocity.magnitude > _idleSpeed || fromHome.magnitude <= _idleHomeRadius)
            {
                IdleSeconds = 0f;
                return false;
            }
            IdleSeconds += dt;
            return IdleSeconds >= _idleResetSeconds;
        }

        private int NearestSolid(int count)
        {
            int nearest = -1;
            float best = float.MaxValue;
            for (int i = 0; i < count && i < Hits.Length; i++)
            {
                Collider hit = Hits[i].collider;
                if (hit == null || hit.transform.IsChildOf(transform))
                {
                    continue;   // 자기 몸은 벽이 아니다
                }
                if (Hits[i].distance < best)
                {
                    best = Hits[i].distance;
                    nearest = i;
                }
            }
            return nearest;
        }

        // <b>무기로 때린다.</b> 호출자는 상호작용 어댑터의 공격 경로다 — 스윙이 허가된 뒤에만 온다.
        // 참을 돌려주면 공을 맞혔다는 뜻이고, 그래도 명중 판정은 평소대로 이어진다(공은 피해자가 아니다).
        public static bool TryKick(PhysicsScene physics, Vector3 origin, Vector3 direction, bool heavy)
        {
            if (ActiveCount <= 0)
            {
                return false;   // 대기방이 아니다 — 물리 질의를 하지 않는다
            }
            int count = physics.OverlapSphere(origin + direction * 2.5f, 4f, Overlaps, ~0,
                QueryTriggerInteraction.Collide);
            LobbyBall nearest = null;
            float best = float.MaxValue;
            for (int i = 0; i < count && i < Overlaps.Length; i++)
            {
                LobbyBall ball = Overlaps[i] == null ? null : Overlaps[i].GetComponentInParent<LobbyBall>();
                if (ball == null || !ball.HasStateAuthority)
                {
                    continue;
                }
                Vector3 toBall = ball.transform.position - origin;
                float distance = toBall.magnitude;
                // 사거리는 <b>공 표면까지</b>로 잰다. 중심으로 재면 공이 커질수록 불리해져
                // 코앞에 있는데도 안 닿는다.
                if (distance - ball._radius > ball._kickRange)
                {
                    continue;
                }
                // 조준선에서 얼마나 벗어났는지 — 구 캐스트와 같은 뜻이되 버퍼를 안 쓴다.
                float offAxis = Vector3.Cross(direction, toBall).magnitude;
                if (offAxis > ball._kickCastRadius + ball._radius)
                {
                    continue;
                }
                if (distance < best)
                {
                    best = distance;
                    nearest = ball;
                }
            }
            if (nearest == null)
            {
                return false;
            }
            nearest.Kick(direction, heavy);
            return true;
        }

        private void Kick(Vector3 direction, bool heavy)
        {
            float speed = heavy ? _kickSpeedBat : _kickSpeedPan;
            Vector3 flat = new Vector3(direction.x, 0f, direction.z);
            if (flat.sqrMagnitude < 0.0001f)
            {
                flat = transform.forward;
            }
            flat.Normalize();
            Velocity = flat * speed + Vector3.up * (speed * _kickLift);
            IdleSeconds = 0f;
        }
    }
}
