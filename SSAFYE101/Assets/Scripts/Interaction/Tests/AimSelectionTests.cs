using NUnit.Framework;

namespace GetOut.Interaction.Tests
{
    // 조준층 통일(2026-09-06 밤)의 순수 규칙 — 거리순 히트에서 무엇을 고르는가와 용도별 분류표.
    // 물리(AimProbe)는 여기 없다. 이 표가 곧 "몸으로 막기 무효", "관통 없음", "면역은 건너뛴다"다.
    public class AimSelectionTests
    {
        private static int Select(params AimHitKind[] kinds) => AimSelection.SelectFirst(kinds, kinds.Length);

        [Test]
        public void SelectFirst_Empty_ReturnsNone()
        {
            Assert.AreEqual(-1, Select());
            Assert.AreEqual(-1, AimSelection.SelectFirst(null, 0));
        }

        [Test]
        public void SelectFirst_FirstTarget_IsChosen()
        {
            Assert.AreEqual(0, Select(AimHitKind.Target, AimHitKind.Target));
            Assert.AreEqual(0, Select(AimHitKind.Target, AimHitKind.Blocking));
        }

        [Test]
        public void SelectFirst_PassableIsSkipped()
        {
            Assert.AreEqual(2, Select(AimHitKind.Passable, AimHitKind.Passable, AimHitKind.Target));
        }

        [Test]
        public void SelectFirst_BlockingStopsEvenWithTargetBehind()
        {
            Assert.AreEqual(-1, Select(AimHitKind.Blocking, AimHitKind.Target));
            Assert.AreEqual(-1, Select(AimHitKind.Passable, AimHitKind.Blocking, AimHitKind.Target));
        }

        [Test]
        public void SelectFirst_OnlyPassable_ReturnsNone()
        {
            Assert.AreEqual(-1, Select(AimHitKind.Passable, AimHitKind.Passable));
        }

        // 버퍼 재사용 — count 뒤의 낡은 칸은 보지 않는다.
        [Test]
        public void SelectFirst_RespectsCount()
        {
            AimHitKind[] buffer = { AimHitKind.Passable, AimHitKind.Target, AimHitKind.Target };
            Assert.AreEqual(-1, AimSelection.SelectFirst(buffer, 1));
            Assert.AreEqual(1, AimSelection.SelectFirst(buffer, 2));
            Assert.AreEqual(1, AimSelection.SelectFirst(buffer, 10));
        }

        // 두께 있는 목록 — 가림은 중심 광선이 정한다: 두께 목록의 Blocking(문 옆 벽 스침)은 건너뛰고, 중심 광선의
        // 첫 Blocking 너머의 Target은 고르지 않는다.
        [Test]
        public void OcclusionDistance_FirstBlockingOnCenterRay_InfinityWhenNone()
        {
            AimHitKind[] kinds = { AimHitKind.Passable, AimHitKind.Target, AimHitKind.Blocking, AimHitKind.Blocking };
            float[] distances = { 0.5f, 1.2f, 1.6f, 3f };
            Assert.AreEqual(1.6f, AimSelection.OcclusionDistance(kinds, distances, kinds.Length));
            Assert.AreEqual(float.PositiveInfinity, AimSelection.OcclusionDistance(kinds, distances, 2));
            Assert.AreEqual(float.PositiveInfinity, AimSelection.OcclusionDistance(null, distances, 4));
        }

        [Test]
        public void SelectFirst_Thick_GrazedWallDoesNotBlock_ButCenterOcclusionDoes()
        {
            // 실측 상황: 구의 가장자리가 문틀 벽(Blocking, 1.20)을 문짝(Target, 1.22)보다 먼저 스친다.
            AimHitKind[] kinds = { AimHitKind.Passable, AimHitKind.Blocking, AimHitKind.Target };
            float[] distances = { 0f, 1.20f, 1.22f };
            // 중심 광선은 문짝에 닿는다(가림 없음) — 문이 골라진다
            Assert.AreEqual(2, AimSelection.SelectFirst(kinds, distances, kinds.Length, float.PositiveInfinity));
            // 중심 광선이 1.0에서 벽에 막혔다 — 문은 그 너머라 없음
            Assert.AreEqual(-1, AimSelection.SelectFirst(kinds, distances, kinds.Length, 1.0f));
            // 정확히 가림 거리의 대상은 닿은 것 — 고른다
            Assert.AreEqual(2, AimSelection.SelectFirst(kinds, distances, kinds.Length, 1.22f));
        }

        // 두께 0이면 중심 광선 목록 그대로 — 단순 규칙과 같은 답
        [Test]
        public void SelectFirst_Thick_WithZeroRadiusList_MatchesSimpleRule()
        {
            AimHitKind[][] lists =
            {
                new[] { AimHitKind.Target, AimHitKind.Blocking },
                new[] { AimHitKind.Blocking, AimHitKind.Target },
                new[] { AimHitKind.Passable, AimHitKind.Target },
                new[] { AimHitKind.Passable, AimHitKind.Blocking, AimHitKind.Target },
                new AimHitKind[0],
            };
            foreach (AimHitKind[] kinds in lists)
            {
                float[] distances = new float[kinds.Length];
                for (int i = 0; i < distances.Length; i++)
                {
                    distances[i] = i;
                }
                float occlusion = AimSelection.OcclusionDistance(kinds, distances, kinds.Length);
                Assert.AreEqual(AimSelection.SelectFirst(kinds, kinds.Length),
                    AimSelection.SelectFirst(kinds, distances, kinds.Length, occlusion));
            }
        }

        // 무기 십자선 — 원거리: 첫 몸이 곧 pick이라 면역이면 빨강(탄약만 나간다). 근접: 유효한 몸만 pick, 없을 때 가림 안에
        // 건너뛴 몸이 있었으면 빨강, 아무 몸도 없으면 중립.
        [Test]
        public void Crosshair_Resolve_PickDecidesValidity()
        {
            AimHitKind[] kinds = { AimHitKind.Target };
            float[] distances = { 2f };
            Assert.AreEqual(AimWeaponTarget.Valid, AimCrosshair.Resolve(0, true, kinds, distances, 1, float.PositiveInfinity));
            Assert.AreEqual(AimWeaponTarget.Ineffective, AimCrosshair.Resolve(0, false, kinds, distances, 1, float.PositiveInfinity));
        }

        [Test]
        public void Crosshair_Resolve_NoPick_PassableBodyWithinOcclusion_IsIneffective()
        {
            AimHitKind[] kinds = { AimHitKind.Passable, AimHitKind.Blocking };
            float[] distances = { 1.5f, 3f };
            Assert.AreEqual(AimWeaponTarget.Ineffective, AimCrosshair.Resolve(-1, false, kinds, distances, 2, 3f));
            // 건너뛴 몸이 가림 너머면 없는 것
            Assert.AreEqual(AimWeaponTarget.None, AimCrosshair.Resolve(-1, false, kinds, distances, 2, 1f));
        }

        [Test]
        public void Crosshair_Resolve_NoPick_NoBody_IsNone()
        {
            AimHitKind[] kinds = { AimHitKind.Blocking };
            float[] distances = { 1f };
            Assert.AreEqual(AimWeaponTarget.None, AimCrosshair.Resolve(-1, false, kinds, distances, 1, 1f));
            Assert.AreEqual(AimWeaponTarget.None, AimCrosshair.Resolve(-1, false, kinds, distances, 0, float.PositiveInfinity));
        }

        // 원거리 — "속박된 면역 대상을 향해 발사해 적중하더라도 탄약은 정상적으로 소비한다": 투사체는 몸을
        // 고르지 않는다. 첫 몸이 곧 대상이고(면역 여부는 분류에 없다), 몸이 아닌 것은 전부 막는다(관통 없음).
        [Test]
        public void Ranged_FirstBodyIsTarget_EvenWhenImmune()
        {
            Assert.AreEqual(AimHitKind.Target, AimClassification.Ranged(isBody: true));
            Assert.AreEqual(AimHitKind.Blocking, AimClassification.Ranged(isBody: false));
            // 면역인 몸 뒤에 유효한 몸 — 앞의 면역 몸이 맞는다
            Assert.AreEqual(0, Select(AimClassification.Ranged(true), AimClassification.Ranged(true)));
            // 벽 뒤의 몸 — 빗나감
            Assert.AreEqual(-1, Select(AimClassification.Ranged(false), AimClassification.Ranged(true)));
        }

        // 근접 — "가장 먼저 맞은 유효 대상 한 명": 무효한 몸(면역·규칙 미정)은 건너뛰고 그 뒤의 유효한 몸을 친다.
        // 환경은 막는다(벽 너머 근접 불가).
        [Test]
        public void Melee_SkipsInvalidBody_BlockedByEnvironment()
        {
            Assert.AreEqual(AimHitKind.Target, AimClassification.Melee(isBody: true, isValidVictim: true));
            Assert.AreEqual(AimHitKind.Passable, AimClassification.Melee(isBody: true, isValidVictim: false));
            Assert.AreEqual(AimHitKind.Blocking, AimClassification.Melee(isBody: false, isValidVictim: false));
            Assert.AreEqual(AimHitKind.Blocking, AimClassification.Melee(isBody: false, isValidVictim: true));
            // 면역인 몸 앞, 유효한 몸 뒤 — 뒤의 유효한 몸
            Assert.AreEqual(1, Select(AimClassification.Melee(true, false), AimClassification.Melee(true, true)));
            // 벽 뒤의 유효한 몸 — 없음
            Assert.AreEqual(-1, Select(AimClassification.Melee(false, false), AimClassification.Melee(true, true)));
        }

        // E — 내 역할의 후보만 대상. 다른 플레이어 몸("몸으로 막기 무효")과 트리거(은닉 함정 감지 구)는 통과,
        // 그 밖의 고정 콜라이더는 막는다.
        [Test]
        public void Interact_CandidateTargeted_BodiesAndTriggersPass_SolidsBlock()
        {
            Assert.AreEqual(AimHitKind.Target, AimClassification.Interact(isCandidate: true, isPlayerBody: false, isTrigger: false));
            Assert.AreEqual(AimHitKind.Target, AimClassification.Interact(isCandidate: true, isPlayerBody: true, isTrigger: false));
            Assert.AreEqual(AimHitKind.Passable, AimClassification.Interact(isCandidate: false, isPlayerBody: true, isTrigger: false));
            Assert.AreEqual(AimHitKind.Passable, AimClassification.Interact(isCandidate: false, isPlayerBody: false, isTrigger: true));
            Assert.AreEqual(AimHitKind.Blocking, AimClassification.Interact(isCandidate: false, isPlayerBody: false, isTrigger: false));
            // 동료가 문 앞을 막고 서 있어도 문이 열린다
            Assert.AreEqual(1, Select(AimClassification.Interact(false, true, false), AimClassification.Interact(true, false, false)));
            // 도둑에게 후보가 아닌 은닉 함정(트리거)이 문 앞에 있어도 문이 열린다 — 존재가 새지 않는다
            Assert.AreEqual(1, Select(AimClassification.Interact(false, false, true), AimClassification.Interact(true, false, false)));
            // 벽 너머의 후보 — 없음
            Assert.AreEqual(-1, Select(AimClassification.Interact(false, false, false), AimClassification.Interact(true, false, false)));
        }

        // 함정 설치 — 시선이 처음 닿는 표면이 지점, 플레이어 몸이면 지점 없음(사람 뒤의 바닥을 고르지 않는다).
        [Test]
        public void TrapSite_FirstSurfaceIsSite_PlayerBodyMeansNoSite()
        {
            Assert.AreEqual(AimHitKind.Target, AimClassification.TrapSite(isPlayerBody: false));
            Assert.AreEqual(AimHitKind.Blocking, AimClassification.TrapSite(isPlayerBody: true));
            Assert.AreEqual(-1, Select(AimClassification.TrapSite(true), AimClassification.TrapSite(false)));
            Assert.AreEqual(0, Select(AimClassification.TrapSite(false), AimClassification.TrapSite(false)));
        }
    }
}
