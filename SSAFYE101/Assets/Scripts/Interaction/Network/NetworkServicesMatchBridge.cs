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

        // 경기 번호 — Network 의 MatchId 를 복제용 int 로 옮기는 자리. 백엔드가 붙어 있을 때만 참이고,
        // 유효한 번호의 ToNetworkValue() 는 0 이 아니다(Network 확인 2026-09-14: IsValid 가 곧 값≠0).
        // 그래서 0 을 「미설정」으로 쓰는 MatchIdStamp 와 어긋나지 않는다.
        public bool TryGetCurrentMatchId(out int networkValue)
        {
            if (_services.TryGetCurrentMatchId(out MatchId matchId))
            {
                networkValue = matchId.ToNetworkValue();
                return true;
            }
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
