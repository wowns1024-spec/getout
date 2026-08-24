using System.Threading.Tasks;

namespace GetOut.Network
{
    /// <summary>
    /// 세션 시작을 실제로 수행하는 계층. Fusion 구현이 이 인터페이스를 채운다.
    /// 흐름 로직(<see cref="SessionCoordinator"/>)과 Fusion 을 갈라놓는 경계이며,
    /// 테스트에서는 가짜 구현을 끼워 넣어 실패 경로를 재현한다.
    /// </summary>
    public interface ISessionBackend
    {
        /// <summary>Host 로 세션을 시작한다. <paramref name="sessionName"/> 은 방 코드를 그대로 사용한다.</summary>
        Task<SessionStartOutcome> StartHostAsync(string sessionName);

        /// <summary>Client 로 기존 세션에 참가한다.</summary>
        Task<SessionStartOutcome> StartClientAsync(string sessionName);
    }
}
