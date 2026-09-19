using System.Collections.Generic;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 준비 국면에만 서는 경계 벽 — 맵이 그린 볼륨을 국면에 맞춰 세우고 내린다.
    //
    // "60초 준비 시간 동안 도둑은 집 밖 준비 구역에 머물며 집 안으로 진입할 수 없다" /
    // "도둑 준비 구역과 집주인의 집·마당 준비 구역은 물리적으로 분리해 준비시간 동안 서로
    // 진입하거나 방해할 수 없게 한다"(GAME_RULES 372·375행). 맵 층이 볼륨을 그리고
    // (PrepBoundary 레이어), 언제 서는지는 여기가 정한다 — TrapSurface 와 같은 문법이다.
    //
    // <b>복제도 RPC도 없다.</b> 국면은 복제 값이라 피어마다 같은 값을 읽는다. 각자 자기 씬의
    // 콜라이더를 스스로 토글하면 결과가 같으므로 주고받을 것이 없다. <b>모든 피어에서 서야
    // 한다</b>는 것이 중요하다 — 이동은 Host 만 도는 것이 아니라 예측으로 전 피어에서 돌고
    // (PlayerMovementController.controller.Move 에 권한 가드가 없다), 벽이 없는 피어에서는
    // 제 화면에서만 통과했다가 되밀리는 고무줄이 된다.
    //
    // <b>전용 레이어여야 하는 이유.</b> 스폰 후보 유효성 검사가 Default+Environment 를 장애물로
    // 보고 트리거를 무시한다(NetworkMatchSpawner.CollectValidPoints). 벽을 그 레이어에 두면
    // 실체로 세우는 순간 금고·하수구·장비 후보가 통째로 덮여 "유효한 금고 후보 지점이 없다"로
    // 경기가 시작되지 않는다. Level 에 레이어를 따로 요청한 것이 이 때문이다.
    [DisallowMultipleComponent]
    public sealed class PrepBoundaryGate : MonoBehaviour
    {
        // 맵과 맺은 계약. 이 레이어에 있는 콜라이더가 곧 경계 볼륨이다.
        public const string LayerName = "PrepBoundary";

        private InteractionLedgerContext _context;
        private readonly List<Collider> _walls = new List<Collider>();
        private bool _standing;
        private bool _warnedMissing;
        private bool _warnedNoBridge;

        // 설치 컴포넌트가 부른다(MatchBridgeInstaller) — 프리팹·씬 배선 없이 붙는다.
        // AimProbe.GetOrAttach 와 같은 문법이다.
        public static PrepBoundaryGate GetOrAttach(GameObject host, InteractionLedgerContext context)
        {
            PrepBoundaryGate gate = host.GetComponent<PrepBoundaryGate>();
            if (gate == null)
            {
                gate = host.AddComponent<PrepBoundaryGate>();
            }
            gate._context = context;
            return gate;
        }

        private void Start()
        {
            if (_context == null)
            {
                _context = InteractionLedgerContext.FindInScene(gameObject.scene);
            }
            Collect();
        }

        // 자기 씬만 훑는다 — 멀티피어 에디터 검증에서 다른 피어 씬의 벽을 잡으면 남의 화면을
        // 막는다(InteractionSpawnPoint.CollectInScene 과 같은 이유).
        private void Collect()
        {
            _walls.Clear();
            int layer = LayerMask.NameToLayer(LayerName);
            if (layer < 0)
            {
                WarnMissing($"레이어 '{LayerName}' 이 프로젝트에 없다 — 맵이 경계 볼륨을 그렸는지, TagManager 에 레이어가 있는지 확인할 것");
                return;
            }
            foreach (Collider collider in FindObjectsByType<Collider>(FindObjectsSortMode.None))
            {
                if (collider.gameObject.layer != layer || collider.gameObject.scene != gameObject.scene)
                {
                    continue;
                }
                // 맵은 씬 편집 중에 보이라고 트리거로 그려 둔다. 벽으로 쓰려면 실체여야 한다 —
                // 트리거는 CharacterController 를 막지 않는다.
                collider.isTrigger = false;
                collider.enabled = false;
                _walls.Add(collider);
            }
            if (_walls.Count == 0)
            {
                WarnMissing($"'{LayerName}' 레이어에 콜라이더가 없다 — 준비 시간에 도둑을 막을 벽이 서지 않는다");
            }
            _standing = false;
        }

        private void Update()
        {
            if (_walls.Count == 0)
            {
                return;
            }
            Apply(ReadStage() == MatchStage.Preparation);
        }

        private MatchStage ReadStage()
        {
            IMatchPhaseBridge bridge = _context != null ? _context.MatchPhaseBridge : null;
            if (bridge != null)
            {
                return bridge.CurrentStage;
            }
            // 브리지가 없으면 국면을 모른다. 벽을 세우지 않는 쪽으로 기운다 — 잘못 세우면
            // 맵이 잠겨 아무도 못 움직이지만, 안 세우면 준비 분리만 빠진다.
            if (!_warnedNoBridge)
            {
                _warnedNoBridge = true;
                Debug.LogWarning("[PrepBoundaryGate] 국면 공급자가 없다 — 경계 벽이 서지 않는다(세션 없이 씬을 직접 연 경우 정상)", this);
            }
            return MatchStage.Unknown;
        }

        private void Apply(bool standing)
        {
            if (standing == _standing)
            {
                return;
            }
            _standing = standing;
            for (int i = 0; i < _walls.Count; i++)
            {
                if (_walls[i] != null)
                {
                    _walls[i].enabled = standing;
                }
            }
        }

        // 벽이 안 서는 것은 화면에서 "아무 일도 안 일어남"으로만 보인다 — 조용히 넘기지 않는다.
        private void WarnMissing(string reason)
        {
            if (_warnedMissing)
            {
                return;
            }
            _warnedMissing = true;
            Debug.LogWarning("[PrepBoundaryGate] " + reason, this);
        }
    }
}
