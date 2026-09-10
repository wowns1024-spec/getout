using System;
using System.Collections.Generic;

namespace GetOut.Network
{
    /// <summary>
    /// 「이 사람을 관전해도 되는가」 판정. 상태를 들고 있지 않은 순수 함수다.
    ///
    /// <para>
    /// <b>판정 자체는 Interaction 이 한다.</b> 개인 결과와 속박은 그쪽 값이고
    /// <c>GetOut.Network</c> 는 그 어셈블리를 참조하지 않는다. 여기 있는 것은
    /// <b>술어를 부르기 전후로 Network 가 지키는 약속</b>이다.
    /// </para>
    ///
    /// <para>
    /// <b>씬 없이 검증하려고 뺐다.</b> 이 판정이 <c>NetworkServices</c> 안에 있으면
    /// EditMode 가 한 줄도 안 덮는다 — <see cref="MatchRosterRules"/> 를 뺀 것과
    /// 같은 이유다.
    /// </para>
    /// </summary>
    public static class SpectatorTargetRules
    {
        /// <summary>
        /// 관전 대상으로 삼아도 되는가. <b>모르면 언제나 거짓이다.</b>
        ///
        /// <para>
        /// <b>순서를 이렇게 고정한 것은 UI 요청이다</b> (2026-09-04).
        /// 공개 표면의 약속이 <b>누가 술어를 구현하는지와 무관해야</b> 한다 —
        /// 술어 구현이 바뀌어도 아래 세 경우의 답은 그대로다.
        /// </para>
        ///
        /// <code>
        /// 1  명부에 없는 id 면        거짓
        /// 2  술어가 없으면            거짓
        /// 3  술어를 부른다
        /// 4  술어가 던지면            거짓 (예외는 밖으로 안 나간다)
        /// </code>
        ///
        /// <para>
        /// <b>명부 조회를 Network 가 하는 비용은 없다.</b> 정원이
        /// <see cref="LobbyRules.RequiredPlayerCount"/> 명이고 명부는 이 프로세스가
        /// 이미 들고 있다.
        /// </para>
        ///
        /// <para>
        /// <b>명부가 비어 있는 구간은 전부 거짓이다.</b> 명부는 본게임 씬 로드가
        /// 끝나야 채워지므로 로비와 그 이전에는 1번에서 걸린다. 그때는 관전할 대상
        /// 자체가 없으므로 맞는 답이다 —
        /// <see cref="MatchPhaseSnapshot.HasClock"/> 이 거짓인 구간과 성격이 같다.
        /// </para>
        ///
        /// <para>
        /// <b>피어 간 일치는 보장하지 않는다.</b> 각 피어의 복제 상태가 수렴하면
        /// 동일한 명부 순서와 판정으로 같은 후보 순서를 얻는다. 일시적인 복제 지연
        /// 동안의 동시 선택 일치는 보장하지 않으며, 관전 대상 선택은 경기 판정에
        /// 영향을 주지 않는 로컬 표현이다 (UI 가 정한 문구, 2026-09-04).
        /// </para>
        /// </summary>
        /// <param name="roster">본게임 명부. null 이어도 된다 — 거짓이 된다.</param>
        /// <param name="check">Interaction 이 등록한 판정. null 이어도 된다 — 거짓이 된다.</param>
        /// <param name="id">물어볼 사람.</param>
        /// <param name="onCheckThrew">
        /// 술어가 던졌을 때 부른다. <b>여기서 다시 던지면 안 된다</b> — 부르는 쪽이
        /// 로그만 남기라고 두는 자리다. null 이면 조용히 삼킨다.
        /// </param>
        public static bool CanSpectate(
            IReadOnlyList<MatchParticipant> roster,
            Func<PlayerId, bool> check,
            PlayerId id,
            Action<Exception> onCheckThrew = null)
        {
            if (Contains(roster, id) == false) { return false; }

            if (check == null) { return false; }

            try
            {
                return check(id);
            }
            catch (Exception exception)
            {
                onCheckThrew?.Invoke(exception);
                return false;
            }
        }

        /// <summary>
        /// 명부에 있는가. <c>Contains</c> 를 쓰지 않는 것은 <see cref="MatchParticipant"/>
        /// 가 이름·역할까지 들고 있어 값 전체가 같아야 참이 되기 때문이다 —
        /// 여기서 묻는 것은 <b>식별자</b> 하나다.
        /// </summary>
        private static bool Contains(IReadOnlyList<MatchParticipant> roster, PlayerId id)
        {
            if (roster == null) { return false; }

            for (var i = 0; i < roster.Count; i++)
            {
                if (roster[i].Id.Equals(id)) { return true; }
            }

            return false;
        }
    }
}
