using System.Text;

namespace GetOut.Network
{
    /// <summary>
    /// <b>표시 이름을 전선에 실을 수 있는 길이로 자른다.</b> 이것 하나만 한다.
    ///
    /// <para>
    /// ★ <b>왜 길이만인가.</b> 이름을 다듬는 일은 네 가지인데 셋은 이미 UI 가 하고 있다 —
    /// 리치텍스트 태그는 이름을 그리는 라벨마다 <c>richText = false</c> 로 막고,
    /// 제어문자와 빈 이름은 <c>ThiefHudView.Clean</c> 이 버리고 대체하며, 칸 넘침은
    /// <c>TextOverflowModes.Ellipsis</c> 가 줄인다. 그쪽은 단언까지 있다
    /// (<c>SpectatorHudCheck</c> 의 「닉네임 태그 미해석·제어문자 제거」).
    /// <b>여기서 또 하면 두 곳이 같은 일을 하고, 둘이 어긋나면 어느 쪽이 맞는지 모르게 된다.</b>
    /// </para>
    ///
    /// <para>
    /// 길이만 이쪽인 이유는 <b>전선이 강제하기 때문</b>이다. 복제에 쓰는
    /// <c>NetworkString&lt;_32&gt;</c> 는 고정 길이 UTF-32 라 <b>32 코드포인트가 상한</b>이고,
    /// 넘치면 Fusion 이 말없이 자른다. <b>어디서 자를지를 우리가 정하지 못한다.</b>
    /// 그래서 전선에 올리기 전에 우리가 먼저 자른다.
    /// 화면 사정(칸 너비)으로 줄이는 것과는 다른 문제다 — 그쪽은 UI 몫으로 남는다.
    /// </para>
    ///
    /// <para>
    /// ★ <b>C# 문자열은 UTF-16 이라 그냥 32 글자를 세면 안 된다.</b> 이모지 같은 보조 평면
    /// 문자는 <c>char</c> 둘(서로게이트 쌍)로 들어 있어서, 32번째에서 끊으면
    /// <b>쌍이 갈려 깨진 글자가 남는다.</b> 그래서 쌍을 하나로 세고 쌍 가운데서 끊지 않는다.
    /// </para>
    /// </summary>
    public static class DisplayNameRules
    {
        /// <summary>
        /// 전선에 실을 수 있는 최대 코드포인트 수. <c>NetworkString&lt;_32&gt;</c> 와 같은 수다.
        /// <b>한쪽만 바꾸면 조용히 잘린다</b> — 바꿀 때는 <c>LobbyPlayerNetState</c> 의
        /// 선언도 같이 본다.
        /// </summary>
        public const int MaxCodePoints = 32;

        /// <summary>
        /// 앞뒤 공백을 떼고 <see cref="MaxCodePoints"/> 개까지만 남긴다.
        ///
        /// <para>
        /// <b>비어 있으면 빈 문자열을 돌려준다. 대체 이름을 만들지 않는다</b> —
        /// 무엇으로 대체할지는 부르는 쪽이 안다(호스트는 임시 이름을, 화면은 자기 문구를 쓴다).
        /// 여기서 정하면 그 선택이 두 곳으로 갈린다.
        /// </para>
        /// </summary>
        public static string Cut(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) { return string.Empty; }

            string trimmed = raw.Trim();

            // 코드포인트를 센다. char 가 아니다 — 위 주석의 서로게이트 쌍 때문이다.
            int taken = 0;
            int index = 0;

            while (index < trimmed.Length && taken < MaxCodePoints)
            {
                // 쌍이면 둘을 한 번에 넘긴다. 쌍의 앞글자만 남기고 끊는 일이 없어야 한다.
                bool isPair = char.IsHighSurrogate(trimmed[index])
                    && index + 1 < trimmed.Length
                    && char.IsLowSurrogate(trimmed[index + 1]);

                index += isPair ? 2 : 1;
                taken++;
            }

            return index >= trimmed.Length ? trimmed : trimmed.Substring(0, index);
        }

        /// <summary>
        /// <see cref="Cut"/> 한 값이 UTF-8 로 몇 바이트인가. <b>전선에 실을 양을 세는 용도다.</b>
        /// 접속 토큰에 이름을 담는 쪽이 「너무 크지 않은가」를 로그로 남길 때 쓴다 —
        /// Fusion 문서에 토큰 상한이 적혀 있지 않아, 우리가 보내는 양을 대신 기록한다.
        /// </summary>
        public static int Utf8ByteCount(string value)
            => string.IsNullOrEmpty(value) ? 0 : Encoding.UTF8.GetByteCount(value);
    }
}
