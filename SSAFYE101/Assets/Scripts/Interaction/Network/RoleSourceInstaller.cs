using Fusion;
using GetOut.Network;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GetOut.Interaction.Network
{
    // 세션 실물 공급 설치 — 씬의 장부 컨텍스트에 역할(RoleSnapshotSource)과 상태이상
    // (IncapacitationQuerySource) 공급자를 꽂는다. 둘 다 세션이 있어야 값이 있는 공급자라
    // 설치 지점을 하나로 둔다(프리팹에 붙는 컴포넌트를 늘리지 않는다).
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
                Debug.LogWarning("[RoleSourceInstaller] 장부 컨텍스트가 씬에 없다 — 역할·상태이상 공급이 배선되지 않는다");
                return;
            }

            // 상태이상 — 러너는 조회 시점마다 이 오브젝트가 "지금" 속한 씬으로 찾는다. Start에서 씬 핸들을
            // 붙잡아 두면 멀티피어 모드에서 죽는다: Fusion이 로드한 씬의 오브젝트를 러너 씬으로 옮기므로 그
            // 핸들에는 러너가 없고 공급자가 영영 "상태 없음"으로 답했다(2026-09-06 플레이 실측 — 자는 집주인의
            // 손 바꾸기가 통과했고, 같은 공급자를 읽는 홀드 취소·기절 대상 판정·강제 드롭·강제 하차도 전부
            // 잠자고 있었다). 세션 없는 단독 검증에서는 러너가 없어 "상태 없음"으로 답한다(스텁과 같은 값).
            var incapacitation = new IncapacitationQuerySource(
                () => this != null ? NetworkRunner.GetRunnerForGameObject(gameObject) : null);
            _context.KnockoutSource = incapacitation;
            _context.IncapacitationSource = incapacitation;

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
