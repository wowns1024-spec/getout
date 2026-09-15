using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace GetOut.Network.Tests
{
    /// <summary>
    /// 같은 역할 칸끼리 자리를 맞바꾸는 것 테스트. 씬도 Fusion 도 없이 역할 목록만으로 검증한다.
    ///
    /// <para>
    /// <b>이 파일의 중심은 「같은 씨앗이면 같은 결과」다.</b> 배정은 스폰마다 다시 계산되므로
    /// (5명이면 5번), 계산마다 다른 순서가 나오면 두 사람이 같은 자리에 선다.
    /// 그 회귀를 여기서 잠근다.
    /// </para>
    /// </summary>
    public class SpawnPointShuffleTests
    {
        // ─── 읽기 쉽게 만드는 도구 ──────────────────────────────────

        private const SpawnRole H = SpawnRole.Homeowner;
        private const SpawnRole T = SpawnRole.Thief;
        private const SpawnRole A = SpawnRole.Any;

        private static IReadOnlyList<SpawnRole> Points(params SpawnRole[] roles) => roles;

        /// <summary>정식 경기 구성에 집주인 지점만 늘린 판. 집주인 3 + 도둑 4.</summary>
        private static IReadOnlyList<SpawnRole> ThreeHomeownerPoints()
            => Points(H, H, H, T, T, T, T);

        /// <summary>순서표를 적용한 뒤의 역할 배열.</summary>
        private static SpawnRole[] RolesAfter(IReadOnlyList<SpawnRole> roles, int[] order)
        {
            var shuffled = roles.ToArray();

            SpawnPointShuffle.Apply(shuffled, order);

            return shuffled;
        }

        // ─── 함정: 같은 경기 안에서는 몇 번을 불러도 같아야 한다 ──────

        [Test]
        public void 같은_씨앗이면_몇_번_불러도_같은_순서가_나온다()
        {
            var roles = ThreeHomeownerPoints();

            var first = SpawnPointShuffle.BuildOrder(roles, H, seed: 4242);

            // 5명이 스폰되면 배정이 5번 계산된다. 그 5번이 같아야 한다.
            for (var again = 0; again < 5; again++)
            {
                var later = SpawnPointShuffle.BuildOrder(roles, H, seed: 4242);

                Assert.That(
                    later,
                    Is.EqualTo(first),
                    $"{again + 2}번째 계산이 첫 계산과 다르다 — 두 사람이 같은 자리에 선다");
            }
        }

        [Test]
        public void 씨앗이_다르면_집주인_자리가_바뀐다()
        {
            var roles = ThreeHomeownerPoints();

            var atFirstHomeownerSlot = new HashSet<int>();

            // 0 부터 센다 — 난수 상태가 0으로 떨어지는 갈래도 여기서 같이 걸린다.
            for (var seed = 0; seed <= 200; seed++)
            {
                atFirstHomeownerSlot.Add(SpawnPointShuffle.BuildOrder(roles, H, seed)[0]);
            }

            Assert.That(
                atFirstHomeownerSlot.Count,
                Is.GreaterThan(1),
                "씨앗을 200개 바꿨는데 첫 집주인 칸에 항상 같은 지점이 왔다 — 섞이지 않는다");
        }

        // ─── 보존: 섞어도 역할 배치는 그대로다 ───────────────────────

        [Test]
        public void 섞은_뒤에도_각_칸의_역할이_그대로다()
        {
            var roles = ThreeHomeownerPoints();

            for (var seed = 1; seed <= 50; seed++)
            {
                var after = RolesAfter(roles, SpawnPointShuffle.BuildOrder(roles, H, seed));

                Assert.That(
                    after,
                    Is.EqualTo(roles.ToArray()),
                    $"씨앗 {seed} 에서 역할 배치가 바뀌었다 — Assign 이 보는 모양이 달라진다");
            }
        }

        [Test]
        public void 대상이_아닌_칸은_제자리다()
        {
            var roles = Points(H, T, H, A, T);

            for (var seed = 1; seed <= 50; seed++)
            {
                var order = SpawnPointShuffle.BuildOrder(roles, H, seed);

                for (var i = 0; i < roles.Count; i++)
                {
                    if (roles[i] == H) { continue; }

                    Assert.That(order[i], Is.EqualTo(i), $"씨앗 {seed} · {i}번 칸이 움직였다");
                }
            }
        }

        [Test]
        public void 순서표는_순열이다()
        {
            var roles = ThreeHomeownerPoints();

            for (var seed = 1; seed <= 50; seed++)
            {
                var order = SpawnPointShuffle.BuildOrder(roles, H, seed);

                Assert.That(
                    order.OrderBy(value => value).ToArray(),
                    Is.EqualTo(Enumerable.Range(0, roles.Count).ToArray()),
                    $"씨앗 {seed} 에서 색인이 빠지거나 겹쳤다: [{string.Join(", ", order)}]");
            }
        }

        // ─── 역방향: 섞을 것이 없으면 지금과 같아야 한다 ─────────────

        [Test]
        public void 집주인_지점이_하나면_순서가_그대로다()
        {
            // 지금 씬의 배치다. 이 변경이 병합돼도 동작이 바뀌지 않는다는 뜻이다.
            var roles = Points(H, T, T, T, T);

            for (var seed = 1; seed <= 50; seed++)
            {
                Assert.That(
                    SpawnPointShuffle.BuildOrder(roles, H, seed),
                    Is.EqualTo(new[] { 0, 1, 2, 3, 4 }),
                    $"씨앗 {seed} 에서 순서가 바뀌었다 — 섞을 대상이 하나인데 움직였다");
            }
        }

        [Test]
        public void 대상_역할이_없으면_순서가_그대로다()
        {
            var roles = Points(T, T, T, T);

            Assert.That(
                SpawnPointShuffle.BuildOrder(roles, H, seed: 7),
                Is.EqualTo(new[] { 0, 1, 2, 3 }));
        }

        [Test]
        public void 지점이_없으면_빈_순서표다()
        {
            Assert.That(SpawnPointShuffle.BuildOrder(Points(), H, seed: 7), Is.Empty);
            Assert.That(SpawnPointShuffle.BuildOrder(null, H, seed: 7), Is.Empty);
        }

        [Test]
        public void 씨앗이_0이어도_순서표가_깨지지_않는다()
        {
            // 난수 상태가 0이면 영원히 0을 낸다. 그 갈래에서도 순서표는 순열이어야 한다.
            //
            // 이름을 「섞인다」로 두었다가 고쳤다 — 역방향(섞기를 끈 판)에서 이 테스트가
            // 통과했다. 순열 검사는 항등도 통과하므로 「섞였는지」는 이것이 아니라
            // 아래 「씨앗이 다르면」이 잡는다. 그 검사에 씨앗 0을 포함시켰다.
            var roles = ThreeHomeownerPoints();

            var order = SpawnPointShuffle.BuildOrder(roles, H, seed: 0);

            Assert.That(
                order.OrderBy(value => value).ToArray(),
                Is.EqualTo(Enumerable.Range(0, roles.Count).ToArray()),
                "씨앗 0에서 순서표가 깨졌다");
        }

        // ─── 적용 ──────────────────────────────────────────────────

        [Test]
        public void 순서표대로_다시_늘어놓는다()
        {
            var items = new[] { 10, 20, 30 };

            SpawnPointShuffle.Apply(items, new[] { 2, 0, 1 });

            Assert.That(items, Is.EqualTo(new[] { 30, 10, 20 }));
        }

        [Test]
        public void 길이가_어긋나면_아무것도_바꾸지_않는다()
        {
            var items = new[] { 10, 20, 30 };

            SpawnPointShuffle.Apply(items, new[] { 1, 0 });

            Assert.That(items, Is.EqualTo(new[] { 10, 20, 30 }), "절반만 옮기면 뒤에서 알 수 없다");
        }

        [Test]
        public void 범위를_벗어난_색인이_있으면_아무것도_바꾸지_않는다()
        {
            // 무효 색인이 실제로 중복을 만드는 입력을 골라야 이 테스트가 물린다.
            // {0, 5, 2} 로 두면 「그 자리만 제자리로」 두는 구현도 {10,20,30} 을 내
            // 통과해 버린다. {1, 5, 0} 은 그 구현에서 {20,20,10} 이 된다 —
            // 20이 두 자리를 차지하고 30이 사라진다.
            var items = new[] { 10, 20, 30 };

            SpawnPointShuffle.Apply(items, new[] { 1, 5, 0 });

            Assert.That(items, Is.EqualTo(new[] { 10, 20, 30 }), "같은 지점이 두 자리를 차지한다");
        }

        [Test]
        public void 같은_색인이_두_번_나오면_아무것도_바꾸지_않는다()
        {
            var items = new[] { 10, 20, 30 };

            SpawnPointShuffle.Apply(items, new[] { 1, 1, 2 });

            Assert.That(items, Is.EqualTo(new[] { 10, 20, 30 }), "같은 지점이 두 자리를 차지한다");
        }
    }
}
