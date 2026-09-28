using System.Collections.Generic;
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

        // 타일 스냅 측정(MeasureOnTile)이 고른 타일의 경계(월드). HasTile 이 거짓이면 의미가 없다 —
        // 미리보기가 "이 타일이 꺼진다"를 사각형으로 그리는 데 쓴다.
        public readonly bool HasTile;
        public readonly Bounds TileBounds;

        public TrapSiteMeasurement(bool hasSite, Vector3 point, Vector3 normal, Quaternion rotation, Collider surface, TrapPlacementSite facts)
            : this(hasSite, point, normal, rotation, surface, facts, false, default)
        {
        }

        public TrapSiteMeasurement(bool hasSite, Vector3 point, Vector3 normal, Quaternion rotation, Collider surface, TrapPlacementSite facts,
            bool hasTile, Bounds tileBounds)
        {
            HasSite = hasSite;
            Point = point;
            Normal = normal;
            Rotation = rotation;
            Surface = surface;
            Facts = facts;
            HasTile = hasTile;
            TileBounds = tileBounds;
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
        // <b>64 였다가 키웠다.</b> 이 버퍼가 차면 유니티는 <b>말없이 잘라낸다</b> — 방 안은 바닥 타일·
        // 슬래브·소품이 빽빽해 반경 3m 질의가 64칸을 그것들로 먼저 채웠고, 그래서 함정·플레이어·금지
        // 구역이 목록에 들어오지도 못했다(실측 2026-09-20: hits=64 로 포화). 함정 간격은 명부를 훑는
        // 쪽으로 옮겼지만, 플레이어 거리와 금지 구역은 여전히 이 질의를 쓰므로 자리를 넉넉히 준다.
        private static readonly Collider[] Overlaps = new Collider[512];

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

        // <b>타일 스냅 측정</b> — 면을 없애는 종류(붕괴)가 쓴다. 자리는 조준점이 아니라 <b>꺼질 타일의 윗면 중심</b>이다.
        //
        // 붕괴는 "밟은 타일 하나를 끈다"인데 설치는 바닥 어느 점에나 됐다 — 조준점이 타일 가장자리면 설치한 자리와
        // 실제로 뚫리는 타일이 달랐다(2026-09-17 실측). 그래서 붕괴만 조준점이 속한 타일로 자리를 옮기고, 그 타일이
        // 유효하지 않으면(너무 크다·아래 공간 없음) 반경 안에서 <b>가장 가까운 유효 타일</b>로 옮겨 붙는다 — 빨간
        // 표시 대신 놓을 수 있는 자리로 건너뛰는 것이다(사용자 확정). 바닥이 아닌 표면(벽·천장)을 조준했거나 반경 안에
        // 유효 타일이 없으면 보통 측정을 그대로 돌려준다 — 그때는 평소처럼 빨강(InvalidTrapSurface·NoSpaceBelowTrap)이다.
        //
        // 타일의 기준은 붕괴 표시(FloorCollapseView)와 같다: 바닥·가구 윗면으로 분류되고 한 변이 상한 이하인 콜라이더.
        // Host 의 사이트 소스와 클라이언트 미리보기가 같은 함수를 부르므로 잠긴 자리와 그려진 자리가 어긋나지 않는다.
        public static TrapSiteMeasurement MeasureOnTile(
            AimProbe aim, Transform placer, float detectionRadius, in TrapSiteProbeSettings settings, float footprintMeters,
            Collider stickTile = null)
        {
            TrapSiteMeasurement aimed = Measure(aim, placer, detectionRadius, in settings);
            if (!aimed.HasSite || !aim.TryGetPhysicsScene(out PhysicsScene physics))
            {
                return aimed;
            }
            TrapSurfaceKind aimedKind = TrapSurfaceOrientation.Refine(TrapSurface.Resolve(aimed.Surface, aimed.Point), aimed.Normal);
            if (!IsTileKind(aimedKind))
            {
                return aimed;   // 벽·천장 — 평소대로 표면 거부가 난다
            }
            // 직전 고스트 타일에 붙는다 — 조준점이 그 타일 밖으로 TileStickMeters 넘게 나가기 전엔 안 바꾼다(경계 떨림 방지).
            Collider tile;
            if (stickTile != null && stickTile.enabled && stickTile.gameObject.activeInHierarchy && !stickTile.isTrigger
                && IsTileKind(TrapSurfaceOrientation.Refine(TrapSurface.Resolve(stickTile), Vector3.up))
                && DistanceOutsideXZ(stickTile.bounds, aimed.Point) <= TileStickMeters
                && Mathf.Abs(stickTile.bounds.max.y - aimed.Point.y) <= HintHeightToleranceMeters)
            {
                tile = stickTile;
            }
            else if (!TryFindNearestTile(aimed.Point, TileSnapRadiusMeters, physics, out tile))
            {
                return aimed;   // 반경 안에 놓을 타일이 없다 — 평소대로(아래 공간 없음 등) 거부가 난다
            }
            Bounds bounds = tile.bounds;
            Vector3 top = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
            // <b>설치자 정면으로 돌리지 않는다 — 타일 축에 맞춘다.</b>
            //
            // 붕괴가 끄는 것은 조준점 둘레가 아니라 <b>딛고 선 타일 하나</b>이고, 그 타일의 경계는
            // 월드 축에 정렬된 AABB(Collider.bounds)다. 고스트만 설치자 정면으로 돌리면 네모난 타일
            // 위에 <b>비스듬히 돌아간 네모</b>가 얹혀, 서 있는 각도에 따라 마름모로 보인다
            // (사용자 지적 2026-09-18 "바닥붕괴 설치할 때 왜 마름모로 되냐").
            //
            // 보이는 네모와 실제로 꺼지는 네모가 같아야 한다 — 그래서 자리(top)를 타일 중심으로
            // 옮긴 것과 같은 이유로 각도도 타일을 따른다. 다른 표면(벽·천장)은 이 갈래를 타지
            // 않으므로 설치자 정면 정렬이 그대로다.
            Quaternion rotation = SurfaceRotation(Vector3.up, Vector3.forward);
            TrapPlacementSite facts = MeasureFacts(top, Vector3.up, tile, placer, detectionRadius, in settings, physics);
            Bounds hole = FootprintBoundsOf(physics, tile, top, footprintMeters);
            // <b>함정 간격은 구멍끼리 직접 잰다.</b>
            //
            // 자리(top)와 반경으로 재면 안 된다 — 함정은 밟은 타일 중심에 서는데 구멍은 <b>한쪽으로
            // 치우쳐</b> 있어(CollapseFootprint 의 모서리 정렬), 자리끼리의 거리가 구멍끼리의 거리와
            // 다르다. 그래서 내 반경을 키우면 맞닿는 것까지 막히고, 안 키우면 치우침이 반대인 조합에서
            // 구멍이 겹친 채 둘이 깔린다 — 2026-09-20 에 양쪽을 다 겪었다.
            //
            // 경계 상자끼리의 간격은 치우침이 어떻든 옳은 답을 낸다. 겹치면 음수라 거부되고, 맞닿으면
            // 0 이상이라 허락된다.
            facts = WithTrapSpacing(in facts, hole, physics, placer);
            facts = WithHoleWallCheck(in facts, hole, physics);
            return new TrapSiteMeasurement(true, top, Vector3.up, rotation, tile, facts, true, hole);
        }

        // <b>미리보기가 그릴 네모 = 실제로 꺼질 묶음의 경계.</b>
        //
        // 예전에는 고른 타일 한 장의 경계를 그대로 냈다. 그런데 붕괴가 실제로 끄는 것은 타일 한 장이
        // 아니라 <b>발자국(CollapseFootprintMeters, 4m)이 덮는 묶음 전부</b>다 — 맵이 2m 격자라
        // 2×2 네 장이 꺼진다. 그래서 <b>보이는 판자보다 두 배 넓게 부서졌다</b>(사용자 지적 2026-09-20).
        //
        // 붕괴가 쓰는 바로 그 함수로 묶음을 구해 경계를 낸다. 두 곳이 같은 계산을 써야
        // "미리보기와 Host의 최종 검증은 동일한 판정 로직을 사용한다"가 크기에도 성립한다.
        // <b>클라이언트가 고스트에 쓴 타일을 그대로 잰다.</b>
        //
        // 고스트는 클라이언트가 제 카메라로, 확정은 Host 가 제 사본의 카메라(복제된 시선, 왕복 지연만큼 늦고
        // 되감김 보정 빚이 없는 눈)로 잰다. 다른 함정은 그 차이가 몇 cm 로 끝나지만 타일 스냅은 경계 근처에서
        // 옆 칸(2m)으로 넘어가거나 벽 쪽 타일이 골라져 거부된다 — "고스트와 다른 곳에 깔림·잘 안 깔림"
        // (실기 2026-09-23, 클라이언트만). 그래서 클라이언트가 고스트 타일의 윗면 중심을 보내고, Host 는
        // <b>그 지점이 실제로 놓을 수 있는 타일 위인지</b>만 확인해 그 타일을 쓴다. 규칙(거리·아래 공간·간격)은
        // 이 측정의 사실로 그대로 판정되므로 Host 검증은 남는다.
        //
        // 후보는 지점을 <b>XZ 로 품는</b> 타일 하나다 — 가장 가까운 타일이 아니다. 클라가 본 타일이 없으면
        // (지점이 타일 사이·벽 위) 지점 없음으로 돌려 Host 가 제 측정으로 물러난다. 꼬리(자세·사실·발자국·간격)는
        // 조준 스냅(MeasureOnTile)과 같은 식이어야 고스트가 그린 네모와 실제로 꺼질 묶음이 같다.
        public static TrapSiteMeasurement MeasureOnTileAt(
            Vector3 tileTop, Transform placer, float detectionRadius, in TrapSiteProbeSettings settings, float footprintMeters,
            PhysicsScene physics)
        {
            if (placer == null)
            {
                return TrapSiteMeasurement.None(Vector3.zero);
            }
            int count = PhysicsBufferWatch.Check(physics.OverlapSphere(tileTop, HintProbeRadiusMeters, TileCandidates, ~0,
                QueryTriggerInteraction.Ignore), 64, "고스트 타일 후보");
            Collider tile = null;
            float best = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                Collider candidate = TileCandidates[i];
                if (candidate == null || candidate.isTrigger
                    || !IsTileKind(TrapSurfaceOrientation.Refine(TrapSurface.Resolve(candidate), Vector3.up))
                    || TrapSurface.Resolve(candidate) == TrapSurfaceKind.Ceiling)
                {
                    continue;
                }
                Bounds bounds = candidate.bounds;
                float heightGap = Mathf.Abs(bounds.max.y - tileTop.y);
                if (bounds.size.x > TileMaxSpanMeters || bounds.size.z > TileMaxSpanMeters
                    || heightGap > HintHeightToleranceMeters || DistanceOutsideXZ(bounds, tileTop) > HintEdgeToleranceMeters)
                {
                    continue;
                }
                if (heightGap >= best)
                {
                    continue;
                }
                Vector3 candidateTop = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
                if (!HasSpaceBelow(candidateTop, candidate, physics))
                {
                    continue;
                }
                best = heightGap;
                tile = candidate;
            }
            if (tile == null)
            {
                return TrapSiteMeasurement.None(tileTop);
            }
            Bounds tileBounds = tile.bounds;
            Vector3 top = new Vector3(tileBounds.center.x, tileBounds.max.y, tileBounds.center.z);
            Quaternion rotation = SurfaceRotation(Vector3.up, Vector3.forward);
            TrapPlacementSite facts = MeasureFacts(top, Vector3.up, tile, placer, detectionRadius, in settings, physics);
            Bounds hole = FootprintBoundsOf(physics, tile, top, footprintMeters);
            facts = WithTrapSpacing(in facts, hole, physics, placer);
            facts = WithHoleWallCheck(in facts, hole, physics);
            return new TrapSiteMeasurement(true, top, Vector3.up, rotation, tile, facts, true, hole);
        }

        // 고스트 타일 지점 주변을 훑는 반경과, 지점이 그 타일 위라고 볼 허용치. 지점은 타일 윗면 중심이라
        // 정확히 맞으면 0 이고, 허용치는 부동소수·보간 오차 몫이다.
        private const float HintProbeRadiusMeters = 0.5f;
        private const float TileStickMeters = 0.2f;   // 고스트 타일 붙임 — 이만큼 밖으로 나가야 옆 칸으로 넘어간다
        private const float HintHeightToleranceMeters = 0.15f;
        private const float HintEdgeToleranceMeters = 0.05f;

        private static Bounds FootprintBoundsOf(PhysicsScene physics, Collider tile, Vector3 point, float footprintMeters)
        {
            Bounds union = tile.bounds;
            Collider[] tiles = CollapseFootprint.Collect(physics, tile, point, footprintMeters, TileMaxSpanMeters);
            for (int i = 0; i < tiles.Length; i++)
            {
                if (tiles[i] != null)
                {
                    union.Encapsulate(tiles[i].bounds);
                }
            }
            return union;
        }

        // 꺼질 구멍과 이미 깔린 함정들 사이의 <b>경계 간 거리</b>로 함정 간격 항목을 다시 채운다.
        //
        // 상대 쪽은 그 함정의 콜라이더 경계를 쓴다 — 붕괴라면 제 구멍만 한 감지 박스
        // (FloorCollapseView.FitTriggerToHole)가 있어 구멍 대 구멍으로 재지고, 다른 종류면 감지 구라
        // 예전과 같은 뜻이 된다. 규칙(최소 0.5m)은 그대로 이 값을 읽는다.
        private static TrapPlacementSite WithTrapSpacing(
            in TrapPlacementSite facts, Bounds hole, PhysicsScene physics, Transform placer)
        {
            float nearest = float.MaxValue;
            // <b>물리 질의로 찾지 않는다.</b> OverlapBox 는 버퍼가 차면 말없이 잘라내고, 방 안은 바닥
            // 타일·소품으로 64칸이 먼저 찬다 — 함정이 목록에 들어오지도 못해 겹설치가 통과됐다
            // (실측 2026-09-20: hits=64 trapCols=0). 명부를 직접 훑으면 몇 개가 있든 전부 보인다.
            IReadOnlyList<NetworkPlacedTrapAuthority> live = NetworkPlacedTrapAuthority.Live;
            for (int i = 0; i < live.Count; i++)
            {
                NetworkPlacedTrapAuthority trap = live[i];
                if (trap == null || (placer != null && trap.transform.IsChildOf(placer)))
                {
                    continue;
                }
                if (placer != null && trap.gameObject.scene != placer.gameObject.scene)
                {
                    continue;   // 다른 러너의 씬 — 멀티피어에서 남의 판을 보지 않는다
                }
                foreach (Collider col in trap.GetComponentsInChildren<Collider>())
                {
                    if (col == null || !col.enabled)
                    {
                        continue;
                    }
                    float gap = BoundsGapXZ(hole, col.bounds);
                    if (gap < nearest)
                    {
                        nearest = gap;
                    }
                }
            }
            return new TrapPlacementSite(facts.Surface, facts.IsInBlockedZone, nearest,
                facts.DistanceToNearestOtherPlayer, facts.DetectionIntersectsBlockingGeometry,
                facts.ParentObjectId, facts.HasSpaceBelow, facts.SurfaceSupportsFootprint, facts.SurfaceCarriesWall);
        }

        // 두 상자의 수평 간격. 겹치면 음수(겹친 깊이)다 — 높이는 보지 않는다(같은 층의 구멍만 겨룬다).
        private static float BoundsGapXZ(Bounds a, Bounds b)
        {
            float dx = Mathf.Max(a.min.x - b.max.x, b.min.x - a.max.x);
            float dz = Mathf.Max(a.min.z - b.max.z, b.min.z - a.max.z);
            if (dx >= 0f && dz >= 0f)
            {
                return Mathf.Sqrt(dx * dx + dz * dz);
            }
            return Mathf.Max(dx, dz);   // 한 축이라도 겹치면 그 축의 겹친 깊이(음수)를 낸다
        }

        // 유효 타일로 옮겨 붙는 거리. 설치 지점 탐색 반경과 <b>따로</b> 둔다 — 그쪽은 금지 영역까지
        // 담아야 해서 넓어졌는데(2026-09-21), 스냅까지 같이 넓어지면 조준한 곳에서 멀리 건너뛴다.
        private const float TileSnapRadiusMeters = 3f;

        // 타일 한 변 상한 — FloorCollapseView._maxTileSpan 과 같은 값. 이보다 크면 방바닥이라 꺼지지 않으므로 자리도 아니다.
        public const float TileMaxSpanMeters = 6f;

        // 후보 타일의 윗면이 조준점 높이에서 이만큼 안에 있어야 한다 — 위층·아래층 타일을 끌어오지 않게.
        private const float TileHeightToleranceMeters = 0.5f;

        private static bool IsTileKind(TrapSurfaceKind kind) =>
            kind == TrapSurfaceKind.Floor || kind == TrapSurfaceKind.FurnitureTop;

        // 조준점에서 가장 가까운 <b>유효</b> 타일 — 조준점이 안에 든 타일은 거리 0 이라 유효하기만 하면 그것이다.
        // 유효 = 타일 기준을 만족하고 윗면 중심 아래에 떨어질 공간이 있다(HasSpaceBelow, 설치 규칙과 같은 검사).
        private static bool TryFindNearestTile(Vector3 point, float radius, PhysicsScene physics, out Collider tile)
        {
            int count = PhysicsBufferWatch.Check(physics.OverlapSphere(point, radius, TileCandidates, ~0, QueryTriggerInteraction.Ignore), 64, "설치 타일 후보");
            tile = null;
            float nearest = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                Collider candidate = TileCandidates[i];
                // <b>표시를 그대로 비교하지 않는다 — 법선으로 좁힌 뒤에 본다.</b>
                //
                // 여기만 원시 비교(<c>== Floor</c>)로 남아 있었다. 같은 판을 위에서는 바닥,
                // 아래에서는 천장으로 쓰려고 맵이 <b>Floor|Ceiling(9)</b> 조합을 적기 시작하자
                // (천장 표시 작업 2026-09-21, 바닥판 2,550곳) 그 조합이 이 등호에 걸려 전부
                // 탈락했다 — <b>타일 스냅이 되는 자리와 안 되는 자리가 갈렸다</b>(사용자 지적:
                // "타일에 맞게 실루엣이 딱딱 배치되게 했는데 왜 일부만 되냐").
                //
                // 구멍을 실제로 뚫는 쪽(FloorCollapseView.TryFindTile·CollapseFootprint)은 이미
                // Refine 을 거치고 있었다. 그래서 <b>구멍은 제대로 뚫리는데 미리보기만 안 맞는</b>
                // 어긋남이 났다. 윗면을 찾는 자리이므로 법선은 위쪽이다.
                if (candidate == null || candidate.isTrigger
                    || !IsTileKind(TrapSurfaceOrientation.Refine(TrapSurface.Resolve(candidate), Vector3.up)))
                {
                    continue;
                }
                // <b>천장 표시뿐인 판은 타일이 아니다.</b> Refine 은 Ceiling 표시도 위에서 보면 Floor 로 돌려주는데
                // (2026-09-21 조합값 정제 되돌림), 1층 타일 0.2m 밑에 깔린 지하 천장 슬래브 1,379장이 그 길로 후보에
                // 들어왔다. 조준점은 타일 안이자 슬래브 안이라 XZ 거리가 둘 다 0 이고, 겹침 버퍼는 순서가 없어 어느
                // 쪽이 이길지 자리마다 갈렸다 — 슬래브가 이기면 설치점이 슬래브 윗면(-0.16)이 되고 그 위에 띄운
                // 감지 구가 바로 위 타일에 걸려 TrapDetectionObstructed 로 거부됐다(실측 2026-09-22: 1층 여덟 자리
                // 중 셋, 사용자 보고 "1층 잘 안 깔림"). 바닥 표시가 없는 판은 여기서 거른다.
                if (TrapSurface.Resolve(candidate) == TrapSurfaceKind.Ceiling)
                {
                    continue;
                }
                Bounds bounds = candidate.bounds;
                if (bounds.size.x > TileMaxSpanMeters || bounds.size.z > TileMaxSpanMeters
                    || Mathf.Abs(bounds.max.y - point.y) > TileHeightToleranceMeters)
                {
                    continue;
                }
                // 같은 XZ 거리면 조준점 높이에 가까운 윗면을 고른다 — 층이 겹친 자리에서 순서 운에 맡기지 않는다.
                float distance = DistanceOutsideXZ(bounds, point) + Mathf.Abs(bounds.max.y - point.y) * 0.001f;
                if (distance >= nearest)
                {
                    continue;
                }
                Vector3 top = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
                if (!HasSpaceBelow(top, candidate, physics))
                {
                    continue;
                }
                nearest = distance;
                tile = candidate;
            }
            return tile != null;
        }

        // 점이 경계의 XZ 사각형 밖으로 얼마나 나갔는가(안이면 0).
        private static float DistanceOutsideXZ(Bounds bounds, Vector3 point)
        {
            float dx = Mathf.Max(bounds.min.x - point.x, 0f, point.x - bounds.max.x);
            float dz = Mathf.Max(bounds.min.z - point.z, 0f, point.z - bounds.max.z);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private static readonly Collider[] TileCandidates = new Collider[64];

        // 지점 하나의 사실 — 잠긴 지점의 매 틱 재측정도 이 함수다("잠기는 것은 자리이지 판정이 아니다").
        public static TrapPlacementSite MeasureFacts(
            Vector3 point, Vector3 normal, Collider surface, Transform placer,
            float detectionRadius, in TrapSiteProbeSettings settings, PhysicsScene physics)
        {
            // 맵의 표시를 맞은 면의 방향으로 좁힌다 — 같은 바닥 큐브라도 윗면은 바닥, 아랫면은 천장이다.
            TrapSurfaceKind surfaceKind = TrapSurfaceOrientation.Refine(TrapSurface.Resolve(surface, point), normal);
            float radius = detectionRadius;
            float nearestTrapBoundary = float.MaxValue;
            float nearestPlayer = float.MaxValue;
            bool blockedZone = false;

            int count = PhysicsBufferWatch.Check(physics.OverlapSphere(point, settings.SearchRadius, Overlaps, ~0, QueryTriggerInteraction.Collide), 512, "설치 간격·관통 검사");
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
                        if (!blockedZone && (float.IsNaN(_lastZoneLogAt.x) || Vector3.Distance(_lastZoneLogAt, point) > 1f))
                        {
                            _lastZoneLogAt = point;
                            Debug.Log(string.Format("[TrapSite] zone blocked at {0} by '{1}' ({2}) dist={3:F2} margin={4:F2}", point.ToString("F2"),
                                other.name, zone.GetType().Name, SurfaceDistance(other, point), zone.TrapExclusionMargin));
                        }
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
            bool supported = SurfaceSupportsFootprint(point, normal, radius, physics);
            bool carriesWall = SurfaceCarriesWall(surface, physics);
            return new TrapPlacementSite(surfaceKind, blockedZone, nearestTrapBoundary, nearestPlayer, obstructed,
                parentObjectId: 0, hasSpaceBelow: spaceBelow, surfaceSupportsFootprint: supported,
                surfaceCarriesWall: carriesWall);
        }

        // 이 표면 아래에 <b>떨어질 만한</b> 공간이 있는가.
        //
        // <b>타일 아랫면에서 쏘면 안 된다.</b> 시작점이 이미 다른 지형 안이면 유니티는 그것을
        // 맞은 것으로 세지 않아 조용히 건너뛰고 그 아래를 읽는다. Game Main 이 정확히 그 모양이다 —
        // 지하 천장 슬래브(윗면 -0.05, 아랫면 -0.55)가 1층 타일(0.0~-0.2)과 높이가 겹쳐서,
        // 아랫면에서 쏘면 슬래브를 지나쳐 지하 바닥까지 3.51m 로 읽힌다. <b>실제 낙차는 0.10m다.</b>
        // 그래서 1층 어디에나 붕괴가 깔렸고 밟으면 10cm 떨어지고 말았다(2026-09-14 플레이).
        // 윗면 바로 위에서 쏘고 타일 자신만 건너뛴다 — 함정터 도구가 같은 이유로 이미 그렇게 잰다.
        //
        // <b>그리고 "뭐라도 있으면 참"이 아니다.</b> 떨어진다는 것이 이 함정의 전부라, 한 층을
        // 내려가지 못하는 낙차는 함정이 아니라 턱이다. 실측 층 간격은 2층→1층 4.65m, 1층→지하
        // 3.5m 이고 위의 가짜 자리는 0.10m 였다 — 그 사이에 선을 긋는다.
        //
        // <b>타일과 함께 꺼지는 조각도 낙차가 아니다.</b> 지하 천장 슬래브를 타일 크기로 쪼갠 조각이
        // 타일 바로 아래 깔려 있으면 붕괴가 그것도 같이 끈다(FloorCollapseView) — 그러니 여기서도
        // 건너뛰고 그 밑까지 잰다. 조각인지는 붕괴 쪽과 같은 술어(CollapseCompanion)로 본다.
        private static bool HasSpaceBelow(Vector3 point, Collider surface, PhysicsScene physics)
        {
            if (surface == null)
            {
                return false;
            }
            Vector3 origin = new Vector3(point.x, surface.bounds.max.y + BelowProbeClearance, point.z);
            int count = PhysicsBufferWatch.Check(physics.Raycast(origin, Vector3.down, BelowHits, BelowProbeRange, ~0,
                QueryTriggerInteraction.Ignore), 24, "설치 낙차 검사");
            float nearest = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                if (BelowHits[i].collider == null || BelowHits[i].collider == surface)
                {
                    continue;   // 딛고 선 타일 자신은 낙차가 아니다
                }
                if (CollapseCompanion.IsCompanion(BelowHits[i].collider, surface, CollapseCompanion.DefaultMaxSpanMeters))
                {
                    continue;   // 타일과 함께 꺼질 조각 — 그 밑을 본다
                }
                if (BelowHits[i].distance < nearest)
                {
                    nearest = BelowHits[i].distance;
                }
            }
            // ★ <b>허공도 자리다</b>(사용자 결정 2026-09-18 — 지하에도 깔리게).
            //
            //   예전에는 여기서 막았다: 아무것도 없으면 "떨어지기는 하지만 돌아올 수 없다"고 봤다.
            //   그 전제가 틀렸다 — <b>Player 가 되돌린다.</b> 맵 아래로 벗어나면
            //   PlayerMovementController 가 killFloorY(-50)에서 잡아 LastGroundedPosition
            //   (접지 틱마다 갱신 = 밟기 직전 자리)으로 텔레포트한다. 실측으로 확인했다:
            //   Game Main 최하층 윗면 -3.72, 씬 최저점 -15, killFloorY -50.
            //
            //   그래서 최하층 붕괴는 "떨어졌다가 제자리로" 가 된다 — 낙하와 복귀에 걸리는 시간이
            //   곧 함정 효과다. 최하층 타일 637개가 전부 막혀 있던 것이 이 한 줄이었다.
            //
            // ⚠️ <b>턱은 여전히 거부한다.</b> 2m 미만 낙차는 함정이 아니라 계단 한 칸이다 —
            //   지하 천장 슬래브를 지나쳐 0.10m 를 낙차로 읽던 버그(2026-09-14)가 그 자리였다.
            //   막는 것은 「낮은 곳」이지 「빈 곳」이 아니다.
            return nearest == float.MaxValue || nearest >= MinimumDropMeters;
        }

        // 아래 지형 탐색 사거리·시작 여유. 40m 는 층 높이(실측 최대 8m)에 여유를 크게 준 값이고,
        // 야외에서 지면까지 닿을 만큼 길어야 "떨어질 곳이 없다"가 최하층에만 뜬다.
        private const float BelowProbeRange = 40f;
        private const float BelowProbeClearance = 0.05f;

        // 한 층을 내려갔다고 할 수 있는 최소 낙차.
        private const float MinimumDropMeters = 2f;

        private static readonly RaycastHit[] BelowHits = new RaycastHit[24];

        // 부착면이 함정 발자국을 끝까지 받치는가 — 감지 반경 둘레를 훑어 면이 이어지는지 본다.
        //
        // 관통 검사와 방향만 반대다. 그쪽은 "있으면 안 될 곳에 지형이 있다"를 보고, 이쪽은
        // "있어야 할 곳에 지형이 없다"를 본다. 없으면 함정 몸체가 면 밖 허공으로 나간다 —
        // 실측(2026-09-14) 천장 가장자리에 깔린 밀가루는 둘레 12방향 중 5방향에 천장이 없었고
        // 자루와 밧줄 한쪽이 허공에 떠 있었다.
        //
        // 면을 <b>맞은 면의 뒤쪽에서</b> 되쏘지 않는다. 표면에서 법선 쪽으로 조금 띄운 자리에서
        // 면 쪽으로 짧게 쏘면, 같은 평면의 이웃 타일도 잡히고(바닥은 타일 여럿으로 쪼개져 있다)
        // 가장자리 밖에서는 아무것도 안 잡힌다.
        // 이 면 위에 벽이 서 있는가 — 면을 통째로 없애는 종류(붕괴)를 위한 사실.
        //
        // <b>반경이 아니라 면 전체로 본다.</b> 붕괴가 없애는 것은 감지 반경(0.6m)이 아니라 딛고 선
        // 타일 전체이고, 그 크기는 자리마다 다르다(실측 1.96~4.05m). 벽에서 0.69m 떨어져 깔아도
        // 3.45m 타일이 꺼지면서 벽 밑바닥이 통째로 구멍 안에 들어갔다(2026-09-14 재현).
        //
        // 타일 윗면 바로 위를 한 겹 훑어 벽으로 분류된 것이 서 있는지만 본다. 가구·소품은
        // 벽으로 분류되지 않으므로 걸리지 않는다 — 없애면 안 되는 것은 <b>받치는 구조물</b>이다.
        private static bool SurfaceCarriesWall(Collider surface, PhysicsScene physics)
        {
            if (surface == null)
            {
                return false;
            }
            Bounds tile = surface.bounds;
            Vector3 center = new Vector3(tile.center.x, tile.max.y + WallProbeHeight * 0.5f, tile.center.z);
            Vector3 half = new Vector3(tile.extents.x, WallProbeHeight * 0.5f, tile.extents.z);
            int count = PhysicsBufferWatch.Check(physics.OverlapBox(center, half, Overlaps, Quaternion.identity, ~0,
                QueryTriggerInteraction.Ignore), 512, "설치 간격·관통 검사");
            for (int i = 0; i < count; i++)
            {
                Collider other = Overlaps[i];
                if (other == null || other == surface)
                {
                    continue;
                }
                // 벽 비트가 있으면 벽으로 본다 — 조합 표시(Floor|Wall 같은)가 등호를 빠져나가면
                // 벽을 관통한 자리가 허락된다. 막는 검사는 넓게 보는 쪽이 안전하다.
                if ((TrapSurface.Resolve(other) & TrapSurfaceKind.Wall) != 0)
                {
                    return true;
                }
            }
            return false;
        }

        // 타일 윗면에서 이만큼 위까지를 "이 면이 받치는 것"으로 본다. 벽 밑동만 잡으면 되므로 얕다.
        private const float WallProbeHeight = 0.5f;

        // <b>벽은 "구멍 위에 서 있는" 것만 센다 — 구멍 가장자리를 스치는 것은 아니다.</b>
        //
        // 벽 콜라이더는 타일 경계 위에 놓여 두께의 절반(10cm 안팎)이 양옆 타일에 걸친다. 타일 전체 넓이로 훑으면 벽에
        // 붙은 타일마다 "벽이 서 있다"가 나와 폭 두 장짜리 복도에서는 어느 타일도 못 깐다(사용자 실기 2026-09-28
        // "바닥붕괴가 안 깔리는 곳이 있다" — 지하 복도 전부 TrapWouldUndermineWall). 그래서 <b>꺼질 묶음(구멍) 전체</b>를
        // 보되 가장자리에서 WallEdgeMarginMeters 안쪽만 훑는다. 구멍 한가운데를 가로지르는 칸막이벽은 그대로 잡힌다.
        private const float WallEdgeMarginMeters = 0.3f;
        private static Vector3 _lastWallLogAt = new Vector3(float.NaN, 0f, 0f);

        private static bool HoleCarriesWall(Bounds hole, PhysicsScene physics)
        {
            float halfX = hole.extents.x - WallEdgeMarginMeters;
            float halfZ = hole.extents.z - WallEdgeMarginMeters;
            if (halfX <= 0f || halfZ <= 0f)
            {
                return false;
            }
            Vector3 center = new Vector3(hole.center.x, hole.max.y + WallProbeHeight * 0.5f, hole.center.z);
            Vector3 half = new Vector3(halfX, WallProbeHeight * 0.5f, halfZ);
            int count = PhysicsBufferWatch.Check(physics.OverlapBox(center, half, Overlaps, Quaternion.identity, ~0,
                QueryTriggerInteraction.Ignore), 512, "구멍 위 벽 검사");
            for (int i = 0; i < count; i++)
            {
                Collider other = Overlaps[i];
                if (other == null || (TrapSurface.Resolve(other) & TrapSurfaceKind.Wall) == 0)
                {
                    continue;
                }
                // 바닥 타일 자체가 Floor|Wall 조합이면 위 등호가 잡는다 — 타일 윗면보다 아래에서 끝나는 것은 벽이 아니다
                if (other.bounds.max.y <= hole.max.y + 0.02f)
                {
                    continue;
                }
                if (float.IsNaN(_lastWallLogAt.x) || Vector3.Distance(_lastWallLogAt, hole.center) > 1f)
                {
                    _lastWallLogAt = hole.center;
                    Debug.Log(string.Format("[TrapSite] hole {0} size {1} carries wall '{2}' bounds {3}~{4}", hole.center.ToString("F2"),
                        hole.size.ToString("F2"), other.name, other.bounds.min.ToString("F2"), other.bounds.max.ToString("F2")));
                }
                return true;
            }
            return false;
        }

        // <b>잠긴 자리의 사실 재측정</b> — 확정 뒤 2초 동안 매 틱 다시 재는 값. 시작 판정과 <b>같은 식</b>이어야 한다.
        // 예전에는 여기서 MeasureFacts(지점+반경)만 다시 재서, 붕괴의 함정 간격·벽 검사가 시작 때(구멍 기준)와 달라졌다 —
        // 초록 고스트에서 눌러 시작까지 됐는데 홀드 중 TargetInvalid 로 취소됐다(클라 집주인 하네스 2026-09-28, 구멍 간격이
        // 딱 최소치일 때). 타일 묶음이 있으면 구멍 기준 간격·벽 검사를 그대로 덧씌운다.
        public static TrapPlacementSite RefreshFacts(in TrapSiteMeasurement locked, Transform placer, float detectionRadius,
            in TrapSiteProbeSettings settings, PhysicsScene physics)
        {
            TrapPlacementSite facts = MeasureFacts(locked.Point, locked.Normal, locked.Surface, placer, detectionRadius, in settings, physics);
            if (!locked.HasTile)
            {
                return facts;
            }
            facts = WithTrapSpacing(in facts, locked.TileBounds, physics, placer);
            return WithHoleWallCheck(in facts, locked.TileBounds, physics);
        }

        private static TrapPlacementSite WithHoleWallCheck(in TrapPlacementSite facts, Bounds hole, PhysicsScene physics)
        {
            bool carries = HoleCarriesWall(hole, physics);
            return new TrapPlacementSite(facts.Surface, facts.IsInBlockedZone, facts.DistanceToNearestTrapBoundary,
                facts.DistanceToNearestOtherPlayer, facts.DetectionIntersectsBlockingGeometry, facts.ParentObjectId,
                facts.HasSpaceBelow, facts.SurfaceSupportsFootprint, carries);
        }

        private static bool SurfaceSupportsFootprint(Vector3 point, Vector3 normal, float radius, PhysicsScene physics)
        {
            // 둘레 여덟 방향이면 4m 타일에서도 한 변당 두 점이 걸린다.
            Vector3 side = Vector3.Cross(normal, Mathf.Abs(normal.y) > 0.9f ? Vector3.forward : Vector3.up).normalized;
            Vector3 other = Vector3.Cross(normal, side).normalized;
            for (int i = 0; i < FootprintSamples; i++)
            {
                float angle = i * (Mathf.PI * 2f / FootprintSamples);
                Vector3 offset = (side * Mathf.Cos(angle) + other * Mathf.Sin(angle)) * radius;
                Vector3 origin = point + offset + normal * FootprintClearance;
                if (!physics.Raycast(origin, -normal, out RaycastHit _, FootprintClearance * 2f, ~0,
                        QueryTriggerInteraction.Ignore))
                {
                    return false;   // 이 방향은 면이 끊겼다 — 몸체가 허공으로 나간다
                }
            }
            return true;
        }

        private const int FootprintSamples = 8;

        // 면에서 띄우는 거리. 크면 층을 건너뛰고 작으면 표면 요철에 걸린다.
        private const float FootprintClearance = 0.25f;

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
            // <b>천장 부착물은 옆 벽에 막히지 않는다</b>(사용자 결정 2026-09-28 "벽에 붙여도 깔려야지"). 밀가루는 매달려서 곧장
            // 아래로 떨어지므로 옆 벽은 감지·낙하에 상관없다. 기둥 반경(0.645)으로도 벽에서 0.65m 안쪽은 막혔기에, 천장이면
            // 자루 폭 정도(CeilingObstructionRadius)만 본다 — 자루가 파묻힐 기둥·보만 막는다.
            if (normal.y < -0.5f)
            {
                radius = Mathf.Min(radius, CeilingObstructionRadius);
            }
            Vector3 center = point + normal * (radius + clearance);
            int count = PhysicsBufferWatch.Check(physics.OverlapSphere(center, radius, Overlaps, mask, QueryTriggerInteraction.Ignore), 512, "설치 간격·관통 검사");
            for (int i = 0; i < count; i++)
            {
                Collider other = Overlaps[i];
                if (other == null || other == surface || other.transform.IsChildOf(placer))
                {
                    continue;
                }
                // 실기 추적 로그(2026-09-28 "깔려야 하는데 안 깔린다") — 무엇이 관통됐는지 이름·경계·거리를 남긴다. 자리가 1m 넘게
                // 바뀔 때만 한 줄.
                if (float.IsNaN(_lastObstructLogAt.x) || Vector3.Distance(_lastObstructLogAt, point) > 1f)
                {
                    _lastObstructLogAt = point;
                    Debug.Log(string.Format("[TrapSite] detection obstructed at {0} normal {1} r={2:F2} center {3} by '{4}' layer={5} bounds {6}~{7} dist={8:F2} surface='{9}'",
                        point.ToString("F2"), normal.ToString("F2"), radius, center.ToString("F2"), other.name, LayerMask.LayerToName(other.gameObject.layer),
                        other.bounds.min.ToString("F2"), other.bounds.max.ToString("F2"), Vector3.Distance(center, other.ClosestPoint(center)),
                        surface != null ? surface.name : "null"));
                }
                return true;
            }
            return false;
        }
        private static Vector3 _lastObstructLogAt = new Vector3(float.NaN, 0f, 0f);
        private const float CeilingObstructionRadius = 0.2f;
        private static Vector3 _lastZoneLogAt = new Vector3(float.NaN, 0f, 0f);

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
