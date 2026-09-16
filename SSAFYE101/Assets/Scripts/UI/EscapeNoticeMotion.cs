using UnityEngine;

namespace GetOut.UI
{
    /// <summary>S193 승인 표시 시간. 경기의 탈출 개방 시점이나 남은 시간을 계산하는 타이머가 아니다.</summary>
    public static class EscapeNoticeMotion
    {
        public const float HoldSeconds = 2.5f;
        public const float ObjectiveFadeSeconds = .16f;
        public const float SlidePixels = 16;
        public static float EnterSeconds(bool reduced) => reduced ? .1f : .18f;
        public static float ExitSeconds(bool reduced) => reduced ? .1f : .14f;
        public static float FadeOutAt(bool reduced) => EnterSeconds(reduced) + HoldSeconds;
        public static float BannerEndAt(bool reduced) => FadeOutAt(reduced) + ExitSeconds(reduced);
        public static float EndAt(bool reduced) => FadeOutAt(reduced) + Mathf.Max(ExitSeconds(reduced), ObjectiveFadeSeconds);
        public static float Alpha(double elapsed, bool reduced)
        {
            if (double.IsNaN(elapsed) || elapsed < 0 || elapsed >= BannerEndAt(reduced)) return 0;
            if (elapsed < EnterSeconds(reduced)) return Mathf.Clamp01((float)elapsed / EnterSeconds(reduced));
            return 1 - Mathf.Clamp01(((float)elapsed - FadeOutAt(reduced)) / ExitSeconds(reduced));
        }
        public static float ObjectiveBlend(double elapsed, bool reduced) =>
            double.IsNaN(elapsed) ? 1 : Mathf.Clamp01(((float)elapsed - FadeOutAt(reduced)) / ObjectiveFadeSeconds);
        public static float Slide(double elapsed, bool reduced) => reduced ? 0 : (1 - Alpha(elapsed, false)) * SlidePixels;
    }
}
