using System;

namespace GetOut.Interaction
{
    // 일반 장비 인벤토리 규칙 값. 하드코딩 대신 설정 객체로 분리 (GIT_RULES).
    public readonly struct EquipmentInventorySettings : IRuleSettings
    {
        // "일반 장비 인벤토리는 2칸으로 시작한다" — 기본 무기가 한 칸을 고정 점유한다.
        public readonly int GeneralSlots;

        // "자동 교환으로 장비를 떨어뜨린 플레이어는 정확히 0.5초 동안 해당 장비를 다시 획득할 수 없다."
        public readonly float RepickupBlockSeconds;

        // 바닥의 장비를 주울 수 있는 유효 거리. 가위 전달의 거리 검증에도 같은 값을 쓴다.
        public readonly float MaxInteractDistance;

        // "집주인은 최대 4개까지 한 슬롯에 중첩 소지할 수 있다" — 케이블타이 전용 슬롯 한도.
        public readonly int CableTieMaxStack;

        public bool IsInitialized => GeneralSlots > 0; // 생성자를 거쳤으면 항상 참

        public EquipmentInventorySettings(
            int generalSlots,
            float repickupBlockSeconds,
            float maxInteractDistance,
            int cableTieMaxStack)
        {
            if (generalSlots < 2)
            {
                // 기본 무기 고정 한 칸 + 자유 한 칸이 원문의 전제다. 1칸이면 기본 무기만으로
                // 가득 차 모든 획득이 막힌다.
                throw new ArgumentOutOfRangeException(nameof(generalSlots), "일반 장비 칸은 2칸 이상이어야 한다.");
            }
            if (repickupBlockSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(repickupBlockSeconds), "재획득 금지 시간은 음수일 수 없다.");
            }
            if (maxInteractDistance <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(maxInteractDistance), "유효 거리는 0보다 커야 한다.");
            }
            if (cableTieMaxStack < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(cableTieMaxStack), "케이블타이 중첩 한도는 1 이상이어야 한다.");
            }

            GeneralSlots = generalSlots;
            RepickupBlockSeconds = repickupBlockSeconds;
            MaxInteractDistance = maxInteractDistance;
            CableTieMaxStack = cableTieMaxStack;
        }
    }
}
