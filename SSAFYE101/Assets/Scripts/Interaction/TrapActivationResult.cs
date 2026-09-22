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

        // <b>실제로 열린 국면.</b> 호출자가 "앞 국면인 줄 알고" 보고해도 규칙이 재무장 때문에
        // 뒤 국면으로 내릴 수 있다 — 그 사실이 안 돌아가면 어댑터가 재무장 중에도 발동 횟수를
        // 올리고 연출을 다시 재생한다(2026-09-13 실측: 밀가루가 2~3초마다 다시 떨어졌다).
        public readonly TrapPhase Phase;

        // <b>이번 발동으로 장부에서 사라졌는가.</b> 어댑터는 참이면 실물을 디스폰한다.
        //
        // 효과의 ConsumedOnTrigger 와 따로 두는 이유: 그쪽은 「이 종류는 한 번 쓰면 없어진다」는
        // 정의의 성질이고, 이쪽은 「이번 한 번이 마지막이었다」는 이 자리의 사실이다. 사용 한도
        // (MaxActivations)로 사라지는 재사용형 함정은 정의가 소모형이 아니므로 그 불리언으로는
        // 표현할 수 없다.
        public readonly bool Removed;

        private TrapActivationResult(bool triggered, TrapActivationDenyReason reason, TrapEffect effect,
            bool moneyBagDropped, TrapPhase phase, bool removed)
        {
            Triggered = triggered;
            Reason = reason;
            Effect = effect;
            MoneyBagDropped = moneyBagDropped;
            Phase = phase;
            Removed = removed;
        }

        public static TrapActivationResult Trigger(in TrapEffect effect, bool moneyBagDropped,
            TrapPhase phase = TrapPhase.Trigger, bool removed = false) =>
            new TrapActivationResult(true, TrapActivationDenyReason.None, effect, moneyBagDropped, phase, removed);

        public static TrapActivationResult Deny(TrapActivationDenyReason reason) =>
            new TrapActivationResult(false, reason, default, false, TrapPhase.Trigger, false);
    }
}
