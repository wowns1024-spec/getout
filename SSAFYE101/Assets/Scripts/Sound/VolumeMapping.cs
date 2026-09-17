using UnityEngine;

namespace GetOut.Sound
{
    /// 0~1 슬라이더 값 ↔ dB. 선형이면 슬라이더 절반에서 -40dB(원음의 1%)라 못 쓴다 — 로그 매핑.
    public static class VolumeMapping
    {
        public const float SilenceDb = -80f;

        public static float ToDecibel(float value01)
        {
            if (!float.IsFinite(value01)) return SilenceDb;   // NaN·∞는 무음 — 저장값 복원 경로에서 올 수 있다
            float v=Mathf.Clamp(value01, 0, 1);
            if (v <= 0.0001f) return SilenceDb;    // 20·log10(0.0001) = -80. 그 아래는 전부 무음으로
            return 20f * Mathf.Log10(v);
        }

        public static float ToNormalized(float db)
        {
            if (db <= SilenceDb) return 0f;

            return Mathf.Clamp01(Mathf.Pow(10f, db / 20f));
        }
    }
}