using System;

namespace GetOut.Interaction
{
    // 함정 종류를 가리지 않는 공통 설치·회수 규칙 값. 종류별 값(감지 범위·허용 표면·
    // 준비 시간·효과)은 TrapDefinition에 있다.
    //
    // 수치는 대부분 "플레이테스트 후 변경할 수 있는 초기값"이라 하드코딩 대신 설정
    // 객체로 분리한다 (GIT_RULES).
    public readonly struct TrapPlacementSettings : IRuleSettings
    {
        // "레고 함정 설치는 유효한 위치에서 정확히 2초 동안 상호작용을 완료해야 한다."
        public readonly float PlaceHoldSeconds;

        // "발동하지 않은 레고 함정은 정확히 1초 동안 회수 상호작용을 완료하면 인벤토리로 돌아온다."
        public readonly float RetrieveHoldSeconds;

        // 설치 지점·설치된 함정과의 유효 거리.
        public readonly float MaxInteractDistance;

        // "다른 플레이어와 1m 이내이거나 플레이어의 충돌 영역과 겹치는 위치에는
        //  함정을 설치할 수 없다."
        public readonly float MinPlayerDistance;

        // "서로 다른 함정의 트리거 경계 사이에는 최소 0.5m 간격을 둔다."
        public readonly float MinTrapSpacing;

        // 소지 한도(4)와 맵 동시 설치 한도(6)는 여기 없다 — 한도를 실제로 지키는
        // TrapInventory·TrapPlacementLedger가 각각 하나씩만 들고 있다. 같은 숫자를 두 곳에
        // 적으면 한쪽만 고치는 사고가 나므로, 값이 사는 곳과 강제되는 곳을 일치시킨다.

        public bool IsInitialized => PlaceHoldSeconds > 0f; // 생성자를 거쳤으면 항상 참

        public TrapPlacementSettings(
            float placeHoldSeconds,
            float retrieveHoldSeconds,
            float maxInteractDistance,
            float minPlayerDistance,
            float minTrapSpacing)
        {
            if (placeHoldSeconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(placeHoldSeconds), "홀드 시간은 0보다 커야 한다.");
            }
            if (retrieveHoldSeconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(retrieveHoldSeconds), "홀드 시간은 0보다 커야 한다.");
            }
            if (maxInteractDistance <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(maxInteractDistance), "유효 거리는 0보다 커야 한다.");
            }
            if (minPlayerDistance < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(minPlayerDistance), "최소 설치 거리는 음수일 수 없다.");
            }
            if (minTrapSpacing < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(minTrapSpacing), "함정 간 최소 간격은 음수일 수 없다.");
            }

            PlaceHoldSeconds = placeHoldSeconds;
            RetrieveHoldSeconds = retrieveHoldSeconds;
            MaxInteractDistance = maxInteractDistance;
            MinPlayerDistance = minPlayerDistance;
            MinTrapSpacing = minTrapSpacing;
        }
    }
}
