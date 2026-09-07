namespace GetOut.Interaction
{
    // 트리거 겹침 판정의 결과.
    public readonly struct TrapActivationResult
    {
        public readonly bool Triggered;
        public readonly TrapActivationDenyReason Reason;

        // 발동이 확정됐을 때 적용해야 할 효과 명세. 실제 적용(이동속도 감소·비명 재생)은
        // 각각 Player·Sound 층의 일이고, 어댑터는 이 값을 그쪽에 그대로 통보한다.
        // Triggered가 거짓이면 읽지 않는다(default).
        public readonly TrapEffect Effect;

        // 발동으로 돈보따리가 바닥에 떨어졌는가. 어댑터는 참이면 발동 지점에 돈보따리
        // 실물을 생성해야 한다 — 장부는 이미 OnGround로 옮겨 두었고 위치는 맵 층의 일이다.
        public readonly bool MoneyBagDropped;

        private TrapActivationResult(bool triggered, TrapActivationDenyReason reason, TrapEffect effect, bool moneyBagDropped)
        {
            Triggered = triggered;
            Reason = reason;
            Effect = effect;
            MoneyBagDropped = moneyBagDropped;
        }

        public static TrapActivationResult Trigger(in TrapEffect effect, bool moneyBagDropped) =>
            new TrapActivationResult(true, TrapActivationDenyReason.None, effect, moneyBagDropped);

        public static TrapActivationResult Deny(TrapActivationDenyReason reason) =>
            new TrapActivationResult(false, reason, default, false);
    }
}
