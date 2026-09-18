namespace GetOut.UI
{
    /// <summary>
    /// 개인 상태 표시 문구 키. 표를 만드는 쪽은 <c>Editor/PersonalStatusLocalizationSetup.cs</c> 이며
    /// 여기 상수를 그대로 쓴다.
    ///
    /// <para>
    /// <b>원인 문구는 수면 진입에서만 화면에 나간다.</b> 승인 시안 다섯 중 원인 줄을 그리는 것은
    /// 그 하나뿐이고, 나머지 넷은 상태 이름과 남은 시간만 그린다.
    /// </para>
    /// </summary>
    public static class PersonalStatusTextKeys
    {
        public const string KoTable = "UI/PersonalStatusKo";
        public const string EnTable = "UI/PersonalStatusEn";

        // 상태 이름 — 하네스가 승인 시안과 맞춰 쓰던 문구 그대로다.
        public const string Sleep = "status.sleep";
        public const string Taser = "status.taser";
        public const string Knockdown = "status.knockdown";
        public const string Bound = "status.bound";

        // 원인. Unknown 은 키가 없다 — 모르는 것을 지어내지 않고 줄을 비운다.
        public const string CauseTranquilizer = "status.cause.tranquilizer";
        public const string CauseTaser = "status.cause.taser";
        public const string CauseTrap = "status.cause.trap";
        public const string CauseCableTie = "status.cause.cabletie";

        /// <summary>남은 시간. <c>{0}</c> 에 소수 첫째 자리까지의 초가 들어간다.</summary>
        public const string Seconds = "status.time.seconds";
    }
}
