using System;

namespace GetOut.Interaction
{
    // 빠루 사용 규칙 값. 하드코딩 대신 설정 객체로 분리 (GIT_RULES).
    // 값 확정은 밸런싱 몫이고, 추후 ScriptableObject 래퍼가 이 struct를 채워 공급한다.
    public readonly struct CrowbarSettings : IRuleSettings
    {
        // 빠루는 즉시형이다 — "빠루·락픽 단계 생략은 Host가 요청을 승인하는 즉시 해당 단계를
        // 완료 처리한다"(GAME_RULES). 한동안 홀드로 두었던 것은 "즉시 생략이면 단계 설계가
        // 무의미해진다"는 우려 때문이었는데, 대가는 시간이 아니라 사용음이라는 쪽으로 정리됐고
        // (사용자 확정 2026-09-10) 홀드는 원문과 어긋나 있었다. 그래서 홀드 시간 값이 없다.
        public readonly float MaxInteractDistance;  // 유효 거리

        public bool IsInitialized => MaxInteractDistance > 0f; // 생성자를 거쳤으면 항상 참

        public CrowbarSettings(float maxInteractDistance)
        {
            if (maxInteractDistance <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(maxInteractDistance), "유효 거리는 0보다 커야 한다.");
            }

            MaxInteractDistance = maxInteractDistance;
        }
    }
}
