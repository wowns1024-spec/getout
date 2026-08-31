using System;

namespace GetOut.Interaction
{
    // 돈보따리 규칙 값. 하드코딩 대신 설정 객체로 분리 (GIT_RULES).
    public readonly struct MoneyBagSettings : IRuleSettings
    {
        // "돈보따리를 자발적으로 내려놓은 캐릭터는 정확히 0.5초 동안 해당 돈보따리를
        //  다시 획득할 수 없다. 다른 유효 캐릭터의 즉시 획득은 막지 않는다."
        public readonly float RepickupBlockSeconds;

        // 바닥의 돈보따리를 주울 수 있는 유효 거리.
        public readonly float MaxInteractDistance;

        public bool IsInitialized => MaxInteractDistance > 0f; // 생성자를 거쳤으면 항상 참

        public MoneyBagSettings(float repickupBlockSeconds, float maxInteractDistance)
        {
            if (repickupBlockSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(repickupBlockSeconds), "재획득 금지 시간은 음수일 수 없다.");
            }
            if (maxInteractDistance <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(maxInteractDistance), "유효 거리는 0보다 커야 한다.");
            }

            RepickupBlockSeconds = repickupBlockSeconds;
            MaxInteractDistance = maxInteractDistance;
        }
    }
}
