namespace GetOut.Interaction
{
    // 기믹별 홀드 규칙의 공통 계약. 금고·케이블타이·함정·탈출이 전부 이 모양으로 구현된다.
    // 시간·상태 전이는 HoldInteractionTracker가, 선점·완료 승인은 IHoldAuthority가 맡으므로
    // 규칙 객체는 "이 기믹만의 조건"만 답한다.
    public interface IHoldInteractionRule
    {
        // "정확히 N초" — 값은 구현체의 설정 객체가 공급한다.
        float HoldSeconds { get; }

        // 홀드를 시작해도 되는가 (역할·거리·시야·상태·대상 유효성)
        HoldRuleVerdict CanBegin(in ActorSnapshot actor);

        // 진행 중 매 틱, 계속해도 되는가. GAME_RULES: 시작 후에도 거리 이탈·상태이상이면 취소.
        HoldRuleVerdict CanContinue(in ActorSnapshot actor);
    }
}
