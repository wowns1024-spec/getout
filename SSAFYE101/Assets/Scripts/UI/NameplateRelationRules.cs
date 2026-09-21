using GetOut.Network;

namespace GetOut.UI
{
    /// <summary>
    /// 머리 위 네임태그가 <b>보는 사람 기준</b>으로 아군인지 적인지 가른다.
    /// 실제 색(빨강·흰색)은 여기서 정하지 않는다 — <b>관계</b>만 정한다.
    ///
    /// <para>
    /// <b>색을 안 담는 이유.</b> 「색은 로비와 같게」가 사용자 확정이라 흰색의 실제
    /// 값은 로비 리소스가 가진다. 여기서 <c>UnityEngine.Color</c> 를 박으면 그 값이
    /// 두 곳에 생겨 한쪽만 바뀐다. View 가 이 관계를 받아 로비 색(아군)·빨강(적)으로
    /// 옮긴다.
    /// </para>
    ///
    /// <para>
    /// <b>상태를 안 들고 순수 함수로 뺐다.</b> <c>MatchRosterRules</c>·
    /// <c>SpectatorTargetRules</c> 와 같은 이유다 — 씬·Fusion 없이 EditMode 가 덮는다.
    /// 「모를 때 적으로 칠하지 않는다」가 조용히 뒤집히는 것을 테스트로 잡는다.
    /// </para>
    /// </summary>
    public static class NameplateRelationRules
    {
        /// <summary>
        /// 보는 사람(<paramref name="viewer"/>)이 대상(<paramref name="target"/>)을
        /// 어떻게 보는가. 두 진영뿐이라 <b>역할이 다르면 곧 적 진영</b>이다 —
        /// 도둑↔집주인. 같으면 아군(도둑끼리). 집주인은 하나라 같은 진영 상대가 없다.
        ///
        /// <para>
        /// <b>⚠️ 하나라도 <see cref="FinalRole.Unassigned"/> 면 <see cref="NameplateRelation.Ally"/> 다.</b>
        /// <c>Unassigned</c> 는 「적이 아니다」가 아니라 「모른다」다
        /// (<see cref="MatchParticipant"/> 주석). 모르는데 빨강으로 칠하면
        /// 카운트다운 전 한 프레임이나 명부가 덜 온 피어에서 애먼 사람이 적으로 뜬다.
        /// <b>모를 때는 중립(아군 색)으로 둔다</b> — 잘못된 적 표시보다 안전하다.
        /// <c>viewer == target</c> 만으로 판정하지 않는 이유가 이것이다:
        /// <c>Unassigned == Unassigned</c> 도 같지만 그건 「둘 다 모른다」라
        /// 아군으로 단정할 근거가 아니고, 그래도 결과는 중립이어야 해서 먼저 걸러낸다.
        /// </para>
        /// </summary>
        public static NameplateRelation Relate(FinalRole viewer, FinalRole target)
        {
            if (viewer == FinalRole.Unassigned || target == FinalRole.Unassigned)
            {
                return NameplateRelation.Ally;
            }

            return viewer == target ? NameplateRelation.Ally : NameplateRelation.Enemy;
        }
    }

    /// <summary>네임태그 색을 고르는 두 갈래. 실제 RGB 는 View 가 로비 리소스에서 옮긴다.</summary>
    public enum NameplateRelation
    {
        /// <summary>같은 진영이거나 아직 모른다 — 로비 기본색(흰색).</summary>
        Ally = 0,

        /// <summary>상대 진영 — 빨강.</summary>
        Enemy
    }
}
