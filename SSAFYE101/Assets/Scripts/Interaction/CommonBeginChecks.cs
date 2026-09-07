namespace GetOut.Interaction
{
    // 모든 기믹에 공통인 "시작 전용" 조건 — 시야.
    // "몸으로 막더라도 유효 거리와 ... 시야 조건을 만족하면 시작할 수 있다" —
    // 시야는 플레이어 충돌체를 제외한 환경 장애물 기준이고(몸으로 막기 무효),
    // 진행 중 취소 사유 목록에는 시야가 없어 시작 시에만 검사한다.
    // 이 해석이 하수구·구조·케이블타이·함정 회수·금고 조작에 같은 문장으로 반복되므로
    // 판정을 한 곳에 둔다 — CommonHoldChecks(매 틱 지속 조건)와 달리 CanBegin에서만 부른다.
    public static class CommonBeginChecks
    {
        public static HoldDenyReason CheckLineOfSight(in ActorSnapshot actor)
        {
            if (!actor.HasLineOfSight)
            {
                return HoldDenyReason.NoLineOfSight;
            }
            return HoldDenyReason.None;
        }
    }
}
