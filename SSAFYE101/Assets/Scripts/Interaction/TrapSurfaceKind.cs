using System;

namespace GetOut.Interaction
{
    // 설치를 허용하는 표면 분류.
    //
    // "함정 종류마다 설치를 허용하는 표면 분류를 설정 데이터로 따로 정의한다. 기본 분류는
    //  바닥, 계단, 벽, 천장, 가구 윗면, 가구 측면, 문, 운반할 수 없는 대형 이동
    //  오브젝트로 구분한다."
    //
    // None은 "어떤 함정도 설치할 수 없는 표면"이다 — "플레이어가 손에 들고 운반할 수 있는
    // 작은 물체에는 함정을 설치할 수 없다"가 이 값으로 표현된다. 맵 오브젝트가 자기
    // 분류를 밝히지 않으면 자동으로 설치 불가가 되므로, 분류 누락이 허용으로 새지 않는다.
    [Flags]
    public enum TrapSurfaceKind
    {
        None = 0,
        Floor = 1 << 0,
        Stairs = 1 << 1,
        Wall = 1 << 2,
        Ceiling = 1 << 3,
        FurnitureTop = 1 << 4,
        FurnitureSide = 1 << 5,
        Door = 1 << 6,
        LargeMovableObject = 1 << 7,
        // 야외 지면(마당의 Terrain). 실내 바닥(Floor)과 갈라 두는 이유: 지형은 타일이 없어 구멍을 뚫을 수
        // 없고(붕괴 제외), 위에 천장이 없어 떨어질 것도 없다(밀가루 제외). "울타리 안 마당에도 함정을
        // 깐다"(사용자 확정 2026-09-22)는 종류별 허용 목록에 이 비트를 더하는 것으로 표현한다.
        // 지형에는 TrapSurface 를 붙이지 않는다 — 지형 한 장이 3km 라 울타리 밖까지 열린다. 대신
        // TrapGroundArea(울타리 안 사각형)가 분류 없는 지형 콜라이더에 이 값을 준다.
        Ground = 1 << 8,

        // 레고 함정처럼 "모든 유효 표면"에 붙는 종류가 쓰는 조합.
        All = Floor | Stairs | Wall | Ceiling | FurnitureTop | FurnitureSide | Door | LargeMovableObject,

        // 움직이지 않는 표면만. 문·대형 이동 오브젝트는 설치물이 부모를 따라가야 하는데(원문 292행)
        // 그 종속을 구현하지 않기로 했다 — 열리는 문에 붙은 함정이 공중에 뜬다. 그래서 「모든 유효
        // 표면」을 요구하는 종류도 All이 아니라 이 조합을 쓴다(사용자 확정: 문 종속 함정 제외).
        Static = Floor | Stairs | Wall | Ceiling | FurnitureTop | FurnitureSide,
    }
}
