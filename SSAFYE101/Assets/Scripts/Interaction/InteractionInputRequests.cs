using System;

namespace GetOut.Interaction
{
    // UI가 Interaction에 입력을 보내는 통로 — 읽는 쪽(AimStateFeed·TrapPreviewFeed·InteractionDenialFeed)의
    // 반대 방향이다.
    //
    // <b>왜 정적 이벤트인가.</b> UI는 아바타를 잡지 않는다(Core의 LocalAvatarCamera도 준비 여부만 알린다).
    // 그래서 Player가 쓰는 방식(Core 인터페이스 + GetComponent, IInteractionStateQuery)을 UI에는 쓸 수 없다 —
    // 잡을 대상이 없다. 정적으로 두면 UI는 이 어셈블리만 참조하면 되고, 인자 타입(TrapKind)도 여기 있어
    // Core용 어휘를 따로 만들 필요가 없다.
    //
    // <b>왜 비트가 아닌가.</b> 손 전환(숫자키)은 매 틱 입력 비트로 가지만, 함정 종류와 금고 추측은 비트에
    // 담기지 않는다 — 비트는 "누르고 있다"만 담는다. 그래서 이 둘은 앞으로도 RPC로 간다(임시가 아니다).
    //
    // 씬 핸들이 첫 인자인 이유는 다른 표면과 같다 — 멀티 피어 에디터 검증에서 피어가 섞이지 않게.
    // 구독은 입력 권한자 피어의 릴레이가 하고, 자기 씬이 아니면 무시한다.
    //
    // 구독자가 없으면 요청은 조용히 버려진다 — 아바타가 아직 안 섰거나 이미 내려간 때다. UI가 눌렀는데
    // 아무 일이 없는 것이 정상인 구간이라 예외로 만들지 않는다.
    public static class InteractionInputRequests
    {
        // 함정 휠에서 종류를 고르고 뗀 순간. 보유하지 않은 종류면 Host가 거른다.
        public static event Action<int, TrapKind> HoldTrapRequested;

        // 금고 1단계 숫자야구 입력(UI 키패드). 형식 불량은 Host가 통지 없이 버린다.
        public static event Action<int, string> SafeDialGuessRequested;

        // 금고 조작 이탈 — UI의 Esc·닫기 버튼. 우클릭(AltFire 비트)과 <b>같은 곳</b>으로 들어가므로
        // 권한 해제 경로가 하나로 유지된다. 버튼 클릭은 비트로 표현할 수 없어 이 통로가 필요하다.
        //
        // 2·3단계 스페이스바는 여기 없다(의도). 그쪽은 <b>누른 틱이 곧 판정 기준</b>이라(SafeLockBar가
        // 그 틱의 바 위치로 맞았는지 본다) RPC로 보내면 "도착한 틱"이 되어 지연·지터가 판정에 섞인다.
        // 핑이 높을수록 정확히 쳐도 빗나가는 종류의 손해라, 그 입력만은 입력 비트로 남긴다.
        public static event Action<int> ReleaseSafeOperationRequested;

        public static void RequestHoldTrap(int sceneHandle, TrapKind kind)
        {
            HoldTrapRequested?.Invoke(sceneHandle, kind);
        }

        public static void RequestSafeDialGuess(int sceneHandle, string guess)
        {
            SafeDialGuessRequested?.Invoke(sceneHandle, guess);
        }

        public static void RequestReleaseSafeOperation(int sceneHandle)
        {
            ReleaseSafeOperationRequested?.Invoke(sceneHandle);
        }

        // 테스트·씬 전환용. 정적 이벤트라 구독이 새면 다음 판까지 살아남는다.
        public static void ClearSubscribers()
        {
            HoldTrapRequested = null;
            SafeDialGuessRequested = null;
            ReleaseSafeOperationRequested = null;
        }
    }
}
