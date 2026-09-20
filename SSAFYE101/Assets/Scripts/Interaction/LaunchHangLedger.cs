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
            _pusher.Remove(actorId);   // 밀기 권한도 함께 놓는다
            _push.Remove(actorId);
        }

        // <b>맞은 방향을 든다.</b>
        //
        // 매달린 사람을 미는 것은 주먹 기계이고, 그 사람을 옮기는 것은 바운스 패드의 감시다 — 서로
        // 다른 어댑터라 직접 말을 걸 수 없다. 그래서 사실만 장부에 적는다: 언제, 어느 수평 방향으로
        // 맞았나. 감시가 그것을 읽어 <b>밀릴 길을 미리 계산</b>한다(사용자 결정 2026-09-21
        // "미리 계산해 두고 최대 4칸만, 보기에는 따다다다닥").
        // meters = 그 함정이 원래 미는 거리(정의값). 매달린 사람이라고 약하게 밀지 않는다 —
        // 「평소 주먹에 밀릴 때 속도급으로」(사용자 결정 2026-09-21). 실제로는 길 길이와 이 값 중
        // 짧은 쪽만큼 밀어, 갈 수 없는 칸으로는 넘어가지 않는다.
        public void NotePush(int actorId, UnityEngine.Vector3 flatDirection, float atSeconds, float meters)
        {
            flatDirection.y = 0f;
            if (flatDirection.sqrMagnitude < 0.0001f)
            {
                return;
            }
            _push[actorId] = new PushNote
            {
                Direction = flatDirection.normalized,
                At = atSeconds,
                Meters = meters,
            };
        }

        // 아직 소비하지 않은 밀기가 있으면 참. 소비 시각(consumedAt)보다 나중에 적힌 것만 준다.
        public bool TryTakePush(int actorId, float consumedAt, out UnityEngine.Vector3 direction, out float at,
            out float meters)
        {
            direction = UnityEngine.Vector3.zero;
            at = 0f;
            meters = 0f;
            if (!_push.TryGetValue(actorId, out PushNote note) || note.At <= consumedAt)
            {
                return false;
            }
            direction = note.Direction;
            at = note.At;
            meters = note.Meters;
            return true;
        }

        private struct PushNote
        {
            public UnityEngine.Vector3 Direction;
            public float At;
            public float Meters;
        }

        private readonly Dictionary<int, PushNote> _push = new Dictionary<int, PushNote>();

        // <b>한 번에 한 대만 민다.</b>
        //
        // 넉백은 Player 에서 누적(+=)된다. 위층에 주먹 기계가 여럿이면 매달린 머리를 두 대가 같이
        // 보고, 합이 <b>대각선</b>이 되거나 마주 본 두 대가 <b>상쇄</b>해 아예 안 밀렸다
        // (실기 2026-09-21 "옆 방향으로 밀리거나 안 밀린다").
        //
        // 그래서 먼저 민 기계가 lockSeconds 동안 권한을 쥔다. 그 시간이 지나면 다음 기계가 이어받아
        // 연쇄가 계속된다 — 「거기서 또 감지되면 연쇄된다」는 살리고 합산만 막는 것이 목적이다.
        // 참을 받은 쪽만 민다. 거짓이면 그 명중은 피해만 주고 밀지 않는다.
        public bool TryClaimPusher(int actorId, int placementId, float matchSeconds, float lockSeconds)
        {
            if (_pusher.TryGetValue(actorId, out PushClaim claim)
                && claim.PlacementId != placementId
                && matchSeconds < claim.Until)
            {
                return false;
            }
            _pusher[actorId] = new PushClaim { PlacementId = placementId, Until = matchSeconds + lockSeconds };
            return true;
        }

        private struct PushClaim
        {
            public int PlacementId;
            public float Until;
        }

        private readonly Dictionary<int, PushClaim> _pusher = new Dictionary<int, PushClaim>();

        // <b>발사 비행 중이라는 사실</b> — 패드가 쏘아 올린 순간부터 착지까지.
        //
        // 매달림(_until)만으로는 비행을 덮지 못한다. 매달림이 끝나면 구멍으로 <b>떨어지는 동안</b>이
        // 남는데, 그 길이 주먹 기계 앞을 다시 지나간다 — 재무장은 0.9초뿐이라 그때 또 맞았다
        // (사용자 실기 2026-09-21 "체력 50 에서 주먹 두 방 맞고 15 남았다"). 비행은 한 사건이므로
        // 한 기계는 한 번만 때린다. 그 판단을 하려면 「지금 비행 중」이 필요하다.
        //
        // 끝은 시각이 정한다(매달림과 같은 문법) — 착지 보고를 기다리지 않으므로 지우는 것을 잊어도
        // 시간이 지나면 거짓이 된다.
        public void BeginFlight(int actorId, float untilMatchSeconds)
        {
            if (_flight.TryGetValue(actorId, out float existing) && existing >= untilMatchSeconds)
            {
                return;
            }
            _flight[actorId] = untilMatchSeconds;
        }

        public bool IsInFlight(int actorId, float matchSeconds)
        {
            return _flight.TryGetValue(actorId, out float until) && matchSeconds < until;
        }

        private readonly Dictionary<int, float> _flight = new Dictionary<int, float>();

        public bool IsHanging(int actorId, float matchSeconds)
        {
            return _until.TryGetValue(actorId, out float until) && matchSeconds < until;
        }
    }
}
