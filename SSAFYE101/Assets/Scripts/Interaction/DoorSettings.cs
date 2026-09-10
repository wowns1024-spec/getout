using System;

namespace GetOut.Interaction
{
    // 문 여닫기 규칙 값. 하드코딩 대신 설정 객체로 분리 (GIT_RULES).
    public readonly struct DoorSettings : IRuleSettings
    {
        // 문 손잡이에 닿는다고 볼 유효 거리.
        public readonly float MaxInteractDistance;

        public bool IsInitialized => MaxInteractDistance > 0f; // 생성자를 거쳤으면 항상 참

        public DoorSettings(float maxInteractDistance)
        {
            if (maxInteractDistance <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(maxInteractDistance), "유효 거리는 0보다 커야 한다.");
            }

            MaxInteractDistance = maxInteractDistance;
        }
    }
}
