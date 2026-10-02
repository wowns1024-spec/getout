using System;
using System.Globalization;

namespace GetOut.Network
{
    /// <summary>
    /// <b>Fusion 이 준 실패 문장에서 Photon 오류 코드를 읽는다.</b>
    ///
    /// <para>
    /// ★ <b>왜 문자열을 파냐.</b> <c>StartGameResult</c> 가 주는 것은
    /// <c>ShutdownReason</c> 과 <c>ErrorMessage</c> 둘뿐이고, 숫자 코드를 담은 필드가
    /// 없다. 그런데 <c>ShutdownReason.Error</c> 하나에 서로 다른 사유가 여럿 들어와서
    /// (같은 사람이 같은 방에 두 번 들어오는 것도 그중 하나다) <b>사유 이름만으로는
    /// 못 가른다.</b>
    /// </para>
    ///
    /// <para>
    /// ★★ <b>「포함」이 아니라 「끝」으로 읽는다.</b> 그 문장은 <b>UserID 를 통째로
    /// 품고</b>, UserID 는 <b>클라이언트가 스스로 주장하는 문자열</b>이다
    /// (<see cref="ILocalIdentitySource"/> 의 주석 참조). 그래서 이름에
    /// <c>(ErrorCode: 32746)</c> 을 통째로 넣으면 <b>단순 검색은 속는다.</b>
    /// <b>진짜 코드는 문장 맨 끝에 붙고 UserID 는 앞쪽에 들어간다.</b>
    /// </para>
    ///
    /// <para>
    /// <b>관측한 모양</b> — 2026-10-02 까지의 실측 로그 전부에서 뽑았다.
    /// <code>
    /// Connection Refused
    /// Game closed (ErrorCode: 32764)
    /// Game does not exist (ErrorCode: 32758)
    /// Game full (ErrorCode: 32765)
    /// Join failed: UserId '…' already joined the specified game (JoinMode=0). (ErrorCode: 32746)
    /// Found inactive UserId '…', but not rejoining (JoinMode=0). (ErrorCode: 32749)
    /// A game with the specified id already exist. (ErrorCode: 32766)
    /// </code>
    /// <b>코드가 있는 것은 전부 그 토큰으로 끝났고, 아예 없는 것도 하나 있다.</b>
    /// ★ 맨 끝 32766 은 생성 경로에서 나온 것이고, <c>ShutdownReason</c> 으로 먼저
    /// 갈려 <b>이 함수까지 오지 않는다</b> — 모양의 근거를 더할 뿐 <b>여기를 지나간
    /// 표본은 아니다.</b>
    /// </para>
    ///
    /// <para>
    /// ★ <b>일곱 개는 보장이 아니라 관측이다.</b> 틀릴 수 있는 방향이 둘인데
    /// <b>값이 서로 다르다.</b>
    /// <list type="bullet">
    /// <item><b>못 읽는 쪽 — 안전하다.</b> SDK 가 형식을 바꾸면 <c>false</c> 가 나가고
    /// 부르는 쪽이 기존 사유로 떨어뜨린다. <b>표에 실측 문장을 고정해 두었으니
    /// 그 표가 먼저 깨진다.</b></item>
    /// <item>★★ <b>잘못 읽는 쪽 — 안전하지 않다.</b> 이 함수가 서는 근거는
    /// <b>「진짜 코드는 끝에 붙고 UserID 는 앞쪽에 들어간다」</b> 하나뿐이고,
    /// 그 근거가 <b>표본 일곱</b>이다. <b>클라이언트가 고른 문자열로 끝나는 메시지가
    /// 하나라도 있으면</b>(따옴표 없이) 이름을 <c>x(ErrorCode: 32746)</c> 로 지어
    /// <b>전혀 다른 실패를 이 사유로 보이게 만들 수 있다.</b></item>
    /// </list>
    /// </para>
    ///
    /// <para>
    /// ★ <b>지금은 닿지 않는다</b> — 관측한 문장들은 UserID 를 작은따옴표 안에 넣어
    /// <c>'</c> 로 끝나고, 그래서 아래 ①(닫는 괄호로 끝날 것)에서 걸린다.
    /// <b>하지만 그것도 관측이다.</b> 끝에 식별자가 오는 메시지를 보게 되면
    /// <b>여기를 다시 본다</b> — 그때는 <c>ShutdownReason</c> 과 같이 보거나
    /// 문장 앞머리까지 맞추는 쪽으로 좁혀야 한다.
    /// </para>
    ///
    /// <para>
    /// ★ <b>피해 크기는 작다.</b> 그렇게 속여도 <b>자기 화면의 안내 문구가 바뀔 뿐</b>이고
    /// 권한이나 남의 화면에는 닿지 않는다. 그래서 지금 더 좁히지 않았다.
    /// </para>
    /// </summary>
    internal static class PhotonErrorCode
    {
        /// <summary>코드 앞에 붙는 꼬리표. 뒤의 공백 한 칸까지가 한 덩이다.</summary>
        private const string Marker = "(ErrorCode: ";

        /// <summary>
        /// 문장 <b>맨 끝</b>의 <c>(ErrorCode: N)</c> 에서 N 을 읽는다.
        ///
        /// <para>
        /// <b>읽지 못하면 <c>false</c> 를 내고 <paramref name="code"/> 는 0 이다.</b>
        /// 비었거나, 꼬리표가 없거나, 끝이 아니거나, 숫자가 아니면 전부 이 갈래다 —
        /// <b>부르는 쪽은 그때 기존 사유를 그대로 쓴다.</b>
        /// </para>
        ///
        /// <para>
        /// ★ 끝의 공백은 떼고 본다. 그 밖에는 자르거나 다듬지 않는다.
        /// </para>
        ///
        /// <para>
        /// ★★ <b>처음에 「포함」으로 짰다가 표가 잡았다</b>(2026-10-02). 실측 문장
        /// 다섯과 빈 값·숫자 아님 같은 음성 일곱은 <b>그 판으로도 전부 통과했고</b>,
        /// <b>식별자에 가짜 꼬리표를 심은 둘만 빨개졌다.</b> 그 둘이 이 함수가 있는
        /// 이유다 — <b>가짜를 안 심으면 두 구현이 구분되지 않는다.</b>
        /// </para>
        /// </summary>
        public static bool TryReadTrailing(string message, out int code)
        {
            code = 0;

            if (string.IsNullOrEmpty(message)) { return false; }

            string trimmed = message.TrimEnd();

            // ★★ 세 가지가 같이 「끝」을 강제한다. 하나라도 빼면 식별자 안의
            //   가짜 표식에 걸린다 — 셋 다 아래 표가 지키고 있다.
            //
            //   ① 닫는 괄호로 끝나야 한다
            //      "… (JoinMode=0)" 처럼 다른 괄호로 끝나는 문장을 여기서 거르지는
            //      못하지만, ③ 이 받는다.
            if (trimmed.EndsWith(")", StringComparison.Ordinal) == false) { return false; }

            //   ② 꼬리표는 ★ 뒤에서부터 찾는다. 앞에서 찾으면 가짜가 먼저 걸린다.
            int marker = trimmed.LastIndexOf(Marker, StringComparison.Ordinal);
            if (marker < 0) { return false; }

            //   ③ 꼬리표와 ★ 맨 끝 괄호 사이가 통째로 숫자여야 한다.
            //      가짜가 앞에 있고 끝이 다른 괄호면, 그 사이에 문장이 섞여 들어와
            //      여기서 걸린다 (예: "32746)' already joined … (JoinMode=0").
            int digitsFrom = marker + Marker.Length;
            int digitsTo = trimmed.Length - 1;
            if (digitsTo <= digitsFrom) { return false; }

            string digits = trimmed.Substring(digitsFrom, digitsTo - digitsFrom);
            return int.TryParse(digits, NumberStyles.Integer, CultureInfo.InvariantCulture, out code);
        }
    }
}
