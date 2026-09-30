namespace GetOut.Network
{
    /// <summary>
    /// <b>Steam 없이 도는 개발·QA 경로의 신원.</b> 이름을 실행 인자로 받는다.
    ///
    /// <para>
    /// <b>왜 필요한가.</b> Steam 신원은 기계당 하나라 한 기계에서 창을 셋 띄우면
    /// 셋 다 같은 이름이 된다. 로컬 다피어로 확인하는 일이 그대로 막히므로,
    /// <b>피어마다 다른 값을 줄 수 있는 경로</b>가 따로 있어야 한다.
    /// </para>
    ///
    /// <para>
    /// <b>주는 방법은 창마다 <c>-logFile</c> 을 따로 주는 것과 같다.</b>
    /// <code>
    /// SSAFYE101.exe -identityName 집주인 -logFile win1.log
    /// SSAFYE101.exe -identityName 도둑A  -logFile win2.log
    /// </code>
    /// </para>
    ///
    /// <para>
    /// <b>인자를 안 주면 난수 이름으로 떨어진다.</b> 난수는 부를 때마다 달라서,
    /// 에디터에서 다피어를 띄워도(<c>PeerMode.Multiple</c>) 서로 겹치지 않는다.
    /// </para>
    ///
    /// <para>
    /// ⚠️ <b>한 프로세스에 피어를 여럿 띄우면서 인자를 주면 전부 같은 이름이 된다.</b>
    /// 명령줄은 프로세스당 하나라 인자 하나로 여럿을 가를 수 없다. 이름을 갈라야 하는
    /// 검증은 <b>프로세스를 나눠서</b> 한다 — 창마다 <c>-logFile</c> 을 따로 주는
    /// 지금 방식이 그대로 쓰인다.
    /// </para>
    /// </summary>
    internal sealed class DevIdentitySource : ILocalIdentitySource
    {
        /// <summary>
        /// 이름을 주는 실행 인자. 값은 바로 다음 인자다.
        /// <b>유니티가 해석하지 않는 이름이어야 한다</b> — 엔진이 쓰는 인자와 겹치면
        /// 엔진이 먼저 가져가고 우리 쪽에는 안 온다.
        /// </summary>
        internal const string NameArgument = "-identityName";

        private readonly string _name;
        private readonly string _id;

        /// <summary>
        /// 주어진 인자 배열로 만든다. <b>실행 환경을 읽지 않으므로 표로 시험할 수 있다.</b>
        /// 난수 이름을 원하면 <c>null</c> 을 넘긴다.
        ///
        /// <para>
        /// ★ <b>인자를 안 받는 생성자를 두지 않는다.</b> 처음에는 편의로
        /// <c>: this(Environment.GetCommandLineArgs())</c> 짜리를 뒀는데,
        /// 그것이 <see cref="LocalIdentity"/> 의 <b>출시 빌드 게이트를 통째로 우회했다.</b>
        /// 게이트는 <b>넘겨받은 배열</b>을 보고 거부하는데, 그 아래 대체 경로가
        /// 매개변수 없는 생성자를 불러 <b>명령줄을 다시 읽었다</b> — Steam
        /// 「시작 옵션」으로 준 <c>-identityName</c> 이 출시 빌드에서 그대로 먹었다.
        /// <b>인자는 위에서 내려온다. 이 타입은 스스로 환경을 읽지 않는다.</b>
        /// </para>
        /// </summary>
        internal DevIdentitySource(string[] args)
        {
            if (TryReadName(args, out string given))
            {
                // ★ 인자를 그대로 쓴다. 번호를 덧붙이지 않는다.
                //
                //   처음에는 「한 프로세스의 몇 번째 피어인가」를 정적 카운터로 세어
                //   두 번째부터 번호를 붙였다. 그런데 그 카운터는 살아 있는 피어 수가
                //   아니라 이 생성자가 불린 횟수를 센다. 세션 시작은 한 프로세스에서
                //   여러 번 불린다 — 방 코드가 충돌하면 SessionCoordinator 가 최대
                //   다섯 번까지 다시 시도하고, 로비로 돌아와 방을 또 만들 수도 있다.
                //   그래서 러너가 하나뿐인데도 이름이 「집주인-2」로 바뀌었고,
                //   StableId 까지 같이 바뀌어 「같은 사람을 다시 알아보는 값」이
                //   재시도 한 번에 깨졌다.
                _name = given;
            }
            else
            {
                // 인자가 없으면 난수다. 부를 때마다 달라서 한 프로세스에 피어가
                // 여럿이어도(에디터 다피어) 서로 겹치지 않는다.
                _name = FusionLobbyBackend.BuildPlaceholderName();
            }

            _id = "dev:" + _name;
        }

        public bool IsReady => true;

        public string RawName => _name;

        public string StableId => _id;

        /// <summary>
        /// <see cref="NameArgument"/> 다음 인자를 읽는다.
        ///
        /// <para>
        /// <b>이름이 「있나」와 「무엇인가」를 한 곳에서 판정한다.</b> 두 판정을 따로 두면
        /// 파싱 규칙을 한쪽만 고쳤을 때 조용히 어긋난다 — 사람이 인자를 줬는데 무시되고,
        /// 무시된 이유가 아무 데도 안 남는다.
        /// </para>
        ///
        /// <para>
        /// <b>에디터에서는 대개 없다</b> — 에디터를 띄운 인자가 오기 때문이다.
        /// </para>
        ///
        /// <para>
        /// <b>먼저 나온 것이 이긴다.</b> 값이 못 쓸 것이면 없는 것으로 치고
        /// <b>거기서 멈춘다</b> — 뒤에 같은 인자가 또 있어도 보지 않는다. 명령줄 인자의
        /// 흔한 관례대로 첫 지정을 존중하는 쪽이고, 「앞의 빈 값을 뒤가 덮는다」로 하면
        /// 어느 것이 쓰였는지 읽는 사람이 예측하기 어려워진다.
        /// </para>
        ///
        /// <para>
        /// <b>실행 환경을 읽지 않으므로 표로 시험할 수 있다.</b>
        /// 규칙을 문서에만 적어 두면 다음 사람이 「버그인가?」 하고 고친다.
        /// </para>
        ///
        /// <para>
        /// ★ <b>명령줄을 대신 읽어 주는 과부하를 두지 않는다.</b> 생성자 쪽과 같은
        /// 이유다 — 그런 편의 함수가 있으면 <see cref="LocalIdentity"/> 의 출시 빌드
        /// 게이트를 거치지 않고 인자를 읽는 자리가 생긴다. 실제로 생성자에서 그렇게
        /// 났다. <b>명령줄을 읽는 곳은 <c>LocalIdentity.CreateForPeer()</c> 한 곳뿐이다.</b>
        /// </para>
        ///
        /// <para>
        /// <b>값이 <c>-</c> 로 시작하면 거부한다.</b> <c>-identityName -logFile win1.log</c>
        /// 처럼 값을 빠뜨리면 다음 깃발이 이름이 되어 버린다. 이름이 <c>-logFile</c> 인
        /// 플레이어가 로비에 서는 것보다, 인자를 못 읽었다고 보고 난수로 떨어지는 쪽이
        /// 낫다 — 개발용 이름에 <c>-</c> 로 시작하는 값을 쓸 일은 없다.
        /// </para>
        /// </summary>
        internal static bool TryReadName(string[] args, out string name)
        {
            name = null;

            if (args == null) { return false; }

            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] != NameArgument) { continue; }

                string value = args[i + 1];

                // 빈 값·공백뿐인 값·다음 깃발을 값으로 집은 경우는 못 쓴다.
                if (string.IsNullOrWhiteSpace(value)) { break; }
                if (value[0] == '-') { break; }

                name = value;
                return true;
            }

            return false;
        }
    }
}
