namespace GetOut.Interaction
{
    // 설치 후보 지점의 "사실" 묶음 — ActorSnapshot과 같은 역할을 지점 쪽에서 한다.
    //
    // 표면 분류·겹침·관통을 누가 어떻게 재는지는 바깥(맵·물리 층) 책임이고, 규칙은 잰
    // 결과를 받아 판단만 한다. 그래서 캐릭터·콜라이더 없이도 설치 판정이 검증된다.
    public readonly struct TrapPlacementSite
    {
        // 맵 오브젝트가 스스로 밝힌 표면 분류. None이면 설치 불가 표면이다.
        public readonly TrapSurfaceKind Surface;

        // "하수구의 사용 위치에는 함정을 직접 겹쳐 설치할 수 없는 최소 설치 금지 영역을 둔다."
        public readonly bool IsInBlockedZone;

        // 가장 가까운 다른 함정의 트리거 경계까지 거리. 주변에 함정이 없으면 float.MaxValue.
        public readonly float DistanceToNearestTrapBoundary;

        // 가장 가까운 다른 플레이어까지 거리. 충돌 영역이 겹치면 0을 넣는다 —
        // "다른 플레이어와 1m 이내이거나 플레이어의 충돌 영역과 겹치는 위치에는
        //  함정을 설치할 수 없다"의 두 조건이 한 값으로 합쳐진다.
        public readonly float DistanceToNearestOtherPlayer;

        // "부착 대상 표면과 맞닿는 부분을 제외한 함정 감지 범위가 벽, 바닥, 천장 등
        //  통과할 수 없는 고정 지형을 관통하면 설치할 수 없다."
        public readonly bool DetectionIntersectsBlockingGeometry;

        // 이 표면 아래에 떨어질 공간이 있는가 — 아래로 재서 다른 지형이 잡히면 참.
        // 바닥이 꺼지는 종류만 요구한다(RequiresSpaceBelow). 최하층과 야외에서는 거짓이라
        // 떨어질 곳이 없는 자리에 붕괴를 깔 수 없다.
        public readonly bool HasSpaceBelow;

        // <b>부착면이 함정 발자국을 끝까지 받치는가.</b> 감지 반경만큼 둘레를 훑어 표면이
        // 이어지는지 본다. 거짓이면 함정 몸체의 일부가 면 밖 허공에 걸린다 — 실측
        // (2026-09-14) 천장 가장자리에 깔린 밀가루는 둘레 12방향 중 5방향에 천장이 없었고,
        // 자루와 밧줄 한쪽이 허공에 떠 있었다.
        //
        // 관통 검사(DetectionIntersectsBlockingGeometry)와 반대 방향의 사실이다 — 그쪽은
        // "있으면 안 될 곳에 지형이 있다", 이쪽은 "있어야 할 곳에 지형이 없다".
        public readonly bool SurfaceSupportsFootprint;

        // <b>부착면 위에 벽이 서 있는가.</b> 면을 없애는 종류(RemovesSurface)만 요구한다 —
        // 벽을 받치던 바닥이 사라지면 벽이 허공에 뜨고 그 아래로 지나갈 수 있다.
        public readonly bool SurfaceCarriesWall;

        // 종속 설치의 부모 오브젝트 식별자. 0이면 종속 없음(고정 지형에 직접 설치).
        // "문이나 움직일 수 있는 가구에 설치한 함정은 해당 오브젝트에 종속되어 위치와
        //  회전을 함께 따른다."
        public readonly int ParentObjectId;

        public TrapPlacementSite(
            TrapSurfaceKind surface,
            bool isInBlockedZone,
            float distanceToNearestTrapBoundary,
            float distanceToNearestOtherPlayer,
            bool detectionIntersectsBlockingGeometry,
            int parentObjectId = 0,
            bool hasSpaceBelow = false,
            bool surfaceSupportsFootprint = true,
            bool surfaceCarriesWall = false)
        {
            Surface = surface;
            IsInBlockedZone = isInBlockedZone;
            DistanceToNearestTrapBoundary = distanceToNearestTrapBoundary;
            DistanceToNearestOtherPlayer = distanceToNearestOtherPlayer;
            DetectionIntersectsBlockingGeometry = detectionIntersectsBlockingGeometry;
            ParentObjectId = parentObjectId;
            HasSpaceBelow = hasSpaceBelow;
            SurfaceSupportsFootprint = surfaceSupportsFootprint;
            SurfaceCarriesWall = surfaceCarriesWall;
        }
    }
}
