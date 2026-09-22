using System.Collections.Generic;

namespace GetOut.Interaction
{
    // 조준 히트 하나의 분류 — 어댑터가 물리 히트마다 답하고, 선택 규칙은 이 분류만 본다.
    //
    // 조준층 통일(사용자 확정 2026-09-06 밤): 원거리·근접·E·함정 설치가 전부 "눈에서 시선 방향으로
    // 던진 광선(두께 있음)의 거리순 히트"라는 한 프리미티브(AimProbe) 위에서 돌고, 용도별 차이는
    // 히트를 무엇으로 분류하는가뿐이다. 그 분류표(AimClassification)와 고르는 규칙(AimSelection)을
    // 순수 코드로 빼서 EditMode에 고정한다 — 물리는 밖(Network 어댑터)에 있다.
    //
    // 요청자 자신의 콜라이더는 분류 전에 이미 제외돼 있다(AimProbe가 걸러낸다) — 여기에는 Self가 없다.
    public enum AimHitKind : byte
    {
        Target = 0,   // 고른다 — 앞을 막는 것이 없으면 이것이 결과
        Passable = 1, // 건너뛴다 — 없는 것처럼 뒤를 본다(다른 플레이어 몸, 트리거, 무효한 몸)
        Blocking = 2, // 막는다 — 뒤에 무엇이 있든 결과 없음(벽·바닥·문짝 같은 고정 지형)
    }

    public static class AimSelection
    {
        // 거리순 분류 목록(두께 0 — 중심 광선)에서 하나 고른다: Passable을 건너뛰며 첫 Target의 인덱스,
        // Blocking을 먼저 만나면 -1. count 뒤의 칸은 보지 않는다(버퍼 재사용).
        public static int SelectFirst(IReadOnlyList<AimHitKind> kinds, int count)
        {
            if (kinds == null)
            {
                return -1;
            }
            int limit = count < kinds.Count ? count : kinds.Count;
            for (int i = 0; i < limit; i++)
            {
                switch (kinds[i])
                {
                    case AimHitKind.Target:
                        return i;
                    case AimHitKind.Blocking:
                        return -1;
                }
            }
            return -1;
        }

        // 중심 광선 목록에서 첫 Blocking까지의 거리 — 그 너머는 가려진 것이다. 없으면 무한대.
        public static float OcclusionDistance(IReadOnlyList<AimHitKind> kinds, IReadOnlyList<float> distances, int count)
        {
            if (kinds == null || distances == null)
            {
                return float.PositiveInfinity;
            }
            int limit = Min(count, kinds.Count, distances.Count);
            for (int i = 0; i < limit; i++)
            {
                if (kinds[i] == AimHitKind.Blocking)
                {
                    return distances[i];
                }
            }
            return float.PositiveInfinity;
        }

        // 두께 있는 목록(구 캐스트)에서 하나 고른다: 가려지지 않은(거리 ≤ occlusionDistance) 첫 Target.
        // 가림은 중심 광선(OcclusionDistance)만 정한다 — 두께 목록의 Blocking은 문 옆 벽을 구의 가장자리가
        // 스친 것일 수 있어(실측 2026-09-06: 문짝 3cm 앞에서 문틀 벽에 걸림) 가림으로 보지 않고 건너뛴다.
        // 두께가 0이면 중심 광선과 같은 목록이므로 SelectFirst(kinds, count)와 같은 답이 된다.
        public static int SelectFirst(IReadOnlyList<AimHitKind> kinds, IReadOnlyList<float> distances, int count, float occlusionDistance)
        {
            if (kinds == null || distances == null)
            {
                return -1;
            }
            int limit = Min(count, kinds.Count, distances.Count);
            for (int i = 0; i < limit; i++)
            {
                if (kinds[i] == AimHitKind.Target && distances[i] <= occlusionDistance)
                {
                    return i;
                }
            }
            return -1;
        }

        // 가림 안에 Passable(무효한 몸 등)이 하나라도 있는가 — 십자선이 "몸은 있는데 안 먹힌다"(빨강)를 낼 근거.
        public static bool AnyPassableWithin(IReadOnlyList<AimHitKind> kinds, IReadOnlyList<float> distances, int count, float occlusionDistance)
        {
            if (kinds == null || distances == null)
            {
                return false;
            }
            int limit = Min(count, kinds.Count, distances.Count);
            for (int i = 0; i < limit; i++)
            {
                if (kinds[i] == AimHitKind.Passable && distances[i] <= occlusionDistance)
                {
                    return true;
                }
            }
            return false;
        }

        private static int Min(int a, int b, int c)
        {
            int m = a < b ? a : b;
            return m < c ? m : c;
        }
    }

    // 무기 십자선의 답.
    public enum AimWeaponTarget : byte
    {
        None = 0,        // 사거리 안에 몸이 없거나 가려졌다 — 중립
        Valid = 1,       // 지금 쏘면/휘두르면 효과가 성립하는 몸 — 초록
        Ineffective = 2, // 몸에는 닿지만 효과가 없다(속박 면역·규칙 미정) — 빨강. 원거리는 탄약만 나간다
    }

    public static class AimCrosshair
    {
        // 무기 십자선 규칙 — 원거리·근접 공용. pick은 선택 규칙이 고른 히트(없으면 -1), pickEffective는 그 몸에 효과가
        // 성립하는가. 원거리는 첫 몸이 pick이라 면역이면 Ineffective(투사체는 몸을 고르지 않는다), 근접은 유효한 몸만
        // pick이 되므로 pick이 없을 때 가림 안에 건너뛴 몸(Passable)이 있었으면 Ineffective다.
        public static AimWeaponTarget Resolve(int pick, bool pickEffective,
            IReadOnlyList<AimHitKind> kinds, IReadOnlyList<float> distances, int count, float occlusionDistance)
        {
            if (pick >= 0)
            {
                return pickEffective ? AimWeaponTarget.Valid : AimWeaponTarget.Ineffective;
            }
            return AimSelection.AnyPassableWithin(kinds, distances, count, occlusionDistance)
                ? AimWeaponTarget.Ineffective
                : AimWeaponTarget.None;
        }
    }

    // 용도별 분류표 — 원문 문장이 곧 표다.
    public static class AimClassification
    {
        // 원거리(마취총·테이저) — 투사체는 몸을 고르지 않는다: 첫 몸이 면역(속박)이어도 거기서 멈추고
        // 탄약은 소비된다(GAME_RULES 240행). 몸이 아닌 것은 전부 막힘 — 관통하지 않는다(393행).
        public static AimHitKind Ranged(bool isBody)
        {
            return isBody ? AimHitKind.Target : AimHitKind.Blocking;
        }

        // 같은 규칙에 <b>자동차 껍데기</b>를 더한 갈래. 차체는 탑승자를 가리지 않는다 — 몸도 아니고
        // 막지도 않는다(통과).
        //
        // 규칙 층이 이미 「탑승 중인 피해자」를 셈에 넣고 있다: ResolveHit 의 근접 갈래가
        // "169행: 탑승 중엔 좌석에서 밀리지 않는다"로 넉백만 지우고 <b>피해는 넣는다</b>. 그런데
        // 차체 콜라이더(EscapeCar 루트의 상자)가 조준을 먼저 막아 그 갈래에 닿을 길이 없었다 —
        // 탑승자는 어떤 무기로도 맞지 않았다(사용자 지적 2026-09-21 "차 안에 탄 애들 피격당해야
        // 하는데 안 그러더라"). 껍데기를 통과로 두면 그 문장이 그대로 산다.
        //
        // 차 <b>뒤에 숨은</b> 사람까지 뚫리지는 않는다 — 껍데기를 지나 고른 몸이 탑승자인지는
        // 호출부가 다시 본다(InteractionInputRelay.IsPickThroughCarValid).
        public static AimHitKind Ranged(bool isBody, bool isCarShell)
        {
            if (isBody)
            {
                return AimHitKind.Target;
            }
            return isCarShell ? AimHitKind.Passable : AimHitKind.Blocking;
        }

        // 근접(프라이팬·야구방망이) — "판정 순서상 가장 먼저 맞은 유효 대상 한 명"(402행). 무효한 몸
        // (속박 면역·규칙 미정·역할 미확정)은 휘두름을 낭비하지 않도록 건너뛰고 그 뒤의 유효한 몸을 친다.
        // 환경(벽·문짝)은 막는다 — 벽 너머 근접 불가.
        public static AimHitKind Melee(bool isBody, bool isValidVictim)
        {
            if (!isBody)
            {
                return AimHitKind.Blocking;
            }
            return isValidVictim ? AimHitKind.Target : AimHitKind.Passable;
        }

        // 근접도 같다 — 차체는 통과. 위 Ranged(bool, bool) 주석의 근거가 사실 근접 갈래의 문장이다.
        public static AimHitKind Melee(bool isBody, bool isValidVictim, bool isCarShell)
        {
            if (!isBody)
            {
                return isCarShell ? AimHitKind.Passable : AimHitKind.Blocking;
            }
            return isValidVictim ? AimHitKind.Target : AimHitKind.Passable;
        }

        // E(상호작용) — 내 역할로 성립하는 후보(IHostInteractable.IsCandidateFor)가 대상이다. 다른
        // 플레이어의 몸은 통과한다("몸으로 막기 무효" — 플레이어 충돌체를 제외한 환경 장애물 기준),
        // 트리거(함정 감지 구 등)도 통과한다 — 은닉 함정이 문 앞을 가리거나 존재를 흘리면 안 된다.
        // 그 밖의 고정 콜라이더(벽·후보 아닌 물체)는 막는다.
        public static AimHitKind Interact(bool isCandidate, bool isPlayerBody, bool isTrigger)
        {
            if (isCandidate)
            {
                return AimHitKind.Target;
            }
            return isPlayerBody || isTrigger ? AimHitKind.Passable : AimHitKind.Blocking;
        }

        // 함정 설치 지점 — 시선이 처음 닿는 표면이 지점이다. 그것이 플레이어 몸이면 지점 없음(막힘) —
        // 사람 위에는 놓을 수 없고, 사람 뒤의 바닥을 고르지도 않는다(사용자 확정 2026-09-06 밤).
        public static AimHitKind TrapSite(bool isPlayerBody)
        {
            return isPlayerBody ? AimHitKind.Blocking : AimHitKind.Target;
        }
    }
}
