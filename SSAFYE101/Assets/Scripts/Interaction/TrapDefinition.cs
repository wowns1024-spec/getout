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

        // 밟는 순간, 그 한 명에게. 소모와 돈보따리 강제 드롭이 이 국면에만 있다.
        public readonly TrapEffect OnTrigger;

        // 남아 있는 동안, 겹친 모두에게. 채우지 않으면(default) 뒤 국면이 없다는 뜻이고,
        // 이미 걸린 배우가 계속 겹쳐 있어도 아무 일이 일어나지 않는다(레고·바나나).
        //
        // 이 자리가 예전의 "체류 중 재적용하는가" 참·거짓을 대신한다. 불리언으로는 두 국면의
        // 값이 다른 경우를 못 적어서, 앞 국면의 값을 뒤에서 일부만 빼는 종류별 조건문이
        // 필요해졌다 — 그것이 원문의 하드코딩 금지에 걸린다.
        public readonly TrapEffect WhileLingering;

        // 이 함정이 한 번 터진 뒤 다시 터지기까지 남기는 효과의 수명(초). 0이면 함정 단위
        // 잔존이 없다는 뜻이고, 재발동은 배우별 겹침으로만 결정된다(레고·바나나·슬라임·주먹·붕괴).
        //
        // 0보다 크면 <b>이 값이 곧 쿨다운이다</b> — 별도 재무장 타이머를 두지 않는다. 밀가루
        // 구름이 남아 있는 동안 뒤따르는 도둑이 지나가도 앞 국면(피해)이 아니라 뒤 국면
        // (시야 차단)만 적용되고, 구름이 걷히는 순간이 곧 재무장이다. 재사용형 함정이
        // 늘어나도 같은 문법을 쓴다.
        public readonly float LingerSeconds;

        // 함정 단위 잔존을 쓰는가. 수명 값 하나로만 판단한다.
        public bool HasTrapLinger => LingerSeconds > 0f;

        // 아래에 떨어질 공간을 요구하는가. 바닥이 꺼지는 종류만 참이다.
        // 이것을 값으로 두는 이유는 판정 코어에 「붕괴면 아래를 본다」 같은 종류별 조건문을
        // 만들지 않기 위해서다 — 규칙은 정의가 요구하는지와 지점이 만족하는지만 대조한다.
        public readonly bool RequiresSpaceBelow;

        // 뒤 국면이 있는가. 값이 채워졌는지로만 판단한다(TrapEffect.IsInitialized).
        public bool HasLingering => WhileLingering.IsInitialized;

        public bool IsInitialized => Kind != TrapKind.None; // 생성자를 거쳤으면 항상 참

        public TrapDefinition(
            TrapKind kind,
            float detectionRadius,
            TrapSurfaceKind allowedSurfaces,
            float armingSeconds,
            TrapEffect onTrigger,
            TrapEffect whileLingering = default,
            bool requiresSpaceBelow = false,
            float lingerSeconds = 0f)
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
            // 뒤 국면은 검사하지 않는다 — 거기서는 비어 있음이 "뒤 국면이 없다"는 뜻이고,
            // 그것이 정상값이다(레고·바나나).
            SettingsGuard.ThrowIfDefault(in onTrigger, nameof(onTrigger));
            if (lingerSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(lingerSeconds), "잔존 수명은 음수일 수 없다.");
            }
            // 잔존 수명이 있는데 뒤 국면이 없으면, 그 시간 동안 아무 값도 적용하지 못하면서
            // 재발동만 막는 함정이 된다 — 설정 실수이지 의도한 종류가 아니다.
            if (lingerSeconds > 0f && !whileLingering.IsInitialized)
            {
                throw new ArgumentException("잔존 수명을 둔 함정에는 뒤 국면 효과가 있어야 한다.", nameof(lingerSeconds));
            }

            Kind = kind;
            DetectionRadius = detectionRadius;
            AllowedSurfaces = allowedSurfaces;
            ArmingSeconds = armingSeconds;
            OnTrigger = onTrigger;
            WhileLingering = whileLingering;
            RequiresSpaceBelow = requiresSpaceBelow;
            LingerSeconds = lingerSeconds;
        }

        // 국면이 요구하는 효과. 뒤 국면이 없는데 Linger를 물으면 거짓 — 호출자는 아무것도
        // 적용하지 않는다.
        public bool TryGetEffect(TrapPhase phase, out TrapEffect effect)
        {
            if (phase == TrapPhase.Trigger)
            {
                effect = OnTrigger;
                return true;
            }
            effect = WhileLingering;
            return HasLingering;
        }

        public bool Allows(TrapSurfaceKind surface)
        {
            // 분류가 없는 표면(None)은 어떤 함정도 받지 않는다 — 0 & 무엇이든 0이라
            // 아래 식이 그대로 거부로 떨어진다.
            return (AllowedSurfaces & surface) != TrapSurfaceKind.None;
        }
    }
}
