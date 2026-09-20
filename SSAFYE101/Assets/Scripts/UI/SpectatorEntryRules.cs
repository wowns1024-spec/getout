using GetOut.Interaction;

namespace GetOut.UI
{
    /// <summary>
    /// 관전 화면을 언제 켜는가. <b>순수 규칙이라 씬 없이 검사한다.</b>
    ///
    /// <para>
    /// <b>UI 가 탈출을 판정하지 않는다.</b> 개인 결과의 정본은 Host 장부이고 여기 오는 값은
    /// 종료 판정 어댑터가 접어 낸 사본이다. 이 클래스가 하는 일은 그 사본을 화면 on/off 로
    /// 옮기는 것뿐이고, 결과가 무엇인지(탈출·체포·이탈)로 갈래를 만들지 않는다 —
    /// <b>맵에 남지 않은 도둑이면 관전자다.</b>
    /// </para>
    /// </summary>
    public static class SpectatorEntryRules
    {
        /// <summary>
        /// 지금 관전 화면을 띄우는가.
        ///
        /// <para>
        /// 셋을 모두 본다.
        /// </para>
        /// <list type="number">
        /// <item>명부가 왔는가 — 오기 전 값은 전부 기본값이라 <c>IsSettled</c> 가 거짓인 것이
        /// 「아직 맵에 있다」인지 「아직 모른다」인지 구분되지 않는다.</item>
        /// <item>결과가 확정됐는가(<c>IsSettled</c>) — 집주인은 여기서 걸러진다. 개인 결과가 없다.</item>
        /// <item>경기가 아직 안 끝났는가 — <b>끝났으면 결과 화면이 받는다.</b> 둘을 같이 띄우면
        /// 사용자가 결과를 보는 동안 뒤에서 관전 입력이 살아 있다.</item>
        /// </list>
        /// </summary>
        public static bool ShouldSpectate(in MatchOutcomeState state)
            => state.IsRosterReady && state.IsSettled && !state.IsEnded;
    }
}
