using System.Threading;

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
    /// ★ <b>인자를 안 주면 난수 이름으로 떨어진다.</b> 한 프로세스 안에 러너가 여럿인
    /// 경우(<c>PeerMode.Multiple</c> 로 에디터에서 다피어를 띄울 때)는 인자 하나로 여럿을
    /// 가를 수 없으므로, <b>두 번째 피어부터 번호를 붙인다.</b> 난수 쪽은 부를 때마다
    /// 달라서 번호가 필요 없다.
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

        /// <summary>
        /// 이 프로세스에서 몇 번째로 만들어진 피어인가. 1부터 센다.
        /// <b>한 프로세스에 러너가 하나면 언제나 1</b> 이라 이름이 그대로 쓰인다.
        /// </summary>
        private static int _peerCount;

        private readonly string _name;
        private readonly string _id;

        internal DevIdentitySource()
        {
            int peer = Interlocked.Increment(ref _peerCount);
            string given = ReadNameArgument();

            if (string.IsNullOrWhiteSpace(given))
            {
                // 난수는 부를 때마다 다르다. 같은 프로세스의 다른 피어와 겹치지 않는다.
                _name = FusionLobbyBackend.BuildPlaceholderName();

                // ★ 이 경우 식별자는 실행마다 달라진다. 「같은 사람을 다시 알아본다」가
                //   성립하지 않는데, 이름 자체가 매번 새로 뽑히므로 그게 정직한 값이다.
                _id = "dev:" + _name;
            }
            else
            {
                _name = peer == 1 ? given : given + "-" + peer;
                _id = "dev:" + _name;
            }
        }

        public bool IsReady => true;

        public string RawName => _name;

        public string StableId => _id;

        /// <summary>
        /// <see cref="NameArgument"/> 다음 인자를 읽는다. 없으면 <c>null</c>.
        /// <b>에디터에서는 대개 없다</b> — 에디터를 띄운 인자가 오기 때문이다.
        /// </summary>
        private static string ReadNameArgument()
        {
            string[] args = System.Environment.GetCommandLineArgs();

            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == NameArgument) { return args[i + 1]; }
            }

            return null;
        }
    }
}
