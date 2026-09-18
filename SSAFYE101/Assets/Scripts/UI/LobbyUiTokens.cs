using UnityEngine;

namespace GetOut.UI
{
    /// <summary>
    /// 확정된 "노을진 작전" 톤앤매너의 색상 및 타이포그래피 토큰이다.
    /// 역할색은 역할 정보에만, 의미색은 상태 피드백에만 사용한다.
    /// </summary>
    public static class LobbyUiTokens
    {
        public enum FontFace { NotoRegular, NotoMedium, NotoBold, BlackHanRegular }

        /// <summary>크기와 행간은 1920×1080 Canvas 기준 단위이며 TMP lineSpacing 값이 아니다.</summary>
        public readonly struct TypeStyle
        {
            public string Name { get; }
            public FontFace Face { get; }
            public int Weight { get; }
            public float Size { get; }
            public float LineHeight { get; }

            internal TypeStyle(string name, FontFace face, int weight, float size, float lineHeight)
            {
                Name = name;
                Face = face;
                Weight = weight;
                Size = size;
                LineHeight = lineHeight;
            }
        }

        public const string InformationFontFamily = "Noto Sans KR";
        public const string DisplayFontFamily = "Black Han Sans";
        public static readonly TypeStyle CaptionS = new("Caption/S", FontFace.NotoRegular, 400, 16, 22);
        public static readonly TypeStyle BodyM = new("Body/M", FontFace.NotoRegular, 400, 18, 28);
        public static readonly TypeStyle LabelL = new("Label/L", FontFace.NotoMedium, 500, 22, 28);
        public static readonly TypeStyle HeadingM = new("Heading/M", FontFace.NotoBold, 700, 32, 40);
        public static readonly TypeStyle DisplayL = new("Display/L", FontFace.BlackHanRegular, 400, 44, 52);
        public static readonly TypeStyle HudNumberL = new("HUD Number/L", FontFace.NotoBold, 700, 44, 52);
        public static readonly TypeStyle DisplayXL = new("Display/XL", FontFace.BlackHanRegular, 400, 64, 72);

        // 카운트다운의 기존 160px 표시는 일반 Type Scale과 구분하는 화면 전용 예외다.
        public static readonly TypeStyle CountdownNumber = new("Countdown/Number", FontFace.NotoBold, 700, 160, 192);
        public const float ButtonHeight = 56f;
        public const float ButtonMinWidth = 160f;
        public const float ButtonPadding = 24f;
        public const float HoverDuration = 0.12f;
        public const float PressDuration = 0.08f;
        public const float RestoreDuration = 0.14f;

        public static readonly Color InkNavy = Hex("#1B2230");
        public static readonly Color WarmIvory = Hex("#F4EFE3");
        public static readonly Color HomeownerAmber = Hex("#E89B3C");
        public static readonly Color ThiefTeal = Hex("#36B7B0");
        public static readonly Color PlayfulYellow = Hex("#F1D66A");
        public static readonly Color Success = Hex("#59BE70");
        public static readonly Color Warning = Hex("#F4B942");
        public static readonly Color Error = Hex("#E66050");
        public static readonly Color Critical = Hex("#BF3655");
        public static readonly Color SkyBlue = Hex("#7FD1E8");   // 스태미너 막대 — 하늘색 계열(2026-09-18 디자인 결정)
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
