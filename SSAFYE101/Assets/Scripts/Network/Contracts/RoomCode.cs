using System.Text;

namespace GetOut.Network
{
    /// <summary>
    /// 방 코드의 형식 규칙과 정규화를 한곳에 모은다.
    /// UI와 Network가 같은 코드를 사용해 검증 결과가 갈리지 않게 하는 것이 목적이다.
    /// UI는 입력 즉시 피드백용으로, Network는 최종 안전망으로 같은 함수를 호출한다.
    /// 사양은 UI-Network 데이터 계약을 따른다.
    /// </summary>
    public static class RoomCode
    {
        /// <summary>방 코드 길이. 정규화 후 정확히 이 길이여야 한다.</summary>
        public const int Length = 6;

        /// <summary>
        /// 사용 가능한 문자 29개.
        /// 화면과 구두 전달에서 혼동되는 0 O 1 I 를 빼고, 모음 A E I O U 도 뺐다.
        /// 모음 제외는 우연히 단어가 만들어지는 것을 막기 위한 것으로 해외 출시를 고려한 결정이다.
        /// </summary>
        public const string Alphabet = "BCDFGHJKLMNPQRSTVWXYZ23456789";

        /// <summary>
        /// 정규화 전 입력의 허용 길이 상한. 이 길이를 넘으면 내용과 무관하게 거절한다.
        /// Network는 신뢰 경계이므로 변조된 클라이언트가 거대한 문자열을 보내는 경우를 막는다.
        /// 공백과 하이픈을 넉넉히 감안한 값이며, UI-Network 데이터 계약에 명시된 동작이다.
        /// </summary>
        public const int MaxRawLength = 64;

        /// <summary>
        /// 입력을 정규화하고 형식을 검사한다.
        /// 순서는 공백·ASCII 하이픈 제거 → 대문자 변환 → 길이·허용 문자 검사다.
        /// 공백과 하이픈 외의 문자는 제거하지 않는다.
        /// 제거하면 "K7XM29!!!" 같은 입력이 정상 코드로 통과해버리기 때문이다.
        /// </summary>
        /// <param name="raw">사용자 입력. null을 허용한다.</param>
        /// <param name="normalized">성공하면 정규화된 코드, 실패하면 빈 문자열.</param>
        /// <returns>형식이 올바르면 true.</returns>
        public static bool TryNormalize(string raw, out string normalized)
        {
            normalized = string.Empty;

            if (string.IsNullOrEmpty(raw)) { return false; }
            if (raw.Length > MaxRawLength) { return false; }

            var builder = new StringBuilder(raw.Length);

            foreach (var c in raw)
            {
                if (char.IsWhiteSpace(c)) { continue; }
                if (c == '-') { continue; }

                // 문화권에 따라 대문자 변환 결과가 달라지지 않도록 Invariant를 사용한다.
                builder.Append(char.ToUpperInvariant(c));
            }

            if (builder.Length != Length) { return false; }

            for (var i = 0; i < builder.Length; i++)
            {
                if (Alphabet.IndexOf(builder[i]) < 0) { return false; }
            }

            normalized = builder.ToString();
            return true;
        }
    }
}
