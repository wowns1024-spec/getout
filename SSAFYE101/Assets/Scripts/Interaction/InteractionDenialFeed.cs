using System;

namespace GetOut.Interaction
{
    // 로컬 플레이어에게 도착한 거부·취소 통지의 구독 지점. 표시(문구 변환)는 UI 몫이라
    // 여기는 값만 흘린다.
    //
    // 정적인 이유: 로컬 플레이어는 프로세스당 하나이고, UI가 아바타 프리팹의 네트워크
    // 컴포넌트(Fusion 의존)를 직접 잡지 않게 하기 위해서다 — UI는 이 어셈블리만 참조하면
    // 된다. 멀티 피어 에디터 검증에서는 피어들이 한 프로세스라 이 이벤트를 공유한다 —
    // 그 검증에서는 어느 피어 것인지 갈리지 않으니 로그로 본다.
    public static class InteractionDenialFeed
    {
        public static event Action<InteractionDenial> Denied;

        // 구독자가 던졌을 때의 보고 훅. 코어는 UnityEngine을 모르므로 로그는 어댑터가 붙인다.
        public static event Action<Exception> SubscriberFailed;

        // 구독자 하나가 던져도 나머지 구독자와 발행자(Host 틱·RPC 수신)는 계속 간다 —
        // 예외는 여기서 끝난다(UI 구독자 호출을 감싸는 Network 쪽 관례와 같은 이유).
        public static void Publish(in InteractionDenial denial)
        {
            Action<InteractionDenial> handlers = Denied;
            if (handlers == null)
            {
                return;
            }
            foreach (Delegate handler in handlers.GetInvocationList())
            {
                try
                {
                    ((Action<InteractionDenial>)handler)(denial);
                }
                catch (Exception exception)
                {
                    SubscriberFailed?.Invoke(exception);
                }
            }
        }

        // 테스트·씬 전환용 전체 해제. 정적 이벤트라 구독이 새면 다음 판까지 살아남는다.
        public static void ClearSubscribers()
        {
            Denied = null;
            SubscriberFailed = null;
        }
    }
}
