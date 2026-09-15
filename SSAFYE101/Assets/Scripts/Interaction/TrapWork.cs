namespace GetOut.Interaction
{
    // 내 배우가 지금 하고 있는 함정 작업 — 설치(좌클릭 확정 뒤 2초) 또는 회수(E 홀드 1초).
    public enum TrapWorkKind : byte
    {
        None = 0,
        Placing,
        Retrieving,
    }

    // 함정 작업이 어떻게 끝났나. Host 가 정한다.
    public enum TrapWorkOutcome : byte
    {
        Completed = 0, // 설치 = 장부 등록·수량 소모·실물 스폰 성공 / 회수 = 장부 삭제·수량 복귀·실물 제거 성공
        Canceled,      // 시작은 됐는데 끊겼다(우클릭·손 바꿈·거리 이탈·피격·자격 상실) — 사유 CancelReason
        Denied,        // 시작조차 안 됐다(자리 없음·거리·다른 함정 근접…) — 사유 DenyReason
    }

    // 함정 작업 하나의 결과. 같은 종류의 작업이 연달아 끝나도 Sequence 로 한 번씩 구분한다 —
    // "한 틱에 끝나서 폴링이 놓친다"를 막으려고 이벤트로도 보내고 LastResult 로도 남긴다(TrapWorkFeed).
    public readonly struct TrapWorkResult
    {
        public readonly int Sequence;            // 내 배우 기준 단조 증가(1부터). 0 = 결과 없음
        public readonly TrapWorkKind Kind;
        public readonly TrapKind Trap;
        public readonly int PlacementId;         // 회수 = 대상 실물 / 설치 완료 = 새 실물 / 그 밖엔 0
        public readonly TrapWorkOutcome Outcome;
        public readonly HoldDenyReason DenyReason;     // Outcome == Denied 일 때
        public readonly HoldCancelReason CancelReason; // Outcome == Canceled 일 때

        public TrapWorkResult(int sequence, TrapWorkKind kind, TrapKind trap, int placementId, TrapWorkOutcome outcome,
            HoldDenyReason denyReason, HoldCancelReason cancelReason)
        {
            Sequence = sequence;
            Kind = kind;
            Trap = trap;
            PlacementId = placementId;
            Outcome = outcome;
            DenyReason = denyReason;
            CancelReason = cancelReason;
        }

        public bool HasValue => Sequence > 0;

        public static TrapWorkResult None => default;
    }

    // 진행 중인 함정 작업의 최신값 — UI 의 원형 게이지가 읽는다. 값은 Host 가 복제한 경과(권위)에서 나온다.
    // UI 가 2초/1초 타이머를 따로 돌려 완료를 확정하지 않는다 — 완료는 결과(TrapWorkResult)로만 온다.
    public readonly struct TrapWork
    {
        public readonly bool IsShown;          // 내 아바타가 있고 함정 자격이 있는 역할(집주인)일 때만
        public readonly TrapWorkKind Kind;     // None = 지금 진행 중인 작업 없음(게이지 숨김)
        public readonly TrapKind Trap;         // 설치 중인 종류 / 회수 대상의 종류
        public readonly int PlacementId;       // 회수 대상 실물(설치 중엔 0)
        public readonly float ElapsedSeconds;  // Host 가 복제한 경과
        public readonly float TotalSeconds;    // 설정의 설치/회수 홀드 시간
        public readonly TrapWorkResult LastResult; // 가장 최근 결과(늦게 구독한 UI 가 마지막 결과를 읽는 자리)

        public float Progress01 => TotalSeconds > 0f ? (ElapsedSeconds < 0f ? 0f : ElapsedSeconds > TotalSeconds ? 1f : ElapsedSeconds / TotalSeconds) : 0f;
        public bool IsWorking => Kind != TrapWorkKind.None;

        public TrapWork(bool isShown, TrapWorkKind kind, TrapKind trap, int placementId, float elapsedSeconds, float totalSeconds,
            in TrapWorkResult lastResult)
        {
            IsShown = isShown;
            Kind = kind;
            Trap = trap;
            PlacementId = placementId;
            ElapsedSeconds = elapsedSeconds;
            TotalSeconds = totalSeconds;
            LastResult = lastResult;
        }

        public static TrapWork Hidden => default;
    }
}
