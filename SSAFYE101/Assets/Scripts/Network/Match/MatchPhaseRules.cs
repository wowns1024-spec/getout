using System;

namespace GetOut.Network
{
    /// <summary>
    /// 경기 국면의 전이 규칙. 상태를 들고 있지 않은 순수 함수 모음이다.
    ///
    /// <para>
    /// Host 가 이 계산의 유일한 주인이다. 클라이언트는 결과를 받아 표시만 한다 —
    /// 로비와 같은 구조다 (<see cref="LobbyRules"/>).
    /// </para>
    ///
    /// <para>
    /// <b>씬 없이 검증하려고 뺐다.</b> <c>Network/dev</c> 에는 게임 흐름 씬이 없어
    /// <c>NetworkBehaviour</c> 안에 두면 전이를 눈으로 짚는 수밖에 없다.
    /// 같은 종류의 계산을 손으로 짚다가 회귀를 만든 적이 있다 (Task 125).
    /// </para>
    ///
    /// <para>
    /// 규칙 출처는 docs/GAME_RULES.md 40 · 41 · 43 · 82 · 150 · 154 행이다.
    /// </para>
    /// </summary>
    public static class MatchPhaseRules
    {
        /// <summary>준비 시간. GAME_RULES 40행. <b>본게임 경과 시간에 포함되지 않는다.</b></summary>
        public const float PreparationSeconds = 60f;

        /// <summary>자동차·하수구가 열리는 시각. GAME_RULES 41 · 42행. 본게임 기준.</summary>
        public const float EscapeOpensAtSeconds = 300f;

        /// <summary>경찰 도착 시각. GAME_RULES 43행. 본게임 기준.</summary>
        public const float PoliceArrivesAtSeconds = 360f;

        /// <summary>
        /// 세션 경과를 본게임 경과로 옮긴다. 준비 시간 동안에는 음수다.
        ///
        /// <para>
        /// 시계를 하나만 받는 이유는 부르는 쪽이 매번 "어느 시계를 넘길 차례인가"를
        /// 고르지 않게 하기 위해서다. "준비 60초는 빼고 센다"는 GAME_RULES 지식이므로
        /// 여기가 그 지식의 자리다.
        /// </para>
        /// </summary>
        public static float ToMatchElapsedSeconds(float sessionElapsedSeconds)
            => sessionElapsedSeconds - PreparationSeconds;

        /// <summary>
        /// 시간만으로 갈 수 있는 다음 국면. 갈 곳이 없으면 <paramref name="current"/> 그대로다.
        ///
        /// <para>
        /// <b>한 틱에 한 단계만 올라간다.</b> 호스트가 멈췄다 살아나면 경과가 훌쩍 뛰는데,
        /// 그때 준비에서 탈출로 건너뛰면 침입 진입과 "5분 탈출 단계" 자막이 통째로
        /// 사라진다 (GAME_RULES 154행). 다음 틱에 따라잡으므로 손해가 없다.
        /// </para>
        ///
        /// <para>
        /// <b>조기 종료는 여기서 나지 않는다.</b> 탈출로 소진·전원 속박·전원 결과 확정은
        /// Interaction 안에서 나므로 시간으로는 알 수 없다. 그 전이는 부르는 쪽이
        /// <see cref="CanTransition"/> 로 확인하고 직접 옮긴다.
        /// </para>
        /// </summary>
        public static MatchPhase ResolveByTime(MatchPhase current, float sessionElapsedSeconds)
        {
            if (current == MatchPhase.Ended) { return MatchPhase.Ended; }

            var next = NextOf(current);
            var matchElapsed = ToMatchElapsedSeconds(sessionElapsedSeconds);

            return HasReachedEntry(next, matchElapsed) ? next : current;
        }

        /// <summary>
        /// 그 국면에 들어갈 시각이 됐는지. 부등호가 <c>EscapeTimeWindow.JudgeAt</c> 와 짝이다.
        ///
        /// <para>
        /// <b>종료만 초과(<c>&gt;</c>)다.</b> "완료 시각이 6분 경찰 도착 시각과 같거나
        /// 빠를 때만 성공"(GAME_RULES 150행)이라 정각 360.0 에는 탈출 창이 아직 열려 있다.
        /// <c>&gt;=</c> 로 쓰면 정각에 탈출한 도둑이 체포로 뒤집힌다.
        /// </para>
        ///
        /// <para>
        /// 반대로 탈출 개방은 이상(<c>&gt;=</c>)이다. <c>JudgeAt</c> 이 <c>t &lt; 300</c> 만
        /// 막으므로 정각 300.0 은 열려 있다. 국면과 홀드 판정이 갈리지 않으려면
        /// 두 부등호가 이렇게 맞물려야 한다.
        /// </para>
        /// </summary>
        private static bool HasReachedEntry(MatchPhase phase, float matchElapsedSeconds)
        {
            switch (phase)
            {
                case MatchPhase.Intrusion:
                    return matchElapsedSeconds >= 0f;
                case MatchPhase.Escape:
                    return matchElapsedSeconds >= EscapeOpensAtSeconds;
                case MatchPhase.Ended:
                    return matchElapsedSeconds > PoliceArrivesAtSeconds;
                default:
                    return false;
            }
        }

        /// <summary>
        /// 바로 다음 국면.
        ///
        /// <para>
        /// <b>모르는 국면이면 던진다.</b> 새 국면을 끼웠는데 여기를 갱신하지 않으면
        /// 그 국면이 통째로 건너뛰어지고 경기가 조용히 조기 종료된다. 새 국면을 모르는
        /// 테스트는 하나도 깨지지 않으므로 알아챌 방법이 없다. 빠뜨리면 시끄럽게 실패시킨다
        /// (같은 이유로 <c>MatchResolution.IsRouteSpent</c> 도 던진다).
        /// </para>
        ///
        /// <para>
        /// <c>Ended</c> 로는 불리지 않는다 — 두 호출부가 모두 먼저 걸러낸다.
        /// </para>
        /// </summary>
        private static MatchPhase NextOf(MatchPhase phase)
        {
            switch (phase)
            {
                case MatchPhase.Preparation:
                    return MatchPhase.Intrusion;
                case MatchPhase.Intrusion:
                    return MatchPhase.Escape;
                case MatchPhase.Escape:
                    return MatchPhase.Ended;
                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(phase), phase, "전이표가 모르는 국면이다 — NextOf 를 같이 고쳐야 한다.");
            }
        }

        /// <summary>
        /// 허용되는 전이인지.
        ///
        /// <para>
        /// 되돌아가기와 건너뛰기를 막는다. 다만 <b>어느 국면에서든 종료로는 갈 수 있다</b> —
        /// 전원 이탈·탈출로 소진·전원 속박이 준비 중에도 일어날 수 있기 때문이다.
        /// 종료에서 나가는 전이는 없다.
        /// </para>
        ///
        /// <para>같은 국면으로의 전이는 전이가 아니므로 false 다.</para>
        /// </summary>
        public static bool CanTransition(MatchPhase from, MatchPhase to)
        {
            if (from == to) { return false; }
            if (from == MatchPhase.Ended) { return false; }
            if (to == MatchPhase.Ended) { return true; }

            return to == NextOf(from);
        }
    }
}
