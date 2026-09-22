using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 결과 조립기를 씬에서 돌리는 몸 — 모든 피어에서 돈다(조립이 피어 로컬이라서). 설치 컴포넌트가
    // PrepBoundaryGate 와 같은 문법으로 붙인다. 이 씬의 것이라 씬이 내려가면 같이 내려가고, 그때 핸들을 놓는다.
    //
    // 종료 판정 어댑터가 컨텍스트에 등록되는 시점(Spawned)이 이 컴포넌트의 Start 보다 늦을 수 있어
    // 조립기는 지연 생성한다 — 어댑터가 보이는 첫 프레임에 만든다.
    //
    // Fusion 틱이 아니라 Update 다. 읽는 값이 전부 복제 값이고 게시는 로컬 호출이라 시뮬레이션 틱에 맞출
    // 이유가 없고, 재시도 간격은 벽시계로 잰다.
    [DisallowMultipleComponent]
    public sealed class MatchResultAssemblerDriver : MonoBehaviour
    {
        // 재시도 간격 — 종료 직후 복제가 덜 온 구간에서 거절 로그를 매 프레임 남기지 않기 위한 값.
        // Network 의 실패 시계가 5초라 그 안에 여러 번 돈다.
        [SerializeField] private float _retryIntervalSeconds = 0.25f;

        private InteractionLedgerContext _context;
        private IMatchResultSurface _surface;
        private MatchResultAssembler _assembler;
        private bool _reported;

        public static MatchResultAssemblerDriver GetOrAttach(GameObject host, InteractionLedgerContext context, IMatchResultSurface surface)
        {
            MatchResultAssemblerDriver driver = host.GetComponent<MatchResultAssemblerDriver>();
            if (driver == null)
            {
                driver = host.AddComponent<MatchResultAssemblerDriver>();
            }
            driver._context = context;
            driver._surface = surface;
            return driver;
        }

        // 지금 조립기의 상태 — 실측·하네스가 읽는다. 아직 안 만들어졌으면 Pending.
        public MatchResultAssembler.Phase State => _assembler != null ? _assembler.State : MatchResultAssembler.Phase.Pending;

        private void Update()
        {
            if (_surface == null || _context == null)
            {
                return; // 세션 없는 단독 검증 — 올릴 곳이 없다
            }
            if (_assembler == null)
            {
                NetworkMatchAuthority authority = _context.MatchAuthority;
                if (authority == null)
                {
                    return; // 어댑터가 아직 Spawned 전이다
                }
                _assembler = new MatchResultAssembler(authority, _surface, _retryIntervalSeconds);
            }
            _assembler.Tick(Time.unscaledTimeAsDouble);
            Report();
        }

        private void Report()
        {
            if (_reported || _assembler.State == MatchResultAssembler.Phase.Pending)
            {
                return;
            }
            _reported = true;
            if (_assembler.State == MatchResultAssembler.Phase.Published)
            {
                Debug.Log($"[MatchResultAssemblerDriver] 경기 결과를 게시했다 — 시도 {_assembler.PublishAttempts}회", this);
                return;
            }
            // 중단은 조용히 넘기지 않는다 — 결과 화면이 빈손이 되는 원인이 여기 있다.
            Debug.LogWarning($"[MatchResultAssemblerDriver] 경기 결과 게시를 중단했다 — {_assembler.AbortReason} (시도 {_assembler.PublishAttempts}회)", this);
        }

        private void OnDestroy()
        {
            // 씬이 내려간다 — 핸들을 놓는다. Network 도 전환 시작에서 같이 닫지만, 놓는 쪽이 놓는 것이 맞다.
            _assembler?.Release();
        }
    }
}
