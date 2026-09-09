namespace GetOut.Interaction
{
    // 모든 홀드형 기믹에 공통인 지속 조건 — 유효 거리와 행동 불가.
    // "유효 거리를 벗어나거나 ... 피해, 넉백, 마취총 수면, 테이저건 행동 불가,
    //  체력 소진 기절 중 하나가 발생하면 취소한다"가 하수구·자동차·케이블타이·가위에
    // 같은 문장으로 반복되므로, 판정도 한 곳에 둔다 — 경계 해석(초과만 거부,
    // 정확히 최대 거리는 허용)이 기믹마다 갈라지는 사고를 막는 것이 목적이다.
    public static class CommonHoldChecks
    {
        public static HoldDenyReason Check(in ActorSnapshot actor, float maxInteractDistance)
        {
            if (actor.DistanceToTarget > maxInteractDistance)
            {
                return HoldDenyReason.TooFar;
            }
            if (actor.IsIncapacitated)
            {
                return HoldDenyReason.ActorIncapacitated;
            }
            return HoldDenyReason.None;
        }
    }
}
