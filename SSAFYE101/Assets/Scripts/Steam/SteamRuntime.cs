using System;
using Steamworks;
using UnityEngine;

namespace GetOut.Steam
{
    /// <summary>
    /// <b>Steam API 를 켜고 끄는 한 곳.</b> 성공 여부만 내고, 실패해도 던지지 않는다.
    ///
    /// <para>
    /// ★★ <b>부트스트랩에서 이 타입을 부르지 않는다.</b> 부르는 것은 같은 어셈블리의
    /// <see cref="SteamLifecycle"/> 하나뿐이고, 그것이
    /// <see cref="UnityEngine.RuntimeInitializeOnLoadMethod"/> 로 스스로 뜬다.
    /// <b>이 어셈블리를 참조하는 asmdef 는 0개이며, 그것이 의도다</b> — 이유는 아래.
    /// </para>
    ///
    /// <para>
    /// ★ <b>플랫폼을 Editor·Windows64 로 좁혔다</b>(asmdef). 참조하는
    /// <c>com.rlabrecque.steamworks.net</c> 자체가 플랫폼 여섯으로 제한돼 있어서,
    /// 이쪽이 더 넓으면 제외된 플랫폼에서 참조가 끊겨 컴파일이 깨진다.
    /// <b>이 어셈블리를 참조하는 쪽은 같은 제약을 그대로 물려받는다</b> —
    /// 부트스트랩이 이것을 부르면 부트스트랩이 Windows 전용이 된다.
    /// 그래서 참조하지 않고 스스로 뜨는 쪽을 골랐다(T19). 제외된 플랫폼에서는
    /// 어셈블리가 통째로 빠지므로 부를 사람도, 깨질 참조도 없다.
    /// </para>
    ///
    /// <para>
    /// <c>LocalIdentity.RegisterSteamSource</c> 로 신원을 꽂는 배선은 <b>아직 없다</b> — T20 이다.
    /// 그것도 참조를 거꾸로 만들지 않는다. 이 어셈블리가 위층에 <b>등록</b>하는 방향이다.
    /// </para>
    /// </summary>
    public static class SteamRuntime
    {
        private static bool _initialized;

        /// <summary>
        /// 초기화에 성공해 Steam 을 쓸 수 있는 상태인가.
        /// <b>거짓이어도 정상이다</b> — Steam 이 안 떠 있는 기계와 헤드리스 실행이 있다.
        /// </summary>
        public static bool IsReady => _initialized;

        /// <summary>
        /// Steam API 를 켠다. <b>성공하면 참, 그 외에는 거짓. 던지지 않는다.</b>
        ///
        /// <para>
        /// ★ <b>실패가 예외로 나가면 안 되는 이유.</b> 이 함수를 부르는 자리는 게임이
        /// 서는 경로 위에 있게 된다. 여기서 예외가 밖으로 나가면 위층의
        /// <c>catch (Exception)</c> 이 그것을 자기 사유로 바꿔 버리고, 실제 원인이
        /// 「Steam 이 없다」였다는 것이 아무 데도 안 남는다.
        /// <b>연동이 실패한 실행에서도 게임은 서야 한다.</b>
        /// </para>
        ///
        /// <para>
        /// ★ <b>두 번 불러도 안전하다.</b> 이미 켜져 있으면 그대로 참을 돌려준다 —
        /// 부트스트랩이 여러 번 도는 판(씬 재로드)이 실제로 있다.
        /// </para>
        /// </summary>
        public static bool TryInitialize()
        {
            if (_initialized) { return true; }

            try
            {
                // 네이티브 DLL 과 구조체 크기가 맞는지 먼저 본다. 어긋나면 Init 이
                // 성공해도 나중에 엉뚱한 자리에서 깨지므로, 여기서 끊는 쪽이 낫다.
                if (Packsize.Test() == false)
                {
                    Debug.LogError("[STEAM] Packsize.Test 실패 — 잘못된 플랫폼용 steam_api 를 쓰고 있습니다.");
                    return false;
                }

                if (DllCheck.Test() == false)
                {
                    Debug.LogError("[STEAM] DllCheck.Test 실패 — steam_api DLL 이 없거나 판이 다릅니다.");
                    return false;
                }

                // ★ SteamAPI.RestartAppIfNecessary 는 부르지 않는다. 지금은.
                //
                //   ★★ 2026-10-01 정정 — 앞서 여기 적어 둔 이유가 틀렸었다.
                //   「에디터에서 부르면 에디터가 재시작 대상이 되어 절차를 깬다」고 적었는데,
                //   Steamworks 문서는 steam_appid.txt 가 있으면 이 호출이 무조건 거짓을
                //   돌려준다고 적는다. 에디터는 프로젝트 뿌리의 그 파일을 보므로 무해하다.
                //
                //   ★ 실제로 위험한 쪽은 빌드다. Steamworks.NET 은 steam_appid.txt 를
                //   빌드로 복사하지 않는다(고객에게 줄 파일이 아니라서다). 그래서 빌드에는
                //   그 파일이 없고, 이 호출이 참을 돌려주며 steam://run/<AppID> 로 재시작한다.
                //   ★★ 그리고 지금 AppID 는 480, 밸브의 SpaceWar 다 — 우리 게임이 아니라
                //   남의 샘플이 뜬다. 증상이 「절차가 깨진다」보다 나쁘다.
                //
                //   켜는 조건은 둘이고 아직 하나도 안 찼다.
                //     ① 진짜 AppID 를 받는다 (480 이 아니어야 한다)
                //     ② 출시 빌드에서만 켠다. 검증용 3창 절차는 Steam 을 거치지 않는다
                //   문서는 이 호출을 「highly recommended」로 적는다 — 안 켜면 Steam 으로
                //   띄우지 않은 실행에서 오버레이와 앱 문맥이 없다. 출시 전에 다시 꺼낼 것.
                _initialized = SteamAPI.Init();

                if (_initialized == false)
                {
                    // 흔한 사유가 셋이라 함께 적는다 — 로그만 보고 가를 수 있어야 한다.
                    Debug.LogWarning(
                        "[STEAM] SteamAPI.Init 이 거짓을 돌려줬습니다."
                        + " Steam 클라이언트가 꺼져 있거나, 로그인돼 있지 않거나,"
                        + " steam_appid.txt 를 못 찾은 경우입니다. 게임은 그대로 진행합니다.");
                }

                return _initialized;
            }
            catch (Exception exception)
            {
                // DllNotFoundException 이 대표적이다 — 플러그인이 빌드에 안 들어간 경우.
                Debug.LogError(
                    $"[STEAM] 초기화 중 예외가 났습니다. 게임은 그대로 진행합니다."
                    + $" {exception.GetType().Name}: {exception.Message}");
                _initialized = false;
                return false;
            }
        }

        /// <summary>
        /// Steam API 를 끈다. <b>켜지 않았으면 아무것도 하지 않는다.</b>
        /// 켠 적 없이 <c>SteamAPI.Shutdown</c> 을 부르면 네이티브 쪽에서 터질 수 있다.
        ///
        /// <para>
        /// ★ <b>성공했을 때도 한 줄 남긴다.</b> 조용히 성공하면 이 경로를 지났는지 영영 못 센다 —
        /// 실제로 T19 검증에서 프로세스를 강제로 죽여 놓고 「끄기도 된다」고 적을 뻔했다.
        /// 켜는 쪽에 로그가 있는데 끄는 쪽에 없으면 짝도 안 맞는다.
        /// </para>
        /// </summary>
        public static void Shutdown()
        {
            if (_initialized == false) { return; }

            try
            {
                SteamAPI.Shutdown();
                Debug.Log("[STEAM] 종료했습니다.");
            }
            catch (Exception exception)
            {
                Debug.LogError($"[STEAM] 종료 중 예외 — {exception.GetType().Name}: {exception.Message}");
            }
            finally
            {
                // 예외가 났어도 「꺼졌다」로 둔다. 안 그러면 다음 Shutdown 이 또 들어간다.
                _initialized = false;
            }
        }
    }
}
