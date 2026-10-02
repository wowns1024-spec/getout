using System;
using System.Threading.Tasks;
using Fusion;
using Fusion.Photon.Realtime;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GetOut.Network
{
    /// <summary>
    /// <see cref="ISessionBackend"/> 의 Photon Fusion 구현.
    /// Fusion 타입이 등장하는 유일한 세션 파일이며, 흐름 로직은 여기를 모른다.
    /// 하는 일은 StartGame 호출과 실패 사유 변환 두 가지뿐이다.
    /// </summary>
    public sealed class FusionSessionBackend : ISessionBackend
    {
        private readonly Func<NetworkRunner> _createRunner;

        /// <summary>
        /// 세션이 쓸 네트워크 씬을 알려주는 함수. 세션을 시작할 때마다 다시 묻는다.
        ///
        /// Bootstrap 에서 초기화하고 Lobby 에서 방을 여는 흐름이라, 생성 시점에 한 번
        /// 정하면 Bootstrap 이 박혀 버린다 (2026-08-29 실측: 로비에 있는데도 플레이어가
        /// Bootstrap 에 스폰되고, 바닥이 없어 Y 가 -1642 까지 떨어졌다).
        /// </summary>
        private readonly Func<SceneRef> _resolveSessionScene;

        /// <summary>시작에 성공한 러너. 실패한 러너는 Fusion 이 파괴하므로 여기에 남지 않는다.</summary>
        private NetworkRunner _activeRunner;

        /// <summary>
        /// 가장 최근 시작 시도에서 정해진 <b>이 피어 자신의</b> 표시 이름. 이미 잘려 있다.
        /// 구할 수 없었으면 빈 문자열이다 — 대체 이름을 여기서 지어내지 않는다.
        /// </summary>
        private string _localDisplayName = string.Empty;

        /// <param name="createRunner">시도마다 새 러너를 만들어 주는 함수.</param>
        /// <param name="resolveSessionScene">
        /// 세션이 쓸 네트워크 씬을 돌려준다. 유효하지 않으면 씬을 지정하지 않는다.
        ///
        /// <b>이 함수는 활성 씬을 읽어서는 안 된다.</b> 러너를 한 번 껐다 켜면 활성 씬이
        /// Fusion 의 임시 씬으로 바뀌어 있어, 두 번째 세션부터 빌드 목록에 없는 씬을 가리킨다.
        /// 멀티피어 모드에서는 그것이 경고가 아니라 오류라서 스폰까지 막힌다 (2026-08-27 관측).
        ///
        /// 부르는 쪽이 <b>일부러 넣어둔 값</b>을 돌려주어야 한다.
        /// <see cref="NetworkServices.SetNetworkScene"/> 가 그 값을 관리한다.
        /// </param>
        public FusionSessionBackend(Func<NetworkRunner> createRunner, Func<SceneRef> resolveSessionScene)
        {
            _createRunner = createRunner ?? throw new ArgumentNullException(nameof(createRunner));
            _resolveSessionScene = resolveSessionScene ?? throw new ArgumentNullException(nameof(resolveSessionScene));
        }

        /// <summary>현재 살아 있는 러너. 로비·게임 계층이 참조한다. 세션이 없으면 null 이다.</summary>
        public NetworkRunner ActiveRunner => _activeRunner;

        /// <summary>
        /// <b>이 피어 자신이 접속에 실어 보낸 표시 이름.</b> 이미 전선 길이로 잘려 있고,
        /// 구하지 못했으면 빈 문자열이다.
        ///
        /// <para>
        /// ★ <b>왜 밖에서 필요한가.</b> 받는 쪽은 남이 보낸 이름을
        /// <c>NetworkRunner.GetPlayerConnectionToken</c> 으로 읽는데, <b>그 통로에
        /// 자기 자신은 없다</b> — 문서가 「서버로 접속할 때 플레이어가 쓴 토큰」이라
        /// 적어 두었고 Host 는 자기에게 접속하지 않는다. 그래서 명부에 자기 줄을 넣는
        /// 자리(<c>NetworkServices</c>)가 이 값을 쓴다.
        /// </para>
        ///
        /// <para>
        /// <b>마지막 시도의 값이다.</b> 방 코드가 충돌하면 시작이 여러 번 불리고 그때마다
        /// 다시 정해진다. 살아 있는 세션의 값과는 언제나 맞는다 — 성공한 시도가 마지막이다.
        /// </para>
        /// </summary>
        public string LocalDisplayName => _localDisplayName;

        public Task<SessionStartOutcome> StartHostAsync(string sessionName)
            => StartAsync(GameMode.Host, sessionName);

        public Task<SessionStartOutcome> StartClientAsync(string sessionName)
            => StartAsync(GameMode.Client, sessionName);

        private async Task<SessionStartOutcome> StartAsync(GameMode gameMode, string sessionName)
        {
            // 시도마다 러너를 새로 만든다.
            // NetworkRunner.Shutdown 은 기본적으로 자기 GameObject 를 파괴하므로,
            // 오래 사는 서비스와 러너를 같은 오브젝트에 두면 시작 실패 한 번에 서비스까지 사라진다.
            // 실패한 러너를 재사용할 수 없다는 문제도 함께 해결된다.
            var runner = _createRunner();

            if (runner == null) { return SessionStartOutcome.NetworkError; }

            // 이 피어의 신원을 여기서 정한다. 러너마다 한 번이다 — 한 프로세스에 러너가
            // 여럿일 수 있어(PeerMode.Multiple) 정적 단일 인스턴스로 두면 값이 겹친다.
            ILocalIdentitySource identity = LocalIdentity.CreateForPeer();

            // ★★ 구현체를 읽는 것을 감싼다. 이 try 는 출시 빌드에서도 일한다 —
            //   전에는 아래 로그만 쓰려고 개발 빌드에서만 읽었지만, 이제 그 값이
            //   접속 토큰에 실려 나간다.
            //
            //   감싸는 이유는 사유를 지키기 위해서다. 여기서 예외가 나가면
            //   SessionCoordinator 의 catch (Exception) 이 그것을 「네트워크 오류」로
            //   바꿔 버린다 — 신원 문제가 네트워크 장애로 오진되고, 출시 빌드에서는
            //   아래 로그도 빠져 있어 단서가 하나도 안 남는다.
            //   Steam 래퍼는 클라이언트 부재·초기화 실패로 실제로 던질 수 있다.
            //
            //   ★ 값마다 한 번씩만 읽는다. IsReady 를 여러 번 읽으면 비동기 초기화가
            //     중간에 끝났을 때 서로 어긋난 값이 남는다 — 토큰에는 이름이 실렸는데
            //     로그에는 「준비 안 됨」으로 찍히는 식이다.
            bool identityReady = false;
            string rawName = string.Empty;
            string stableId = string.Empty;
            string identityFailure = null;

            try
            {
                identityReady = identity.IsReady;
                rawName = identityReady ? identity.RawName : string.Empty;
                stableId = identityReady ? identity.StableId : string.Empty;
            }
            catch (Exception exception)
            {
                identityFailure = $"{exception.GetType().Name}: {exception.Message}";
            }

            // 전선 길이로 잘라 둔다. 명부에 오르는 값과 같은 규칙이어야 한다.
            //
            // ★ 비어 있어도 그대로 둔다. 대체 이름은 Host 가 정한다 — 여기서 지어내면
            //   「이름을 못 구했다」와 「이름이 이것이다」가 Host 쪽에서 구분되지 않는다.
            _localDisplayName = DisplayNameRules.Cut(rawName);

            // ★ 자기 이름을 접속에 실어 보낸다. Host 는 OnPlayerJoined 시점에 이름이
            //   있어야 하고, Fusion 이 그 시점에 같이 날라 주는 통로가 이것 하나다.
            //
            //   Host 자신도 싣는다. 쓰이지 않을 수 있지만(아래 참조) 두 모드의 인자를
            //   가르지 않는 쪽이 낫다 — 가르면 「Host 일 때만 나는 결함」이 생긴다.
            //
            //   ★★ Host 자신의 토큰은 Fusion 이 들고 있지 않을 수 있다. 문서가
            //      GetPlayerConnectionToken 을 「서버로 접속할 때 플레이어가 쓴 토큰의
            //      사본」이라 적어 두었고, Host 는 자기에게 접속하지 않는다.
            //      그래서 받는 쪽(NetworkServices.ResolveDisplayName)은 자기 자리를
            //      토큰이 아니라 LocalDisplayName 에서 가져간다.
            byte[] connectionToken = DisplayNameToken.Encode(_localDisplayName);

            // ★ 같은 사람을 다시 알아보는 값을 Photon 인증에 싣는다.
            var authValues = BuildAuthValues(stableId);

            // ★ 아래 로그는 출시 빌드에서 컴파일에서 빠진다. 계측이지 제품 기능이 아니고,
            //   이름과 식별자(Steam 에서는 SteamID)가 Player.log 에 평문으로 남기 때문이다.
            //   그래서 신원을 눈으로 확인하려면 Development Build 로 구워야 한다.
            //
            //   ★ 출시 빌드에서 무엇이 보이고 무엇이 안 보이는지:
            //     보인다     Steam 신원을 못 쓴 경우 — LocalIdentity 가 경고를 남긴다(가드 밖)
            //     안 보인다   정상 해석된 이름·식별자 — 이 줄이 그것이고 빠진다
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            string identityLine = identityFailure != null
                ? $"읽기 실패 — {identityFailure}"
                : $"ready={(identityReady ? 1 : 0)} name={rawName} id={stableId}";

            // ★ 토큰 바이트 수를 같이 찍는다. Fusion 문서에 접속 토큰 상한이 없어,
            //   「우리가 얼마를 보냈나」를 우리가 기록해 둔다 (DisplayNameToken.MaxBytes).
            Debug.Log($"[IDENTITY] {identityLine} cut={_localDisplayName}"
                + $" token={(connectionToken == null ? 0 : connectionToken.Length)}B"
                + $" source={identity.GetType().Name} mode={gameMode}");
#endif

            // 방 코드를 세션 이름으로 그대로 쓴다. 별도 매핑 테이블을 두면 조회용 저장소가 필요해진다.
            var result = await runner.StartGame(new StartGameArgs
            {
                GameMode = gameMode,
                SessionName = sessionName,
                Scene = BuildSceneInfo(),
                SceneManager = EnsureSceneManager(runner),

                // 세션 정원. ★ 안 넘기면 NetworkProjectConfig 의 값이 쓰인다
                // (S15P21E101-459).
                //
                // 넘기는 이유는 값을 바꾸려는 것이 아니다 — 지금 설정도 5 라 동작이 같다.
                // 상한의 주인을 코드 한 곳으로 모으는 것이다.
                //
                // 전에는 「정원」이 두 군데 따로 적혀 있었다 — 이 코드의 상수와 그 설정
                // 파일. 그런데 실제로 6번째를 거절하는 것은 설정 쪽이고, 코드는 그 값을
                // 읽지도 않았다. 그래서 상수만 올리면 복제 배열은 늘어나는데 접속은
                // 그대로 막히고, 설정만 올리면 배열이 모자라 뒤 사람이 복제에서 잘린다.
                PlayerCount = LobbyRules.SessionCapacity,

                // 접속 설정. null 이면 Fusion 이 전역 에셋을 그대로 쓴다.
                // 여기서 넘기는 이유는 AppVersion 을 빌드 버전에 묶기 위해서다.
                CustomPhotonAppSettings = BuildAppSettings(),

                // 자기 표시 이름. 이름이 없으면 null 이고, 그것이 Fusion 의 기본값(빈 토큰)이다.
                //
                // ★ Shared 모드에서는 안 쓰인다(Fusion 문서). 우리는 Host/Client 만 쓴다.
                ConnectionToken = connectionToken,

                // 같은 사람을 다시 알아보는 값. null 이면 서버가 GUID 를 준다.
                AuthValues = authValues
            });

            if (result.Ok == false)
            {
                // 실패한 러너는 Fusion 이 이미 정리했다. 참조를 들고 있지 않는다.
                return ToOutcome(result.ShutdownReason, result.ErrorMessage);
            }

            _activeRunner = runner;

            // ★★ 보낸 값이 아니라 서버가 돌려준 값을 찍는다. 같은 변수를 두 번 찍으면
            //   「내가 넣었으니 들어갔겠지」밖에 확인이 안 된다 — 서버가 거절했거나
            //   (글자·길이) 인증 공급자가 덮었으면 여기서만 보인다.
            //   NetworkRunner.UserId 는 Photon Cloud 가 알려 준 값이다.
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.Log($"[IDENTITY] 서버가 본 UserId={runner.UserId ?? "<null>"}"
                + $" / 보낸 값={(authValues == null ? "<안 보냄>" : authValues.UserId)}");
#endif

            return SessionStartOutcome.Success;
        }

        /// <summary>
        /// 이 피어의 Photon 인증값. <b>같은 사람을 다시 알아보는 값(UserID)만 담는다.</b>
        ///
        /// <para>
        /// <b>안 담으면 어떻게 되나.</b> 「Photon Server will assign GUIDs as IDs for users
        /// that did not get UserIDs」 — 즉 <b>지금도 UserID 는 있고, 매 접속 새로 생긴다.</b>
        /// 그래서 이 변경은 식별자를 <b>만드는</b> 것이 아니라 <b>세션을 넘어 같게 만드는</b> 것이다.
        /// </para>
        ///
        /// <para>
        /// ★★ <b>이것은 인증이 아니라 주장이다.</b> Photon 문서가 못 박아 두었다 —
        /// 「Clients are by default allowed to identify themselves by sending a userId
        /// but this is not checked in any way」. 누구나 남의 UserID 를 보낼 수 있다.
        /// <b>검증된 신원이 필요해지면 Steam 인증 공급자를 붙인다</b>(대시보드 설정이 따로 있고,
        /// 그때는 공급자가 돌려주는 값이 여기서 보낸 값을 덮는다).
        /// <b>그러므로 이 값으로 권한을 가르지 않는다.</b>
        /// </para>
        ///
        /// <para>
        /// ★★ <b>한 방에 같은 UserID 가 둘일 수 없다.</b> 「you can't join the same Photon room
        /// from two separate clients using the same UserID」. 그래서 <b>피어마다 다른 값이
        /// 나오는 것이 이 값의 요구사항</b>이고, <see cref="LocalIdentity"/> 가 개발 경로를
        /// Steam 경로보다 먼저 보는 이유가 여기서 한 번 더 선다 —
        /// Steam 신원은 기계당 하나라 한 기계의 두 창이 같은 값을 든다.
        /// </para>
        ///
        /// <para>
        /// <b>대소문자를 구분한다</b>(「UserIDs are case sensitive」). 값을 다듬지 않고
        /// 그대로 보내는 이유다 — 손대면 「같은 사람」이 깨진다.
        /// 표시 이름과 달리 <b>화면에 나가지 않으므로 자르지도 않는다.</b>
        /// </para>
        /// </summary>
        private static AuthenticationValues BuildAuthValues(string stableId)
        {
            // 빈 값이면 아예 안 보낸다. 「If the AuthValues.UserId is null or empty when it's
            // sent to the server, then the Photon Server assigns a UserId」 — 어차피 같은
            // 결과지만, 안 보내는 쪽이 「우리가 정하지 않았다」를 코드에서 읽히게 한다.
            if (string.IsNullOrWhiteSpace(stableId)) { return null; }

            return new AuthenticationValues(stableId);
        }

        /// <summary>
        /// 이 세션이 쓸 Photon 접속 설정. 전역 에셋의 <b>사본</b>에 <c>AppVersion</c> 하나만
        /// 빌드 버전으로 바꿔 넣는다. 나머지 값(AppId·FixedRegion 등)은 사본이 그대로 들고 온다.
        ///
        /// <para>
        /// <b>무엇을 가르나.</b> <c>AppVersion</c> 은 하나의 AppId 를 여러 「가상 AppId」로
        /// 쪼갠다(<c>PhotonRealtime/Code/AppSettings.cs</c> 의 <c>AppVersion</c> 선언부 주석).
        /// 값은 인증 요청에 실려 서버로 가므로(같은 폴더 <c>RealtimeClient.cs</c> 의
        /// <c>OpAuthenticate</c> 호출) <b>가르는 주체는 서버</b>다 — 클라이언트 쪽 필터가 아니다.
        /// 그래서 값이 다른 두 빌드는 <b>같은 방 코드를 쳐도 서로를 못 찾는다.</b>
        /// </para>
        ///
        /// <para>
        /// 키가 무엇인지는 같은 파일의 <c>GetMatchmakingHash</c> 가 적어 두었다 —
        /// <c>AppId + AppVersion + Region + Cluster</c>. 그 메서드는 디버그 문자열을 만들 뿐이라
        /// 가르는 동작 자체는 아니지만, <b>Photon 이 키를 직접 적어 둔 자리</b>라 여기 남긴다.
        /// ★ 리전이 같은 키에 들어 있다는 뜻이기도 하다 — 지역 정책을 바꾸면 이 묶음도 같이 본다.
        /// </para>
        ///
        /// <para>
        /// <b>왜 에셋을 고치지 않나.</b> <c>PhotonAppSettings</c> 는 팀이 공유하는
        /// ScriptableObject 다. 런타임에 전역 인스턴스를 고치면 에디터에서 그 에셋이 더러워져
        /// 의도치 않게 커밋될 수 있고, 빌드 전처리로 쓰면 에디터는 마지막에 쓰인 낡은 값을
        /// 쓰게 된다. 사본을 넘기면 두 문제가 다 없다.
        /// </para>
        ///
        /// <para>
        /// <b>★ 조건 — 이 묶음이 효과를 내려면 <c>bundleVersion</c> 을 실제로 올려야 한다.</b>
        /// 이 코드가 없애는 것은 「두 값이 따로 놀아 어긋나는 것」이다.
        /// 릴리스마다 버전을 올리지 않으면 구버전과 신버전이 그대로 서로 보인다 —
        /// 그것은 코드가 아니라 릴리스 절차가 보장한다.
        /// </para>
        ///
        /// <para>
        /// 값을 못 구하면 <c>null</c> 을 돌려주어 전역 에셋이 쓰이게 두고 경고를 남긴다.
        /// 접속을 막지 않는다 — 버전을 못 묶은 것이 접속 못 하는 것보다 가볍다.
        /// 다만 <b>조용히 넘어가지는 않는다.</b> 경고가 없으면 묶였다고 믿게 된다.
        /// </para>
        /// </summary>
        private static FusionAppSettings BuildAppSettings()
        {
            if (PhotonAppSettings.TryGetGlobal(out var global) == false || global == null)
            {
                Debug.LogWarning(
                    "[SESSION] PhotonAppSettings 전역 에셋을 못 찾아 AppVersion 을 빌드 버전에 "
                    + "묶지 못했습니다. 버전이 다른 빌드끼리 서로 보일 수 있습니다.");
                return null;
            }

            // Application.version 은 PlayerSettings 의 bundleVersion 을 읽는다.
            // 에디터와 빌드가 같은 값을 보므로 에디터도 같은 가상 AppId 에 들어간다.
            string buildVersion = Application.version;

            if (string.IsNullOrWhiteSpace(buildVersion))
            {
                // ★ 빈 값을 넣으면 전역 에셋의 값보다 나빠진다 — 쪼개는 칸이 사라진다.
                Debug.LogWarning(
                    "[SESSION] 빌드 버전(bundleVersion)이 비어 있어 AppVersion 을 묶지 못했습니다. "
                    + "Player Settings 의 Version 을 채우십시오.");
                return null;
            }

            var appSettings = global.AppSettings.GetCopy();
            appSettings.AppVersion = buildVersion;

            // 어느 가상 AppId 에 붙었는지를 로그에 남긴다. 버전이 갈려 방을 못 찾을 때
            // 서버는 「방 없음」만 알려 주므로, 양쪽 로그의 이 줄을 대 보는 것이 유일한 단서다.
            Debug.Log($"[SESSION] AppVersion={appSettings.AppVersion}");

            return appSettings;
        }

        /// <summary>
        /// 러너가 다룰 네트워크 씬을 지정한다.
        /// PeerMode 가 Multiple 이면 Fusion 이 피어마다 씬 사본을 만들어야 해서 이 값을 요구한다.
        /// 지정하지 않으면 NetworkSceneManagerDefault 가 오류를 남기고, 그 피어에는
        /// 스폰할 곳이 없어 <c>Runner.Spawn</c> 도 조용히 아무 일도 하지 않는다.
        ///
        /// 씬은 밖에서 받는다. 여기서 활성 씬을 읽지 않는다.
        /// 세션을 시작할 때마다 다시 물으므로, 로비에서 방을 열면 로비가 네트워크 씬이 된다.
        /// </summary>
        private NetworkSceneInfo BuildSceneInfo()
        {
            var sceneInfo = new NetworkSceneInfo();
            var sessionScene = _resolveSessionScene();

            if (sessionScene.IsValid)
            {
                sceneInfo.AddSceneRef(sessionScene, LoadSceneMode.Additive);
            }
            else
            {
                Debug.LogWarning(
                    "세션에 쓸 네트워크 씬이 지정되지 않았습니다. " +
                    "멀티피어 모드에서는 Fusion 이 오류를 남기고 스폰이 되지 않습니다. " +
                    "현재 씬을 Build Profiles 의 Scene List 에 추가하세요.");
            }

            return sceneInfo;
        }

        /// <summary>
        /// 씬 매니저가 없으면 기본 구현을 붙인다. FusionBootstrap 이 하는 것과 같은 처리다.
        /// StartGame 이 알아서 붙여주지는 않으므로 호출부가 챙겨야 한다.
        /// </summary>
        private static INetworkSceneManager EnsureSceneManager(NetworkRunner runner)
        {
            var sceneManager = runner.GetComponent<INetworkSceneManager>();

            if (sceneManager == null)
            {
                sceneManager = runner.gameObject.AddComponent<NetworkSceneManagerDefault>();
            }

            return sceneManager;
        }

        /// <summary>
        /// <b>같은 UserID 가 이 방에 ★ 활성으로 남아 있다.</b> 다른 창이 실제로 접속
        /// 중이거나, 강제 종료 직후라 서버가 아직 끊긴 줄 모르는 경우다.
        /// <code>Join failed: UserId '…' already joined the specified game (JoinMode=0).</code>
        /// </summary>
        private const int AlreadyJoinedErrorCode = 32746;

        /// <summary>
        /// <b>같은 UserID 의 자리가 ★ 비활성으로 남아 있다.</b> <b>정상 종료 뒤</b>에 온다.
        /// <code>Found inactive UserId '…', but not rejoining (JoinMode=0).</code>
        /// <para>
        /// ★ 「not rejoining」은 <b>우리가 재참가로 묻지 않았다</b>는 뜻이다. 그 길은
        /// Fusion 이 열어 두지 않았다(세션 시작 인자에 JoinMode 가 없다) —
        /// <b>지금은 안내로 덮고, 재접속을 제대로 다룰 때 다시 본다.</b>
        /// </para>
        /// </summary>
        private const int InactiveUserErrorCode = 32749;

        /// <summary>
        /// Fusion 의 종료 사유를 세션 흐름이 아는 값으로 옮긴다.
        /// 각 사유의 의미는 Fusion.Runtime.xml 의 ShutdownReason 문서를 근거로 한다.
        /// </summary>
        private static SessionStartOutcome ToOutcome(ShutdownReason reason, string errorMessage)
        {
            switch (reason)
            {
                // "the Game the Peer is trying to Join does not exist"
                case ShutdownReason.GameNotFound:
                    return SessionStartOutcome.RoomNotFound;

                // "trying to join a Room with already the max capacity of players"
                case ShutdownReason.GameIsFull:
                    return SessionStartOutcome.RoomFull;

                // "the Game the Peer is trying to Join is Closed"
                // 경기가 시작되면 Host 가 방을 닫으므로 중도 참가가 이 사유로 걸린다.
                //
                // ★ 같은 원인이 사유 둘로 갈린다 (S15P21E101-459). 접수를 닫는 것은
                // Photon 클라우드 쪽 문이라, 닫기 직전에 승인을 받은 접속은 그 문을 지나
                // 호스트까지 온다. 그때는 호스트가 거절하고 ConnectionRefused 가 온다.
                //
                // 2026-09-18 간격 사다리 실측 — 참가와 시작 사이 간격만 바꿨다.
                //   250ms · 500ms   GameClosed          클라우드가 막았다
                //   1000ms          ConnectionRefused   호스트가 막았다
                //
                // 둘을 같은 값으로 옮긴다. 원인이 같은데 안내 문구가 갈리면
                // 「어떤 날은 경기 중이라고 뜨고 어떤 날은 연결 오류가 뜬다」가 된다.
                //
                // ⚠️ ConnectionRefused 는 Fusion 문서상 「원격 서버가 거부했다」로 넓다.
                // 그래도 여기서 경기 중으로 단정하는 근거는, 우리 쪽에서 그 값을 만드는
                // 자리가 하나뿐이고 경쟁할 만한 원인을 재서 배제했기 때문이다.
                //
                //   거부하는 자리    RunnerCallbackRelay.OnConnectRequest 하나뿐이다
                //   정원 초과       ★ 클라우드가 GameIsFull 로 막는다 (2026-09-18 실측).
                //                  6번째 접속 요청은 호스트에 오지도 않았다 — 호스트
                //                  로그의 도달 줄이 1~5번째 넷뿐이었다
                //   연결 실패       ConnectionTimeout 이 따로 있고 그쪽은 손대지 않았다
                //
                // ★ 이 단정이 깨지는 조건 — 위 셋 중 하나라도 바뀌면 여기를 다시 본다.
                // 특히 OnConnectRequest 에서 거절하는 조건을 늘리면, 그 사유가 전부
                // 「이미 경기가 시작되었습니다」로 나간다.
                case ShutdownReason.GameClosed:
                case ShutdownReason.ConnectionRefused:
                    return SessionStartOutcome.MatchInProgress;

                // "a Session with the same name was already created"
                // 방 코드 충돌 신호다. 생성 경로에서 코드를 다시 뽑는 근거가 된다.
                case ShutdownReason.GameIdAlreadyExists:
                    return SessionStartOutcome.RoomCodeTaken;

                // "Raised when all CCU available for the Photon Application are in use"
                // 특정 방의 정원이 아니라 서비스 전체 수용량이다. RoomFull 과 합치지 않는다 (계약 v1.1).
                case ShutdownReason.MaxCcuReached:
                    return SessionStartOutcome.ServiceCapacityReached;

                // "the Region is not valid"
                //
                // 플레이어에게는 일어나지 않는다. 로컬 PhotonAppSettings 의 FixedRegion 을
                // 잘못 적은 개발자에게만 온다. 그래서 SessionStartOutcome 에 새 값을 만들지
                // 않는다 — 그 enum 은 UI-Network 데이터 계약이라, 값을 늘리면 UI 가 화면에
                // 띄울 수 없는 분기를 하나 더 갖게 된다. 밖으로는 NetworkError 그대로 나간다.
                //
                // 다만 개발자에게는 무엇이 잘못됐는지 정확히 말해준다. 기본 경고문
                // ("매핑되지 않은 종료 사유") 은 이 경우 틀린 안내다 — 매핑이 빠진 게 아니라
                // 설정이 틀린 것이다 (Task 127).
                //
                // 2026-08-29 에 FixedRegion 에 없는 토큰(zz)을 넣어 실제로 관측했다.
                // 대시보드 「리전 허가 리스트」가 kr 로 좁혀진 뒤로는, 허가 목록에 없는
                // 지역을 적어도 같은 사유로 막힌다.
                case ShutdownReason.InvalidRegion:
                    Debug.LogError(
                        "Photon 지역 설정이 잘못됐습니다. " +
                        "PhotonAppSettings 의 FixedRegion 을 확인하세요 — 저장소 값은 kr 입니다. " +
                        "비우면 대시보드 「리전 허가 리스트」를 따르고, " +
                        "허가 리스트에 없는 지역을 적으면 이 오류가 납니다. " +
                        "정본은 대시보드입니다.");
                    return SessionStartOutcome.NetworkError;

                // 연결 거부·타임아웃·인증 실패 등은 사용자가 구분해도 할 수 있는 일이 없다.
                default:
                    // MaxCcuReached 매핑은 문서를 근거로 넣었을 뿐 실제로 관측한 적이 없다.
                    // 다른 사유로 온다면 새 값이 영영 발생하지 않으므로, 무엇으로 왔는지 남긴다.
                    //
                    // ★★ 사유 이름만으로는 모자란 갈래가 하나 생겼다 (2026-10-01).
                    //   같은 UserID 로 같은 방에 두 번 들어가면 Photon 이 32746 으로 막는데,
                    //   ShutdownReason 은 그냥 Error 라 이 줄이 「매핑되지 않은 종료 사유: Error」
                    //   하나만 남긴다. 그래서 Photon 이 준 문장을 같이 찍는다 —
                    //   거기에 코드와 UserID 가 들어 있다.
                    //
                    //   ★★ 코드가 ★ 둘이다 (2026-10-02 실측).
                    //       32746  Join failed: UserId '…' already joined the specified game
                    //              서버에 ★ 활성 참가자가 남아 있다 — 다른 창이 떠 있거나
                    //              강제 종료 직후라 아직 끊긴 줄 모르거나
                    //       32749  Found inactive UserId '…', but not rejoining
                    //              ★ 정상 종료 뒤. 자리가 비활성으로 남아 있다
                    //   ★ 「튕겼을 때만」이 아니다 — 로비에서 그냥 나갔다 들어와도 막힌다.
                    //
                    //   ★ 실측 (정상 종료 뒤 재참가, 같은 식별자. t20-0017·0018 두 회차)
                    //       T0+9초쯤    막힘 32749      (정확히 +9 / +8)
                    //       T0+18초쯤   들어감          (정확히 +18 / +19)
                    //     판정 시각은 어림이 아니다 — 재참가 창의 로그를 0.5초마다 읽어
                    //     판정 줄이 나타난 순간을 찍었다.
                    //   ★★ 그래도 ★ 9초와 18초 사이는 재지 않았다. 「몇 초 지나면 된다」를
                    //     이 주석에서 읽어 가지 말 것 — 다른 환경에서 같다는 보장도 없다.
                    //   ★ 강제 종료 쪽은 정밀도가 낮다(가로축이 「창을 띄운 시각」이고
                    //     점이 하나씩이며 재현을 안 했다). 같은 자릿수라는 것까지만 말한다.
                    //
                    //   ★ 밖으로 나가는 사유는 ★ 아래에서 가른다 (IdentityAlreadyInRoom).
                    //     전에는 둘 다 NetworkError 로 나가서 화면에 「네트워크 상태를
                    //     확인하라」가 떴다 — 망은 멀쩡하고 잠시 뒤면 들어가므로 틀린
                    //     안내였다. UI 와 이름·문구·범위를 맞춘 뒤 갈랐다 (2026-10-02).

                    // ★★ 사유 이름이 Error 하나인데 그 안에 서로 다른 사유가 들어 있다.
                    //   숫자 코드를 담은 필드가 없어 ★ 문장 끝에서 읽는다 —
                    //   왜 「포함」이 아니라 「끝」인지는 PhotonErrorCode 주석에 있다
                    //   (그 문장이 ★ 클라가 주장하는 UserID 를 품기 때문이다).
                    //
                    //   ★ 못 읽으면 그냥 아래로 떨어진다. SDK 가 형식을 바꿔도
                    //   「모르는 실패」로 가지 ★ 엉뚱한 안내로 가지 않는다.
                    if (PhotonErrorCode.TryReadTrailing(errorMessage, out int photonCode)
                        && (photonCode == AlreadyJoinedErrorCode || photonCode == InactiveUserErrorCode))
                    {
                        // ★★ 이 갈래를 지났다는 ★ 유일한 흔적이다. 아래 경고 앞에서
                        //   돌아가므로, 이 줄이 없으면 ★ 로그에 아무것도 안 남는다 —
                        //   전에는 「매핑되지 않은 종료 사유: Error」가 찍히던 자리다.
                        //   실기에서 「정말 이 길로 갔나」를 볼 수 있어야 한다.
                        //
                        //   ★ 출시 빌드에서도 남긴다. 아래 경고와 달리 ★ 식별자를
                        //   찍지 않기 때문이다 — 코드 숫자뿐이고 errorMessage 는 안 넣는다.
                        //   (그 문장에 UserID 가 들어 있다. 리뷰 3번과 같은 이유다.)
                        //
                        //   ★ 경고가 아니라 Log 다. 우리가 ★ 다루는 사유이고,
                        //   고칠 것이 있다는 신호가 아니다.
                        Debug.Log($"[Session] 같은 자리가 남아 참가가 막혔다 —"
                            + $" ErrorCode {photonCode} → {nameof(SessionStartOutcome.IdentityAlreadyInRoom)}");

                        return SessionStartOutcome.IdentityAlreadyInRoom;
                    }

                    // ★ 출시 빌드에서는 ★ 사유 이름만 남긴다 (2026-10-02 리뷰 3번).
                    //   errorMessage 에 Photon 이 UserID 를 그대로 박는데, Steam 경로에서
                    //   그 값이 SteamID 다. 같은 파일 위쪽 [IDENTITY] 로그를 개발 빌드로
                    //   막은 것과 ★ 같은 이유다 — 한쪽만 막으면 규칙이 어긋난다.
                    //
                    //   ★ 진단을 잃지 않는다. 사유 이름은 양쪽에 남고, 출시 빌드에서
                    //   코드까지 봐야 하면 ★ Fusion 자신의 로그에 같은 문장이 있다
                    //   (그쪽은 가드가 없다 — 그래서 우리가 막아도 노출 감소분은 작다.
                    //    그래도 우리 쪽 규칙은 맞춰 둔다).
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                    Debug.LogWarning($"[Session] 매핑되지 않은 종료 사유: {reason}"
                        + (string.IsNullOrEmpty(errorMessage) ? "" : $" — {errorMessage}"));
#else
                    Debug.LogWarning($"[Session] 매핑되지 않은 종료 사유: {reason}");
#endif
                    return SessionStartOutcome.NetworkError;
            }
        }
    }
}
