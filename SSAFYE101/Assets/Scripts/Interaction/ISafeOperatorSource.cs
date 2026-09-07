namespace GetOut.Interaction
{
    // "지금 이 금고의 조작 권한을 가진 도둑이 누구인가"의 공급 계약.
    //
    // "한 번에 한 명의 도둑만 금고를 조작할 수 있다" / "여러 도둑이 동시에 금고 조작을
    // 요청하면 Host가 먼저 승인한 한 명에게 조작 권한을 예약한다. 예약이 취소되면 다른
    // 도둑이 즉시 요청할 수 있다" — 그 예약을 관리하는 규칙 객체는 아직 없다.
    //
    // 빠루는 그 권한을 전제로만 쓸 수 있으므로("현재 금고 조작 권한을 가진 도둑만 빠루와
    // 락픽을 사용할 수 있다") 권한을 사실로 주입받는다. 기절 잔여 시간(IKnockoutSource)·
    // 설치 지점(ITrapSiteSource)과 같은 자리의 계약이고, 금고 조작 규칙 객체가 착륙하면
    // 그것이 이 인터페이스의 구현체가 된다. 그때까지는 테스트 스텁이 공급한다.
    public interface ISafeOperatorSource
    {
        // 조작 권한자가 있으면 true와 함께 그 도둑의 ActorId를 돌려준다. 없으면 false.
        bool TryGetOperator(out int actorId);
    }
}
