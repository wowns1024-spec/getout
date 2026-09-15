namespace GetOut.Network
{
    /// <summary>
    /// 결과를 올리는 통로. <b>등록에 성공한 조립기만 받는다.</b>
    ///
    /// <para>
    /// <b>핸들은 등록 시점의 경기에 묶인다.</b> 경기가 바뀌면 이 핸들은 죽는다 —
    /// 끊긴 것을 들고 있어도 못 쓴다는 것이 <c>MatchResultRejected.NotRegistered</c>
    /// 로 강제된다. <b>들고 있는 쪽이 「아직 유효한가」를 따로 묻지 않아도 되게</b>
    /// 하려는 것이다.
    /// </para>
    ///
    /// <para>
    /// <b>UX/UI 에는 노출하지 않는다.</b> 읽는 쪽이 올릴 수 있으면 화면 코드가
    /// 결과를 만들어 낼 수 있게 된다.
    /// </para>
    ///
    /// <para>
    /// <b>이 인터페이스에는 「지금 유효한가」를 묻는 통로가 없다.</b> 물어보고 나서
    /// 게시하는 사이에 상태가 바뀔 수 있어서, 그 조합은 답이 될 수 없다 —
    /// <b>게시해 보고 사유를 받는 것이 유일하게 정확한 방법이다.</b>
    /// </para>
    /// </summary>
    public interface IMatchResultPublisher
    {
        /// <summary>
        /// 결과를 올린다. <b>거절은 예외가 아니라 사유와 함께 <c>false</c> 다.</b>
        ///
        /// <para>
        /// <paramref name="rejection"/> 은 <c>false</c> 일 때만 뜻이 있다.
        /// 사유마다 조립기가 할 일이 다르다 — 다시 시도할지, 재등록할지, 중단할지.
        /// </para>
        ///
        /// <para>
        /// <b>같은 내용을 다시 올려도 된다.</b> 확정이 이미 있고 내용이 같으면
        /// 받아들이되 캐시를 그대로 두고 알림도 다시 내지 않는다. 내용이 다르면
        /// <c>AlreadySettled</c> 로 거절하고 <b>최초 확정을 지킨다.</b>
        /// </para>
        ///
        /// <para>
        /// <c>in</c> 으로 받는 것은 <see cref="MatchResultSnapshot"/> 이
        /// <c>readonly struct</c> 라서다 — 값 복사를 줄이되 부르는 쪽의 값은 안 바뀐다.
        /// </para>
        /// </summary>
        /// <returns>확정으로 받아들였으면 <c>true</c>.</returns>
        bool TryPublish(in MatchResultSnapshot snapshot, out MatchResultRejected rejection);

        /// <summary>
        /// 이 핸들을 놓는다. <b>여러 번 불러도 된다.</b>
        ///
        /// <para>
        /// <b>경기가 끝났다는 것만으로 놓지 않는다.</b> 종료 직후에는 결과 복제가 아직
        /// 덜 도착해 있을 수 있어서, 그 순간 놓으면 재시도가 끊긴다. 놓는 때는
        /// <b>게시 성공 · 경기 변경 · 제공 종료 · 세션 종료</b> 넷이고, 앞의 셋은
        /// Network 쪽에서도 같이 닫는다.
        /// </para>
        ///
        /// <para>
        /// <b>게시가 한 번도 성공하지 못해도 조용히 사라지지 않는다</b> — 종료 뒤
        /// 정해진 시간이 지나면 <c>MatchResultPublishFailure</c> 로 올라간다.
        /// </para>
        /// </summary>
        void Release();
    }
}
