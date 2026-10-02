using System.Text;

namespace GetOut.Network
{
    /// <summary>
    /// <b>표시 이름을 접속 토큰(<c>StartGameArgs.ConnectionToken</c>)에 싣고 꺼낸다.</b>
    ///
    /// <para>
    /// <b>왜 접속 토큰인가.</b> 이름은 <b>접속하는 순간</b> Host 에게 있어야 한다 —
    /// Host 가 명부에 넣는 시점(<c>OnPlayerJoined</c>)이 그때고, 그 뒤에 RPC 로 받으면
    /// 그 사이에 명부가 한 번 대체 이름으로 공표된다. Fusion 이 접속에 같이 실어 주는
    /// 통로가 이것 하나다.
    /// </para>
    ///
    /// <para>
    /// ★ <b>보내는 쪽과 받는 쪽이 같은 규칙을 써야 한다.</b> 그래서 한 타입에 둘을 둔다.
    /// 양쪽이 각자 자르면 길이 규칙이 갈려서, 보낸 이름과 명부에 오른 이름이 달라진다.
    /// </para>
    ///
    /// <para>
    /// ★★ <b>받는 쪽이 신뢰 경계다.</b> 토큰은 상대가 만든 바이트 배열이라
    /// <b>우리 클라이언트가 보냈다는 보장이 없다.</b> 고친 클라이언트는 길이도 내용도
    /// 마음대로 넣을 수 있다. 그래서 <see cref="Decode"/> 는 보내는 쪽을 믿지 않고
    /// <b>상한을 다시 보고 길이를 다시 자른다.</b>
    /// </para>
    /// </summary>
    public static class DisplayNameToken
    {
        /// <summary>
        /// 받아 주는 토큰의 최대 바이트 수.
        ///
        /// <para>
        /// <b>왜 이 수인가.</b> UTF-8 은 코드포인트 하나에 최대 4바이트를 쓴다. 전선 상한이
        /// <see cref="DisplayNameRules.MaxCodePoints"/> 이므로, <b>규칙을 지킨 이름은
        /// 아무리 커도 이 수를 넘지 않는다.</b> 넘는 토큰은 우리 규칙으로 만든 것이 아니다.
        /// </para>
        ///
        /// <para>
        /// ★ <b>Fusion 문서에 접속 토큰의 상한이 적혀 있지 않다.</b> 그래서 「Fusion 이
        /// 허용하는 최대」가 아니라 <b>우리가 보내는 최대</b>를 우리가 정해 둔다 —
        /// 상한을 모르는 통로에 길이를 안 보고 실으면, 언젠가 터질 때 그 원인을
        /// 접속 실패로만 보게 된다.
        /// </para>
        /// </summary>
        public const int MaxBytes = 4 * DisplayNameRules.MaxCodePoints;

        /// <summary>
        /// ★ 깨진 바이트를 <b>거부하는</b> 해석기. <c>Encoding.UTF8</c> 은 깨진 바이트를
        /// 말없이 U+FFFD 로 바꿔 넣으므로, 그것을 쓰면 「못 읽는 토큰」이 <b>물음표가
        /// 섞인 이름</b>으로 둔갑해 명부에 오른다. 못 읽으면 못 읽었다고 해야
        /// 부르는 쪽이 대체 이름으로 떨어질 수 있다.
        /// </summary>
        private static readonly UTF8Encoding StrictUtf8 =
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

        /// <summary>
        /// 이름을 토큰으로 만든다. <b>실을 것이 없으면 <c>null</c></b> —
        /// <c>StartGameArgs.ConnectionToken</c> 의 기본값이 <c>null</c>(빈 토큰)이라
        /// 빈 배열 대신 그것으로 맞춘다.
        ///
        /// <para>
        /// <b>보내기 전에 자른다.</b> Host 가 다시 자르므로 여기서 안 잘라도 명부는 맞지만,
        /// <b>상한을 모르는 통로에 필요 이상을 싣지 않는다.</b>
        /// </para>
        /// </summary>
        public static byte[] Encode(string rawName)
        {
            string cut = DisplayNameRules.Cut(rawName);

            if (cut.Length == 0) { return null; }

            return StrictUtf8.GetBytes(cut);
        }

        /// <summary>
        /// 토큰에서 이름을 꺼낸다. <b>못 쓰면 빈 문자열이다</b> —
        /// 토큰이 없는 경우(<c>null</c>)와 못 읽는 경우를 가르지 않는다.
        /// 부르는 쪽이 할 일이 「대체 이름을 쓴다」로 같기 때문이다.
        ///
        /// <para>
        /// ★ <b>자르는 것이 여기서도 필요하다.</b> 128바이트짜리 ASCII 토큰은
        /// 코드포인트가 128개다 — 상한을 지킨 토큰이어도 전선 상한은 넘는다.
        /// </para>
        /// </summary>
        public static string Decode(byte[] token)
        {
            if (token == null || token.Length == 0) { return string.Empty; }

            // ★ 길이를 먼저 본다. 해석한 뒤에 자르면 상대가 보낸 만큼 먼저 할당하게 된다.
            if (token.Length > MaxBytes) { return string.Empty; }

            try
            {
                return DisplayNameRules.Cut(StrictUtf8.GetString(token));
            }
            catch (DecoderFallbackException)
            {
                // UTF-8 이 아니다. 우리 클라이언트가 보낸 것이 아니므로 없는 것으로 친다.
                return string.Empty;
            }
        }
    }
}
