namespace GetOut.Network
{
    /// <summary>
    /// 경기 국면·시계를 <b>한 번에</b> 읽는 값.
    ///
    /// <para>
    /// <b>왜 묶어서 내는가.</b> 국면과 시계를 따로 읽으면 「국면은 침입인데 시계는 아직
    /// 없음」 같은 <b>찢어진 조합</b>을 볼 수 있다. 두 번 읽는 사이에 값이 바뀌기 때문이다.
    /// UI 가 그 조합을 그리면 사용자가 모순된 HUD 를 본다. 한 번에 내면 그 자리가 없다.
    /// </para>
    ///
    /// <para>
    /// <b>남은 시간을 Network 가 계산한다.</b> 뺄셈을 UI 가 하면 「준비는 60에서,
    /// 침입·탈출은 360에서 뺀다」는 GAME_RULES 지식이 UI 로 넘어간다. 규칙이 바뀔 때
    /// 고쳐야 할 곳이 두 곳이 되고, 둘이 갈리면 화면과 판정이 어긋난다.
    /// </para>
    ///
    /// <para>
    /// Fusion 타입을 담지 않는다 — 계약 v1 불변조건 3.
    /// </para>
    /// </summary>
    public readonly struct MatchPhaseSnapshot
    {
        /// <summary>지금 국면.</summary>
        public MatchPhase Phase { get; }

        /// <summary>
        /// 시계가 돌고 있는가. <b>false 면 타이머를 그리지 않는다.</b>
        ///
        /// <para>
        /// 경기 백엔드가 아직 서지 않았거나 시작 Tick 이 안 찍힌 상태다.
        /// 그때 <see cref="RemainingSeconds"/> 는 0 인데, 그 0 은 「다 됐다」가 아니라
        /// 「모른다」다. 두 뜻을 숫자로 구분할 수 없으므로 이 값으로 구분한다.
        /// </para>
        /// </summary>
        public bool HasClock { get; }

        /// <summary>
        /// 준비 단계에서는 준비 종료까지, 침입·탈출 단계에서는 경찰 도착까지 남은 초.
        /// <b>0 아래로 내려가지 않는다.</b>
        ///
        /// <para>
        /// 준비는 60 에서, 침입·탈출은 360 에서 줄어든다 — 침입과 탈출은 경찰 도착
        /// 하나를 같이 기다리므로 카운트다운이 이어진다. 종료는 언제나 0 이다.
        /// </para>
        ///
        /// <para><see cref="HasClock"/> 이 false 면 0 이다.</para>
        /// </summary>
        public float RemainingSeconds { get; }

        /// <summary>
        /// <b>시계가 없으면 남은 시간을 0 으로 강제한다.</b>
        ///
        /// <para>
        /// 「시계는 없는데 42초 남았다」는 스냅샷을 <b>만들 수가 없어야</b> 한다.
        /// 부르는 쪽에 맡기면 언젠가 한 곳이 빠뜨리고, 그 스냅샷은 찢어진 조합을
        /// 없애려고 만든 이 타입이 도리어 찢어진 조합을 나르는 것이 된다.
        /// </para>
        /// </summary>
        public MatchPhaseSnapshot(MatchPhase phase, bool hasClock, float remainingSeconds)
        {
            Phase = phase;
            HasClock = hasClock;
            RemainingSeconds = hasClock ? remainingSeconds : 0f;
        }

        /// <summary>
        /// 경기 백엔드가 아직 없거나 스폰 전일 때의 값 — <b>준비 · 시계 없음 · 0</b>.
        ///
        /// <para>
        /// <b>이 답이 한 곳에만 있어야 한다.</b> 「백엔드가 없을 때 무엇을 내는가」를
        /// 부르는 쪽마다 손으로 만들면, 기본 국면을 바꾸기로 할 때 한 곳만 고치고
        /// 넘어갈 수 있다. 그러면 <c>NetworkServices</c> 의 「백엔드 null」 경로와
        /// 백엔드의 「스폰 전」 경로가 서로 다른 값을 내는데, 그 둘은 씬 전환 직후
        /// 몇 프레임 사이에 실제로 번갈아 나타난다.
        /// </para>
        ///
        /// <para>
        /// 준비를 기본값으로 두는 이유는 <b>그것이 유일하게 안전한 오답</b>이기 때문이다 —
        /// 늦게 받은 피어가 잠깐 준비로 보이면 다음 복제에 따라잡지만, 종료로 보이면
        /// 그 사이에 종료 연출이 뜬다.
        /// </para>
        /// </summary>
        public static MatchPhaseSnapshot NotReady { get; }
            = new MatchPhaseSnapshot(MatchPhase.Preparation, hasClock: false, remainingSeconds: 0f);
    }
}
