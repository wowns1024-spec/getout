using UnityEngine;

namespace GetOut.UI
{
    /// <summary>
    /// 확정된 "노을진 작전" 톤앤매너를 Unity에서 공유하는 최소 색상 토큰이다.
    /// 역할색은 역할 정보에만, 의미색은 상태 피드백에만 사용한다.
    /// </summary>
    public static class LobbyUiTokens
    {
        public static readonly Color InkNavy = Hex("#1B2230");
        public static readonly Color WarmIvory = Hex("#F4EFE3");
        public static readonly Color HomeownerAmber = Hex("#E89B3C");
        public static readonly Color ThiefTeal = Hex("#36B7B0");
        public static readonly Color PlayfulYellow = Hex("#F1D66A");
        public static readonly Color Success = Hex("#59BE70");
        public static readonly Color Warning = Hex("#F4B942");
        public static readonly Color Error = Hex("#E66050");
        public static readonly Color Critical = Hex("#BF3655");
        public static readonly Color DisabledSurface = Hex("#D2CEC5");
        public static readonly Color DisabledBorder = Hex("#85868A");
        public static readonly Color DisabledLabel = Hex("#454B55");

        public static readonly Color SunsetSky = Hex("#D98970");
        public static readonly Color SunsetGlow = Hex("#F0B86E");
        public static readonly Color DistantHill = Hex("#40565B");
        public static readonly Color EveningYard = Hex("#6D8060");

        public static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        private static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString(value, out Color color);
            return color;
        }
    }
}
