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

        // 이 함정이 다시 앞 국면을 열 수 있는 시점(본게임 경과 초). 0이면 재무장 중이 아님.
        //
        // 남은 시간을 세는 타이머 대신 시각 하나만 든다 — "지금이 이 시각을 넘었는가"가
        // 곧 "다시 터질 수 있는가"다. 시계는 바깥이 재서 넣어 준다
        // (ActorSnapshot.MatchElapsedSeconds). 규칙 층이 Unity 시간을 알 필요가 없다.
        public readonly float RearmAtSeconds;

        // 이 자리에서 앞 국면이 열린 횟수. 정의의 사용 한도(MaxActivations)와 대조한다 —
        // "작동 3번되면 사라지게 하자, 4번 되기 전에 회수할 수 있다 치고"(사용자 확정 2026-09-21).
        //
        // 체류(뒤 국면)는 세지 않는다. 슬라임 위에 서 있는 1초가 세 번으로 읽히면 밟자마자
        // 사라진다 — 세는 것은 "새로 걸린 사건"이다.
        public readonly int ActivationCount;

        public TrapPlacement(int placementId, int ownerId, TrapKind kind, int parentObjectId,
            TrapPlacementState state, float rearmAtSeconds = 0f, int activationCount = 0)
        {
            PlacementId = placementId;
            OwnerId = ownerId;
            Kind = kind;
            ParentObjectId = parentObjectId;
            State = state;
            RearmAtSeconds = rearmAtSeconds;
            ActivationCount = activationCount;
        }

        public TrapPlacement WithState(TrapPlacementState state)
        {
            return new TrapPlacement(PlacementId, OwnerId, Kind, ParentObjectId, state, RearmAtSeconds, ActivationCount);
        }

        public TrapPlacement WithRearmAt(float atSeconds)
        {
            return new TrapPlacement(PlacementId, OwnerId, Kind, ParentObjectId, State, atSeconds, ActivationCount);
        }

        public TrapPlacement WithActivationCount(int count)
        {
            return new TrapPlacement(PlacementId, OwnerId, Kind, ParentObjectId, State, RearmAtSeconds, count);
        }
    }
}
