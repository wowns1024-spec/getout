using System;
using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 경기 스폰 배선 — 씬에 하나(살림 묶음). 국면을 읽어 "언제"를 잡고, 맵의 자리 표시
    // (InteractionSpawnPoint)에서 "어디"를 뽑아 기믹 실물을 세운다. Host 전용.
    //
    // 시점은 셋이다.
    //   준비 시작 — 도둑 명부·기본 무기·집주인 레고 지급, 금고(+돈보따리)·하수구 무작위
    //              스폰, 맵 장비 지점마다 하나씩. "집주인은 준비 시간 동안 무작위로 배치된
    //              금고와 하수구의 실제 위치를 직접 확인할 수 있다"라 경기 시작이 아니라
    //              준비 시작이 스폰 시점이다.
    //   탈출 개방 — "5분이 되면 도둑 편 자동차 운전 NPC가 고정 탈출 구역에 나타나" —
    //              자동차는 무작위가 아니라 고정 자리 하나에 이 시점 스폰이다.
    //   시간 종료 — 국면이 종료로 바뀌었는데 판정이 아직 열려 있으면 경찰 도착이다.
    //              (조기 종료는 반대 방향 — 판정이 국면 주인에게 통보한다.)
    //
    // "유효 후보가 하나도 없으면 오류를 표시하고 경기를 시작하지 않는다" — 시작을 멈추는
    // 권한은 국면 주인에게 있으므로 여기서는 검증 실패를 복제 값(SetupFailed)과 오류
    // 로그로 알리고 스폰을 건너뛴다. 시작 전 검증 입구(HostValidateSpawnSetup)는
    // 국면 주인이 시작 직전에 부를 수 있게 열어둔다.
    //
    // 스폰 위치는 Fusion이 원격 피어에 전달하지 않는다 — 실물 프리팹마다 NetworkTransform이
    // 있어야 클라이언트가 같은 자리를 본다(프리팹 쪽 전제).
    public sealed class NetworkMatchSpawner : NetworkBehaviour
    {
        [SerializeField] private InteractionLedgerContext _context;

        // 스폰할 실물 — 전부 NetworkProjectConfig 프리팹 테이블에 등록돼 있어야 한다.
        [SerializeField] private NetworkSafeAuthority _safePrefab;
        [SerializeField] private NetworkMoneyBagAuthority _moneyBagPrefab;
        [SerializeField] private NetworkHoldAuthority _sewerPrefab;
        [SerializeField] private NetworkCarAuthority _escapeCarPrefab;

        // 후보 검증 — "플레이어, 함정, 장애물과 겹치지 않고". 이 레이어와 겹치는 후보는
        // 뺀다. Nothing이면 겹침 검증 없이 전 후보가 유효하다(단독 검증 씬).
        // ⚠️ 여기에는 Environment(벽·바닥)를 넣지 않는다 — 후보 자리는 바닥 위라 바닥
        // 콜라이더와 반드시 겹쳐 전 후보가 무효가 된다. 플레이어·함정 레이어가 생기면 그것.
        // 한계: "도둑이 실제로 접근할 수 있는지"(경로 존재)는 검증하지 않는다 —
        // 후보 자리를 접근 가능한 곳에 심는 것은 맵 층의 몫이다.
        [SerializeField] private LayerMask _candidateBlockingLayers;
        [SerializeField] private float _candidateClearRadius = 0.75f;

        // 맵 장비 구성 — "케이블타이는 맵에 기본 4개를 배치" / 빠루 1~3(팀 확정) /
        // 근접 무기 최소 1(프라이팬·방망이 0개인 판에 집주인 승리 루트가 없다).
        [SerializeField] private int _cableTieCount = 4;
        // "가위는 맵의 지정 후보 지점에 경기당 2개를 무작위로 배치"(GAME_RULES 403행)
        [SerializeField] private int _scissorsCount = 2;
        [SerializeField] private int _crowbarMin = 1;
        [SerializeField] private int _crowbarMax = 3;
        [SerializeField] private int _meleeMinimum = 1;
        // "설정된 후보 목록" — 보장분을 채우고 남은 지점에 놓을 종류. 락픽·케이블타이·가위(보장분) 금지.
        // 마취총·테이저건은 역할별 기본 무기로 경기 시작 시 지급되므로 맵에 또 깔지 않는다(사용자 확정 2026-09-04).
        [SerializeField] private EquipmentKind[] _freeCandidates =
        {
            EquipmentKind.FryingPan, EquipmentKind.BaseballBat,
        };
        // "준비 시간에 집주인에게 레고 함정 4개를 지급"
        // 준비 시간 함정 기본 지급 — 목록에 없는 종류가 받는 수량. 새 종류가 TrapKind에 늘어도
        // 배선 없이 이 수량을 받는다(사용자 확정 2026-09-03: 전 종류 각 4개, 소지 한도 28).
        //
        // 기본값을 상수로 드러내는 이유: 로비 카탈로그(Network)가 같은 숫자를 따로 들고 있어
        // 정합 테스트가 이 값을 읽는다. 인스펙터로 프리팹 값을 바꾸면 상수와 어긋날 수 있으니
        // 수량 조정은 이 상수를 고치는 것으로 한다.
        public const int DefaultInitialTrapCountPerKind = 4;

        // <b>무거운 셋만 적게 준다</b>(사용자 확정 2026-09-21: 붕괴·밀가루·주먹 3개).
        //
        // 세 함정이 값이 큰 쪽이다 — 붕괴는 층을 가르고, 밀가루는 15초 동안 구름으로 방을 지우며,
        // 주먹은 미는 방향을 집주인이 벽으로 고른다. 피해를 올린 같은 판(2026-09-21)에서 <b>수량으로
        // 총량을 되돌린 것</b>이라, 한 방은 무거워지고 몇 번 쓸 수 있는지는 줄었다.
        //
        // <b>붕괴·바운스는 2개</b>(사용자 확정 2026-09-22 "바운스 2개 바닥붕괴 2개로"). 둘 다 집을 세로로
        // 가르는 함정이다 — 붕괴는 층을 뚫고, 바운스는 천장을 뚫어 위층을 엿보게 한다. 한 자리 두 번
        // 한도(TrapUseLimit 2)와 합쳐 "네 번의 세로 이동"이 상한이다.
        //
        // 합계는 4×3 + 3×2 + 2×2 = 22 로 소지 한도 28 안이고, 동시 설치 한도(맵 16)보다 크다 — 다 깔지
        // 못하니 무엇을 아낄지가 집주인의 선택이 된다.
        public static int DefaultInitialCountFor(TrapKind kind)
        {
            switch (kind)
            {
                case TrapKind.Collapse:
                case TrapKind.Bounce:
                    return 2;
                case TrapKind.Flour:
                case TrapKind.Punch:
                    return 3;
                default:
                    return DefaultInitialTrapCountPerKind;
            }
        }

        [UnityEngine.Serialization.FormerlySerializedAs("_initialLegoCount")]
        [SerializeField] private int _initialTrapCountPerKind = DefaultInitialTrapCountPerKind;

        // 도둑 한 명당 마취총 탄약(사용자 확정 2026-09-21 "3x 도둑수"). 1대4 면 12발이다.
        [SerializeField, Min(1)] private int _tranquilizerAmmoPerThief = 3;

        // 집주인이 들고 시작하는 케이블타이(사용자 확정 2026-09-21). 맵에서 줍는 8개와 별개다 —
        // 첫 체포까지 맵을 뒤지지 않아도 되게 하는 시작 자원이고, 최대 중첩에 걸리면 그만큼만 든다.
        [SerializeField, Min(0)] private int _initialCableTies = 2;

        // [테스트전용] 국면 공급자 미배선이면 자체 시계로 국면을 흉내 낸다 — 세션 없이
        // 씬을 직접 연 단독 검증용. 공급자가 설치되면 무시된다.
        [SerializeField] private bool _debugTimelineWhenUnbridged = true;
        [SerializeField] private float _debugPreparationSeconds = 60f;
        [SerializeField] private float _debugEscapeOpensAtSeconds = 240f;
        [SerializeField] private float _debugPoliceArrivesAtSeconds = 300f;

        // 복제 상태 — 클라이언트 표시용. 검증 실패의 표시는 Network의 MatchStartBlockReason
        // 한 곳이다(시작 조건 검사 훅) — 진실을 두 군데 두지 않는다.
        [Networked] public NetworkBool PreparationSpawned { get; private set; }
        [Networked] public NetworkBool EscapeCarSpawned { get; private set; }

        private System.Random _rng = new System.Random();
        private readonly Collider[] _overlapBuffer = new Collider[1];
        private bool _preparationHandled;
        private bool _escapeHandled;
        private bool _timeEndHandled;
        private float _spawnedAtSeconds;

        public override void Spawned()
        {
            if (!HasStateAuthority)
            {
                return;
            }
            if (_context == null)
            {
                _context = InteractionLedgerContext.FindInScene(gameObject.scene);
            }
            if (_context == null)
            {
                Debug.LogWarning("[NetworkMatchSpawner] 장부 컨텍스트가 씬에 없다 — 스폰이 배선되지 않는다");
                return;
            }
            _rng = new System.Random();
            _spawnedAtSeconds = Runner.SimulationTime;
            // 시작 조건 검사(MatchBridgeInstaller)가 지연 해석으로 찾는 자기 등록.
            _context.MatchSpawner = this;
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || _context == null)
            {
                return;
            }
            MatchStage stage = ReadStage();
            if (stage == MatchStage.Unknown)
            {
                return;
            }
            // 늦게 본 국면이라도 앞 단계 일을 건너뛰지 않는다(>= 비교).
            if (stage >= MatchStage.Preparation && !_preparationHandled)
            {
                _preparationHandled = true;
                HostBeginPreparation();
            }
            if (stage >= MatchStage.Escape && !_escapeHandled)
            {
                _escapeHandled = true;
                HostOpenEscape();
            }
            if (stage == MatchStage.Ended && !_timeEndHandled)
            {
                _timeEndHandled = true;
                HostHandleTimeEnd();
            }
        }

        private MatchStage ReadStage()
        {
            IMatchPhaseBridge bridge = _context.MatchPhaseBridge;
            if (bridge != null)
            {
                return bridge.CurrentStage;
            }
            if (!_debugTimelineWhenUnbridged)
            {
                return MatchStage.Unknown;
            }
            // [테스트전용] 자체 시계 — 스폰 시각을 준비 시작으로 본다.
            float elapsed = Runner.SimulationTime - _spawnedAtSeconds;
            float matchElapsed = elapsed - _debugPreparationSeconds;
            if (matchElapsed > _debugPoliceArrivesAtSeconds) return MatchStage.Ended;
            if (matchElapsed >= _debugEscapeOpensAtSeconds) return MatchStage.Escape;
            if (matchElapsed >= 0f) return MatchStage.Intrusion;
            return MatchStage.Preparation;
        }

        // --- 시작 전 검증 ---

        // 국면 주인이 경기 시작 직전(준비→침입 전이)에 부르는 입구. 거짓이면 "경기를 시작하지 않는다".
        // 정상 경로에서 던지지 않는다 — 마커 수집·프리팹 null·겹침 검사뿐이다(Network 쪽은 예외를 차단으로 본다).
        //
        // 스폰이 이미 끝났으면 참이다(멱등). 준비 진입 때 이 검증을 통과해 금고를 세웠는데
        // 60초 시점 재검사가 그 금고 콜라이더를 후보 자리의 "겹침"으로 잡으면, 후보가
        // 하나뿐인 맵에서 시작이 막힌다 — 검증의 뜻은 "세울 수 있는가"이고 이미 세웠다.
        public bool HostValidateSpawnSetup(out string error)
        {
            error = null;
            if (PreparationSpawned)
            {
                return true;
            }
            if (!HasStateAuthority || _context == null)
            {
                error = "Host가 아니거나 장부 컨텍스트가 없다";
                return false;
            }
            if (_safePrefab == null || _moneyBagPrefab == null || _sewerPrefab == null || _escapeCarPrefab == null)
            {
                error = "실물 프리팹 참조가 비어 있다(금고·돈보따리·하수구·자동차)";
                return false;
            }
            if (CollectValidPoints(InteractionSpawnKind.Safe).Count == 0)
            {
                error = "유효한 금고 후보 지점이 없다";
                return false;
            }
            if (CollectValidPoints(InteractionSpawnKind.Sewer).Count == 0)
            {
                error = "유효한 하수구 후보 지점이 없다";
                return false;
            }
            if (InteractionSpawnPoint.CollectInScene(gameObject.scene, InteractionSpawnKind.EscapeCar, Runner.GetPhysicsScene(), _rng).Count == 0)
            {
                error = "자동차 고정 탈출 구역 표시가 없다";
                return false;
            }
            return true;
        }

        // --- 준비 시작 ---

        private void HostBeginPreparation()
        {
            if (!HostValidateSpawnSetup(out string error))
            {
                // 시작을 멈추고 사유를 복제하는 것은 Network의 시작 조건 검사 훅이 한다
                // (같은 함수를 부른다). 여기서는 스폰만 건너뛴다.
                Debug.LogError($"[NetworkMatchSpawner] 스폰 검증 실패 — 경기를 시작할 수 없다: {error}", this);
                return;
            }

            HostInitializeRosterAndIssue();

            SpawnCandidate safePoint = PickUniform(CollectValidPoints(InteractionSpawnKind.Safe));
            NetworkObject safe = Runner.Spawn(_safePrefab.GetComponent<NetworkObject>(), safePoint.Position, YawOnly(safePoint.Rotation));
            // 돈보따리는 금고 안에서 시작한다(장부 초기값 InSafe) — 실물도 금고 자리에 둔다.
            Runner.Spawn(_moneyBagPrefab.GetComponent<NetworkObject>(), safe.transform.position, safe.transform.rotation);

            SpawnCandidate sewerPoint = PickUniform(CollectValidPoints(InteractionSpawnKind.Sewer));
            Runner.Spawn(_sewerPrefab.GetComponent<NetworkObject>(), sewerPoint.Position, YawOnly(sewerPoint.Rotation));

            HostSpawnMapEquipment();
            PreparationSpawned = true;
        }

        // 도둑 명부(종료 판정)·기본 무기(전원)·집주인 레고 — 역할이 확정된 전원을 훑는다.
        private void HostInitializeRosterAndIssue()
        {
            List<int> thieves = new List<int>();
            List<(int actorId, PlayerRole role)> roster = new List<(int, PlayerRole)>();
            foreach (PlayerRef player in Runner.ActivePlayers)
            {
                int actorId = ActorIds.From(player);
                if (!_context.TryGetRole(actorId, out PlayerRole role))
                {
                    Debug.LogWarning($"[NetworkMatchSpawner] 역할 미확정 배우 {actorId} — 명부·지급에서 제외", this);
                    continue;
                }
                roster.Add((actorId, role));
                if (role == PlayerRole.Thief)
                {
                    thieves.Add(actorId);
                }
            }

            if (_context.MatchAuthority != null)
            {
                try
                {
                    _context.MatchAuthority.HostInitializeMatch(thieves);
                }
                catch (ArgumentException e)
                {
                    // 도둑이 0명인 판(단독 검증·전원 이탈 뒤 시작)은 종료 판정을 세울 수 없다 —
                    // 코어가 던지는 게 맞지만, 그 예외가 금고·하수구 스폰까지 죽여선 안 된다.
                    // 판정 없는 판으로 계속 가고(IsMatchReady 거짓 = 어댑터가 기존 동작 유지) 기록만 남긴다.
                    Debug.LogError($"[NetworkMatchSpawner] 종료 판정 명부를 세우지 못했다(도둑 {thieves.Count}명): {e.Message}", this);
                }
            }
            else
            {
                Debug.LogWarning("[NetworkMatchSpawner] 종료 판정 어댑터가 없다 — 명부가 서지 않는다", this);
            }

            // <b>마취총 탄창은 도둑 수에 비례한다</b>(사용자 확정 2026-09-21 "3x 도둑수").
            // 잡아야 할 사람이 늘면 재울 기회도 같이 늘어야 한다 — 집주인 체력이 도둑 수를
            // 따라가는 것과 같은 축이다. 명부가 선 <b>직후, 무기를 쥐여 주기 전</b>이 이 값을
            // 정할 자리다(탄약은 첫 발사 때 이 용량으로 채워진다).
            if (thieves.Count > 0)
            {
                _context.WeaponAmmo.TranquilizerAmmoOverride = _tranquilizerAmmoPerThief * thieves.Count;
            }

            for (int i = 0; i < roster.Count; i++)
            {
                (int actorId, PlayerRole role) = roster[i];
                EquipmentKind basicWeapon = role == PlayerRole.Homeowner
                    ? EquipmentKind.TranquilizerGun   // "집주인의 기본 무기는 마취총이다"
                    : EquipmentKind.TaserGun;         // "도둑의 기본 무기는 테이저건이며"
                try
                {
                    _context.Equipment.GrantBasicWeapon(actorId, basicWeapon);
                }
                catch (InvalidOperationException e)
                {
                    // 호출 순서 문제(중복 지급·칸 없음)는 코어가 던진다 — 틱을 죽이지 않고 기록한다.
                    Debug.LogError($"[NetworkMatchSpawner] 기본 무기 지급 실패 배우 {actorId}: {e.Message}", this);
                }
                if (role == PlayerRole.Homeowner && _initialCableTies > 0)
                {
                    int ties = _context.Equipment.GrantCableTies(actorId, _initialCableTies);
                    if (ties < _initialCableTies)
                    {
                        Debug.LogWarning($"[NetworkMatchSpawner] 케이블타이 초기 지급 {ties}/{_initialCableTies} — 최대 중첩이 지급량보다 작다", this);
                    }
                }
                if (role == PlayerRole.Homeowner && _initialTrapCountPerKind > 0)
                {
                    foreach (TrapKind kind in Enum.GetValues(typeof(TrapKind)))
                    {
                        if (kind == TrapKind.None)
                        {
                            continue;
                        }
                        // 인스펙터 값이 기본과 다르면 그것이 전 종류에 우선한다(수동 조정·검증용).
                        // 기본 그대로면 종류별 표를 쓴다.
                        int want = _initialTrapCountPerKind == DefaultInitialTrapCountPerKind
                            ? DefaultInitialCountFor(kind)
                            : _initialTrapCountPerKind;
                        int granted = _context.TrapInventory.Grant(actorId, kind, want);
                        if (granted < want)
                        {
                            Debug.LogWarning($"[NetworkMatchSpawner] {kind} 초기 지급 {granted}/{want} — 소지 한도가 지급량보다 작다", this);
                        }
                    }
                }
            }
        }

        // "맵 장비와 추가 함정은 지정된 생성 지점에서 설정된 후보 목록 중 무작위로 등장한다"
        // — 지점마다 하나, 무작위인 것은 자리다. 계획은 코어(MapEquipmentSpawnPlan).
        private void HostSpawnMapEquipment()
        {
            if (_context.EquipmentManager == null)
            {
                Debug.LogWarning("[NetworkMatchSpawner] 장비 매니저가 없다 — 맵 장비가 서지 않는다", this);
                return;
            }
            List<SpawnCandidate> points = InteractionSpawnPoint.CollectInScene(gameObject.scene, InteractionSpawnKind.GroundItem, Runner.GetPhysicsScene(), _rng);
            MapEquipmentSpawnSettings settings;
            try
            {
                settings = new MapEquipmentSpawnSettings(
                    _cableTieCount, _scissorsCount, _crowbarMin, _crowbarMax, _meleeMinimum, _freeCandidates ?? Array.Empty<EquipmentKind>());
            }
            catch (ArgumentException e)
            {
                Debug.LogError($"[NetworkMatchSpawner] 맵 장비 설정 오류 — 맵 장비를 세우지 않는다: {e.Message}", this);
                return;
            }
            MapEquipmentSpawnPlan plan = MapEquipmentSpawnPlan.Build(points.Count, settings, _rng);
            if (plan.IsShort)
            {
                Debug.LogWarning(
                    $"[NetworkMatchSpawner] 맵 장비 지점 부족({points.Count}곳) — 케이블타이 {plan.CableTiesPlaced}/{_cableTieCount}, 가위 {plan.ScissorsPlaced}/{_scissorsCount}, " +
                    $"빠루 {plan.CrowbarsPlaced}/{plan.CrowbarsWanted}, 근접 무기 {plan.MeleePlaced}/{_meleeMinimum}", this);
            }
            foreach (MapEquipmentAssignment assignment in plan.Assignments)
            {
                SpawnCandidate point = points[assignment.PointIndex];
                _context.EquipmentManager.HostCreateGroundItem(assignment.Kind, point.Position);
            }
        }

        // 마커 회전은 Y축(바라보는 방향)만 쓴다. 맵 층이 마커를 기울여 놓아도 실물이 눕거나 서지 않는다
        // — 금고·하수구·자동차는 전부 바닥에 놓이는 물건이라 기울기는 언제나 실수다.
        private static Quaternion YawOnly(Quaternion rotation)
        {
            return Quaternion.Euler(0f, rotation.eulerAngles.y, 0f);
        }

        // --- 탈출 개방 ---

        private void HostOpenEscape()
        {
            if (!PreparationSpawned || _escapeCarPrefab == null)
            {
                // 준비 스폰이 안 된 판(검증 실패)에는 자동차도 세우지 않는다 — 어차피 국면이 준비에 머무른다.
                return;
            }
            List<SpawnCandidate> points = InteractionSpawnPoint.CollectInScene(gameObject.scene, InteractionSpawnKind.EscapeCar, Runner.GetPhysicsScene(), _rng);
            if (points.Count == 0)
            {
                Debug.LogError("[NetworkMatchSpawner] 자동차 고정 탈출 구역 표시가 없다 — 자동차 탈출이 열리지 않는다", this);
                return;
            }
            if (points.Count > 1)
            {
                Debug.LogWarning($"[NetworkMatchSpawner] 자동차 탈출 구역 표시가 {points.Count}곳 — 고정 위치는 하나다. 첫 번째를 쓴다", this);
            }
            SpawnCandidate point = points[0];
            Runner.Spawn(_escapeCarPrefab.GetComponent<NetworkObject>(), point.Position, YawOnly(point.Rotation));
            EscapeCarSpawned = true;
        }

        // --- 시간 종료 ---

        // 국면이 종료로 바뀌었는데 판정이 아직 열려 있다 = 경찰 도착. 조기 종료로 끝난
        // 판이면 이미 닫혀 있어 아무 일도 없다. 같은 틱의 탈출 완료는 시간 창이 먼저
        // 닫혀(EscapeTimeWindow) 스스로 취소되므로 순서 충돌이 없다.
        private void HostHandleTimeEnd()
        {
            NetworkMatchAuthority match = _context.MatchAuthority;
            if (match == null || !match.IsMatchReady || _context.Match.IsEnded)
            {
                return;
            }
            match.HostResolvePoliceArrival();
        }

        // --- 후보 ---

        private static int DefaultCandidateBlockingMask()
        {
            int mask = 1 << LayerMask.NameToLayer("Default");
            int environment = LayerMask.NameToLayer(InteractionLayers.EnvironmentLayerName);
            if (environment >= 0)
            {
                mask |= 1 << environment;
            }
            return mask;
        }

        private List<SpawnCandidate> CollectValidPoints(InteractionSpawnKind kind)
        {
            List<SpawnCandidate> points = InteractionSpawnPoint.CollectInScene(gameObject.scene, kind, Runner.GetPhysicsScene(), _rng);
            // 마스크가 비어 있으면 검사를 건너뛰는 게 아니라 기본 장애물(Default + Environment)로 본다.
            // 가구·플레이어·함정은 전부 Default 레이어라 따로 요청할 레이어가 없다(실측 2026-09-04).
            int mask = _candidateBlockingLayers.value != 0 ? _candidateBlockingLayers.value : DefaultCandidateBlockingMask();
            List<SpawnCandidate> valid = new List<SpawnCandidate>(points.Count);
            // 러너의 물리 씬 — 멀티피어 모드에서 전역 Physics는 다른 씬을 본다. 겹침 유무만
            // 필요하므로 버퍼 1칸이면 된다.
            PhysicsScene physics = Runner.GetPhysicsScene();
            // 검사 구는 바닥에서 반경만큼 띄운다 — 지점은 바닥 위에 찍히므로 바닥 자체에 걸리면 안 된다.
            Vector3 lift = Vector3.up * (_candidateClearRadius + 0.05f);
            for (int i = 0; i < points.Count; i++)
            {
                // "유효하지 않은 후보에는 생성하지 않는다" — 겹치는 자리는 뺀다.
                int overlaps = physics.OverlapSphere(points[i].Position + lift, _candidateClearRadius, _overlapBuffer,
                    mask, QueryTriggerInteraction.Ignore);
                if (overlaps == 0)
                {
                    valid.Add(points[i]);
                }
            }
            return valid;
        }

        // "유효 후보 중 하나를 균등한 확률로 선택" — 호출자가 비어 있지 않음을 보장한다.
        private SpawnCandidate PickUniform(List<SpawnCandidate> points)
        {
            return points[_rng.Next(points.Count)];
        }
    }
}
