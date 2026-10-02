using GetOut.Network;
using Steamworks;

namespace GetOut.Steam
{
    /// <summary>
    /// <b>Steam 이 알려 주는 신원.</b> <see cref="ILocalIdentitySource"/> 의 Steam 구현이며,
    /// <see cref="SteamLifecycle"/> 이 초기화에 성공한 뒤 등록한다.
    ///
    /// <para>
    /// ★ <b>하는 일이 Steam 함수 두 개를 그대로 내는 것뿐이다.</b> 다듬는 일은 전부
    /// 아래층(<c>DisplayNameRules</c>)과 Host 가 한다 — 이 속성의 계약이
    /// 「정화 전 이름」이기 때문이다. 여기서 한 번 더 손대면 경계가 둘이 된다.
    /// </para>
    ///
    /// <para>
    /// <b>실측 (2026-10-01, AppID 480 로 붙은 채)</b> — 쓰기 전에 관문부터 쟀다.
    /// <code>
    /// [T20관문] appid=480 name="…" (11char) id=… (17char)
    /// </code>
    /// 분모는 Steam 클라이언트 자신의 로그인 기록(<c>config/loginusers.vdf</c>)이고,
    /// 두 값이 같았다. <b>AppID 가 480(밸브의 SpaceWar)이어도 로그인한 사람의 진짜
    /// 이름과 SteamID 가 나온다</b> — 우리 AppID 를 아직 못 받았으므로 이게 전제였다.
    /// AppID 를 안 주고 같은 빌드를 돌리면 초기화가 실패해 이 타입이 등록되지 않는다.
    /// </para>
    ///
    /// <para>
    /// ★★ <b>이것은 「검증된 신원」이 아니다.</b> Photon 은 Steam 전용 인증 공급자를
    /// 따로 제공하지만 그쪽은 <b>Steam Publisher Web API 키와 Steam Direct 를 통과한
    /// 실제 appid</b> 를 요구한다(Realtime 5 / Steam Authentication). 우리는 둘 다 없다.
    /// 그래서 <c>StableId</c> 는 <b>클라이언트가 스스로 주장하는 값</b>으로 나가고,
    /// Photon 문서가 적은 그대로 <b>서버가 검사하지 않는다.</b>
    /// <b>이 값으로 권한을 가르지 않는다.</b>
    /// 진짜 AppID 를 받으면 그때 티켓 인증으로 갈아탄다 —
    /// <c>Steamworks.NET</c> 에 <c>GetAuthTicketForWebApi</c> 가 이미 있고,
    /// 그때는 공급자가 돌려주는 UserID 가 우리가 보낸 값을 덮으므로 이 타입은 그대로 둔다.
    /// </para>
    /// </summary>
    internal sealed class SteamIdentitySource : ILocalIdentitySource
    {
        /// <summary>
        /// Steam API 가 떠 있나.
        ///
        /// <para>
        /// ★ <b><c>BLoggedOn</c> 을 보지 않는다.</b> Steamworks 문서가 그러지 말라고 적는다 —
        /// 「You usually don't need to check for this yourself. All of the API calls that
        /// rely on this will check internally. Forcefully disabling stuff when the player
        /// loses access is usually not a very good experience for the player」.
        /// <b>Steam 서버와 끊겨도 이름과 SteamID 는 로컬 클라이언트가 들고 있다.</b>
        /// 여기서 막으면 잠깐 끊긴 사람이 난수 이름으로 로비에 선다.
        /// </para>
        /// </summary>
        public bool IsReady => SteamRuntime.IsReady;

        /// <summary>
        /// 정화 전 표시 이름. <b>부를 때마다 새로 읽는다.</b>
        ///
        /// <para>
        /// ★ <b>캐시하지 않는 이유.</b> Steam 표시 이름은 실행 중에 바뀐다. 캐시하려면
        /// <c>PersonaStateChange_t</c> 를 듣고 <c>k_EPersonaChangeName</c> 를 걸러야 하는데,
        /// <b>이 값을 읽는 시점은 세션을 시작할 때 한 번뿐</b>이라 콜백 의존을 더해서 얻는 것이 없다.
        /// (<see cref="SteamLifecycle"/> 의 콜백 펌프는 초대 기능에서 첫 소비자를 만난다.)
        /// </para>
        ///
        /// <para>
        /// <c>GetPersonaName</c> 은 「UTF-8 format. <b>Guaranteed to not be NULL</b>」이고
        /// 최대 <c>k_cchPersonaNameMax</c>(128) 바이트다. 길이를 여기서 줄이지 않는다 —
        /// 전선 길이로 자르는 것은 <c>DisplayNameRules.Cut</c> 하나뿐이어야 한다.
        /// </para>
        /// </summary>
        public string RawName => SteamFriends.GetPersonaName();

        /// <summary>
        /// SteamID 를 10진 문자열로. 실측 17자리다.
        ///
        /// <para>
        /// ★ <b>손대지 않는다.</b> 이 값은 Photon 의 <c>AuthValues.UserId</c> 로 그대로 가고,
        /// Photon UserID 는 대소문자를 구분하며 <b>「같은 사람」의 정의 그 자체</b>다.
        /// 다듬으면 그 성질이 깨진다. 화면에 나가지 않으므로 자를 이유도 없다.
        /// </para>
        ///
        /// <para>
        /// ★★ <b>기계당 하나다.</b> 한 기계의 두 창은 같은 값을 들고,
        /// Photon 은 「you can't join the same Photon room from two separate clients
        /// using the same UserID」라 <b>둘째 창이 참가를 거부당한다</b>(실측 32746).
        /// 그래서 로컬 다창 검증은 개발 빌드 + <c>-identityName</c> 쪽으로만 선다 —
        /// <c>LocalIdentity</c> 가 개발 경로를 이 경로보다 먼저 보는 이유가 여기서 한 번 더 선다.
        /// </para>
        /// </summary>
        public string StableId => SteamUser.GetSteamID().ToString();
    }
}
