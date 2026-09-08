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
    ///
    /// <para>
    /// <b><see cref="IsHost"/>·<see cref="IsSelf"/> 는 그 금지의 예외가 아니다.</b>
    /// 둘은 경기 중에 변하지 않는 <b>신분</b>이고 원천이 로비 하나다. 위에서 막은 것은
    /// <b>경기 중 변하는 값을 두 경로로 흐르게 하는 것</b>이라, 여기 담아도 최신 여부가
    /// 갈리지 않는다. 알파에 방장 이전이 없다는 것이 그 전제다 —
    /// <b>방장 이전이 들어오면 <see cref="IsHost"/> 는 변하는 값이 되고 이 자리가 틀려진다</b>
    /// (S15P21E101-260).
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
        /// 이 사람이 방장인가. <b>전 피어에서 같은 값이다.</b>
        ///
        /// <para>
        /// <b>본게임에는 물어볼 곳이 없어서 여기 담는다.</b> 방장 여부의 원천은 로비
        /// 계약인데 본게임에서는 그 통로가 닫힌다(S15P21E101-255 가 낡은 국면으로
        /// 전부 차단을 답하던 것을 막았다). 소비자가 로비에서 받은 값을 경기 동안
        /// 보존하는 방법도 있었지만, 그러면 <b>「언제 버려야 하나」가 소비자 판단</b>이
        /// 된다. 그 판단을 넘기지 않는다.
        /// </para>
        ///
        /// <para>
        /// 쓰는 곳은 나가기 확인창이다 — 정본이 <b>방장의 나가기 확인에는 다른
        /// 참가자에게 미치는 영향을 안내하라</b>고 정했다(<c>GAME_RULES</c>).
        /// </para>
        /// </summary>
        public bool IsHost { get; }

        /// <summary>
        /// 이 항목이 <b>이 명부를 읽는 피어 자신</b>인가. <b>피어마다 다른 값이다.</b>
        ///
        /// <code>
        /// 한 명부 안에 정확히 하나   그 피어가 명부에 있을 때
        /// 하나도 없음              명부에 없는 사람이 읽을 때 (관전 합류 등)
        /// </code>
        ///
        /// <para>
        /// <b>이 성질은 복제하지 않기 때문에 성립한다.</b> 명부는 <c>[Networked]</c> 가
        /// 아니고 <b>피어마다 각자 만든다</b> — 씬 로드 완료 콜백이 양쪽에서 돌고
        /// (2026-09-08 실측), 만드는 시점의 「보는 사람」이 그 피어의 로컬 값이다.
        /// </para>
        ///
        /// <para>
        /// <b>⚠️ 그래서 명부를 복제 상태로 바꾸면 이 값이 조용히 깨진다.</b> Host 가 만든
        /// 값이 전 피어로 가서 <b>전원이 Host 를 자기로 본다.</b> 예외도 로그도 나지 않고,
        /// 화면에서는 남의 결과가 자기 결과로 강조된다. 명부를 복제로 옮기려면
        /// 이 필드를 먼저 떼고 피어별 판정을 따로 만들어야 한다.
        /// </para>
        ///
        /// <para>
        /// <b>하나도 없을 때 아무나 고르지 않는다.</b> 첫 항목이나 방장으로 대체하면
        /// 「내가 명부에 없다」와 「내가 첫 번째다」가 구분되지 않는다. 소비자도 대체하지
        /// 않기로 했다 — 0개는 식별 정보 이상으로 다룬다.
        /// </para>
        /// </summary>
        public bool IsSelf { get; }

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

        /// <summary>
        /// <b>인자 순서를 로비 쪽 항목과 맞췄다.</b> 옮기는 것이 전부인 함수에서
        /// 순서가 어긋나면 <c>bool</c> 두 개가 서로 바뀌어도 컴파일이 통과한다.
        /// </summary>
        public MatchParticipant(
            PlayerId id,
            string displayName,
            bool isHost,
            bool isSelf,
            FinalRole role)
        {
            Id = id;

            // null 을 빈 문자열로 눌러 둔다. 빈칸은 보기 사나워도 화면을 죽이지 않는데,
            // null 은 UI 가 현지화·표시를 하는 그 자리에서 터진다.
            //
            // 「UI 가 null 검사를 하지 않아도 된다」는 이 표면의 약속이다 —
            // NetworkServices.MatchParticipants 가 null 이 아닌 것과 같은 이유다.
            DisplayName = displayName ?? string.Empty;

            IsHost = isHost;
            IsSelf = isSelf;
            Role = role;
        }
    }
}
