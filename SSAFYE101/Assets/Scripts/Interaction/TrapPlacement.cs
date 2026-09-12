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

        // 이 함정이 남긴 효과가 살아 있는 마지막 시점(본게임 경과 초). 0이면 잔존 없음.
        //
        // 재무장 타이머를 따로 들지 않는 대신 이 시각 하나만 든다 — "지금이 이 시각을
        // 넘었는가"가 곧 "다시 터질 수 있는가"다. 시계는 바깥이 재서 넣어 준다
        // (ActorSnapshot.MatchElapsedSeconds). 규칙 층이 Unity 시간을 알 필요가 없다.
        public readonly float LingerUntilSeconds;

        public TrapPlacement(int placementId, int ownerId, TrapKind kind, int parentObjectId,
            TrapPlacementState state, float lingerUntilSeconds = 0f)
        {
            PlacementId = placementId;
            OwnerId = ownerId;
            Kind = kind;
            ParentObjectId = parentObjectId;
            State = state;
            LingerUntilSeconds = lingerUntilSeconds;
        }

        public TrapPlacement WithState(TrapPlacementState state)
        {
            return new TrapPlacement(PlacementId, OwnerId, Kind, ParentObjectId, state, LingerUntilSeconds);
        }

        public TrapPlacement WithLingerUntil(float untilSeconds)
        {
            return new TrapPlacement(PlacementId, OwnerId, Kind, ParentObjectId, State, untilSeconds);
        }
    }
}
