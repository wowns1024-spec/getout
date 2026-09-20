using Fusion;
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
    // 이탈 통보(NetworkServices.PlayerLeftSession)도 여기서 구독한다 — 발행은 아바타
    // 디스폰 전이라 마지막 위치를 Runner.TryGetPlayerObject로 읽을 수 있고, 못 읽으면
    // 위치 없는 입구로 간다(장비는 드롭 대신 소멸). 세션 범위 이벤트라 로비 이탈에도
    // 오지만 이 컴포넌트는 경기 씬에만 있고, Host 가드는 HostHandlePlayerLeft 한 곳이다.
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
            // 준비 국면 경계 벽 — 모든 피어에서 서야 하므로 권한을 가리지 않는 이 자리에 붙인다.
            // 세션이 없어 아래에서 돌아가는 단독 검증에서도 붙여 둔다(국면 공급자가 없으면
            // 스스로 벽을 세우지 않고 경고만 남긴다).
            PrepBoundaryGate.GetOrAttach(gameObject, _context);

            _services = NetworkServices.Instance;
            if (_services == null)
            {
                // 세션 없이 씬을 직접 연 단독 검증 — 스포너의 [테스트전용] 자체 시계가 그 씬을 살린다.
                return;
            }
            _context.MatchPhaseBridge = new NetworkServicesMatchBridge(_services);
            // 경기 결과 조립·게시 — 모든 피어에서 돈다(명부의 「나」가 피어마다 다르다). 세션이 있어야
            // 올릴 곳이 있으므로 위의 단독 검증 조기 반환 뒤에 붙인다.
            MatchResultAssemblerDriver.GetOrAttach(gameObject, _context, new NetworkServicesResultSurface(_services));
            _services.RegisterMatchStartCheck(CheckMatchStart);
            _services.PlayerLeftSession += HandleLeft;
        }

        private void OnDestroy()
        {
            // 씬이 내려가면 검사도 같이 내린다 — NetworkServices는 씬을 넘어 살아서
            // 안 풀면 사라진 스포너를 가리키는 검사가 남는다.
            // 이탈 구독도 같이 푼다 — 안 풀면 파괴된 컴포넌트의 핸들러가 다음 이탈에 불린다.
            if (_services != null)
            {
                _services.UnregisterMatchStartCheck(CheckMatchStart);
                _services.PlayerLeftSession -= HandleLeft;
            }
        }

        // 이탈 정리 입구 — 위치를 읽을 수 있으면 위치 있는 입구(장비 드롭), 아니면 없는 입구.
        // 클라이언트에서도 불리지만 HostHandlePlayerLeft가 StateAuthority로 거른다.
        private void HandleLeft(PlayerRef player)
        {
            NetworkMatchAuthority authority = _context != null ? _context.MatchAuthority : null;
            if (authority == null)
            {
                return;
            }
            NetworkRunner runner = authority.Runner;
            if (runner != null
                && runner.TryGetPlayerObject(player, out NetworkObject body)
                && body != null)
            {
                authority.HostHandlePlayerLeft(player, body.transform.position);
                return;
            }
            authority.HostHandlePlayerLeft(player);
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
