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

        // 한 번 터진 뒤 다시 앞 국면이 열리기까지의 시간(초). 0이면 함정 단위 재무장이
        // 없다는 뜻이고, 재발동은 배우별 겹침으로만 결정된다.
        //
        // <b>모든 함정에 필요할 수 있는 값이다.</b> 어떤 함정도 발동으로 소모되지 않으므로
        // (원문: "함정은 발동해도 소모되지 않고 자리에 남으며 은닉만 풀린다") 남기는 효과가
        // 없는 종류도 다시 터지기까지의 간격이 필요하다 — 주먹 기계는 팔이 들어와야 다시
        // 때릴 수 있고, 어댑터의 배우별 체류 집합은 "다른 도둑이 들어왔다"를 막지 못한다.
        //
        // 남기는 효과가 있는 종류(밀가루)에서는 <b>그 효과의 수명이 곧 이 값이다</b> —
        // 구름이 걷히는 순간이 재무장이라 시계를 따로 두지 않는다.
        public readonly float RearmSeconds;

        // 함정 단위 재무장을 쓰는가. 값 하나로만 판단한다.
        public bool HasRearm => RearmSeconds > 0f;

        // 아래에 떨어질 공간을 요구하는가. 바닥이 꺼지는 종류만 참이다.
        // 이것을 값으로 두는 이유는 판정 코어에 「붕괴면 아래를 본다」 같은 종류별 조건문을
        // 만들지 않기 위해서다 — 규칙은 정의가 요구하는지와 지점이 만족하는지만 대조한다.
        public readonly bool RequiresSpaceBelow;

        // <b>부착면 자체를 없애는가.</b> 바닥이 꺼지는 종류만 참이다.
        //
        // 감지 반경과 다른 축이다 — 감지 반경은 "누가 걸리는가"(붕괴 0.6m)이고 이쪽은 "무엇이
        // 사라지는가"(딛고 선 타일 전체, 실측 1.96~4.05m)다. 둘을 한 값으로 쓰면 어느 쪽이든
        // 틀린다: 반경을 타일만큼 키우면 설치 간격·관통 검사까지 커져 방 한가운데밖에 못 깔고,
        // 반경대로 두면 <b>설치는 허락했는데 그 타일 위에 선 벽의 밑바닥이 사라진다</b>
        // (실측 2026-09-14: 벽에서 0.69m 에 깔았더니 3.45m 타일이 꺼져 벽 밑이 통째로 뚫렸다).
        //
        // 타일 크기는 자리마다 달라 정의에 숫자로 못 넣는다. 그래서 정의는 "없앤다"만 말하고
        // 무엇이 없어지는지는 지점이 잰다(SurfaceCarriesWall) — RequiresSpaceBelow 와 같은 문법.
        public readonly bool RemovesSurface;

        // <b>몇 번까지 쓸 수 있는가.</b> 0이면 무제한(예전 동작).
        //
        // "작동 3번되면 사라지게 하자 — 4번 되기 전에 회수할 수 있다 치고"(사용자 확정 2026-09-21).
        // 재사용형 함정이 한 자리에서 무한히 일하는 것을 막아, 집주인이 <b>회수해 다시 까는</b>
        // 운영을 하게 만드는 값이다. 소모형(ConsumedOnTrigger)에는 의미가 없다 — 첫 발동에
        // 이미 사라진다.
        //
        // <b>회수하면 횟수가 초기화된다 — 그리고 그것이 의도다</b>(사용자 확정 2026-09-21
        // "걍 냅둘거임 잡기술로"). 횟수는 설치 기록에 붙어 있어 회수로 기록이 지워지고 다시 깔면
        // 0 부터 센다. 갱신 한 바퀴의 값은 회수 1초 + 설치 즉시 + 작동 준비 1초 = <b>약 2초</b>이고,
        // 그동안 집주인은 그 자리에 서 있어야 한다 — 이 게임에서 가장 비싼 자원이 집주인의 시간이라
        // 공짜는 아니다(시뮬: 수색 4초가 승률 10%p). 다만 금고방을 지키는 집주인에게는 거의 무료라,
        // 한도를 실질적으로 무력화하는 기술로 남는다. <b>알고 남긴 것이니 버그로 고치지 말 것.</b>
        // 값을 다시 매기고 싶으면 작동 준비 시간(_legoArmingSeconds 등)을 올리는 쪽이 손잡이다.
        //
        // 바닥 붕괴는 0(무제한)으로 둔다. 그 함정의 값은 <b>꺼진 타일</b> 자체라 실물이 사라지면
        // 구멍을 되돌릴 주인이 없어진다(회수해야 바닥이 돌아온다). 게다가 두 번째부터는 이미
        // 뚫린 구멍에 빠지는 것이라 발동이랄 것도 없다 — 최초 발동만 피해를 주는 규칙이 그
        // 한도를 대신한다.
        public readonly int MaxActivations;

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
            float rearmSeconds = 0f,
            bool removesSurface = false,
            int maxActivations = 0)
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
            if (rearmSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(rearmSeconds), "재무장 시간은 음수일 수 없다.");
            }

            Kind = kind;
            DetectionRadius = detectionRadius;
            AllowedSurfaces = allowedSurfaces;
            ArmingSeconds = armingSeconds;
            OnTrigger = onTrigger;
            WhileLingering = whileLingering;
            RequiresSpaceBelow = requiresSpaceBelow;
            RearmSeconds = rearmSeconds;
            RemovesSurface = removesSurface;
            MaxActivations = maxActivations < 0 ? 0 : maxActivations;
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
