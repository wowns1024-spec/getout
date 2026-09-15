using GetOut.Core;
using GetOut.Network;
using UnityEngine.SceneManagement;

namespace GetOut.UI
{
    public sealed class InGameMenuNetworkContext : IInGameMenuRuntimeContext
    {
        private readonly NetworkServices _services;
        private readonly Scene _scene;
        public InGameMenuNetworkContext(NetworkServices services, Scene scene) { _services = services; _scene = scene; }
        public int SceneHandle => _scene.handle;
        public string ContextId => _services == null ? "" : _services.GetInstanceID() + ":" + SceneHandle;
        public bool Ready => _services != null && _services == NetworkServices.Instance && _scene.isLoaded &&
            LocalAvatarCamera.IsReady(SceneHandle) && _services.IsMatchPhaseReady && !string.IsNullOrEmpty(LeavePolicy);
        public string LeavePolicy
        {
            get
            {
                if (_services == null) return "";
                string policy = ""; int count = 0;
                foreach (var player in _services.MatchParticipants)
                {
                    if (!player.IsSelf) continue;
                    count++;
                    policy = player.IsHost ? "host" : player.Role == FinalRole.Homeowner ? "homeowner" : player.Role == FinalRole.Thief ? "thief" : "";
                }
                return count == 1 ? policy : "";
            }
        }
        public void RequestLeave()
        {
            // 확정 결과를 만들거나 로비용 권한을 우회하지 않고 세션 범위 API를 사용한다.
            if (Ready) _services.RequestLeaveSession();
        }
    }
}
