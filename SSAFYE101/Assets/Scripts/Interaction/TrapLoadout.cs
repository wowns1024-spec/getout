using System.Collections.Generic;

namespace GetOut.Interaction
{
    // 함정 휠 한 칸 — 무슨 종류를 몇 개 들었나.
    public readonly struct TrapLoadoutEntry
    {
        public readonly TrapKind Kind;
        public readonly int Count;

        public TrapLoadoutEntry(TrapKind kind, int count)
        {
            Kind = kind;
            Count = count;
        }
    }

    // 함정 휠 한 장 — UI가 휠을 그리는 데 필요한 값을 한 번에 담는다.
    //
    // 다섯 표면과 같은 이유로 순수 어셈블리에 둔다. 여기가 여섯 번째다.
    //
    // <b>보유 수량은 원래 UI가 읽을 길이 없었다.</b> TrapInventory 는 이 어셈블리에 있지만 인스턴스를
    // 장부 컨텍스트(Network 층)가 들고 있고, 그것은 Host 것만 채워진다 — 집주인이 Host 가 아니면
    // 자기 화면이 자기 수량을 몰랐다. 그래서 릴레이가 자기 것만 복제하고 그 값을 여기로 흘린다.
    //
    // <b>고정 칸이 아니라 목록이다.</b> 지금 종류는 셋(레고·바나나·슬라임)이고 늘 수 있다.
    // 수량 0인 종류는 넣지 않는다 — 휠에 빈 칸을 그릴지는 UI가 정할 일이고, 여기는 사실만 낸다.
    public readonly struct TrapLoadout
    {
        private static readonly TrapLoadoutEntry[] NoEntries = new TrapLoadoutEntry[0];

        // 함정을 쓸 수 있는 역할인가. 거짓이면 UI는 휠 자체를 띄우지 않는다 —
        // "맵에서 획득하는 추가 함정은 집주인 전용 장비다"(GAME_RULES)라 도둑에게는 늘 거짓이다.
        // 참인데 Entries 가 비어 있으면 "쓸 수 있지만 지금 가진 게 없다"이다 — 그 둘은 다른 화면이다.
        public readonly bool IsShown;

        public readonly IReadOnlyList<TrapLoadoutEntry> Entries; // 보유한 종류만, 수량과 함께
        public readonly TrapKind Selected;                       // 지금 손에 든 함정(None = 안 들었음)
        public readonly int TotalCount;
        public readonly int MaxCarried;                          // 총 소지 한도

        /// <summary>
        /// 케이블타이 보유 수(로컬 배우). 집주인 HUD 띠의 케이블타이 칸이 읽는 값이다.
        ///
        /// <para>
        /// <b>함정이 아닌데 여기 실리는 이유</b>는 같은 띠에 그려지기 때문이다 — UI 가 함정 수량과
        /// 케이블타이를 한 줄로 보여주는데, 값을 두 피드에서 따로 받으면 한 프레임 어긋난 조합이
        /// 화면에 뜬다. 함정 수량과 같은 곳에서 같은 틱에 나간다.
        /// </para>
        ///
        /// <para>
        /// 원천은 Host 장부(<c>EquipmentInventory.CableTieCount</c>)다. 장비 인벤토리는 Host 것이라
        /// 클라이언트가 자기 보유도 모르므로 여기로 실어 보낸다(함정 수량과 같은 사정).
        /// </para>
        /// </summary>
        public readonly int CableTieCount;

        public TrapLoadout(bool isShown, IReadOnlyList<TrapLoadoutEntry> entries, TrapKind selected,
            int totalCount, int maxCarried, int cableTieCount = 0)
        {
            IsShown = isShown;
            Entries = entries ?? NoEntries;
            Selected = selected;
            TotalCount = totalCount;
            MaxCarried = maxCarried;
            CableTieCount = cableTieCount;
        }

        // 목록을 비워 두지 않는다 — 발행 전에 읽은 UI가 null 을 받으면 안 된다.
        public static TrapLoadout Hidden => new TrapLoadout(false, NoEntries, TrapKind.None, 0, 0);
    }
}
