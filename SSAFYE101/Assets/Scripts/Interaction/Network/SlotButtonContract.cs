using System;

namespace GetOut.Interaction.Network
{
    // 숫자키 비트 착륙 감지 — 계약 v1.2(PlayerInputButton에 Slot1 = 6 … Slot4 = 9 append) 전에는 그 비트를 읽지 않는다.
    //
    // NetworkButtons는 32비트 묶음이고 enum 값은 비트의 "자리 번호"다. 값(6)만 보고 읽으면 Network가 6번을 다른 버튼
    // (앉기 등)으로 먼저 append했을 때 그 키가 조용히 손을 1번으로 바꾼다 — 컴파일도 되고 경고도 없다. 그래서 자리의
    // **이름**이 "Slot1"…"Slot4"일 때만 그 비트를 켠다. 요청대로 append되면 코드 수정 없이 켜지고, 다른 뜻이면 꺼진 채 남는다.
    // 순수 계산(System.Enum만)이라 EditMode로 고정한다 — 릴레이(InteractionInputRelay)가 도메인 로드 때 한 번 부른다.
    public static class SlotButtonContract
    {
        public const string NamePrefix = "Slot";
        private const int ButtonBits = 32;

        // 반환값의 비트 i(0부터)가 켜져 있으면 buttonEnum의 (firstBit + i)번 자리 이름이 "Slot{i+1}"이라는 뜻이다.
        // 이름이 다르거나(다른 버튼이 그 자리를 씀) 그 값이 없으면(아직 append 전) 꺼진다.
        public static int DetectMask(Type buttonEnum, int firstBit, int count)
        {
            if (buttonEnum == null)
            {
                throw new ArgumentNullException(nameof(buttonEnum));
            }
            if (!buttonEnum.IsEnum)
            {
                throw new ArgumentException("버튼 자리 번호는 enum 형식이어야 한다.", nameof(buttonEnum));
            }
            if (firstBit < 0 || count < 0 || firstBit + count > ButtonBits)
            {
                throw new ArgumentOutOfRangeException(nameof(count), "NetworkButtons는 32비트다 — 자리 번호가 그 밖이다.");
            }
            int mask = 0;
            for (int i = 0; i < count; i++)
            {
                // 밑 형식(int·byte…)이 무엇이든 그 enum의 값으로 바꿔 이름을 읽는다 — int를 그대로 넘기면 byte 기반 enum이 던진다.
                string name = Enum.GetName(buttonEnum, Enum.ToObject(buttonEnum, firstBit + i));
                if (name == NamePrefix + (i + 1))
                {
                    mask |= 1 << i;
                }
            }
            return mask;
        }

        // 마스크의 index번째 칸(Slot{index+1})이 착륙했는가.
        public static bool IsLanded(int mask, int index) => (mask & (1 << index)) != 0;
    }
}
