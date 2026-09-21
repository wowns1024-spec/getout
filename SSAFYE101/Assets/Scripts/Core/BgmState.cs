namespace GetOut.Core
{
    /// BGM 한 곡을 고르는 단위 (-481). <b>판정은 아바타(Player)가, 재생은 씬(Sound)이 한다.</b>
    ///
    /// 왜 MatchPhase 를 그대로 쓰지 않는가 — GetOut.Sound 는 GetOut.Core 만 참조하므로
    /// GetOut.Network 의 MatchPhase 를 읽을 수 없다. 그리고 곡을 가르는 축은 국면만이 아니다:
    /// 금고 조작과 전투는 국면과 직교하는 사정이라 국면 enum 에 끼워 넣을 자리가 없다.
    /// 그래서 아바타가 「금고 &gt; 전투 &gt; 국면」 우선순위를 여기서 한 값으로 합쳐 게시하고,
    /// BgmPlayer 는 그 값으로 곡만 고른다 — 재생 쪽에 판정 지식이 하나도 없다.
    public enum BgmState
    {
        /// <summary>인트로 화면. 게시자가 없는 씬에서 BgmPlayer 의 defaultState 로만 쓴다.</summary>
        Intro,

        /// <summary>로비. Intro 와 같이 게시자가 없는 씬의 defaultState 용 — 아바타는 이 둘을 게시하지 않는다.</summary>
        Lobby,

        /// <summary>준비 60초. 이 동안의 시간은 본게임 경과에 들어가지 않는다(MatchPhase 주석).</summary>
        Preparation,

        /// <summary>침입. <b>여기 진입이 본게임 경과 0</b>이라 이것이 본게임 기본 곡이다(MatchPhase 주석).</summary>
        Intrusion,

        /// <summary>교전 중. 국면을 덮는다 — 침입이든 탈출이든 맞고 때리는 동안은 이 곡이다.</summary>
        Combat,

        /// <summary>금고 조작 중. 가장 높은 우선순위 — 조작 중에는 전투도 국면도 덮는다.</summary>
        SafeOperation,

        /// <summary>탈출. 본게임 5분부터, 자동차와 하수구가 열린다(MatchPhase 주석).</summary>
        Escape,

        /// <summary>종료. 경찰 도착 또는 조기 종료.</summary>
        Ended
    }
}
