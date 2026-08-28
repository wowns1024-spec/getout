using System;

namespace GetOut.Interaction
{
    // 자동차 탈출 규칙 값. 하드코딩 대신 설정 객체로 분리 (GIT_RULES).
    // 값 확정은 밸런싱 몫이고, 추후 ScriptableObject 래퍼가 이 struct를 채워 공급한다.
    public readonly struct CarEscapeSettings : IRuleSettings
    {
        public readonly float HoldSeconds;          // GAME_RULES: 정확히 2초
        public readonly float MaxInteractDistance;  // 유효 거리
        public readonly int SeatCapacity;           // GAME_RULES: 정원은 도둑 전원인 최대 4명

        public bool IsInitialized => SeatCapacity > 0; // 생성자를 거쳤으면 항상 참

        public CarEscapeSettings(float holdSeconds, float maxInteractDistance, int seatCapacity)
        {
            if (holdSeconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(holdSeconds), "홀드 시간은 0보다 커야 한다.");
            }
            if (maxInteractDistance <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(maxInteractDistance), "유효 거리는 0보다 커야 한다.");
            }
            if (seatCapacity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(seatCapacity), "좌석 정원은 0보다 커야 한다.");
            }

            HoldSeconds = holdSeconds;
            MaxInteractDistance = maxInteractDistance;
            SeatCapacity = seatCapacity;
        }
    }
}
