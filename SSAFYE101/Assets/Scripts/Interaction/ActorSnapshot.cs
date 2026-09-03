using GetOut.Core;

namespace GetOut.Interaction
{
    // 판정 시점에 필요한 "요청자의 사실" 묶음.
    // 거리·시야·상태를 누가 어떻게 재는지는 바깥(추후 Player/Network 어댑터) 책임이고,
    // 규칙은 이 값들을 받아 판단만 한다. 그래서 캐릭터·맵 없이도 규칙이 검증된다.
    public readonly struct ActorSnapshot
    {
        public readonly int ActorId;
        public readonly PlayerRole Role;
        public readonly float DistanceToTarget;
        // GAME_RULES: 플레이어 충돌체를 제외한 환경 장애물 기준 시야 (몸으로 막기 무효)
        public readonly bool HasLineOfSight;
        // 수면·테이저 행동 불가·체력 소진 기절을 종류까지 구분해 담는다.
        public readonly IncapacitationKind Incapacitation;
        // 판정 시점의 본게임 경과 시간(초, 준비 시간 제외). 탈출 시간 창 판정에 쓰이며
        // 거리와 마찬가지로 누가 재는가는 바깥(경기 타이머 어댑터) 책임이다.
        public readonly float MatchElapsedSeconds;
        // 판정 시점의 장비 보유 비트. 개수·슬롯은 인벤토리 층의 일 — 규칙은 보유 여부만 본다.
        public readonly EquipmentFlags Equipment;

        // 종류를 가리지 않는 "행동 불가인가" 판정. 홀드 취소는 셋을 똑같이 취급한다.
        public bool IsIncapacitated => Incapacitation != IncapacitationKind.None;

        public ActorSnapshot(
            int actorId,
            PlayerRole role,
            float distanceToTarget,
            bool hasLineOfSight,
            IncapacitationKind incapacitation,
            float matchElapsedSeconds,
            EquipmentFlags equipment = EquipmentFlags.None)
        {
            ActorId = actorId;
            Role = role;
            DistanceToTarget = distanceToTarget;
            HasLineOfSight = hasLineOfSight;
            Incapacitation = incapacitation;
            MatchElapsedSeconds = matchElapsedSeconds;
            Equipment = equipment;
        }
    }
}
