namespace GetOut.UI
{
    /// <summary>
    /// 개인 상태 표시 문구 키. 표를 만드는 쪽은 <c>Editor/PersonalStatusLocalizationSetup.cs</c> 이며
    /// 여기 상수를 그대로 쓴다.
    ///
    /// <para>
    /// <b>원인 문구가 나가는 자리는 둘이다.</b> 하나는 수면 진입(승인 시안의 둘째 줄), 다른 하나는
    /// <b>행동 불가가 걸려 있는 동안 내내</b>다. 행동 불가만 그런 것은 그 상태로 오는 길이 다섯
    /// (테이저·레고·주먹·밀가루·바운스)이라 이름과 시간만으로는 무엇에 당했는지 알 수 없기
    /// 때문이다(사용자 결정 2026-09-21). 기절·포박은 승인 시안대로 원인 줄이 없다.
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
        public const string CauseCableTie = "status.cause.cabletie";

        // 함정별 원인. <c>CauseTrap</c> 은 칸을 내지 않은 함정이 떨어지는 자리로 남긴다
        // (TrapCauseMapping 의 default) — 지우면 새 함정이 빈 줄로 뜬다.
        public const string CauseTrap = "status.cause.trap";
        public const string CauseTrapLego = "status.cause.trap.lego";
        public const string CauseTrapPunch = "status.cause.trap.punch";
        public const string CauseTrapFlour = "status.cause.trap.flour";
        public const string CauseTrapBounce = "status.cause.trap.bounce";

        /// <summary>남은 시간. <c>{0}</c> 에 소수 첫째 자리까지의 초가 들어간다.</summary>
        public const string Seconds = "status.time.seconds";
    }
}
