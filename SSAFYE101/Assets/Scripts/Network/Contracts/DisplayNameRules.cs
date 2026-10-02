using System.Text;

namespace GetOut.Network
{
    /// <summary>
    /// <b>표시 이름을 전선에 올릴 수 있는 꼴로 만든다.</b> 하는 일은 셋이다 —
    /// <b>제어문자를 버리고, 짝 없는 서로게이트를 버리고, 길이로 자른다.</b>
    ///
    /// <para>
    /// ★ <b>무엇을 여기서 하고 무엇을 안 하나.</b> 이름을 다듬는 일이 다섯인데,
    /// <b>소비자마다 누가 하는지가 다르다.</b> 로비 명부(<c>LobbyPlayerInfo</c>)를
    /// 그리는 경로를 기준으로 세면 이렇다.
    /// <list type="table">
    /// <item><term>리치텍스트 태그</term><description>UI 가 막는다 —
    /// <c>LobbyUiViewFactory</c> 가 이름 라벨에 <c>richText = false</c> 를 건다</description></item>
    /// <item><term>칸 넘침</term><description>UI 가 줄인다 —
    /// 같은 자리의 <c>TextOverflowModes.Ellipsis</c></description></item>
    /// <item><term>빈 이름</term><description>부르는 쪽이 대체한다 —
    /// <c>NetworkServices.ResolveDisplayName</c> 이 대체 이름으로 떨어진다</description></item>
    /// <item><term>★ 제어문자</term><description><b>여기서 버린다</b></description></item>
    /// <item><term>★ 짝 없는 서로게이트</term><description><b>여기서 버린다</b> —
    /// 안 버리면 <c>DisplayNameToken.Encode</c> 가 던진다</description></item>
    /// </list>
    /// </para>
    ///
    /// <para>
    /// ★★ <b>제어문자를 여기로 가져온 이유.</b> 처음에는 「<c>ThiefHudView.Clean</c> 이
    /// 이미 버린다」고 보고 뺐는데, <b>그것은 본게임 도둑 HUD 가 쓰는
    /// <c>ThiefHudSnapshot</c> 의 이름이다.</b> 로비 명부를 그리는 경로
    /// (<c>LobbyUiController</c> → <c>LobbyPlayerInfo.DisplayName</c>)는 그곳을 지나지 않는다.
    /// <b>중복이 아니라 빈칸이었다.</b>
    /// </para>
    ///
    /// <para>
    /// 그리고 이 값은 <b>접속 토큰에서 온다</b> — 고친 클라이언트가 임의로 넣을 수 있고,
    /// Host 가 그것을 전 피어 화면으로 복제한다. <b>신뢰 경계를 지나는 값은 경계에서 다듬는다.</b>
    /// </para>
    ///
    /// <para>
    /// <b>서식 문자(U+200B·U+202E 같은 것)는 버리지 않는다.</b> 같이 버리면
    /// <c>U+200D</c>(ZWJ)가 함께 사라져 <b>가족 이모지 같은 연결 문자가 쪼개진다.</b>
    /// 로비 이름 라벨은 <c>NoWrap</c> 에 고정 칸이라 서식 문자로 배치를 흔들 수 없다 —
    /// 값에 비해 비용이 크다고 봤다.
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
        /// 앞뒤 공백을 떼고, 제어문자와 짝 없는 서로게이트를 버리고,
        /// <see cref="MaxCodePoints"/> 개까지만 남긴다.
        ///
        /// <para>
        /// ★ <b>세는 것은 남긴 글자다.</b> 버린 제어문자는 상한에 들어가지 않는다 —
        /// 세고 나서 버리면 제어문자를 섞은 만큼 이름이 짧아진다.
        /// </para>
        ///
        /// <para>
        /// <b>비어 있으면 빈 문자열을 돌려준다. 대체 이름을 만들지 않는다</b> —
        /// 무엇으로 대체할지는 부르는 쪽이 안다(호스트는 임시 이름을, 화면은 자기 문구를 쓴다).
        /// 여기서 정하면 그 선택이 두 곳으로 갈린다.
        /// <b>제어문자만 있던 이름도 이 갈래로 떨어진다.</b>
        /// </para>
        /// </summary>
        public static string Cut(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) { return string.Empty; }

            string trimmed = raw.Trim();

            // 코드포인트를 센다. char 가 아니다 — 위 주석의 서로게이트 쌍 때문이다.
            var kept = new StringBuilder(trimmed.Length);
            int taken = 0;
            int index = 0;

            while (index < trimmed.Length && taken < MaxCodePoints)
            {
                char current = trimmed[index];

                // 쌍이면 둘을 한 번에 넘긴다. 쌍의 앞글자만 남기고 끊는 일이 없어야 한다.
                //
                // ★ 쌍은 제어문자 검사를 거치지 않는다. 제어문자는 전부 기본 다국어 평면에
                //   있어 쌍으로 들어올 수 없고, 서로게이트 하나만 떼어 IsControl 에 물으면
                //   언제나 거짓이라 검사가 하는 일이 없다.
                bool isPair = char.IsHighSurrogate(current)
                    && index + 1 < trimmed.Length
                    && char.IsLowSurrogate(trimmed[index + 1]);

                if (isPair)
                {
                    kept.Append(current).Append(trimmed[index + 1]);
                    index += 2;
                    taken++;
                    continue;
                }

                index++;

                // 버린 글자는 세지 않는다. 남긴 것만 상한을 먹는다.
                if (char.IsControl(current)) { continue; }

                // ★★ 여기까지 온 서로게이트는 짝이 없는 것이다 — 위 분기가 쌍을 전부
                //   가져갔으므로. 그 반쪽을 버린다.
                //
                //   ★ 바로 위 줄의 IsControl 로는 안 걸린다. 서로게이트의 유니코드 범주는
                //   Surrogate 지 Control 이 아니다. 위 주석이 「물으면 언제나 거짓」이라
                //   적어 둔 그 사실이, 쌍 분기에서는 「검사가 필요 없다」는 뜻이고
                //   여기서는 ★ 「검사가 안 먹는다」는 뜻이다. 같은 사실의 결과가 반대다.
                //
                //   ★★ 안 버리면 무슨 일이 나나 (2026-10-02 !708 리뷰에서 나왔다).
                //   DisplayNameToken.Encode 가 throwOnInvalidBytes: true 인 UTF8Encoding
                //   으로 구워서 EncoderFallbackException 을 던지고, 그 예외가
                //   FusionSessionBackend.StartAsync 의 try 밖에서 나가
                //   SessionCoordinator 의 catch 에 잡혀 「네트워크 오류」가 된다.
                //   ★ try 를 넓히지 않고 여기서 막는 이유는 Encode 가 언제나 Cut 을
                //   먼저 부르기 때문이다 — 뿌리를 막으면 그 예외가 생길 수 없다.
                //
                //   그리고 LobbyPlayerInfo.DisplayName 의 「글자가 성하다」가
                //   이것 없이는 거짓이다. 계약을 참으로 만드는 줄이다.
                if (char.IsSurrogate(current)) { continue; }

                kept.Append(current);
                taken++;
            }

            // ★ 한 번 더 뗀다. 제어문자가 공백을 막고 있었을 수 있다 —
            //   "\u0001  집주인" 은 앞의 제어문자 때문에 처음 Trim 이 공백에 닿지 못한다.
            return kept.ToString().Trim();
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
