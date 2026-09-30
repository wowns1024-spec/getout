using System;
using UnityEngine;

namespace GetOut.Network
{
    /// <summary>
    /// <b>이 피어의 신원을 무엇으로 낼지 런타임에 고른다.</b>
    ///
    /// <para>
    /// <b>컴파일 디파인으로 가르지 않는 이유.</b> 디파인으로 나누면 환경마다 빌드가 달라지고,
    /// <b>같은 빌드로 두 경로를 비교할 수 없다.</b> 9월 재측정에서 커밋 세 개를 각각 굽는 대신
    /// 빌드 하나에 런타임 손잡이를 단 것과 같은 판단이다.
    /// </para>
    ///
    /// <para>
    /// ★ <b>Network 는 Steam 라이브러리를 참조하지 않는다.</b> Steam 구현은 부트스트랩 쪽이
    /// 만들어 <see cref="RegisterSteamSource"/> 로 등록한다. 아래층이 계약을 내고 위층이
    /// 구현해 등록하는, 이 모듈이 이미 쓰는 방식 그대로다
    /// (<c>NetworkServices.SetInputProvider</c> 와 같은 모양).
    /// </para>
    /// </summary>
    public static class LocalIdentity
    {
        private static Func<ILocalIdentitySource> _steamFactory;

        /// <summary>
        /// 마지막으로 경고한 사유와 그 사유가 연속 몇 번째인지.
        /// <b>세는 것이 목적이지 억제가 아니다</b> — 줄을 빼면 몇 번 났는지 못 세고,
        /// 번호가 없으면 한 번을 재시도한 것과 여러 번 실패한 것이 같아 보인다.
        /// </summary>
        private static string _lastWarnedReason;

        private static int _sameReasonCount;

        /// <summary>
        /// Steam 신원 공급자를 등록한다. <b>Steam 초기화에 성공한 뒤에만 부른다.</b>
        ///
        /// <para>
        /// 등록되지 않으면 Steam 경로가 아예 후보에서 빠진다 — 그래서 Steam 연동이
        /// 들어오기 전에도 이 파일은 그대로 돌고, <b>연동이 실패한 실행에서도 게임이 선다.</b>
        /// 공급자가 <c>null</c> 을 돌려주든 예외를 던지든 개발용 이름으로 떨어진다
        /// (<see cref="CreateForPeer"/>).
        /// </para>
        ///
        /// <para>
        /// ★ <b><c>null</c> 로는 끄지 않는다.</b> 조용히 꺼지면 「등록한 적 없음」과
        /// 구분되지 않아, Steam 이 붙었는데 안 도는 상황을 로그로 진단할 수 없다.
        /// 끄려면 <see cref="ClearSteamSource"/> 를 쓴다 — 그쪽은 의도를 남긴다.
        /// </para>
        /// </summary>
        public static void RegisterSteamSource(Func<ILocalIdentitySource> factory)
        {
            if (factory == null)
            {
                Debug.LogError(
                    "[IDENTITY] RegisterSteamSource 에 null 이 왔습니다. 등록하지 않습니다."
                    + " 끄려는 것이면 ClearSteamSource 를 쓰십시오.");
                return;
            }

            if (_steamFactory != null)
            {
                // 두 번째 등록이 첫 번째를 덮는다. 말없이 덮으면 어느 쪽이 도는지 못 가른다.
                Debug.LogWarning("[IDENTITY] Steam 공급자가 이미 등록돼 있어 새 것으로 바꿉니다.");
            }

            _steamFactory = factory;
        }

        /// <summary>
        /// 등록을 해제한다. Steam 이 내려갔을 때 부른다.
        /// <b>해제되면 다음 피어부터 개발용 이름으로 돈다.</b>
        /// </summary>
        public static void ClearSteamSource()
        {
            if (_steamFactory == null) { return; }

            _steamFactory = null;
            Debug.Log("[IDENTITY] Steam 공급자 등록을 해제했습니다.");
        }

        /// <summary>
        /// 피어 하나를 위한 신원을 만든다. <b>러너마다 한 번 부른다.</b>
        ///
        /// <para>
        /// 정적 단일 인스턴스로 두지 않는 이유는 <c>PeerMode.Multiple</c> 이다 —
        /// 한 프로세스에 러너가 여럿일 수 있고, 그때 값이 겹치면 로컬 다피어 검증이
        /// 무의미해진다.
        /// </para>
        ///
        /// <para>
        /// <b>고르는 순서와 그 이유.</b>
        /// <code>
        /// ① 실행 인자가 있으면        개발용    — 사람이 명시했으면 그게 우선이다
        /// ② 배치모드(-batchmode)면    없음      — 헤드리스는 로비에 이름을 걸지 않는다
        /// ③ Steam 이 등록돼 있으면    Steam
        /// ④ 그 외                   개발용(난수) — 지금까지의 동작과 같다
        /// </code>
        /// ①이 ②보다 앞인 것은 <b>배치모드로 이름을 확인하는 판을 막지 않기 위해서</b>다.
        /// ③이 ①보다 뒤인 것은 <b>Steam 이 켜진 기계에서도 다피어를 확인해야 하기</b> 때문이다 —
        /// Steam 신원은 기계당 하나라 그대로 쓰면 창 셋이 같은 이름이 된다.
        /// </para>
        ///
        /// <para>
        /// ★ <b>명령줄을 읽는 곳은 여기 한 줄뿐이다.</b> 아래층(<c>DevIdentitySource</c>)이
        /// 환경을 스스로 읽으면 이 함수의 판정을 우회하게 된다 — 실제로 그렇게 났다.
        /// </para>
        ///
        /// <para>
        /// ★ <b>인자에 이름을 붙여 넘긴다.</b> 받는 쪽이 <c>bool</c> 둘을 나란히 받으므로
        /// 위치로 넘기면 <b>순서를 바꿔도 컴파일되고 아래 표가 전부 통과한다.</b>
        /// 바뀌면 개발 빌드가 <c>NullIdentitySource</c> 를 받아 모든 피어의 이름이
        /// 빈 문자열이 되고, 그것은 실기 실측으로만 잡힌다.
        /// </para>
        /// </summary>
        public static ILocalIdentitySource CreateForPeer()
            => CreateForPeer(
                isDebugBuild: Debug.isDebugBuild,
                isBatchMode: Application.isBatchMode,
                args: Environment.GetCommandLineArgs());

        /// <summary>
        /// 위와 같은 판정을 <b>주어진 환경값</b>에 대해 한다.
        ///
        /// <para>
        /// <b>실행 환경을 읽지 않으므로 표로 시험할 수 있다</b> — 그래서 갈랐다.
        /// 특히 <paramref name="isDebugBuild"/> 가 거짓인 경우(출시 빌드)는 에디터에서
        /// 재현할 방법이 없다. 이 매개변수가 없으면 <b>출시 빌드에서 개발용 문이 닫히는지를
        /// 영영 확인할 수 없다</b> — 가장 확인이 필요한 갈래가 가장 확인이 안 되는 갈래였다.
        /// </para>
        /// </summary>
        internal static ILocalIdentitySource CreateForPeer(bool isDebugBuild, bool isBatchMode, string[] args)
        {
            // 「있나」와 「무엇인가」를 같은 함수가 판정한다. 여기서 따로 훑으면
            // 파싱 규칙이 갈려서, 사람이 준 인자가 조용히 무시될 수 있다.
            //
            // ★ 개발 빌드에서만 연다. Steam 은 사용자가 「시작 옵션」으로 임의의 명령줄
            //   인자를 붙일 수 있게 해 준다 — 이 조건이 인자 하나뿐이면 출시 빌드에서도
            //   열려서, 플레이어가 -identityName 으로 자기 신원을 덮어쓸 수 있다.
            //   이름을 실제로 로비에 싣게 되면 그대로 사칭이 된다.
            //   로컬 다피어 검증은 Development 빌드로 하므로 이 조건으로 막히지 않는다.
            if (isDebugBuild && DevIdentitySource.TryReadName(args, out _))
            {
                return new DevIdentitySource(args);
            }

            if (isBatchMode) { return new NullIdentitySource(); }

            // ★ 한 번만 읽는다. null 검사와 호출이 각각 읽으면 그 사이에 ClearSteamSource 가
            //   돌았을 때 호출이 NullReferenceException 을 내고, 사유가 「예외」로 찍혀
            //   Steam 구현체가 터진 것처럼 보인다.
            Func<ILocalIdentitySource> factory = _steamFactory;

            if (factory != null)
            {
                // ★ 반드시 감싼다. 여기서 예외가 나가면 StartAsync 밖으로 흘러
                //   SessionCoordinator 의 catch (Exception) 이 그것을 NetworkError 로
                //   바꿔 버린다 — 플레이어에게는 「네트워크 오류」로 보이고, 출시 빌드에서는
                //   아래 [IDENTITY] 로그도 컴파일에서 빠져 있어 단서가 하나도 안 남는다.
                //   신원 문제가 영영 네트워크 장애로 오진된다.
                //
                //   Steam 래퍼는 클라이언트 부재·초기화 실패로 던질 수 있다. 그것이
                //   세션 시작을 막아서는 안 된다 — 이 등록 지점의 계약이
                //   「연동이 실패한 실행에서도 게임이 선다」이기 때문이다.
                //   ★ 만드는 것과 물어보는 것을 같은 try 안에 둔다. 처음에는 호출만 감쌌는데
                //     바로 다음 줄의 IsReady 읽기가 밖에 남아 있었다 — 구현체가 그 속성에서
                //     던지면 막았다고 생각한 증상이 그대로 났다. 한 결함에 출구가 둘이었다.
                ILocalIdentitySource steam = null;
                bool ready = false;
                string reason;

                try
                {
                    // 등록된 쪽이 null 을 돌려줄 수 있다 — Steam 이 도중에 내려간 경우다.
                    steam = factory();
                    ready = steam != null && steam.IsReady;

                    // 사유는 값을 실제로 알게 된 자리에서 정한다. 미리 정해 두면
                    // 예외로 빠졌을 때 틀린 사유가 남는다.
                    reason = steam == null ? "null 을 돌려줌" : "IsReady=false";
                }
                catch (Exception exception)
                {
                    reason = "예외: " + exception.GetType().Name + " " + exception.Message;
                }

                if (ready) { return steam; }

                // ★ 조용히 넘어가면 안 된다. Steam 이 켜진 기계인데 플레이어가 자기 이름
                //   대신 난수 이름으로 플레이하게 되고, 로그만 봐서는 「아직 준비 안 됐다」와
                //   「아예 없다」와 「터졌다」가 구분되지 않는다.
                //   초기화가 비동기라 세션을 일찍 시작하면 실제로 이 자리에 온다.
                //
                //   이 경고는 #if 로 감싸지 않는다 — 출시 빌드에서 진단할 유일한 줄이고,
                //   이름·식별자를 찍지 않으므로 감쌀 이유도 없다.
                //
                //   ★ 같은 사유가 몇 번째인지 같이 찍는다. 이 자리는 피어를 만들 때마다
                //     지나가고, 방 코드가 충돌하면 한 번의 방 만들기로 다섯 번까지 온다.
                //     번호가 없으면 로그만 보고 「다섯 번 실패」와 「한 번을 다섯 번 재시도」를
                //     가를 수 없다 — 진단하려고 넣은 줄이 진단을 헷갈리게 한다.
                _sameReasonCount = reason == _lastWarnedReason ? _sameReasonCount + 1 : 1;
                _lastWarnedReason = reason;

                Debug.LogWarning(
                    $"[IDENTITY] Steam 신원을 쓰지 못해 개발용 이름으로 대체합니다."
                    + $" 사유={reason} (같은 사유 {_sameReasonCount}번째)");
            }

            // ★★ 여기에 인자를 넘기지 않는다. ④는 「난수」 갈래다.
            //
            //   ★ 4차가 위 127행에 단 출시 게이트를 이 한 줄이 통째로 우회하고 있었다.
            //     그때는 `new DevIdentitySource()` 였고, 그 생성자가 안에서
            //     Environment.GetCommandLineArgs() 를 다시 읽었다. 게이트는 넘겨받은
            //     args 를 보고 거부하는데 대체 경로가 명령줄을 직접 읽어 버려서,
            //     출시 빌드에서 Steam 「시작 옵션」의 -identityName 이 그대로 먹었다.
            //     한 결함에 출구가 둘이었던 3차와 같은 모양이고, 이번에는 시험이
            //     그것을 가렸다 — 시험이 넘긴 args 를 그 경로가 안 읽었기 때문이다.
            //
            //   그래서 그 생성자를 아예 없앴고, 여기서는 null 을 명시해서 넘긴다.
            //   개발 빌드에서 이 자리에 오는 경우는 「인자에 쓸 이름이 없었다」뿐이라
            //   (있으면 127행에서 돌아갔다) null 과 args 의 결과가 같다.
            return new DevIdentitySource(args: null);
        }
    }
}
