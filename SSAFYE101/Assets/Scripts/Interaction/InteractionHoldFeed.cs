using System;
using System.Collections.Generic;

namespace GetOut.Interaction
{
    // 내가 붙들고 있는 홀드의 진행을 UI 가 읽는 자리 — 아홉 번째 표면.
    //
    // 진행은 최신값(Get), 결과는 사건(Completed 이벤트)이면서 최신값에도 남는다(InteractionHold.LastResult).
    //
    // <b>결과를 둘 다 두는 이유.</b> 홀드가 한 틱에 끝나면 「진행 중」이 한 프레임도 안 보일 수 있다 —
    // 이벤트로 놓치지 않게 하고, 늦게 구독한 UI(재활성)는 LastResult.AttemptId 로 「이미 본 결과인지」를
    // 가른다. 진행률이 사라지는 것만으로는 성공·취소·대상 소멸이 구분되지 않는다(UI 지적 2026-09-16).
    //
    // 게시자 소유권(Clear 는 마지막 게시자만)은 다른 표면과 같다(FeedOwnership) — 아바타가 교체되는
    // 순간 옛 릴레이의 Despawned 가 새 릴레이의 값을 지우는 것을 막는다.
    public static class InteractionHoldFeed
    {
        private static readonly Dictionary<int, InteractionHold> Holds = new Dictionary<int, InteractionHold>();
        private static readonly Dictionary<int, object> Publishers = new Dictionary<int, object>();

        // (sceneHandle, result). 내 sceneHandle 이 아니면 무시할 것. 구독자 예외는 다른 구독자를 죽이지 않는다.
        public static event Action<int, InteractionHoldResult> Completed;
        public static event Action<Exception> SubscriberFailed;

        public static InteractionHold Get(int sceneHandle) =>
            Holds.TryGetValue(sceneHandle, out InteractionHold hold) ? hold : InteractionHold.Hidden;

        public static void Publish(int sceneHandle, in InteractionHold hold) => Publish(sceneHandle, in hold, null);

        public static void Publish(int sceneHandle, in InteractionHold hold, object publisher)
        {
            Holds[sceneHandle] = hold;
            FeedOwnership.Record(Publishers, sceneHandle, publisher);
        }

        // 결과 사건 — 릴레이가 Host 의 결과 RPC 를 받아 부른다. 최신값의 LastResult 도 같이 갱신한다.
        // 진행 중이던 값은 건드리지 않는다 — 결과가 온 틱에 진행률이 아직 남아 있을 수 있고, 그것을
        // 지우는 것은 Host 의 복제(Holder 비움)가 할 일이다.
        public static void Raise(int sceneHandle, in InteractionHoldResult result)
        {
            InteractionHold current = Get(sceneHandle);
            Holds[sceneHandle] = new InteractionHold(current.IsShown, current.Target, current.TargetId,
                current.ElapsedSeconds, current.TotalSeconds, current.AttemptId, in result);
            Action<int, InteractionHoldResult> handlers = Completed;
            if (handlers == null)
            {
                return;
            }
            foreach (Delegate handler in handlers.GetInvocationList())
            {
                try
                {
                    ((Action<int, InteractionHoldResult>)handler)(sceneHandle, result);
                }
                catch (Exception exception)
                {
                    SubscriberFailed?.Invoke(exception);
                }
            }
        }

        public static void Clear(int sceneHandle) => Clear(sceneHandle, null);

        public static void Clear(int sceneHandle, object publisher)
        {
            if (!FeedOwnership.MayClear(Publishers, sceneHandle, publisher))
            {
                return;
            }
            Holds.Remove(sceneHandle);
            Publishers.Remove(sceneHandle);
        }

        // 테스트·검증 리셋.
        public static void ClearAll()
        {
            Holds.Clear();
            Publishers.Clear();
        }

        public static void ClearSubscribers()
        {
            Completed = null;
            SubscriberFailed = null;
        }
    }
}
