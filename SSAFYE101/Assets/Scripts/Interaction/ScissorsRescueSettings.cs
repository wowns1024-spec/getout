using System;

namespace GetOut.Interaction
{
    // 가위 구조 규칙 값. 하드코딩 대신 설정 객체로 분리 (GIT_RULES).
    // 값 확정은 밸런싱 몫이고, 추후 ScriptableObject 래퍼가 이 struct를 채워 공급한다.
    public readonly struct ScissorsRescueSettings : IRuleSettings
    {
        public readonly float HoldSeconds;          // GAME_RULES: 정확히 3초
        public readonly float MaxInteractDistance;  // 유효 거리

        public bool IsInitialized => HoldSeconds > 0f; // 생성자를 거쳤으면 항상 참

        public ScissorsRescueSettings(float holdSeconds, float maxInteractDistance)
        {
            if (holdSeconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(holdSeconds), "홀드 시간은 0보다 커야 한다.");
            }
            if (maxInteractDistance <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(maxInteractDistance), "유효 거리는 0보다 커야 한다.");
            }

            HoldSeconds = holdSeconds;
            MaxInteractDistance = maxInteractDistance;
        }
    }
}
