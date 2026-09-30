using UnityEngine;

namespace GetOut.Core
{
    /// <summary>이 기기의 시점 감도. UI 저장 계층과 Player 입력 계층이 공유하며 네트워크로 복제하지 않는다.</summary>
    public static class LocalLookSensitivity
    {
        // 기존 PlayerLookSettings의 범위와 기본값을 유지한다.
        public const float Minimum = .01f;
        public const float Maximum = 1f;
        public const float Default = .1f;
        private static float? _override;
        public static float Current => _override ?? Default;
        public static float Resolve(float assetDefault) => _override ?? assetDefault;
        public static bool IsValid(float value) => !float.IsNaN(value) && !float.IsInfinity(value) &&
            value >= Minimum && value <= Maximum;
        public static bool TrySet(float value)
        {
            if (!IsValid(value)) return false;
            _override = value;
            return true;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset() => _override = null;
    }
}
