using System;
using System.Collections.Generic;

namespace GetOut.Interaction
{
    // 내 함정 작업(설치·회수)의 진행과 결과를 UI 가 읽는 자리 — 여덟 번째 표면.
    //
    // 진행은 최신값(Get), 결과는 사건(Completed 이벤트)이면서 최신값에도 남는다(TrapWork.LastResult).
    // 결과를 둘 다 두는 이유: 설치 완료는 한 틱에 끝나 "진행 중"이 한 프레임도 안 보일 수 있다 — 이벤트로 놓치지
    // 않게 하고, 늦게 구독한 UI(재활성)는 LastResult.Sequence 로 "이미 본 결과인지"를 가른다.
    // 게시자 소유권(Clear 는 마지막 게시자만)은 다른 표면과 같다(FeedOwnership).
    public static class TrapWorkFeed
    {
        private static readonly Dictionary<int, TrapWork> Works = new Dictionary<int, TrapWork>();
        private static readonly Dictionary<int, object> Publishers = new Dictionary<int, object>();

        // (sceneHandle, result). 내 sceneHandle 이 아니면 무시할 것. 구독자 예외는 다른 구독자를 죽이지 않는다.
        public static event Action<int, TrapWorkResult> Completed;
        public static event Action<Exception> SubscriberFailed;

        public static TrapWork Get(int sceneHandle) =>
            Works.TryGetValue(sceneHandle, out TrapWork work) ? work : TrapWork.Hidden;

        public static void Publish(int sceneHandle, in TrapWork work) => Publish(sceneHandle, in work, null);

        public static void Publish(int sceneHandle, in TrapWork work, object publisher)
        {
            Works[sceneHandle] = work;
            FeedOwnership.Record(Publishers, sceneHandle, publisher);
        }

        // 결과 사건 — 릴레이가 Host 의 결과 RPC 를 받아 부른다. 최신값의 LastResult 도 같이 갱신한다.
        public static void Raise(int sceneHandle, in TrapWorkResult result)
        {
            TrapWork current = Get(sceneHandle);
            Works[sceneHandle] = new TrapWork(current.IsShown, current.Kind, current.Trap, current.PlacementId,
                current.ElapsedSeconds, current.TotalSeconds, in result);
            Action<int, TrapWorkResult> handlers = Completed;
            if (handlers == null)
            {
                return;
            }
            foreach (Delegate handler in handlers.GetInvocationList())
            {
                try
                {
                    ((Action<int, TrapWorkResult>)handler)(sceneHandle, result);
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
            Works.Remove(sceneHandle);
            Publishers.Remove(sceneHandle);
        }

        // 테스트·검증 리셋.
        public static void ClearAll()
        {
            Works.Clear();
            Publishers.Clear();
        }

        public static void ClearSubscribers()
        {
            Completed = null;
            SubscriberFailed = null;
        }
    }
}
