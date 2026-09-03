namespace GetOut.Network
{
    /// <summary>
    /// 본게임 참가자 한 명. <b>이름과 역할이 씬을 넘어 남게 하는 그릇이다.</b>
    ///
    /// <para>
    /// <b>왜 필요한가.</b> 로비 백엔드는 게임 씬이 열리면 디스폰돼서 이름을 물어볼 곳이
    /// 없어진다. 그래서 씬이 바뀌는 시점에 한 번 베껴 둔다.
    /// </para>
    ///
    /// <para>
    /// Fusion 타입을 담지 않는다 — 계약 v1 불변조건 3. 사람 식별은
    /// <see cref="PlayerId"/> 로 한다.
    /// </para>
    ///
    /// <para>
    /// <b>상태는 담지 않는다.</b> <c>UI_UX</c> 8.5 가 「이름과 상태 아이콘」을 요구하는데
    /// 상태(속박·수면·기절)는 Interaction 것이다. 여기 담으면 같은 값이 두 경로로
    /// 흐르고 어느 쪽이 최신인지가 갈린다.
    /// </para>
    /// </summary>
    public readonly struct MatchParticipant
    {
        /// <summary>
        /// 사람 식별자. UI 가 이 값으로 상태를 조회해 붙인다 — <b>사실상 키다.</b>
        ///
        /// <para>
        /// <b>한 명부 안에서 중복하지 않는다.</b> 다만 그 보장은 이 파일이 아니라
        /// 로비가 한다 — <c>LobbyCoordinator</c> 의 입장 처리가
        /// <c>if (IndexOf(id) >= 0) { return; }</c> 로 막고 있다.
        /// <b>여기가 그것에 의지하고 있다는 사실을 적어 둔다</b> — 로비 명부 관리가
        /// 바뀌어 이 약속이 깨지면 예외는 안 나고 <b>한 사람이 다른 사람 아이콘을
        /// 달게</b> 된다.
        /// </para>
        /// </summary>
        public PlayerId Id { get; }

        /// <summary>
        /// 표시 이름. <b><c>null</c> 이 아니다</b> — 생성자가 보장한다.
        ///
        /// <para>
        /// <b>빈 문자열일 수는 있다.</b> 지금은 임시 이름이라(진짜 닉네임 원천인 Steam
        /// 연동이 미확정) 로비가 <c>Player 2</c> 같은 값을 만들어 쓰고 있어 비지 않는다.
        /// 진짜 이름이 붙으면 빈 값이 들어올 수 있다 — 그때도 로비 쪽 값만 바뀌고
        /// 이 계약과 UI 는 안 바뀐다.
        /// </para>
        /// </summary>
        public string DisplayName { get; }

        /// <summary>
        /// 확정 역할.
        ///
        /// <para>
        /// <b><see cref="FinalRole.Unassigned"/> 도 담는다.</b> 역할이 없는 사람을 빼면
        /// UI 명부에서 그 사람이 사라지는데, 화면에서 사라지는 것보다 역할 없이
        /// 보이는 편이 낫다. <c>NetworkServices.TryResolveRole</c> 이 쓰는 스폰용
        /// 스냅샷은 반대로 <c>Unassigned</c> 를 빼는데, 그쪽은 「자리를 고르는」
        /// 용도라 「모른다」와 구분해야 해서다.
        /// </para>
        ///
        /// <para>
        /// <b>⚠️ 그래서 읽는 쪽이 <c>Role == Thief</c> 로 거르면 그 보호가 사라진다.</b>
        /// <c>Unassigned</c> 는 「도둑이 아니다」가 아니라 「모른다」다.
        /// 자세한 것은 <c>NetworkServices.MatchParticipants</c> 주석에 있다.
        /// </para>
        /// </summary>
        public FinalRole Role { get; }

        public MatchParticipant(PlayerId id, string displayName, FinalRole role)
        {
            Id = id;

            // null 을 빈 문자열로 눌러 둔다. 빈칸은 보기 사나워도 화면을 죽이지 않는데,
            // null 은 UI 가 현지화·표시를 하는 그 자리에서 터진다.
            //
            // 「UI 가 null 검사를 하지 않아도 된다」는 이 표면의 약속이다 —
            // NetworkServices.MatchParticipants 가 null 이 아닌 것과 같은 이유다.
            DisplayName = displayName ?? string.Empty;

            Role = role;
        }
    }
}
