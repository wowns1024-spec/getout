using System;
using GetOut.Network;

namespace GetOut.Interaction.Network
{
    // 경기 국면·시계 브리지 — NetworkServices의 경기 백엔드 조회를 이쪽 계약으로 옮긴다.
    // NetworkServices는 씬을 넘어 사는 오브젝트라 인스펙터 참조가 안 되고, 설치 컴포넌트가
    // Instance로 찾아 이 브리지를 만든다(RoleSnapshotSource와 같은 문법).
    //
    // 국면 이름 번역은 여기 한 곳이다 — Network의 MatchPhase가 늘면 여기서 던져
    // 조용히 Unknown으로 새지 않게 한다(RoleMapping의 Unassigned 거부와 같은 이유).
    public sealed class NetworkServicesMatchBridge : IMatchPhaseBridge
    {
        private readonly NetworkServices _services;

        public NetworkServicesMatchBridge(NetworkServices services)
        {
            _services = services ?? throw new ArgumentNullException(nameof(services));
        }

        // 백엔드가 서기 전에는 Unknown — NetworkServices는 그때 Preparation을 기본값으로
        // 돌려주지만, 이쪽은 "모름"과 "준비"를 갈라야 준비 스폰을 두 번 시작하지 않는다.
        public MatchStage CurrentStage
        {
            get
            {
                if (!_services.IsMatchPhaseReady)
                {
                    return MatchStage.Unknown;
                }
                return Translate(_services.CurrentMatchPhase);
            }
        }

        public bool TryGetMatchElapsedSeconds(out float seconds)
            => _services.TryGetMatchElapsedSeconds(out seconds);

        public bool TryEndMatch() => _services.TryEndMatch();

        // 경기 번호 — 경기 결과 표면(Network 343)이 내는 NetworkServices.TryGetCurrentMatchId 와
        // MatchId.ToNetworkValue 를 여기서 int 로 옮긴다. 그 API 가 아직 이쪽 기준 브랜치에 없어
        // (Network 구현 완료·병합 전, 2026-09-14) 지금은 언제나 거짓이다 — 명부는 번호 없이 서고
        // 보류가 열린 채 경기가 끝난다. API 가 들어오면 잇는 곳은 이 메서드 하나다:
        // 백엔드가 붙어 있어 조회가 참이면 그 번호의 ToNetworkValue() 를 내준다.
        public bool TryGetCurrentMatchId(out int networkValue)
        {
            networkValue = MatchIdStamp.NotSet;
            return false;
        }

        private static MatchStage Translate(MatchPhase phase)
        {
            switch (phase)
            {
                case MatchPhase.Preparation: return MatchStage.Preparation;
                case MatchPhase.Intrusion: return MatchStage.Intrusion;
                case MatchPhase.Escape: return MatchStage.Escape;
                case MatchPhase.Ended: return MatchStage.Ended;
                default:
                    throw new ArgumentOutOfRangeException(nameof(phase), phase, "번역표가 모르는 국면이다 — MatchStage와 같이 고쳐야 한다.");
            }
        }
    }
}
