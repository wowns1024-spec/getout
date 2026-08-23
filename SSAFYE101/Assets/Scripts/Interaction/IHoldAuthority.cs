namespace GetOut.Interaction
{
    // Host 검증 요청-승인 구조의 자리(seam).
    // 오프라인에서는 LocalHoldAuthority가 즉시 판정하고,
    // Fusion 위빙 도입 후 Network 어댑터가 같은 인터페이스로 Host 판정을 대신한다.
    // 핵심 게임 규칙이 특정 SDK 타입을 참조하지 않게 하는 경계이기도 하다 (GIT_RULES 4장).
    public interface IHoldAuthority
    {
        // 홀드 시작 검증 + 대상 선점 예약. 실패하면 홀드를 시작하지 않는다.
        // 같은 대상에는 먼저 유효하게 시작한 한 명만 예약을 가진다 (하수구 규칙).
        bool TryBeginHold(HoldRequest request);

        // N초 완료 시점의 재검증. 함정 설치·케이블타이처럼 완료 순간 조건을 다시 확인한다.
        // 예약자가 아니면 항상 거부한다.
        bool ValidateCompletion(HoldRequest request);

        // 취소·완료 시 예약 해제. 예약자가 아닌 해제 요청은 무시한다 (멱등).
        void ReleaseHold(HoldRequest request);
    }
}
