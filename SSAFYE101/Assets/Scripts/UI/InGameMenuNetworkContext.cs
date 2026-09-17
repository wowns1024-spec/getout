using GetOut.Core;
using GetOut.Interaction;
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
        /// <summary>
        /// 이 경기에 자리를 갖고 있는가 — <b>메뉴가 서야 하는 조건</b>.
        ///
        /// <para>
        /// 아바타 카메라만 보면 <b>관전자가 메뉴를 못 연다.</b> 탈출·체포로 아바타가 디스폰되면
        /// <c>LocalAvatarCamera</c> 가 꺼지는데, 그 사람은 여전히 세션 안에 있고
        /// <b>경기를 나갈 방법이 그 메뉴뿐이다.</b> 나가기가 막히면 앱을 강제 종료하는 수밖에 없다.
        /// </para>
        ///
        /// <para>
        /// 경기가 끝난 뒤는 넣지 않는다 — <see cref="SpectatorEntryRules.ShouldSpectate"/> 가
        /// <c>IsEnded</c> 를 걸러낸다. 그때는 <b>결과 화면이 제 나가기를 갖고 있다.</b>
        /// </para>
        /// </summary>
        public static bool HasSeat(int sceneHandle)
            => LocalAvatarCamera.IsReady(sceneHandle)
               || SpectatorEntryRules.ShouldSpectate(MatchOutcomeFeed.Get(sceneHandle));

        public bool Ready => _services != null && _services == NetworkServices.Instance && _scene.isLoaded &&
            HasSeat(SceneHandle) && _services.IsMatchPhaseReady && !string.IsNullOrEmpty(LeavePolicy);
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
