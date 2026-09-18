using System.Collections.Generic;

namespace GetOut.Interaction
{
    // <b>천장에 매달려 있는 사람 장부</b> — 바운스 패드에 쏘여 머리를 위층에 내민 그 1초.
    //
    // 이 구간에는 <b>넉백이 들어가지 않는다</b>(사용자 결정 2026-09-18). 매달린 동안에는 그 천장 타일과의
    // 충돌이 꺼져 있어서, 옆으로 밀리면 머리가 위층 바닥을 가로질러 이동한다. 1초가 끝나 충돌을 되살릴 때
    // 다른 타일과 겹쳐 있으면 캐릭터가 밀려 나오며 튄다. 피해는 그대로 들어간다 — 못 때린다는 뜻이 아니라
    // 밀리지 않는다는 뜻이다.
    //
    // 속박 장부(RestraintLedger)와 같은 자리에 둔다: 사실은 장부가 들고, 판정은 읽기만 하며, 쓰기는 Host
    // 확정 경로 하나뿐이다. 다른 점은 <b>시각이 끝을 정한다</b>는 것이다 — 매달림은 스스로 끝나므로 지우는
    // 것을 잊어도 시간이 지나면 거짓이 된다.
    public sealed class LaunchHangLedger
    {
        private readonly Dictionary<int, float> _until = new Dictionary<int, float>();

        // 지금부터 untilMatchSeconds 까지 매달린다. 이미 매달려 있으면 늦은 쪽으로 늘린다 —
        // 천장을 두 번 치는 경우(겹친 패드)에 먼저 끝나는 값이 이기면 안 된다.
        public void Begin(int actorId, float untilMatchSeconds)
        {
            if (_until.TryGetValue(actorId, out float existing) && existing >= untilMatchSeconds)
            {
                return;
            }
            _until[actorId] = untilMatchSeconds;
        }

        // 매달림이 끝났다(충돌을 되살리는 그 자리에서 부른다). 없는 배우를 지워도 탈 없다.
        public void End(int actorId)
        {
            _until.Remove(actorId);
        }

        public bool IsHanging(int actorId, float matchSeconds)
        {
            return _until.TryGetValue(actorId, out float until) && matchSeconds < until;
        }
    }
}
