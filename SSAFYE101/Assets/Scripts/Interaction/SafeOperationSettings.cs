using System;

namespace GetOut.Interaction
{
    // 금고 조작 규칙 값. 하드코딩 대신 설정 객체로 분리 (GIT_RULES).
    //
    // 홀드 시간이 없는 이유: 금고 조작은 N초 홀드가 아니라 조작 모드다. 원문의 "조작자가
    // 상호작용 키를 놓으면"은 조작 모드에서 빠져나오는 것으로 해석했고, 걸리는 시간은
    // 미니게임 자체가 정한다. 그래서 이 설정이 정하는 값은 유효 거리 하나뿐이다.
    public readonly struct SafeOperationSettings : IRuleSettings
    {
        public readonly float MaxInteractDistance;

        public bool IsInitialized => MaxInteractDistance > 0f; // 생성자를 거쳤으면 항상 참

        public SafeOperationSettings(float maxInteractDistance)
        {
            if (maxInteractDistance <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(maxInteractDistance), "유효 거리는 0보다 커야 한다.");
            }

            MaxInteractDistance = maxInteractDistance;
        }
    }
}
