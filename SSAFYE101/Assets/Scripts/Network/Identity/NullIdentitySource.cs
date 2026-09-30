namespace GetOut.Network
{
    /// <summary>
    /// <b>신원이 아예 없는 경로.</b> 헤드리스 배치 실행과 자동 프로브가 쓴다.
    ///
    /// <para>
    /// 그런 실행은 로비에 이름을 걸지 않는다. 억지로 값을 지어내면 <b>로그와 세션 목록에
    /// 사람이 아닌 항목이 섞여</b> 나중에 그 줄이 무엇이었는지 못 가른다.
    /// </para>
    ///
    /// <para>
    /// <see cref="IsReady"/> 가 거짓이므로 호출부는 값을 읽지 않는다.
    /// 그래도 <c>null</c> 이 아니라 <b>빈 문자열</b>을 돌려준다 — 가드를 빠뜨린 호출부가
    /// <c>NullReferenceException</c> 으로 죽는 것보다 빈 이름으로 눈에 띄는 쪽이 낫다.
    /// </para>
    /// </summary>
    internal sealed class NullIdentitySource : ILocalIdentitySource
    {
        public bool IsReady => false;

        public string RawName => string.Empty;

        public string StableId => string.Empty;
    }
}
