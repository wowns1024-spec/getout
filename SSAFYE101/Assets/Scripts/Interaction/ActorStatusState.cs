using GetOut.Core;

namespace GetOut.Interaction
{
    // <b>내 배우의</b> 상태 한 장 — UI 의 개인 상태 표시(속박·기절·수면·테이저)가 읽는다.
    //
    // 순수 어셈블리에 두는 이유는 MatchOutcomeFeed 와 같다. 값의 정본은 Player 의 IIncapacitationQuery(Core 계약,
    // 구현은 GetOut.Player)와 속박 어댑터(NetworkRestraintAuthority, Fusion 층)인데 UI 는 둘 다 닿을 수 없다 —
    // "값은 있는데 UI 가 닿을 어셈블리가 없다"(NetworkServices 주석). 그래서 입력 권한자 아바타의 릴레이가 매 프레임
    // 접어 낸다.
    //
    // <b>속박과 테이저를 가르는 값이 IsRestrained 다.</b> 둘 다 IncapacitationKind.Disabled 로 오므로 종류만으로는
    // 못 가른다. 속박은 별도 장부(RestraintLedger)의 사실이라 그대로 싣는다 — UI 가 "무한 지속이면 속박" 같은
    // 추정을 하지 않게.
    public readonly struct ActorStatusState
    {
        // 내 아바타가 서서 값을 읽을 수 있는가. 거짓이면 아래 값은 전부 기본값이다(로비·스폰 전).
        public readonly bool IsReady;

        // 행동 불가 종류. None 이면 정상.
        public readonly IncapacitationKind Kind;

        // 남은 시간을 아는가 — <b>종류를 가리지 않는다</b>(수면·행동 불가·기절 전부).
        //
        // 한때 기절만 왔다. 릴레이가 TryGetKnockoutRemaining 을 읽었는데 그쪽은 이름과 달리
        // 케이블타이 규칙의 판정식이라 기절에만 참을 주기 때문이다 — 그래서 테이저·함정 알약에
        // 숫자가 영영 뜨지 않았다. 표시용 질의(TryGetIncapacitationRemaining)를 따로 내어 고쳤다
        // (2026-09-21). 판정식 쪽은 그대로다.
        public readonly bool HasRemaining;
        public readonly float RemainingSeconds;   // HasRemaining 이 참일 때만. 무한 지속이면 PositiveInfinity.

        // 케이블타이에 묶였는가 — Disabled 와 함께 오면 속박 화면, Disabled 만 오면 테이저(행동 불가) 화면.
        public readonly bool IsRestrained;

        // 무엇에 당했는가 — 알약의 둘째 줄("마취총 피격")이 읽는다(UI 요청 2026-09-17).
        //
        // 종류는 화면을 반만 만든다. 수면이면 무엇에 잤는지가 없고, 행동 불가는 테이저와 함정이
        // 같은 값으로 온다. 원인은 <b>거는 쪽</b>인 우리가 안다(IncapacitationCause 주석).
        //
        // Unknown 이면 UI 는 둘째 줄을 그리지 않는다 — 우리가 걸지 않은 전이(체력 소진 기절)가
        // 그렇다. 지어내지 않는 것이 이 칸의 목적이다.
        public readonly IncapacitationCause Cause;

        // <b>지금 탈출 자동차에 타고 있는가</b>(UI 요청 2026-09-19).
        //
        // 화면이 「공격·장비 불가」를 띄우는 근거가 둘인데(돈보따리 운반·탑승) 탑승 쪽을 읽을 자리가
        // 없었다 — <c>Aboard</c> 는 좌석 장부와 거부 사유에만 있고 피드에 실린 적이 없다.
        // "돈보따리를 든 캐릭터는 … 무기로 공격하거나 일반 장비를 사용할 수 없다. <b>탑승 중에도 같은
        // 이유로</b> 공격과 일반 장비 사용을 막는다"(GAME_RULES 136행)가 그 둘을 한 문장에 묶는다.
        //
        // <b>돈보따리 쪽(MoneyBagStatusState)이 아니라 여기에 싣는다.</b> 이 구조체의 뜻이 「내 배우의
        // 상태 한 장」이고, 기절·수면·속박과 같은 줄에 서는 것이 탑승이다. 한 틱 어긋남 걱정도 없다 —
        // 두 피드를 같은 Render() 에서 잇따라 발행하므로 같은 틱의 값이다.
        //
        // <b>좌석 번호·차량 식별은 싣지 않는다</b>(UI 가 안 쓴다). 판정도 하지 않는다 — 「타고 있다」는
        // 사실만 내고, 무엇을 띄울지는 화면이 정한다.
        public readonly bool IsAboard;

        public ActorStatusState(bool isReady, IncapacitationKind kind, bool hasRemaining, float remainingSeconds,
            bool isRestrained, IncapacitationCause cause = IncapacitationCause.Unknown, bool isAboard = false)
        {
            IsReady = isReady;
            Kind = kind;
            HasRemaining = hasRemaining;
            RemainingSeconds = remainingSeconds;
            IsRestrained = isRestrained;
            Cause = cause;
            IsAboard = isAboard;
        }

        public static ActorStatusState Hidden => default;
    }
}
