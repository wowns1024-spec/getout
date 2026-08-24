namespace GetOut.Interaction
{
    // 누가(actor) 무엇을(target) 홀드하려는지 식별하는 값 타입.
    // 네트워크 도입 후에도 이 식별자 쌍이 Host 검증 요청의 최소 단위가 된다.
    public readonly struct HoldRequest
    {
        public readonly int ActorId;
        public readonly int TargetId;

        public HoldRequest(int actorId, int targetId)
        {
            ActorId = actorId;
            TargetId = targetId;
        }
    }
}
