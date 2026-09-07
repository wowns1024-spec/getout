using System.Collections.Generic;

namespace GetOut.Interaction
{
    // 케이블타이 속박 장부 — 누가 지금 묶여 있는가.
    //
    // 가위 구조(읽고 해제)와 케이블타이 적용(쓰기)이 같은 사실을 공유하므로
    // 자동차의 CarSeats처럼 상태를 규칙에서 분리했다. 규칙은 장부를 읽어 판정만 하고,
    // 확정(묶기·풀기)은 Host 판정 완료 경로에서만 이 장부를 고친다.
    //
    // "케이블타이에 묶인 도둑은 게임 종료까지 속박이 유지된다. 자유로운 다른 도둑이
    //  가위 아이템을 사용해 케이블타이를 자를 때만 조기에 구조할 수 있다."
    public sealed class RestraintLedger
    {
        private readonly HashSet<int> _restrainedActors = new HashSet<int>();

        // 결과 화면용 속박 통계. 쓰기는 이 장부만 한다 — 전환이 실제로 일어났는지는 장부만
        // 알고, 통계는 실제 전환만 센다(집계 규칙은 RestraintStatistics 참조).
        public RestraintStatistics Statistics { get; } = new RestraintStatistics();

        public bool IsRestrained(int actorId) => _restrainedActors.Contains(actorId);

        // 케이블타이 적용 완료 시 호출 — 실제 완료 경로는 적용자를 넘기는 쪽을 쓴다.
        // 이미 묶인 대상의 재속박은 무시한다 (멱등). 거짓이면 통계도 움직이지 않는다.
        //
        // 귀속 없는 이 판은 테스트 셋업·상태 복원용이다. 속박당한 횟수는 세지만 적용자
        // 횟수는 귀속이 없어 세지 못한다.
        public bool Restrain(int actorId)
        {
            if (!_restrainedActors.Add(actorId))
            {
                return false;
            }
            Statistics.RecordRestrained(actorId);
            return true;
        }

        // 케이블타이 적용 완료(집주인 byActorId가 actorId를 묶음). 반환값은 귀속 없는 판과 같다.
        public bool Restrain(int actorId, int byActorId)
        {
            if (!Restrain(actorId))
            {
                return false;
            }
            Statistics.RecordRestrainedBy(byActorId);
            return true;
        }

        // 가위 구조 완료 시 호출 — 실제 완료 경로는 구조자를 넘기는 쪽을 쓴다.
        // 묶여 있지 않은 대상의 해제는 무시한다 (멱등).
        // "구조 상호작용을 완료하면 케이블타이가 풀리고 묶였던 도둑이 다시 행동할 수 있다."
        // (기절 중 풀린 도둑의 체력 50% 복귀는 Player 층의 일 — 장부는 속박 여부만 안다.)
        //
        // 귀속 없는 이 판은 테스트 셋업·상태 복원용이다. 구조 횟수는 구조자 것이라 세지 못한다.
        public bool Release(int actorId) => _restrainedActors.Remove(actorId);

        // 가위 구조 완료(도둑 byActorId가 actorId를 풀어줌). "구조 완료는 속박→자유 전환 시 1회".
        public bool Release(int actorId, int byActorId)
        {
            if (!Release(actorId))
            {
                return false;
            }
            Statistics.RecordRescuedBy(byActorId);
            return true;
        }

        // 경기 종료 순간의 속박 여부를 통계에 고정한다 — 종료 판정이 부른다. 두 번째부터는 무시.
        // 체포 변환은 개인 결과만 바꾸고 이 장부는 건드리지 않지만, 종료 뒤에 들어오는 구조
        // 완료가 결과 화면의 값을 바꾸지 못하게 종료 순간의 집합을 그대로 남긴다.
        public void CaptureEndStatistics() => Statistics.CaptureEnd(_restrainedActors);
    }
}
