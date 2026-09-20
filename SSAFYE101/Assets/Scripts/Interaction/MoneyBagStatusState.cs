namespace GetOut.Interaction
{
    // 돈보따리 한 장 — UI 의 도둑 HUD 돈보따리 슬롯이 읽는다.
    //
    // 순수 어셈블리에 두는 이유는 ActorStatusFeed·MatchOutcomeFeed 와 같다. 값의 정본은 돈보따리
    // 어댑터(Fusion 층)인데 UI 는 그 어셈블리에 닿을 수 없다. 그래서 입력 권한자 아바타의 릴레이가
    // 매 프레임 접어 낸다.
    //
    // <b>싣는 것은 값뿐이다.</b> "돈보따리 보유" 같은 문구도, 번역도 UI 가 만든다 — 번역된 문자열이
    // 네트워크를 타면 언어 전환이 깨진다(원인 칸 -452 와 같은 판단).
    //
    // <b>왜 「없음」이 아니라 「미수신」이 필요한가.</b> UI 쪽 칸이 bool? 이고 그 주석이
    // "null 은 미수신이며 돈보따리 없음으로 추정하지 않는다"이다. 경기 시작 전·아바타 스폰 전
    // 에는 우리가 답을 모르는데, 그때 「안 들었다」로 답하면 UI 가 빈 슬롯을 사실처럼 그린다.
    // IsReady 가 그 갈림이다.
    public readonly struct MoneyBagStatusState
    {
        // 값을 읽을 수 있는가. 거짓이면 아래는 전부 기본값이고, UI 는 「아직 모른다」로 그린다.
        public readonly bool IsReady;

        // 어디 있는가 — 금고 안·바닥·운반 중·반출됨.
        public readonly MoneyBagLocation Location;

        // 내가 나르는 중인가. Location 이 Carried 여도 남이 들었으면 거짓이다.
        public readonly bool IsCarriedByMe;

        // 운반자 배우 번호(0 = 운반자 없음). 누가 들었는지 이름을 붙이는 것은 UI 몫이다 —
        // 명부(닉네임)는 Network 가 갖고 있고 우리는 번호만 안다.
        public readonly int CarrierActorId;

        public MoneyBagStatusState(bool isReady, MoneyBagLocation location, bool isCarriedByMe, int carrierActorId)
        {
            IsReady = isReady;
            Location = location;
            IsCarriedByMe = isCarriedByMe;
            CarrierActorId = carrierActorId;
        }

        // 남이 나르는 중 — 「누군가 들고 있다」와 「내가 들고 있다」는 다른 화면이라 갈라 둔다.
        public bool IsCarriedByOther => Location == MoneyBagLocation.Carried && !IsCarriedByMe;

        public static MoneyBagStatusState Hidden => default;
    }
}
