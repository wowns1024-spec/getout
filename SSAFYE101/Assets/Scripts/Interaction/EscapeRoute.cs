namespace GetOut.Interaction
{
    // 한 판에 한 번씩만 쓸 수 있는 두 탈출로.
    //
    // "자동차는 한 판에 한 번만 출발할 수 있고" / "하수구는 한 판에 한 번, 도둑 한 명만
    // 사용할 수 있다" — 소진 여부를 한 곳에서 세기 위해 이름을 붙인다.
    public enum EscapeRoute
    {
        Car = 0, // 자동차 출발
        Sewer,   // 하수구 탈출
    }
}
