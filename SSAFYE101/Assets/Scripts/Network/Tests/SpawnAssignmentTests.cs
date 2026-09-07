using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace GetOut.Network.Tests
{
    /// <summary>
    /// 스폰 자리 배정 테스트. 씬도 Fusion 도 없이 역할 목록만으로 검증한다.
    ///
    /// <para>
    /// <b>이 파일이 있는 이유.</b> 같은 계산을 손으로 짚다가 회귀를 만들었다 (2026-09-01).
    /// 집주인과 도둑이 각자 자기 역할 안에서 번호를 세다가 공용 자리에서 만났다.
    /// 표를 그려 확인한 것이 문제를 못 잡았으므로, 그 표를 여기로 옮긴다.
    /// </para>
    /// </summary>
    public class SpawnAssignmentTests
    {
        // ─── 읽기 쉽게 만드는 도구 ──────────────────────────────────

        private const FinalRole H = FinalRole.Homeowner;
        private const FinalRole T = FinalRole.Thief;

        private static IReadOnlyList<SpawnRole> Points(params SpawnRole[] roles) => roles;

        private static IReadOnlyList<FinalRole?> Occupants(params FinalRole?[] roles) => roles;

        /// <summary>정식 경기 구성. 집주인 1 + 도둑 4.</summary>
        private static IReadOnlyList<FinalRole?> Match() => Occupants(H, T, T, T, T);

        private static void AssertAllDistinct(int[] assigned)
        {
            Assert.That(
                assigned.Distinct().Count(),
                Is.EqualTo(assigned.Length),
                $"자리가 겹쳤다: [{string.Join(", ", assigned)}]");
        }

        // ─── 회귀: 지점을 전부 Any 로 두면 겹쳤다 ────────────────────

        [Test]
        public void 지점이_전부_공용이어도_다섯이_서로_다른_자리에_선다()
        {
            var points = Points(
                SpawnRole.Any, SpawnRole.Any, SpawnRole.Any, SpawnRole.Any, SpawnRole.Any);

            var assigned = SpawnAssignment.Assign(points, Match());

            // 고치기 전에는 집주인과 첫 도둑이 둘 다 0 을 받고 4번이 비었다.
            Assert.AreEqual(new[] { 0, 1, 2, 3, 4 }, assigned);
            AssertAllDistinct(assigned);
        }

        [Test]
        public void 역할_자리가_하나도_없으면_공용을_순서대로_나눠_쓴다()
        {
            var points = Points(SpawnRole.Any, SpawnRole.Any, SpawnRole.Any);
            var assigned = SpawnAssignment.Assign(points, Occupants(H, T, T));

            Assert.AreEqual(new[] { 0, 1, 2 }, assigned);
        }

        // ─── 정상 배치 ─────────────────────────────────────────────

        [Test]
        public void 집주인은_집주인_자리에_도둑은_도둑_자리에_선다()
        {
            var points = Points(
                SpawnRole.Homeowner,
                SpawnRole.Thief, SpawnRole.Thief, SpawnRole.Thief, SpawnRole.Thief);

            var assigned = SpawnAssignment.Assign(points, Match());

            Assert.AreEqual(new[] { 0, 1, 2, 3, 4 }, assigned);
        }

        [Test]
        public void 집주인이_앞자리를_써도_도둑_번호가_밀리지_않는다()
        {
            // 집주인 자리가 도둑 자리 사이에 끼어 있다.
            var points = Points(
                SpawnRole.Thief,
                SpawnRole.Homeowner,
                SpawnRole.Thief, SpawnRole.Thief, SpawnRole.Thief);

            var assigned = SpawnAssignment.Assign(points, Match());

            Assert.AreEqual(1, assigned[0], "집주인이 집주인 자리에 서야 한다");
            Assert.AreEqual(new[] { 0, 2, 3, 4 }, assigned.Skip(1).ToArray());
            AssertAllDistinct(assigned);
        }

        // ─── 모자랄 때 공용으로 흘러간다 ────────────────────────────

        [Test]
        public void 도둑_자리가_모자라면_남는_공용으로_흘러간다()
        {
            var points = Points(
                SpawnRole.Homeowner,
                SpawnRole.Thief, SpawnRole.Thief,
                SpawnRole.Any, SpawnRole.Any);

            var assigned = SpawnAssignment.Assign(points, Match());

            // 고치기 전에는 남는 도둑들이 T0·T1 로 되돌아가 겹쳤다.
            Assert.AreEqual(new[] { 0, 1, 2, 3, 4 }, assigned);
            AssertAllDistinct(assigned);
        }

        [Test]
        public void 도둑_자리를_하나_빼먹어도_빈_지점을_두고_겹치지_않는다()
        {
            // 레벨디자인이 Thief 를 하나 빼먹은 배치.
            var points = Points(
                SpawnRole.Homeowner, SpawnRole.Homeowner,
                SpawnRole.Thief, SpawnRole.Thief, SpawnRole.Thief);

            var assigned = SpawnAssignment.Assign(points, Match());

            // 고치기 전에는 네 번째 도둑이 4 % 5 = 4 를 받아 세 번째 도둑 위에 겹쳤고,
            // 두 번째 집주인 지점(1번)이 빈 채로 남았다.
            AssertAllDistinct(assigned);
            Assert.That(assigned, Has.Member(1), "비어 있던 지점을 써야 한다");
        }

        [Test]
        public void 자리가_남아_있으면_역할이_안_맞아도_겹치지_않는다()
        {
            // 도둑 둘인데 도둑 자리는 하나. 남은 집주인 자리로 흘러가야 한다.
            var points = Points(SpawnRole.Homeowner, SpawnRole.Thief);
            var assigned = SpawnAssignment.Assign(points, Occupants(T, T));

            Assert.AreEqual(new[] { 1, 0 }, assigned);
        }

        [Test]
        public void 공용까지_다_차면_겹치지만_예외는_안_난다()
        {
            var points = Points(SpawnRole.Homeowner, SpawnRole.Thief);
            var assigned = SpawnAssignment.Assign(points, Match());

            Assert.AreEqual(0, assigned[0], "집주인은 자기 자리를 받는다");
            Assert.AreEqual(1, assigned[1], "첫 도둑도 자기 자리를 받는다");

            // 남은 셋은 갈 곳이 없다. 자리 번호로 되돌아가되 범위는 안 벗어난다.
            foreach (var index in assigned)
            {
                Assert.That(index, Is.InRange(0, points.Count - 1));
            }
        }

        // ─── 로비 — 역할이 아직 없다 ────────────────────────────────

        [Test]
        public void 로비에서는_전원_미확정이라_자리_순서대로_선다()
        {
            var points = Points(
                SpawnRole.Any, SpawnRole.Any, SpawnRole.Any, SpawnRole.Any, SpawnRole.Any);

            var occupants = Occupants(
                FinalRole.Unassigned, FinalRole.Unassigned, FinalRole.Unassigned,
                FinalRole.Unassigned, FinalRole.Unassigned);

            var assigned = SpawnAssignment.Assign(points, occupants);

            Assert.AreEqual(new[] { 0, 1, 2, 3, 4 }, assigned);
        }

        [Test]
        public void 미확정은_역할_자리를_차지하지_않는다()
        {
            var points = Points(SpawnRole.Homeowner, SpawnRole.Any);
            var assigned = SpawnAssignment.Assign(points, Occupants(FinalRole.Unassigned, H));

            Assert.AreEqual(1, assigned[0], "미확정은 공용으로 간다");
            Assert.AreEqual(0, assigned[1], "집주인 자리는 집주인에게 남아 있다");
        }

        // ─── 빈 자리 ───────────────────────────────────────────────

        [Test]
        public void 나간_사람의_자리는_건너뛰고_번호는_안_준다()
        {
            var points = Points(
                SpawnRole.Homeowner, SpawnRole.Thief, SpawnRole.Thief);

            var assigned = SpawnAssignment.Assign(points, Occupants(H, null, T));

            Assert.AreEqual(-1, assigned[1], "빈 자리는 -1 이다");
            Assert.AreEqual(0, assigned[0]);
            Assert.AreEqual(1, assigned[2], "빈 자리가 도둑 번호를 밀지 않는다");
        }

        [Test]
        public void 앞사람의_배정은_뒷사람_때문에_바뀌지_않는다()
        {
            var points = Points(
                SpawnRole.Homeowner, SpawnRole.Thief, SpawnRole.Thief, SpawnRole.Thief,
                SpawnRole.Thief);

            var full = SpawnAssignment.Assign(points, Match());

            // 사람이 덜 들어온 시점의 결과가 다 들어온 뒤의 앞부분과 같아야 한다.
            // PlayerSpawner 가 스폰마다 다시 계산하므로 이게 어긋나면 자리가 움직인다.
            for (var count = 1; count <= 5; count++)
            {
                var partial = SpawnAssignment.Assign(points, Match().Take(count).ToArray());

                Assert.AreEqual(
                    full.Take(count).ToArray(), partial, $"{count}명일 때 앞부분이 달라졌다");
            }
        }

        // ─── 지점이 없을 때 ────────────────────────────────────────

        [Test]
        public void 지점이_없으면_전부_없음을_돌려준다()
        {
            var assigned = SpawnAssignment.Assign(Points(), Match());

            Assert.AreEqual(new[] { -1, -1, -1, -1, -1 }, assigned);
        }

        [Test]
        public void null_을_넘겨도_안_터진다()
        {
            Assert.AreEqual(new int[0], SpawnAssignment.Assign(null, null));
            Assert.AreEqual(new[] { -1 }, SpawnAssignment.Assign(null, Occupants(H)));
            Assert.AreEqual(new int[0], SpawnAssignment.Assign(Points(SpawnRole.Any), null));
        }

        // ─── 정렬 기준 ─────────────────────────────────────────────
        //
        // 배정이 스폰마다 다시 계산되므로 지점 순서가 매번 같아야 한다.
        // 하나라도 0 이 나오는 짝이 있으면 그 성질이 깨진다 (MR !93 리뷰 지적).

        /// <summary>정렬해서 인스턴스 ID 만 뽑는다. 두 번 정렬한 결과를 비교하려고 쓴다.</summary>
        private static int[] SortedIds(params (int Order, string Name, int Id)[] points)
        {
            var copy = points.ToArray();

            System.Array.Sort(copy, (left, right) => SpawnAssignment.ComparePoints(
                left.Order, left.Name, left.Id, right.Order, right.Name, right.Id));

            return copy.Select(point => point.Id).ToArray();
        }

        [Test]
        public void 번호가_다르면_번호로_가른다()
        {
            Assert.Less(SpawnAssignment.ComparePoints(0, "P", 1, 1, "A", 2), 0);
            Assert.Greater(SpawnAssignment.ComparePoints(2, "A", 1, 1, "P", 2), 0);
        }

        [Test]
        public void 번호가_같으면_이름으로_가른다()
        {
            Assert.Less(SpawnAssignment.ComparePoints(0, "A", 9, 0, "B", 1), 0);
        }

        [Test]
        public void 번호도_이름도_같으면_절대_0_이_아니다()
        {
            var forward = SpawnAssignment.ComparePoints(0, "Point", 10, 0, "Point", 20);
            var backward = SpawnAssignment.ComparePoints(0, "Point", 20, 0, "Point", 10);

            Assert.AreNotEqual(0, forward, "서로 다른 지점에 0 을 돌려주면 정렬이 흔들린다");
            Assert.AreNotEqual(0, backward);
            Assert.That(forward * backward, Is.LessThan(0), "부호가 뒤집혀야 한다");
        }

        [Test]
        public void 같은_지점끼리는_0_이다()
        {
            Assert.AreEqual(0, SpawnAssignment.ComparePoints(0, "Point", 7, 0, "Point", 7));
        }

        [Test]
        public void 이름과_번호가_같아도_정렬_결과가_넣은_순서를_안_탄다()
        {
            // 부모만 다른 같은 이름 — SpawnPoints/Homeowner/Point 와 SpawnPoints/Thief/Point.
            // FindObjectsByType 이 어느 쪽을 먼저 주든 결과가 같아야 한다.
            var forward = SortedIds((0, "Point", 100), (0, "Point", 200), (0, "Point", 300));
            var backward = SortedIds((0, "Point", 300), (0, "Point", 200), (0, "Point", 100));
            var shuffled = SortedIds((0, "Point", 200), (0, "Point", 100), (0, "Point", 300));

            Assert.AreEqual(forward, backward, "넣는 순서를 뒤집었더니 정렬이 달라졌다");
            Assert.AreEqual(forward, shuffled);
        }

        [Test]
        public void 번호가_섞여_있어도_정렬이_한_가지로_정해진다()
        {
            var forward = SortedIds((1, "B", 10), (0, "A", 20), (1, "A", 30), (0, "A", 40));
            var backward = SortedIds((0, "A", 40), (1, "A", 30), (0, "A", 20), (1, "B", 10));

            Assert.AreEqual(forward, backward);

            // 번호 0 이 먼저, 그 안에서 이름이 같으니 ID 순.
            Assert.AreEqual(new[] { 20, 40, 30, 10 }, forward);
        }

        // ─── 역할 변환 ─────────────────────────────────────────────

        [Test]
        public void 확정_역할만_자리_역할로_옮겨진다()
        {
            Assert.AreEqual(SpawnRole.Homeowner, SpawnAssignment.ToSpawnRole(FinalRole.Homeowner));
            Assert.AreEqual(SpawnRole.Thief, SpawnAssignment.ToSpawnRole(FinalRole.Thief));
            Assert.AreEqual(SpawnRole.Any, SpawnAssignment.ToSpawnRole(FinalRole.Unassigned));
        }
    }
}
