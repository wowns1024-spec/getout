using GetOut.Network;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 경기 접합부 설치 — 씬의 장부 컨텍스트에 국면·시계 브리지를 꽂고, 시작 조건 검사를
    // Network에 등록한다. RoleSourceInstaller와 같은 자리(살림 묶음 프리팹)에 붙는다.
    //
    // 시작 조건 검사는 지연 해석이다 — 등록은 Start에서 하지만 검사는 준비→침입 전이
    // 직전(Network 쪽 시점)에 불리고, 그때 스포너는 이미 Spawned가 끝나 컨텍스트에
    // 등록돼 있다. 스포너가 없으면(살림 묶음 미배치·단독 검증) null = 통과 — 검증할
    // 것이 없는 씬에서 경기를 막지 않는다.
    //
    // 이탈 통보(PlayerLeftMatch)는 Network 티켓-174가 착륙하면 여기서 구독한다.
    [DisallowMultipleComponent]
    public sealed class MatchBridgeInstaller : MonoBehaviour
    {
        [SerializeField] private InteractionLedgerContext _context;

        private NetworkServices _services;

        private void Start()
        {
            if (_context == null)
            {
                _context = InteractionLedgerContext.FindInScene(gameObject.scene);
            }
            if (_context == null)
            {
                Debug.LogWarning("[MatchBridgeInstaller] 장부 컨텍스트가 씬에 없다 — 국면·시계가 배선되지 않는다");
                return;
            }
            _services = NetworkServices.Instance;
            if (_services == null)
            {
                // 세션 없이 씬을 직접 연 단독 검증 — 스포너의 [테스트전용] 자체 시계가 그 씬을 살린다.
                return;
            }
            _context.MatchPhaseBridge = new NetworkServicesMatchBridge(_services);
            _services.RegisterMatchStartCheck(CheckMatchStart);
        }

        private void OnDestroy()
        {
            // 씬이 내려가면 검사도 같이 내린다 — NetworkServices는 씬을 넘어 살아서
            // 안 풀면 사라진 스포너를 가리키는 검사가 남는다.
            if (_services != null)
            {
                _services.RegisterMatchStartCheck(null);
            }
        }

        // null = 통과, 문자열 = 그 사유로 시작 차단(Network가 준비 국면에 머무르고 사유를 복제).
        private string CheckMatchStart()
        {
            NetworkMatchSpawner spawner = _context != null ? _context.MatchSpawner : null;
            if (spawner == null)
            {
                return null;
            }
            return spawner.HostValidateSpawnSetup(out string error) ? null : error;
        }
    }
}
