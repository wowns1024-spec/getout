using System;
using System.Collections.Generic;

namespace GetOut.Interaction
{
    // 맵 장비 배치 구성 — "맵 장비와 추가 함정은 지정된 생성 지점에서 설정된 후보 목록 중
    // 무작위로 등장한다"의 '설정된 후보 목록'과 보장 수량이 사는 자리.
    //
    // 보장 수량은 넷이다. "케이블타이는 맵에 기본 4개를 배치"(원문) · "가위는 경기당 2개"(원문 403행)
    // · 빠루 1~3개 무작위(팀 확정) · 근접 무기 최소 1개(프라이팬·방망이가 0개인 판에는 집주인
    // 승리 루트가 없다). 나머지 지점은 후보 목록에서 무작위다.
    public readonly struct MapEquipmentSpawnSettings
    {
        public readonly int CableTieCount;
        public readonly int ScissorsCount;
        public readonly int CrowbarMin;
        public readonly int CrowbarMax;
        public readonly int MeleeMinimum;
        // 보장 수량을 채우고 남은 지점에 놓을 후보. 종류가 중복돼도 그만큼 확률이 오를 뿐이다.
        public readonly IReadOnlyList<EquipmentKind> FreeCandidates;

        public MapEquipmentSpawnSettings(
            int cableTieCount, int scissorsCount, int crowbarMin, int crowbarMax, int meleeMinimum,
            IReadOnlyList<EquipmentKind> freeCandidates)
        {
            if (cableTieCount < 0) throw new ArgumentOutOfRangeException(nameof(cableTieCount));
            if (scissorsCount < 0) throw new ArgumentOutOfRangeException(nameof(scissorsCount));
            if (crowbarMin < 0) throw new ArgumentOutOfRangeException(nameof(crowbarMin));
            if (crowbarMax < crowbarMin) throw new ArgumentOutOfRangeException(nameof(crowbarMax), "빠루 최대는 최소보다 작을 수 없다.");
            if (meleeMinimum < 0) throw new ArgumentOutOfRangeException(nameof(meleeMinimum));
            if (freeCandidates == null) throw new ArgumentNullException(nameof(freeCandidates));
            for (int i = 0; i < freeCandidates.Count; i++)
            {
                // 락픽은 제외된 장비라 발급 자체가 던진다 — 계획 단계에서 미리 막는다.
                if (freeCandidates[i] == EquipmentKind.Lockpick)
                {
                    throw new ArgumentException("락픽은 제외된 장비다 — 후보 목록 오류.", nameof(freeCandidates));
                }
                // 케이블타이는 "기본 4개"가 정확한 수량이라 후보 목록으로 더 늘리지 않는다.
                if (freeCandidates[i] == EquipmentKind.CableTie)
                {
                    throw new ArgumentException("케이블타이 수량은 CableTieCount가 정한다 — 후보 목록에 넣지 않는다.", nameof(freeCandidates));
                }
                // 가위도 "경기당 2개"가 정확한 수량이다(원문 403행).
                if (freeCandidates[i] == EquipmentKind.Scissors)
                {
                    throw new ArgumentException("가위 수량은 ScissorsCount가 정한다 — 후보 목록에 넣지 않는다.", nameof(freeCandidates));
                }
            }
            CableTieCount = cableTieCount;
            ScissorsCount = scissorsCount;
            CrowbarMin = crowbarMin;
            CrowbarMax = crowbarMax;
            MeleeMinimum = meleeMinimum;
            FreeCandidates = freeCandidates;
        }
    }

    // 지점 하나에 놓을 장비 하나. PointIndex는 호출자가 넘긴 지점 목록의 색인이다.
    public readonly struct MapEquipmentAssignment
    {
        public readonly int PointIndex;
        public readonly EquipmentKind Kind;

        public MapEquipmentAssignment(int pointIndex, EquipmentKind kind)
        {
            PointIndex = pointIndex;
            Kind = kind;
        }
    }

    // 한 판의 맵 장비 배치 계획 — 지점 수와 설정, 난수에서 "어느 지점에 무엇"을 정한다.
    //
    // 무작위인 것은 자리다. 보장 수량은 고정이고 어느 지점에 떨어질지만 섞이므로,
    // 지점을 먼저 섞고 보장 목록부터 차례로 채운다. 지점이 모자라면 우선순위대로
    // 채우고 IsShort로 알린다 — 원문(케이블타이) > 팀 확정(빠루 최소) > 제안(근접 무기)
    // > 빠루 추가분 순이다. 금고·하수구와 달리 장비 부족은 경기 시작을 막지 않는다.
    //
    // "한 번 획득한 맵 장비와 함정은 해당 경기에서 같은 생성 지점에 다시 생성되지
    // 않는다" — 계획은 경기당 한 번만 세우고 재생성이 없으므로 이 문장은 저절로 성립한다.
    public sealed class MapEquipmentSpawnPlan
    {
        // 근접 무기 두 종 — "프라이팬과 야구방망이는 집주인과 도둑 모두 사용할 수 있는 추가 근접 무기다".
        private static readonly EquipmentKind[] MeleeKinds = { EquipmentKind.FryingPan, EquipmentKind.BaseballBat };

        private readonly List<MapEquipmentAssignment> _assignments;

        public IReadOnlyList<MapEquipmentAssignment> Assignments => _assignments;
        public int CableTiesPlaced { get; }
        public int ScissorsPlaced { get; }
        public int CrowbarsPlaced { get; }
        public int MeleePlaced { get; }
        public int CrowbarsWanted { get; }
        public bool IsShort { get; }

        private MapEquipmentSpawnPlan(
            List<MapEquipmentAssignment> assignments,
            int cableTies, int scissors, int crowbars, int melee, int crowbarsWanted, bool isShort)
        {
            _assignments = assignments;
            CableTiesPlaced = cableTies;
            ScissorsPlaced = scissors;
            CrowbarsPlaced = crowbars;
            MeleePlaced = melee;
            CrowbarsWanted = crowbarsWanted;
            IsShort = isShort;
        }

        public static MapEquipmentSpawnPlan Build(int pointCount, in MapEquipmentSpawnSettings settings, Random rng)
        {
            if (pointCount < 0) throw new ArgumentOutOfRangeException(nameof(pointCount));
            if (rng == null) throw new ArgumentNullException(nameof(rng));

            int crowbarsWanted = settings.CrowbarMin + rng.Next(settings.CrowbarMax - settings.CrowbarMin + 1);

            // 보장 목록 — 우선순위 순(원문 > 팀 확정 > 제안). 지점이 모자라면 뒤부터 잘린다.
            List<EquipmentKind> guaranteed = new List<EquipmentKind>(
                settings.CableTieCount + settings.ScissorsCount + crowbarsWanted + settings.MeleeMinimum);
            for (int i = 0; i < settings.CableTieCount; i++) guaranteed.Add(EquipmentKind.CableTie);
            for (int i = 0; i < settings.ScissorsCount; i++) guaranteed.Add(EquipmentKind.Scissors);
            for (int i = 0; i < settings.CrowbarMin; i++) guaranteed.Add(EquipmentKind.Crowbar);
            for (int i = 0; i < settings.MeleeMinimum; i++) guaranteed.Add(MeleeKinds[rng.Next(MeleeKinds.Length)]);
            for (int i = settings.CrowbarMin; i < crowbarsWanted; i++) guaranteed.Add(EquipmentKind.Crowbar);

            int[] order = ShuffledIndices(pointCount, rng);
            List<MapEquipmentAssignment> assignments = new List<MapEquipmentAssignment>(pointCount);
            int cableTies = 0, scissors = 0, crowbars = 0, melee = 0;
            for (int i = 0; i < order.Length; i++)
            {
                EquipmentKind kind;
                if (i < guaranteed.Count)
                {
                    kind = guaranteed[i];
                }
                else if (settings.FreeCandidates.Count > 0)
                {
                    kind = settings.FreeCandidates[rng.Next(settings.FreeCandidates.Count)];
                }
                else
                {
                    // 후보 목록이 비면 남은 지점은 빈 채로 둔다 — 임의 장비를 지어내지 않는다.
                    break;
                }
                assignments.Add(new MapEquipmentAssignment(order[i], kind));
                switch (kind)
                {
                    case EquipmentKind.CableTie: cableTies++; break;
                    case EquipmentKind.Scissors: scissors++; break;
                    case EquipmentKind.Crowbar: crowbars++; break;
                    case EquipmentKind.FryingPan:
                    case EquipmentKind.BaseballBat: melee++; break;
                }
            }

            bool isShort = cableTies < settings.CableTieCount
                || scissors < settings.ScissorsCount
                || crowbars < settings.CrowbarMin
                || melee < settings.MeleeMinimum;
            return new MapEquipmentSpawnPlan(assignments, cableTies, scissors, crowbars, melee, crowbarsWanted, isShort);
        }

        private static int[] ShuffledIndices(int count, Random rng)
        {
            int[] order = new int[count];
            for (int i = 0; i < count; i++) order[i] = i;
            for (int i = count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }
            return order;
        }
    }
}
