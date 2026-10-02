using GetOut.Network;
using Steamworks;
using UnityEngine;

namespace GetOut.Steam
{
    /// <summary>
    /// <b>Steam API 의 수명주기를 혼자 책임지는 한 곳.</b> 띄우고, 매 프레임 콜백을 돌리고,
    /// 끝날 때 끈다. <see cref="SteamRuntime"/> 가 「어떻게」를 알고, 이 타입이 「언제」를 안다.
    ///
    /// <para>
    /// ★ <b>아무도 이 타입을 참조하지 않는다. 참조하면 안 된다.</b>
    /// <c>GetOut.Steam</c> 어셈블리는 <c>Editor</c>·<c>WindowsStandalone64</c> 로 좁혀져 있고
    /// (참조하는 Steamworks.NET 패키지 자체가 플랫폼 제한이 있어서다),
    /// <b>이것을 참조하는 어셈블리는 같은 제약을 그대로 물려받는다.</b> 부트스트랩이 이 타입을
    /// 부르게 하면 부트스트랩이 Windows 전용이 된다.
    /// </para>
    ///
    /// <para>
    /// 그래서 <see cref="UnityEngine.RuntimeInitializeOnLoadMethod"/> 로 <b>스스로 뜬다.</b>
    /// 이 모듈이 이미 쓰는 모양이다 — <c>Core</c> 의 <c>ApplicationFrameRateCap</c> 이 같고,
    /// <c>LocalIdentity.RegisterSteamSource</c> 도 「아래층이 계약을 내고 위층이 등록」이다.
    /// 제외된 플랫폼에서는 이 어셈블리가 통째로 빠지므로 <b>부를 사람도, 깨질 참조도 없다.</b>
    /// </para>
    ///
    /// <para>
    /// ★ <b>왜 펌프가 필요한가.</b> Steamworks 문서는 등록된 리스너가
    /// <c>SteamAPI.RunCallbacks</c> 를 부른 <b>그 스레드 문맥에서</b> 실행된다고 적는다.
    /// 부르지 않으면 콜백이 영영 오지 않는다 — 친구 초대·오버레이 열림·업적 알림이
    /// 전부 그 위에 선다. 문서의 권고는 <b>렌더 프레임마다, 최소 1초에 한 번</b>이다.
    /// 여기서는 <c>Update</c> 에서 돈다. 유니티 메인 스레드라 콜백도 거기서 실행된다.
    /// </para>
    /// </summary>
    internal sealed class SteamLifecycle : MonoBehaviour
    {
        /// <summary>
        /// 이미 하나 떠 있나. <b>씬을 다시 로드해도 하나만 둔다.</b>
        /// 펌프가 둘이면 <c>RunCallbacks</c> 가 한 프레임에 두 번 돌고,
        /// 콜백 핸들러가 두 번 불린다.
        /// </summary>
        private static SteamLifecycle _instance;

        /// <summary>
        /// 켜기와 펌프 설치를 한 번에 한다.
        ///
        /// <para>
        /// <c>BeforeSceneLoad</c> 를 쓰는 이유는 <b>세션이 서기 전에 끝나야</b> 하기 때문이다.
        /// ★ <b>이제 실제로 그렇다</b> — <c>FusionSessionBackend</c> 가 러너를 만들 때
        /// 신원을 묻고(<c>LocalIdentity.CreateForPeer</c>), 그때 <see cref="SteamIdentitySource"/>
        /// 가 아직 등록돼 있지 않으면 <b>조용히 개발용 신원으로 떨어진다.</b>
        /// 방을 만들거나 참가하는 것은 사람이 버튼을 눌러야 하는 일이라 시점 차이가 넉넉하지만,
        /// <b>이 순서가 그 여유를 만드는 유일한 근거다.</b>
        /// </para>
        ///
        /// <para>
        /// ★ <b>실패해도 아무것도 안 한다.</b> Steam 이 꺼져 있거나 로그인 전이면
        /// <see cref="SteamRuntime.TryInitialize"/> 가 거짓을 돌려주고, 그때는 펌프를
        /// 만들지 않는다. <b>펌프만 돌리는 것은 의미가 없는 정도가 아니라 위험하다</b> —
        /// 켜지 않은 상태에서 네이티브를 부르는 꼴이 된다.
        /// <b>연동이 실패한 실행에서도 게임은 선다.</b>
        /// </para>
        ///
        /// <para>
        /// ★ <b>한 번만 시도하고 다시 시도하지 않는다.</b> 그래서 게임이 뜬 뒤에
        /// Steam 클라이언트를 켜도 그 실행에서는 연동되지 않는다. 폴링을 걸지 않은 것은
        /// <b>드문 경우 하나 때문에 매 프레임 비용을 물리지 않으려는 판단</b>이다.
        /// 다시 붙이려면 게임을 다시 띄운다.
        /// </para>
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            if (_instance != null) { return; }

            if (SteamRuntime.TryInitialize() == false)
            {
                // 사유는 SteamRuntime 이 이미 적었다. 여기서 또 적지 않는다.
                return;
            }

            // ★ 신원 등록을 펌프보다 먼저 한다. 둘은 서로를 필요로 하지 않는다 —
            //   이름과 SteamID 는 바로 돌려받는 호출이라 콜백을 기다리지 않는다.
            //   아래에서 오브젝트를 못 만들더라도 신원은 서 있는 쪽이 낫다.
            //
            //   ★ RegisterSteamSource 의 조건이 「Steam 초기화에 성공한 뒤에만」이고,
            //     이 줄이 바로 그 자리다.
            LocalIdentity.RegisterSteamSource(() => new SteamIdentitySource());

            // ★ 숨기지 않는다. 이 오브젝트가 DontDestroyOnLoad 에 보이는 것 자체가
            //   「Steam 이 켜졌다」는 신호다. 숨기면 꺼진 판과 켜진 판이 화면에서 같아 보이고,
            //   그때 로그를 뒤지게 된다. 안 보이는 상태를 눈에 보이게 두는 쪽을 택한다.
            var host = new GameObject(nameof(SteamLifecycle));
            Object.DontDestroyOnLoad(host);

            _instance = host.AddComponent<SteamLifecycle>();

            Debug.Log("[STEAM] 초기화 성공. 콜백 펌프를 켭니다.");
        }

        private void Update()
        {
            // IsReady 를 매 프레임 다시 보는 이유는 Shutdown 이 이 오브젝트보다
            // 먼저 돌 수 있기 때문이다(다른 경로에서 껐을 때).
            if (SteamRuntime.IsReady == false) { return; }

            SteamAPI.RunCallbacks();
        }

        /// <summary>
        /// <b>종료는 여기 한 곳에서만 한다.</b>
        ///
        /// <para>
        /// <c>OnApplicationQuit</c> 과 <c>OnDestroy</c> 둘 다 걸지 않는다 —
        /// 종료 때는 둘 다 불리고, <see cref="SteamRuntime.Shutdown"/> 이 두 번째를
        /// 무시하긴 하지만 <b>어느 쪽이 실제로 껐는지가 로그에서 안 갈린다.</b>
        /// <c>OnApplicationQuit</c> 하나로 둔다. 문서도 「프로세스 종료 때 부르라」고 적는다.
        /// </para>
        ///
        /// <para>
        /// ★ 에디터에서 플레이를 멈출 때도 불린다. 그래서 다음 플레이는 깨끗한 상태에서
        /// 다시 <see cref="Install"/> 부터 시작한다.
        /// </para>
        ///
        /// <para>
        /// ★★ <b>그 「깨끗한 상태」에 신원 등록도 들어간다.</b> 전에는 <c>Steam</c> 만 끄고
        /// <c>LocalIdentity</c> 의 등록은 남겨 뒀다 — <c>Install</c> 의
        /// <c>RegisterSteamSource</c> 와 짝이 맞지 않았다.
        /// <b>지금은 domain reload 가 정적 상태를 통째로 날려 줘서 티가 안 난다.</b>
        /// Enter Play Mode Options 에서 그것을 끄는 순간 다음 플레이에
        /// 「이미 등록돼 있어 바꿉니다」 경고가 난다 (2026-10-02 <c>!708</c> 리뷰).
        /// <b>켜는 곳과 끄는 곳의 개수를 맞춰 둔다 — 전제가 바뀌어도 안 깨지게.</b>
        /// </para>
        ///
        /// <para>
        /// ★★ <b>종료 경로에서 Steam 을 쓰는 코드가 생기면 이 순서를 다시 본다.</b>
        /// 유니티는 같은 프레임의 <c>OnApplicationQuit</c>·<c>OnDestroy</c> 호출 순서를
        /// 보장하지 않는다. 다른 쪽(앞으로 붙을 Fusion 세션 정리·Steam 로비 나가기 등)이
        /// 여기보다 늦게 돌면서 Steam API 를 부르면 <b>이미 꺼진 뒤</b>가 된다.
        /// 지금은 종료 경로에서 Steam 을 쓰는 코드가 하나도 없어서 문제가 아니다 —
        /// <b>그 전제가 깨지는 순간 이 주석이 가리키는 자리를 고쳐야 한다.</b>
        /// </para>
        /// </summary>
        private void OnApplicationQuit()
        {
            // ★ 끄기 전에 지운다. 짝을 맞추는 것이 전부이고, 순서는 읽는 사람을 위한 것이다 —
            //   「켠 것을 끄고, 등록한 것을 지운다」가 역순으로 보이게 둔다.
            //
            //   ★★ 순서가 틀려도 사고는 안 난다. 처음에 「등록이 남아 있으면 내려간 Steam 을
            //   부른다」고 적었는데 ★ 그런 일은 없다 — SteamRuntime.Shutdown 이
            //   _initialized 를 내리고, FusionSessionBackend 가 IsReady 를 먼저 보고
            //   거짓이면 RawName·StableId 를 아예 안 부른다. 안 재고 적은 위험이었다.
            //
            //   ★ 진짜 이유는 이것이다 — 등록이 남으면 다음 플레이에서
            //   RegisterSteamSource 가 「이미 등록돼 있어 바꿉니다」 경고를 낸다.
            //   (등록이 없으면 이 호출은 아무 일도 안 하고 바로 돌아간다.)
            LocalIdentity.ClearSteamSource();

            SteamRuntime.Shutdown();
            _instance = null;
        }
    }
}
