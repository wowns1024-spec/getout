using System.Collections.Generic;
using GetOut.Network;

namespace GetOut.UI
{
    /// <summary>
    /// 아바타 하나를 <b>본게임 명부</b>에 대고 「그릴까 · 이름은 · 색은」으로 옮기는 규칙.
    /// 상태를 안 들고 Unity·Fusion 타입도 안 만지는 순수 함수라 EditMode 가 덮는다
    /// (<see cref="MatchRosterRules"/>·<c>NameplateRelationRules</c> 와 같은 이유).
    ///
    /// <para>
    /// <b>Transform·앵커는 여기 없다.</b> 「누구를 그리나」와 「어디에 그리나」를 가른다 —
    /// 자리는 <see cref="NameplateSource"/> 가 앵커에서 엮고, 조용히 틀릴 수 있는
    /// 「누구·이름·색」만 여기서 테스트로 잡는다.
    /// </para>
    /// </summary>
    public static class NameplateRosterRules
    {
        /// <summary>
        /// 보는 사람(이 명부를 읽는 피어)의 역할. 명부에서 <c>IsSelf</c> 인 사람의 Role 이다.
        /// 없으면 <see cref="FinalRole.Unassigned"/> — 그 경우 색 규칙이 전부 중립으로 답한다.
        ///
        /// <para>
        /// 둘 이상이면 첫 번째. 그 경우는 <see cref="MatchRosterRules.CountSelves"/> 가
        /// 이미 결함으로 잡으므로 여기서 또 판정하지 않는다.
        /// </para>
        /// </summary>
        public static FinalRole ViewerRole(IReadOnlyList<MatchParticipant> roster)
        {
            if (roster == null) { return FinalRole.Unassigned; }

            for (var i = 0; i < roster.Count; i++)
            {
                if (roster[i].IsSelf) { return roster[i].Role; }
            }

            return FinalRole.Unassigned;
        }

        /// <summary>
        /// 이 소유자의 아바타를 그릴지, 그린다면 이름과 색 관계를 낸다.
        ///
        /// <para><b>안 그리는 세 경우:</b></para>
        /// <list type="bullet">
        ///   <item><paramref name="isLocal"/> — 본인 머리 위는 비운다(사용자 확정).</item>
        ///   <item>명부에 <paramref name="ownerEncoded"/> 가 없다 — 이름을 모른다.
        ///     (명부가 아직 안 온 피어이거나 명부 밖 오브젝트.)</item>
        ///   <item>이름이 빈 문자열 — 그릴 글자가 없다.</item>
        /// </list>
        ///
        /// <para>
        /// <b><paramref name="ownerEncoded"/> 로 명부를 찾는다.</b> 그 값이 곧
        /// <see cref="PlayerId.Value"/> 다(<c>PlayerRef.RawEncoded</c>). 사람을 찾을 때
        /// 값 전체가 아니라 Id 로 비교하는 것과 같은 자리다 — <c>IsSelf</c> 때문에
        /// 피어마다 값이 달라 <c>Equals</c> 가 안 통한다(<see cref="MatchParticipant"/> 주석).
        /// </para>
        /// </summary>
        public static bool TryResolve(
            int ownerEncoded,
            bool isLocal,
            FinalRole viewerRole,
            IReadOnlyList<MatchParticipant> roster,
            out string name,
            out NameplateRelation relation)
        {
            name = null;
            relation = NameplateRelation.Ally;

            if (isLocal) { return false; }
            if (roster == null) { return false; }

            for (var i = 0; i < roster.Count; i++)
            {
                if (roster[i].Id.Value != ownerEncoded) { continue; }

                var target = roster[i];

                if (string.IsNullOrEmpty(target.DisplayName)) { return false; }

                name = target.DisplayName;
                relation = NameplateRelationRules.Relate(viewerRole, target.Role);
                return true;
            }

            return false;
        }
    }
}
