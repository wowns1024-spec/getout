using GetOut.Network;
using GetOut.UI;
using NUnit.Framework;

namespace GetOut.Tests
{
    // 머리 위 네임태그 색 규칙 — 적 진영은 빨강, 같은 진영·모름은 흰색 (사용자 확정 2026-09-21).
    //
    // 두 팀뿐이라 "역할이 다르다 = 적"이 성립한다. 위험한 것은 Unassigned("모름")을 적으로
    // 칠하는 뒤집힘이다 — 카운트다운 전이나 명부가 덜 온 피어에서 애먼 사람이 빨갛게 뜬다.
    // 그 한 줄이 조용히 뒤집히는 것을 여기서 잡는다.
    public sealed class NameplateRelationRulesTests
    {
        // 도둑이 집주인을 볼 때, 집주인이 도둑을 볼 때 — 양방향 모두 빨강.
        [Test]
        public void OppositeRolesAreEnemy()
        {
            Assert.AreEqual(NameplateRelation.Enemy,
                NameplateRelationRules.Relate(FinalRole.Thief, FinalRole.Homeowner),
                "도둑이 집주인을 볼 때 적이어야 한다");

            Assert.AreEqual(NameplateRelation.Enemy,
                NameplateRelationRules.Relate(FinalRole.Homeowner, FinalRole.Thief),
                "집주인이 도둑을 볼 때 적이어야 한다");
        }

        // 도둑끼리는 같은 진영 — 흰색.
        [Test]
        public void SameRoleIsAlly()
        {
            Assert.AreEqual(NameplateRelation.Ally,
                NameplateRelationRules.Relate(FinalRole.Thief, FinalRole.Thief),
                "도둑끼리는 아군이어야 한다");

            // 집주인은 하나라 실제로는 안 나오지만 규칙은 같은 진영으로 답해야 한다.
            Assert.AreEqual(NameplateRelation.Ally,
                NameplateRelationRules.Relate(FinalRole.Homeowner, FinalRole.Homeowner));
        }

        // 모를 때는 적으로 칠하지 않는다 — 어느 쪽이 Unassigned 든, 둘 다든 중립(아군 색).
        [Test]
        public void UnassignedIsNeverEnemy()
        {
            foreach (FinalRole known in new[] { FinalRole.Thief, FinalRole.Homeowner, FinalRole.Unassigned })
            {
                Assert.AreEqual(NameplateRelation.Ally,
                    NameplateRelationRules.Relate(FinalRole.Unassigned, known),
                    "보는 사람 역할을 모르면 적으로 칠하면 안 된다: 상대=" + known);

                Assert.AreEqual(NameplateRelation.Ally,
                    NameplateRelationRules.Relate(known, FinalRole.Unassigned),
                    "상대 역할을 모르면 적으로 칠하면 안 된다: 보는사람=" + known);
            }
        }
    }
}
