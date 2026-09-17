namespace GetOut.Interaction
{
    // 내 배우가 지금 붙들고 있는 홀드 하나 — UI 의 원형 게이지가 읽는다.
    //
    // <b>왜 함정 것(TrapWork)과 따로 두나.</b> 함정은 설치(좌클릭 확정 뒤 2초)와 회수(E 홀드 1초)라는
    // 두 작업이 있고 종류(TrapKind)·설치 식별값까지 실어야 해서 어휘가 함정에 묶여 있다. 여기는
    // 「E 를 누르고 있는 동안 차오르는 것」 하나만 답한다 — 금고 진입·하수구 탈출·자동차 출발·
    // 케이블타이 속박·가위 구조, 그리고 함정 회수까지 같은 모양으로.
    //
    // 함정 회수는 <b>양쪽에 다 나온다</b>. 겹쳐 보이는 것이 아니라 질문이 다르다 — TrapWork 는
    // "무슨 함정을 어떻게 하고 있나"이고 여기는 "홀드 게이지를 얼마나 채웠나"다. UI 가 공통 게이지
    // 하나로 그리기로 하면 이쪽만 읽으면 되고, 함정 전용 표시를 따로 그리면 그쪽을 읽으면 된다.
    //
    // 값은 전부 Host 가 복제한 것이다. UI 가 초 단위 타이머를 따로 돌려 완료를 확정하지 않는다 —
    // 그러면 지연이 낀 피어에서 게이지가 먼저 차고 판정이 나중에 온다.
    public readonly struct InteractionHold
    {
        public readonly bool IsShown;              // 내 아바타(입력 권한자)에서만 참

        // 무엇을 붙들고 있나. None = 지금 붙들고 있는 것이 없다(게이지 숨김).
        public readonly InteractableKind Target;

        // 대상의 식별값 — 회수할 함정이면 PlacementId, 그 밖엔 어댑터가 답하는 값(기본 0).
        // AimState.InteractableId 와 같은 어휘다(IHostInteractable.InteractableId).
        public readonly int TargetId;

        public readonly float ElapsedSeconds;      // Host 가 복제한 경과
        public readonly float TotalSeconds;        // 이 홀드의 총 시간(규칙이 정한 값, 시작 시점에 복제됨)

        // 지금 차오르는 이 시도의 번호 — 결과가 같은 번호로 온다(421). 붙들고 있지 않으면 0.
        public readonly int AttemptId;

        // 가장 최근 결과. <b>늦게 구독한 UI 가 마지막 결과를 읽는 자리</b>다 — 완료가 한 틱에 끝나
        // 진행 중을 한 프레임도 못 본 경우에도 여기에는 남아 있다. 이미 본 결과인지는 AttemptId 로 가른다.
        public readonly InteractionHoldResult LastResult;

        public InteractionHold(bool isShown, InteractableKind target, int targetId,
            float elapsedSeconds, float totalSeconds)
            : this(isShown, target, targetId, elapsedSeconds, totalSeconds, 0, InteractionHoldResult.None)
        {
        }

        public InteractionHold(bool isShown, InteractableKind target, int targetId,
            float elapsedSeconds, float totalSeconds, int attemptId, in InteractionHoldResult lastResult)
        {
            IsShown = isShown;
            Target = target;
            TargetId = targetId;
            ElapsedSeconds = elapsedSeconds;
            TotalSeconds = totalSeconds;
            AttemptId = attemptId;
            LastResult = lastResult;
        }

        // 0~1. 총 시간이 0 이면(아직 시작 전) 0 이다 — 나누지 않는다.
        public float Progress01 => TotalSeconds > 0f
            ? (ElapsedSeconds < 0f ? 0f : ElapsedSeconds > TotalSeconds ? 1f : ElapsedSeconds / TotalSeconds)
            : 0f;

        // 붙들고 있는 것이 있나 — 게이지를 그릴지 가르는 한 줄.
        public bool IsHolding => IsShown && Target != InteractableKind.None;

        public static InteractionHold Hidden => default;
    }
}
