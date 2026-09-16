using GetOut.Core;
using GetOut.Network;
using UnityEngine.SceneManagement;

namespace GetOut.UI
{
    /// <summary>기존 공개값만 읽는다. MoneyBag·개인 결과의 미제공 계약을 임의로 보완하지 않는다.</summary>
    public sealed class NetworkEscapeObjectiveContext
    {
        private readonly Scene _scene;
        private NetworkServices _services;
        private MatchId _matchId;
        private string _contextId;
        private int _generation;

        public NetworkEscapeObjectiveContext(Scene scene) => _scene = scene;

        public EscapeObjectiveMatchState Read()
        {
            var services = NetworkServices.Instance;
            if (!ReferenceEquals(_services, services))
            {
                _services = services;
                _matchId = MatchId.None;
                _generation++;
            }
            if (services == null || !_scene.isLoaded || !services.IsMatchPhaseReady ||
                !services.TryGetCurrentMatchId(out var matchId) ||
                !services.TryGetParticipants(matchId, out var participants)) return default;

            // S325와 같은 원자적 국면/시계 표면. 명부도 같은 경기 번호인지 재확인한다.
            var match = services.CurrentMatchSnapshot;
            if (!match.HasClock || !services.TryGetCurrentMatchId(out var after) || after != matchId) return default;
            if (_matchId != matchId)
            {
                _matchId = matchId;
                _contextId = _scene.handle + ":" + _generation + ":" + matchId;
            }
            var role = FinalRole.Unassigned;
            int selfCount = 0;
            foreach (var participant in participants)
            {
                if (!participant.IsSelf) continue;
                selfCount++;
                role = participant.Role;
            }
            if (selfCount != 1) role = FinalRole.Unassigned;
            // 카메라 상실 시 개인 플레이 목표를 숨긴다. CanSpectate=false를 생존으로 추정하지 않는다.
            bool visible = LocalAvatarCamera.IsReady(_scene.handle) && !InputFocus.IsUiFocused(_scene.handle);
            return new EscapeObjectiveMatchState(_contextId, match, role, true, visible);
        }
    }
}
