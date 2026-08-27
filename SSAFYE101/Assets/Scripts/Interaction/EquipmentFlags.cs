using System;

namespace GetOut.Interaction
{
    // 판정 시점의 장비 보유 여부. 인벤토리(슬롯·개수·자동 교환)는 별도 층의 일이고,
    // 규칙이 묻는 질문은 "이 장비를 쓸 수 있는가"뿐이라 보유 비트만 주입받는다.
    // 개수가 판정에 쓰이지 않는 이유: 가위는 무소모, 빠루·락픽의 소모 처리는
    // 완료 확정 시 인벤토리에 통보할 일이지 규칙이 셀 일이 아니다.
    [Flags]
    public enum EquipmentFlags
    {
        None = 0,
        Scissors = 1 << 0, // 가위 — 케이블타이 구조 (무소모)
        Crowbar = 1 << 1,  // 빠루 — 금고 단계 생략 (소모)
        Lockpick = 1 << 2, // 락픽 — 금고 단계 생략 (소모)
    }
}
