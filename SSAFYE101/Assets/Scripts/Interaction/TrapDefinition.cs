using System;

namespace GetOut.Interaction
{
    // 함정 한 종류를 정의하는 값 묶음 — 설치 판정이 읽는 축과 발동이 적용할 효과 축.
    //
    // 설치·회수 규칙은 이 정의를 조회해서만 판단한다. 그래서 새 함정을 넣을 때
    // 판정 코어에 종류별 분기를 추가할 일이 없다 ("오브젝트 이름이나 개별 조건문으로
    // 하드코딩하지 않는다"). 값 확정은 밸런싱 몫이고, 추후 ScriptableObject 래퍼가
    // 이 struct를 채워 공급한다.
    public readonly struct TrapDefinition : IRuleSettings
    {
        public readonly TrapKind Kind;

        // 도둑 감지 트리거의 반경 — **측정에는 쓰지 않는다**(사용자 결정 2026-09-07: 정의값 안 씀, 프리팹값으로 간다).
        // 감지 반경의 진실은 실물 프리팹의 감지 트리거(SphereCollider)이고, 미리보기 원반·함정 간격·관통 검사는 설치
        // 어댑터가 프리팹에서 읽은 값을 쓴다. 이 필드는 프리팹이 없을 때의 후퇴값이자 정의의 완전성 검사(> 0)로만 남는다.
        public readonly float DetectionRadius;

        // 이 함정이 붙을 수 있는 표면 분류 집합.
        public readonly TrapSurfaceKind AllowedSurfaces;

        // "설치가 완료된 함정은 1초 동안 작동 준비 상태를 거친 뒤 활성화된다."
        public readonly float ArmingSeconds;

        public readonly TrapEffect Effect;

        public bool IsInitialized => Kind != TrapKind.None; // 생성자를 거쳤으면 항상 참

        public TrapDefinition(
            TrapKind kind,
            float detectionRadius,
            TrapSurfaceKind allowedSurfaces,
            float armingSeconds,
            TrapEffect effect)
        {
            if (kind == TrapKind.None)
            {
                throw new ArgumentException("함정 종류가 지정되지 않았다.", nameof(kind));
            }
            if (detectionRadius <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(detectionRadius), "감지 범위는 0보다 커야 한다.");
            }
            if (allowedSurfaces == TrapSurfaceKind.None)
            {
                throw new ArgumentException("설치 가능 표면이 하나도 없는 함정은 놓을 곳이 없다.", nameof(allowedSurfaces));
            }
            if (armingSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(armingSeconds), "작동 준비 시간은 음수일 수 없다.");
            }
            // 효과 블록이 비어 있으면(default) 이동속도 배수가 0이라 "완전 이동 불가 함정"이
            // 된다. 채워지지 않은 설정이 조용히 최강 함정이 되지 않도록 여기서 막는다.
            SettingsGuard.ThrowIfDefault(in effect, nameof(effect));

            Kind = kind;
            DetectionRadius = detectionRadius;
            AllowedSurfaces = allowedSurfaces;
            ArmingSeconds = armingSeconds;
            Effect = effect;
        }

        public bool Allows(TrapSurfaceKind surface)
        {
            // 분류가 없는 표면(None)은 어떤 함정도 받지 않는다 — 0 & 무엇이든 0이라
            // 아래 식이 그대로 거부로 떨어진다.
            return (AllowedSurfaces & surface) != TrapSurfaceKind.None;
        }
    }
}
