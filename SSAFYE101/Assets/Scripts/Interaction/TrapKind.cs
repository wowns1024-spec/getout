namespace GetOut.Interaction
{
    // 함정 종류 식별자. 값 하나가 TrapDefinition 하나를 가리킨다.
    //
    // GAME_RULES: "함정 종류를 추가할 때는 설정 데이터의 허용 표면 목록을 구성하는
    // 방식으로 확장한다" / "함정별 허용 표면을 오브젝트 이름이나 개별 조건문으로
    // 하드코딩하지 않는다" — 따라서 이 enum이 늘어나도 설치·회수 판정 코어에는
    // 종류별 분기가 생기지 않는다. 늘어나는 것은 카탈로그에 등록되는 정의 데이터뿐이다.
    public enum TrapKind
    {
        None = 0,
        Lego = 1, // MVP의 기본 함정 1종
    }
}
