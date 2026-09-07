namespace GetOut.Interaction
{
    // 맵에 설치된 함정 하나의 기록.
    //
    // 위치·회전은 담지 않는다 — 규칙이 묻는 질문은 "누구 것이고, 무엇이며, 회수할 수
    // 있는가"뿐이고, 좌표는 맵 층이 들고 있다가 거리로 환산해 넘겨준다(ActorSnapshot과 동일).
    public readonly struct TrapPlacement
    {
        public readonly int PlacementId;

        // "다른 플레이어가 부모 오브젝트를 움직여도 함정의 설치자와 소유권은 원래
        //  집주인으로 유지하며 Host가 권한과 상태를 관리한다."
        public readonly int OwnerId;

        public readonly TrapKind Kind;

        // 종속 설치의 부모 오브젝트(문·대형 가구). 0이면 종속 없음.
        public readonly int ParentObjectId;

        public readonly TrapPlacementState State;

        public TrapPlacement(int placementId, int ownerId, TrapKind kind, int parentObjectId, TrapPlacementState state)
        {
            PlacementId = placementId;
            OwnerId = ownerId;
            Kind = kind;
            ParentObjectId = parentObjectId;
            State = state;
        }

        public TrapPlacement WithState(TrapPlacementState state)
        {
            return new TrapPlacement(PlacementId, OwnerId, Kind, ParentObjectId, state);
        }
    }
}
