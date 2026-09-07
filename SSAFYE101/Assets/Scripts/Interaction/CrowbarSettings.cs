using System;

namespace GetOut.Interaction
{
    // 빠루 사용 규칙 값. 하드코딩 대신 설정 객체로 분리 (GIT_RULES).
    // 값 확정은 밸런싱 몫이고, 추후 ScriptableObject 래퍼가 이 struct를 채워 공급한다.
    public readonly struct CrowbarSettings : IRuleSettings
    {
        // 원문은 빠루 사용을 "Host가 요청을 승인하는 즉시 해당 단계를 완료 처리한다"로
        // 두지만, 확정된 방침은 홀드다. 소음도 위험도 없는 즉시 생략이면 빠루를 든
        // 도둑이 금고 미니게임을 통째로 건너뛰어 단계 설계가 무의미해지기 때문이고,
        // 홀드 시간과 강한 사용음이 그 자리를 대신한다. (원문 개정 확인은 팀 안건)
        public readonly float HoldSeconds;
        public readonly float MaxInteractDistance;  // 유효 거리

        public bool IsInitialized => HoldSeconds > 0f; // 생성자를 거쳤으면 항상 참

        public CrowbarSettings(float holdSeconds, float maxInteractDistance)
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
