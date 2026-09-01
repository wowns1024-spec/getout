using GetOut.Network;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 역할 공급 설치 — 씬의 장부 컨텍스트에 RoleSnapshotSource를 꽂는다.
    // NetworkServices는 씬을 넘어 사는 오브젝트(DontDestroyOnLoad)라 인스펙터로
    // 참조할 수 없어 Instance로 찾는다.
    //
    // 스냅샷은 씬 전환 직전에 찍히고 브리지는 조회 시점마다 읽으므로 설치 순서를
    // 기다릴 필요가 없다 — 이벤트 대기 없이 Start 한 번이면 된다.
    [DisallowMultipleComponent]
    public sealed class RoleSourceInstaller : MonoBehaviour
    {
        [SerializeField] private InteractionLedgerContext _context;

        private void Start()
        {
            if (_context == null)
            {
                _context = InteractionLedgerContext.FindInScene(gameObject.scene);
            }
            if (_context == null)
            {
                Debug.LogWarning("[RoleSourceInstaller] 장부 컨텍스트가 씬에 없다 — 역할 공급이 배선되지 않는다");
                return;
            }
            NetworkServices services = NetworkServices.Instance;
            if (services == null)
            {
                // 세션 없이 씬을 직접 연 단독 검증 — 컨텍스트의 [테스트전용] 폴백이 그 씬을 살린다.
                return;
            }
            _context.RoleSource = new RoleSnapshotSource(services);
        }
    }
}
