using Fusion;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 설치 지점 측정의 조정값 — 규칙 값(TrapPlacementSettings)이 아니라 "어떻게 재는가"의 값이라 코어 밖에 둔다.
    public readonly struct TrapSiteProbeSettings
    {
        // 시선 광선의 사거리(m). 심판 유효 거리(3m, 아바타 원점 기준)보다 넉넉하게 — 여기서 잘리면
        // "지점 없음"이 되고, 심판에서 잘리면 "너무 멀다"가 된다. 후자가 안내로 낫다.
        public readonly float AimRange;
        // 지점 주변에서 다른 함정·플레이어·금지 영역을 찾는 반경(m). 관련 최대 거리(플레이어 1m,
        // 함정 간격 0.5 + 반경들)보다 크면 된다.
        public readonly float SearchRadius;
        // 관통 검사에서 감지 구를 표면에서 띄우는 여유(m). 타일로 쪼개진 바닥의 이웃 타일이 관통으로 잡히지
        // 않게 하면서, 반경 안의 벽·계단 단은 잡히게 하는 값.
        public readonly float ObstructionClearance;

        public TrapSiteProbeSettings(float aimRange, float searchRadius, float obstructionClearance)
        {
            AimRange = aimRange;
            SearchRadius = searchRadius;
            ObstructionClearance = obstructionClearance;
        }

        public static TrapSiteProbeSettings Default => new TrapSiteProbeSettings(4f, 3f, 0.05f);
    }

    // 한 번의 측정 결과 — 포즈(어댑터가 실물을 놓는 자리)와 사실(코어 규칙이 판정하는 값)을 함께 담는다.
    // 둘이 같은 측정에서 나와야 "문에 붙였다고 판정해 놓고 고정 지형에 기록하는" 어긋남이 없다.
    public readonly struct TrapSiteMeasurement
    {
        // 시선이 표면에 닿았고 그것이 플레이어 몸이 아니다. 거짓이면 Facts는 무의미하고 Point는 고스트를
        // 그릴 자리(막은 몸의 표면 또는 사거리 끝)다.
        public readonly bool HasSite;
        public readonly Vector3 Point;
        public readonly Vector3 Normal;
        // 법선 정렬 포즈 — 위(Y)가 표면 법선, 앞(Z)은 설치자의 정면을 표면에 눕힌 방향.
        public readonly Quaternion Rotation;
        public readonly Collider Surface;
        public readonly TrapPlacementSite Facts;

        public TrapSiteMeasurement(bool hasSite, Vector3 point, Vector3 normal, Quaternion rotation, Collider surface, TrapPlacementSite facts)
        {
            HasSite = hasSite;
            Point = point;
            Normal = normal;
            Rotation = rotation;
            Surface = surface;
            Facts = facts;
        }

        public static TrapSiteMeasurement None(Vector3 ghostPoint) =>
            new TrapSiteMeasurement(false, ghostPoint, Vector3.up, Quaternion.identity, null, default);
    }

    // 설치 지점 실측 — 시선 광선(AimProbe)으로 표면을 고르고, 그 지점의 사실(표면 분류·금지 영역·함정 간격·
    // 플레이어 거리·관통)을 물리로 잰다. Host의 사이트 소스(설치 어댑터)와 클라이언트의 미리보기가 같은
    // 함수를 부른다 — 색(초록/빨강)이 Host 판정과 어긋나면 안 되기 때문이다.
    //
    // 처음부터 시선 광선 버전이다(사용자 확정 2026-09-06 밤: "결국 벽·천장까지 간다"). 어떤 표면이 허용되는지는
    // 정의 데이터(TrapDefinition.AllowedSurfaces)가 정하고, 여기는 맞은 것의 분류(TrapSurface)를 읽기만 한다.
    // 문 종속 함정은 제외 결정이라 ParentObjectId는 항상 0이다.
    public static class TrapSiteProbe
    {
        private static readonly AimHit[] Hits = new AimHit[32];
        private static readonly AimHitKind[] Kinds = new AimHitKind[32];
        private static readonly Collider[] Overlaps = new Collider[64];

        // detectionRadius는 실물 프리팹의 감지 트리거 반경이다(사용자 결정 2026-09-07: 정의값 안 씀, 프리팹값으로) —
        // 설치 어댑터가 프리팹에서 읽어 넘긴다. 다른 함정과의 간격·관통·미리보기 원반이 전부 이 값을 쓴다.
        public static TrapSiteMeasurement Measure(
            AimProbe aim, Transform placer, float detectionRadius, in TrapSiteProbeSettings settings)
        {
            if (aim == null || placer == null || !aim.TryGetPhysicsScene(out PhysicsScene physics))
            {
                return TrapSiteMeasurement.None(placer != null ? placer.position : Vector3.zero);
            }
            // 전 레이어 — 플레이어(Default)가 걸리면 지점 없음이어야 하므로 Environment만 보면 안 된다.
            // 트리거(함정 감지 구·줍기 구)는 표면이 아니다.
            int count = aim.CastAll(0f, settings.AimRange, ~0, QueryTriggerInteraction.Ignore, Hits);
            for (int i = 0; i < count; i++)
            {
                Kinds[i] = AimClassification.TrapSite(IsPlayerBody(Hits[i].Collider));
            }
            int pick = AimSelection.SelectFirst(Kinds, count);
            if (pick < 0)
            {
                Vector3 ghost = count > 0 ? Hits[0].Point : aim.Origin + aim.Direction * settings.AimRange;
                return TrapSiteMeasurement.None(ghost);
            }
            AimHit hit = Hits[pick];
            Quaternion rotation = SurfaceRotation(hit.Normal, placer.forward);
            TrapPlacementSite facts = MeasureFacts(hit.Point, hit.Normal, hit.Collider, placer, detectionRadius, in settings, physics);
            return new TrapSiteMeasurement(true, hit.Point, hit.Normal, rotation, hit.Collider, facts);
        }

        // 지점 하나의 사실 — 잠긴 지점의 매 틱 재측정도 이 함수다("잠기는 것은 자리이지 판정이 아니다").
        public static TrapPlacementSite MeasureFacts(
            Vector3 point, Vector3 normal, Collider surface, Transform placer,
            float detectionRadius, in TrapSiteProbeSettings settings, PhysicsScene physics)
        {
            // 맵의 표시를 맞은 면의 방향으로 좁힌다 — 같은 바닥 큐브라도 윗면은 바닥, 아랫면은 천장이다.
            TrapSurfaceKind surfaceKind = TrapSurfaceOrientation.Refine(TrapSurface.Resolve(surface), normal);
            float radius = detectionRadius;
            float nearestTrapBoundary = float.MaxValue;
            float nearestPlayer = float.MaxValue;
            bool blockedZone = false;

            int count = physics.OverlapSphere(point, settings.SearchRadius, Overlaps, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                Collider other = Overlaps[i];
                if (other == null || other.transform.IsChildOf(placer))
                {
                    continue;
                }
                // 다른 함정 — 콜라이더(감지 트리거) 표면까지의 거리에서 내 감지 반경을 뺀 것이 경계 간 거리.
                // "서로 다른 함정의 트리거 경계 사이에는 최소 0.5m 간격을 둔다"
                if (other.GetComponentInParent<NetworkPlacedTrapAuthority>() != null)
                {
                    float boundary = SurfaceDistance(other, point) - radius;
                    if (boundary < nearestTrapBoundary)
                    {
                        nearestTrapBoundary = boundary;
                    }
                    continue;
                }
                // 금지 영역 실물(금고·하수구·자동차) — 콜라이더 표면에서 여유 안쪽이면 금지.
                ITrapExclusionZone zone = other.GetComponentInParent<ITrapExclusionZone>();
                if (zone != null)
                {
                    if (SurfaceDistance(other, point) <= zone.TrapExclusionMargin)
                    {
                        blockedZone = true;
                    }
                    continue;
                }
                // 다른 플레이어 — 충돌 영역까지의 거리(겹치면 0). "1m 이내이거나 충돌 영역과 겹치는 위치"
                if (IsPlayerBody(other))
                {
                    float distance = SurfaceDistance(other, point);
                    if (distance < nearestPlayer)
                    {
                        nearestPlayer = distance;
                    }
                }
            }

            bool obstructed = IsDetectionObstructed(point, normal, surface, radius, settings.ObstructionClearance, placer, physics);
            bool spaceBelow = HasSpaceBelow(point, surface, physics);
            return new TrapPlacementSite(surfaceKind, blockedZone, nearestTrapBoundary, nearestPlayer, obstructed,
                parentObjectId: 0, hasSpaceBelow: spaceBelow);
        }

        // 이 표면 아래에 떨어질 곳이 있는가 — 딛고 선 타일 바로 밑에서 아래로 재서 다른 지형이
        // 잡히면 참이다. 붙어 있는 표면 자신은 시작점을 그 아래로 내려 제외한다.
        //
        // 최하층과 야외에서 거짓이 된다. 실측(2026-09-11)으로 Game Main 의 바닥 타일 1160개 중
        // 523곳이 참이었고, 낙하 거리는 1.5~4m 가 315곳 · 4~8m 가 197곳이었다.
        private static bool HasSpaceBelow(Vector3 point, Collider surface, PhysicsScene physics)
        {
            if (surface == null)
            {
                return false;
            }
            // 타일 아래 면에서 조금 더 내려간 자리가 시작점 — 자기 콜라이더를 다시 맞지 않는다.
            Vector3 origin = new Vector3(point.x, surface.bounds.min.y - BelowProbeClearance, point.z);
            return physics.Raycast(origin, Vector3.down, out RaycastHit _, BelowProbeRange, ~0, QueryTriggerInteraction.Ignore);
        }

        // 아래 지형 탐색 사거리·시작 여유. 40m 는 층 높이(실측 최대 8m)에 여유를 크게 준 값이고,
        // 야외에서 지면까지 닿을 만큼 길어야 "떨어질 곳이 없다"가 최하층에만 뜬다.
        private const float BelowProbeRange = 40f;
        private const float BelowProbeClearance = 0.05f;

        // "부착 대상 표면과 맞닿는 부분을 제외한 함정 감지 범위가 벽, 바닥, 천장 등 통과할 수 없는 고정
        //  지형을 관통하면 설치할 수 없다." — 감지 구를 표면 법선 쪽으로 (반경 + 여유)만큼 띄워 표면과
        // 그 평면의 이웃 타일은 닿지 않게 하고, 반경 안으로 들어오는 다른 고정 지형(Environment)만 잡는다.
        private static bool IsDetectionObstructed(
            Vector3 point, Vector3 normal, Collider surface, float radius, float clearance, Transform placer, PhysicsScene physics)
        {
            int mask = InteractionLayers.EnvironmentMask;
            if (mask == 0)
            {
                return false; // 레이어가 없는 씬 — 검사 없음(시야·바닥 측정과 같은 후퇴)
            }
            Vector3 center = point + normal * (radius + clearance);
            int count = physics.OverlapSphere(center, radius, Overlaps, mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider other = Overlaps[i];
                if (other == null || other == surface || other.transform.IsChildOf(placer))
                {
                    continue;
                }
                return true;
            }
            return false;
        }

        // 플레이어 몸 = 입력 권한자가 있는 네트워크 오브젝트의 콜라이더. 떨어진 장비·돈보따리·함정은 권한자가
        // 없다(발동 판정과 같은 기준). CharacterController는 겹침에 잡혀도 ClosestPoint를 지원하지 않아
        // 거리 0으로 읽히므로 뺀다 — 아바타에는 같은 크기의 CapsuleCollider가 따로 있다.
        public static bool IsPlayerBody(Collider collider)
        {
            if (collider == null || collider is CharacterController)
            {
                return false;
            }
            NetworkObject networkObject = collider.GetComponentInParent<NetworkObject>();
            return networkObject != null && networkObject.InputAuthority != PlayerRef.None;
        }

        private static float SurfaceDistance(Collider collider, Vector3 point)
        {
            return Vector3.Distance(point, collider.ClosestPoint(point));
        }

        // 위 = 표면 법선, 앞 = 설치자 정면을 표면에 눕힌 방향(바닥이면 요만 남는다 — 이전의 Euler(0, yaw, 0)과
        // 같다).
        //
        // <b>벽에서는 설치자 정면을 쓰지 않는다.</b> 벽면은 수직이라 남는 자유도가 법선 둘레의
        // <b>롤</b> 하나뿐인데, 설치자 정면을 눕혀 그 롤을 정하면 같은 벽의 같은 자리에 깐 함정이
        // 설치자가 어디를 보고 있었느냐에 따라 90° 씩 굴러 버린다 — 벽을 똑바로 보면 정면이 법선과
        // 평행해 눕힐 것이 없어 폴백(월드 위)으로 빠지고, 비껴 보면 벽을 따라 눕는다. 실측
        // (2026-09-13): 주먹 기계가 같은 벽에서 한 번은 똑바로, 한 번은 90° 굴러 글러브 엄지가
        // 하늘을 보고 섰다.
        //
        // 벽에 붙는 물건은 서 있어야 하므로 롤을 <b>월드 위</b>에 못 박는다. 설치자는 어느 벽
        // 어느 자리인지를 정하고, 그 벽에서 어떻게 서는지는 중력이 정한다.
        public static Quaternion SurfaceRotation(Vector3 normal, Vector3 placerForward)
        {
            if (normal.sqrMagnitude < 1e-6f)
            {
                normal = Vector3.up;
            }
            Vector3 forward = Mathf.Abs(normal.normalized.y) < TrapSurfaceOrientation.UpDot
                ? Vector3.ProjectOnPlane(Vector3.up, normal)
                : Vector3.ProjectOnPlane(placerForward, normal);
            if (forward.sqrMagnitude < 1e-4f)
            {
                forward = Vector3.ProjectOnPlane(Vector3.up, normal);
            }
            if (forward.sqrMagnitude < 1e-4f)
            {
                forward = Vector3.ProjectOnPlane(Vector3.forward, normal);
            }
            return Quaternion.LookRotation(forward.normalized, normal.normalized);
        }

        // 벽이냐 아니냐는 표면 분류가 쓰는 기준(TrapSurfaceOrientation.UpDot, 45도)을 그대로
        // 쓴다 — 같은 면을 두 곳에서 다르게 가르면 "벽으로 분류됐는데 바닥처럼 세워진" 자리가 생긴다.
    }
}
