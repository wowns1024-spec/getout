using System.Collections.Generic;
using GetOut.Network;
using GetOut.UI;
using NUnit.Framework;

namespace GetOut.Tests
{
    // 아바타를 명부에 대고 「그릴까·이름·색」으로 옮기는 규칙.
    // 자리(Transform)는 안 본다 — 조용히 틀릴 수 있는 명부 결합만 여기서 잡는다.
    public sealed class NameplateRosterRulesTests
    {
        private static MatchParticipant Member(int id, FinalRole role, bool isSelf = false, string name = null)
            => new MatchParticipant(new PlayerId(id), name ?? ("Player" + id), isHost: false, isSelf: isSelf, role);

        // viewer 역할은 명부에서 IsSelf 인 사람의 Role 이다.
        [Test]
        public void ViewerRoleReadsSelf()
        {
            var roster = new List<MatchParticipant>
            {
                Member(1, FinalRole.Homeowner),
                Member(2, FinalRole.Thief, isSelf: true),
            };

            Assert.AreEqual(FinalRole.Thief, NameplateRosterRules.ViewerRole(roster));
        }

        // 본인이 명부에 없거나 명부가 null 이면 Unassigned — 색 규칙이 전부 중립으로 답한다.
        [Test]
        public void ViewerRoleUnassignedWhenNoSelf()
        {
            var roster = new List<MatchParticipant> { Member(1, FinalRole.Thief) };

            Assert.AreEqual(FinalRole.Unassigned, NameplateRosterRules.ViewerRole(roster));
            Assert.AreEqual(FinalRole.Unassigned, NameplateRosterRules.ViewerRole(null));
        }

        // 본인 머리 위는 비운다.
        [Test]
        public void LocalAvatarIsNotDrawn()
        {
            var roster = new List<MatchParticipant> { Member(2, FinalRole.Thief, isSelf: true) };

            Assert.IsFalse(NameplateRosterRules.TryResolve(
                ownerEncoded: 2, isLocal: true, FinalRole.Thief, roster, out _, out _));
        }

        // 명부에 없으면(이름을 모르면) 안 그린다.
        [Test]
        public void UnknownOwnerIsNotDrawn()
        {
            var roster = new List<MatchParticipant> { Member(1, FinalRole.Homeowner) };

            Assert.IsFalse(NameplateRosterRules.TryResolve(
                ownerEncoded: 99, isLocal: false, FinalRole.Thief, roster, out _, out _));
        }

        // 이름이 비면 그릴 글자가 없으니 안 그린다.
        [Test]
        public void EmptyNameIsNotDrawn()
        {
            var roster = new List<MatchParticipant> { Member(1, FinalRole.Homeowner, name: "") };

            Assert.IsFalse(NameplateRosterRules.TryResolve(
                ownerEncoded: 1, isLocal: false, FinalRole.Thief, roster, out _, out _));
        }

        // 도둑이 집주인을 볼 때 — 이름이 나오고 적(빨강).
        [Test]
        public void EnemyResolvesToNameAndEnemy()
        {
            var roster = new List<MatchParticipant> { Member(1, FinalRole.Homeowner, name: "집주인") };

            bool drawn = NameplateRosterRules.TryResolve(
                ownerEncoded: 1, isLocal: false, FinalRole.Thief, roster, out var name, out var relation);

            Assert.IsTrue(drawn);
            Assert.AreEqual("집주인", name);
            Assert.AreEqual(NameplateRelation.Enemy, relation);
        }

        // 도둑이 도둑을 볼 때 — 아군(흰).
        [Test]
        public void AllyResolvesToAlly()
        {
            var roster = new List<MatchParticipant> { Member(3, FinalRole.Thief, name: "동료") };

            bool drawn = NameplateRosterRules.TryResolve(
                ownerEncoded: 3, isLocal: false, FinalRole.Thief, roster, out var name, out var relation);

            Assert.IsTrue(drawn);
            Assert.AreEqual("동료", name);
            Assert.AreEqual(NameplateRelation.Ally, relation);
        }
    }
}
