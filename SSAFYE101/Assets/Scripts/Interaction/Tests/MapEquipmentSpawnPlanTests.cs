using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GetOut.Interaction.Tests
{
    // 맵 장비 배치 계획 — 보장 수량·부족 시 우선순위·후보 목록·재현성 검증.
    public class MapEquipmentSpawnPlanTests
    {
        private static readonly EquipmentKind[] DefaultPool =
        {
            EquipmentKind.FryingPan, EquipmentKind.BaseballBat,
            EquipmentKind.TranquilizerGun, EquipmentKind.TaserGun,
        };

        private static MapEquipmentSpawnSettings Defaults(IReadOnlyList<EquipmentKind> pool = null) =>
            new MapEquipmentSpawnSettings(4, 2, 1, 3, 1, pool ?? DefaultPool);

        private static int Count(MapEquipmentSpawnPlan plan, EquipmentKind kind)
        {
            int n = 0;
            foreach (MapEquipmentAssignment a in plan.Assignments)
            {
                if (a.Kind == kind) n++;
            }
            return n;
        }

        [Test]
        public void 넉넉한_지점이면_보장_수량이_전부_채워지고_모든_지점에_하나씩_놓인다()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                MapEquipmentSpawnPlan plan = MapEquipmentSpawnPlan.Build(12, Defaults(), new Random(seed));

                Assert.That(plan.IsShort, Is.False, $"seed {seed}");
                Assert.That(plan.Assignments.Count, Is.EqualTo(12));
                Assert.That(Count(plan, EquipmentKind.CableTie), Is.EqualTo(4), "케이블타이는 정확히 4개");
                Assert.That(Count(plan, EquipmentKind.Scissors), Is.EqualTo(2), "가위는 정확히 2개(원문 403행)");
                Assert.That(Count(plan, EquipmentKind.Crowbar), Is.InRange(1, 3), "빠루 1~3");
                Assert.That(Count(plan, EquipmentKind.Crowbar), Is.EqualTo(plan.CrowbarsPlaced));
                Assert.That(Count(plan, EquipmentKind.FryingPan) + Count(plan, EquipmentKind.BaseballBat),
                    Is.GreaterThanOrEqualTo(1), "근접 무기 최소 1");
                Assert.That(Count(plan, EquipmentKind.Lockpick), Is.Zero, "락픽은 세계에 없다");
            }
        }

        [Test]
        public void 각_지점은_한_번만_배정된다()
        {
            MapEquipmentSpawnPlan plan = MapEquipmentSpawnPlan.Build(9, Defaults(), new Random(7));

            HashSet<int> seen = new HashSet<int>();
            foreach (MapEquipmentAssignment a in plan.Assignments)
            {
                Assert.That(seen.Add(a.PointIndex), Is.True, $"지점 {a.PointIndex} 중복");
                Assert.That(a.PointIndex, Is.InRange(0, 8));
            }
        }

        [Test]
        public void 지점이_모자라면_원문_케이블타이부터_채우고_부족을_알린다()
        {
            MapEquipmentSpawnPlan plan = MapEquipmentSpawnPlan.Build(3, Defaults(), new Random(1));

            Assert.That(plan.IsShort, Is.True);
            Assert.That(plan.Assignments.Count, Is.EqualTo(3));
            Assert.That(plan.CableTiesPlaced, Is.EqualTo(3));
            Assert.That(plan.CrowbarsPlaced, Is.Zero);
            Assert.That(plan.MeleePlaced, Is.Zero);
        }

        [Test]
        public void 일곱_지점이면_케이블타이4_가위2_빠루1까지만_들어가고_근접_무기가_빠져_부족이다()
        {
            MapEquipmentSpawnPlan plan = MapEquipmentSpawnPlan.Build(7, Defaults(), new Random(3));

            Assert.That(plan.CableTiesPlaced, Is.EqualTo(4));
            Assert.That(plan.ScissorsPlaced, Is.EqualTo(2), "가위(원문)는 빠루(팀 확정)보다 먼저");
            Assert.That(plan.CrowbarsPlaced, Is.EqualTo(1), "빠루 최소가 추가분보다 먼저");
            Assert.That(plan.MeleePlaced, Is.Zero);
            Assert.That(plan.IsShort, Is.True);
        }

        [Test]
        public void 여덟_지점이면_보장_넷이_꼭_맞고_빠루_추가분은_들어갈_자리가_없다()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                MapEquipmentSpawnPlan plan = MapEquipmentSpawnPlan.Build(8, Defaults(), new Random(seed));

                Assert.That(plan.IsShort, Is.False, $"seed {seed}");
                Assert.That(plan.CableTiesPlaced, Is.EqualTo(4));
                Assert.That(plan.ScissorsPlaced, Is.EqualTo(2));
                Assert.That(plan.CrowbarsPlaced, Is.EqualTo(1));
                Assert.That(plan.MeleePlaced, Is.EqualTo(1));
            }
        }

        [Test]
        public void 후보_목록이_비면_보장분_밖의_지점은_빈_채로_남는다()
        {
            MapEquipmentSpawnPlan plan = MapEquipmentSpawnPlan.Build(
                20, Defaults(Array.Empty<EquipmentKind>()), new Random(5));

            Assert.That(plan.IsShort, Is.False);
            Assert.That(plan.Assignments.Count, Is.EqualTo(4 + 2 + plan.CrowbarsWanted + 1));
            Assert.That(plan.Assignments.Count, Is.LessThanOrEqualTo(10));
        }

        [Test]
        public void 같은_시드는_같은_계획을_만든다()
        {
            MapEquipmentSpawnPlan a = MapEquipmentSpawnPlan.Build(10, Defaults(), new Random(42));
            MapEquipmentSpawnPlan b = MapEquipmentSpawnPlan.Build(10, Defaults(), new Random(42));

            Assert.That(a.Assignments.Count, Is.EqualTo(b.Assignments.Count));
            for (int i = 0; i < a.Assignments.Count; i++)
            {
                Assert.That(a.Assignments[i].PointIndex, Is.EqualTo(b.Assignments[i].PointIndex));
                Assert.That(a.Assignments[i].Kind, Is.EqualTo(b.Assignments[i].Kind));
            }
        }

        [Test]
        public void 보장_장비의_자리는_시드에_따라_달라진다()
        {
            // 케이블타이가 언제나 앞 네 지점에만 떨어지면 "위치는 무작위"가 아니다.
            bool anyBeyondFirstFour = false;
            for (int seed = 0; seed < 30 && !anyBeyondFirstFour; seed++)
            {
                MapEquipmentSpawnPlan plan = MapEquipmentSpawnPlan.Build(10, Defaults(), new Random(seed));
                foreach (MapEquipmentAssignment a in plan.Assignments)
                {
                    if (a.Kind == EquipmentKind.CableTie && a.PointIndex >= 4)
                    {
                        anyBeyondFirstFour = true;
                    }
                }
            }
            Assert.That(anyBeyondFirstFour, Is.True);
        }

        [Test]
        public void 지점이_없으면_빈_계획이고_부족이다()
        {
            MapEquipmentSpawnPlan plan = MapEquipmentSpawnPlan.Build(0, Defaults(), new Random(0));

            Assert.That(plan.Assignments, Is.Empty);
            Assert.That(plan.IsShort, Is.True);
        }

        [Test]
        public void 설정_검증_락픽_케이블타이_후보와_뒤집힌_빠루_범위는_던진다()
        {
            Assert.Throws<ArgumentException>(() =>
                new MapEquipmentSpawnSettings(4, 2, 1, 3, 1, new[] { EquipmentKind.Lockpick }));
            Assert.Throws<ArgumentException>(() =>
                new MapEquipmentSpawnSettings(4, 2, 1, 3, 1, new[] { EquipmentKind.CableTie }));
            Assert.Throws<ArgumentException>(() =>
                new MapEquipmentSpawnSettings(4, 2, 1, 3, 1, new[] { EquipmentKind.Scissors }));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new MapEquipmentSpawnSettings(4, 2, 3, 1, 1, DefaultPool));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new MapEquipmentSpawnSettings(-1, 2, 1, 3, 1, DefaultPool));
            Assert.Throws<ArgumentNullException>(() =>
                new MapEquipmentSpawnSettings(4, 2, 1, 3, 1, null));
            Assert.Throws<ArgumentNullException>(() =>
                MapEquipmentSpawnPlan.Build(5, Defaults(), null));
        }
    }
}
