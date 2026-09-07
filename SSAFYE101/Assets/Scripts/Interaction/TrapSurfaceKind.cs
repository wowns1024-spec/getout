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

        // 레고 함정처럼 "모든 유효 표면"에 붙는 종류가 쓰는 조합.
        All = Floor | Stairs | Wall | Ceiling | FurnitureTop | FurnitureSide | Door | LargeMovableObject,
    }
}
