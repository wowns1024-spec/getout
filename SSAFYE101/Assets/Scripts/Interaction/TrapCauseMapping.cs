namespace GetOut.Interaction
{
    // 어느 함정이 걸었는가 — <see cref="TrapKind"/> 를 원인 축(<see cref="IncapacitationCause"/>)으로 옮긴다.
    //
    // <b>두 축을 합치지 않고 옮기는 이유.</b> 함정 종류는 설치·회수·카탈로그가 쓰는 값이라
    // 행동 불가를 걸지 않는 칸이 절반이다(바나나·슬라임·붕괴). 원인 축은 그 반대로 「지금 걸린
    // 행동 불가를 무엇이 걸었나」만 담으므로, 대응표를 한 자리에 두고 나머지는 서로를 모른다.
    //
    // <b>모르는 함정은 지어내지 않는다.</b> 칸이 없는 종류는 IncapacitationCause.Trap 으로 떨어져
    // 화면에 「함정 작동」이 뜬다 — 이름을 틀리게 대는 것보다 덜 말하는 쪽이 낫다. 함정이 늘 때
    // 이 표를 같이 고치지 않으면 그 함정은 뭉뚱그려 뜨고, 그것이 실패의 모양이다(조용히 남의
    // 이름을 붙이지 않는다).
    public static class TrapCauseMapping
    {
        public static IncapacitationCause CauseOf(TrapKind kind)
        {
            switch (kind)
            {
                case TrapKind.Lego: return IncapacitationCause.TrapLego;
                case TrapKind.Punch: return IncapacitationCause.TrapPunch;
                case TrapKind.Flour: return IncapacitationCause.TrapFlour;
                case TrapKind.Bounce: return IncapacitationCause.TrapBounce;
                // 바나나·슬라임·붕괴는 행동 불가를 걸지 않아 여기 올 일이 없고, 칸을 내지 않은
                // 새 함정은 「함정 작동」으로 뜬다.
                default: return IncapacitationCause.Trap;
            }
        }
    }
}
