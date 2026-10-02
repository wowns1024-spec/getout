using NUnit.Framework;

namespace GetOut.Network.Tests
{
    /// <summary>
    /// 어느 신원 공급자를 고르는가의 규칙 테스트.
    ///
    /// <para>
    /// ★ <b>출시 빌드 갈래가 이 표의 핵심이다.</b> <c>Debug.isDebugBuild</c> 는
    /// 에디터에서 언제나 참이라, 「출시 빌드에서 개발용 문이 닫히는가」는 실행으로는
    /// 확인할 방법이 없다. 가장 확인이 필요한 갈래가 가장 확인이 안 되는 갈래였다 —
    /// 그래서 판정을 순수 함수로 갈라 여기서 고정한다.
    /// </para>
    ///
    /// <para>
    /// 막는 것: Steam 은 사용자가 「시작 옵션」으로 임의의 명령줄 인자를 붙일 수 있게
    /// 해 준다. 개발용 문이 인자만 보고 열리면 플레이어가 자기 신원을 덮어쓸 수 있고,
    /// 이름이 로비에 실리게 되면 그대로 사칭이 된다.
    /// </para>
    /// </summary>
    public class LocalIdentityChoiceTests
    {
        private static readonly string[] WithName = { "GetOut.exe", DevIdentitySource.NameArgument, "집주인" };
        private static readonly string[] NoName = { "GetOut.exe", "-logFile", "a.log" };

        [TearDown]
        public void 등록을_지운다() => LocalIdentity.ClearSteamSource();

        // --- ★ 출시 빌드에서 개발용 문이 닫힌다 ---

        /// <summary>
        /// ★★ <b>이 시험은 5차 전까지 틀린 이유로 통과하고 있었다.</b> 대체 경로가
        /// 여기서 넘긴 <c>args</c> 를 안 읽고 <b>테스트 러너 프로세스의 실제 명령줄</b>을
        /// 읽었고, 거기엔 <c>-identityName</c> 이 없어서 언제나 난수가 나왔다 —
        /// 게이트가 열려 있어도 초록이었다. 대체 경로에서 환경 읽기를 없앤 지금은
        /// <b>넘긴 배열이 유일한 입력</b>이라 아래 단언이 실제로 그 문을 본다.
        /// </summary>
        [Test]
        public void 출시_빌드는_인자가_있어도_개발용을_쓰지_않는다()
        {
            var source = LocalIdentity.CreateForPeer(isDebugBuild: false, isBatchMode: false, args: WithName);

            Assert.That(source, Is.Not.InstanceOf<DevIdentitySource>().Or.Property("RawName").Not.EqualTo("집주인"),
                "출시 빌드에서 -identityName 이 먹으면 Steam 시작 옵션으로 신원을 덮어쓸 수 있다");
            Assert.That(source.RawName, Is.Not.EqualTo("집주인"));
        }

        [Test]
        public void 개발_빌드는_인자를_쓴다()
        {
            var source = LocalIdentity.CreateForPeer(isDebugBuild: true, isBatchMode: false, args: WithName);

            Assert.That(source, Is.InstanceOf<DevIdentitySource>());
            Assert.That(source.RawName, Is.EqualTo("집주인"));
        }

        // --- 배치모드 ---

        [Test]
        public void 배치모드는_신원이_없다()
        {
            var source = LocalIdentity.CreateForPeer(isDebugBuild: true, isBatchMode: true, args: NoName);

            Assert.That(source, Is.InstanceOf<NullIdentitySource>());
            Assert.That(source.IsReady, Is.False);
        }

        [Test]
        public void 개발_빌드에서_인자가_있으면_배치모드보다_앞선다()
        {
            var source = LocalIdentity.CreateForPeer(isDebugBuild: true, isBatchMode: true, args: WithName);

            Assert.That(source.RawName, Is.EqualTo("집주인"),
                "배치모드로 이름을 확인하는 판을 막지 않는다");
        }

        [Test]
        public void 출시_빌드의_배치모드는_인자가_있어도_신원이_없다()
        {
            var source = LocalIdentity.CreateForPeer(isDebugBuild: false, isBatchMode: true, args: WithName);

            Assert.That(source, Is.InstanceOf<NullIdentitySource>());
        }

        // --- Steam 경로 ---

        [Test]
        public void Steam_이_준비되면_그것을_쓴다()
        {
            var steam = new 가짜신원("SteamUser", ready: true);
            LocalIdentity.RegisterSteamSource(() => steam);

            var source = LocalIdentity.CreateForPeer(isDebugBuild: false, isBatchMode: false, args: NoName);

            Assert.That(source, Is.SameAs(steam));
        }

        [Test]
        public void Steam_이_준비되지_않으면_개발용으로_떨어진다()
        {
            LocalIdentity.RegisterSteamSource(() => new 가짜신원("SteamUser", ready: false));

            var source = LocalIdentity.CreateForPeer(isDebugBuild: false, isBatchMode: false, args: NoName);

            Assert.That(source, Is.InstanceOf<DevIdentitySource>());
        }

        /// <summary>
        /// ★ 5차에서 연 자리. <b>Steam 대체 갈래는 실제 출시 실행이 지나가는 길이다</b> —
        /// Steam 이 켜진 기계에서 초기화가 늦거나 실패하면 여기로 온다. 위 게이트
        /// 시험과 <b>다른 자리</b>라 따로 고정한다: 앞은 ①에서 막히는 길이고
        /// 이쪽은 ③을 지나 ④로 떨어지는 길이다. 한쪽만 잠그면 문이 하나 남는다.
        /// </summary>
        [Test]
        public void 출시_빌드는_Steam_대체로_떨어져도_인자를_쓰지_않는다()
        {
            LocalIdentity.RegisterSteamSource(() => new 가짜신원("SteamUser", ready: false));

            var source = LocalIdentity.CreateForPeer(isDebugBuild: false, isBatchMode: false, args: WithName);

            Assert.That(source, Is.InstanceOf<DevIdentitySource>());
            Assert.That(source.RawName, Is.Not.EqualTo("집주인"),
                "대체 경로가 명령줄을 다시 읽으면 출시 게이트가 무의미해진다");
        }

        [Test]
        public void Steam_공급자가_던져도_게임이_선다()
        {
            LocalIdentity.RegisterSteamSource(() => throw new System.InvalidOperationException("Steam 없음"));

            var source = LocalIdentity.CreateForPeer(isDebugBuild: false, isBatchMode: false, args: NoName);

            Assert.That(source, Is.InstanceOf<DevIdentitySource>(),
                "등록 지점의 계약이 「연동이 실패한 실행에서도 게임이 선다」다");
        }

        /// <summary>
        /// ★ 3차에서 잡은 자리. <c>IsReady</c> 읽기가 try 밖에 있으면 여기서 예외가
        /// 밖으로 나가 세션 시작이 「네트워크 오류」로 둔갑한다.
        /// </summary>
        [Test]
        public void Steam_의_IsReady_가_던져도_게임이_선다()
        {
            LocalIdentity.RegisterSteamSource(() => new 던지는신원());

            var source = LocalIdentity.CreateForPeer(isDebugBuild: false, isBatchMode: false, args: NoName);

            Assert.That(source, Is.InstanceOf<DevIdentitySource>());
        }

        [Test]
        public void Steam_이_null_을_돌려줘도_게임이_선다()
        {
            LocalIdentity.RegisterSteamSource(() => null);

            var source = LocalIdentity.CreateForPeer(isDebugBuild: false, isBatchMode: false, args: NoName);

            Assert.That(source, Is.InstanceOf<DevIdentitySource>());
        }

        [Test]
        public void 개발_빌드의_인자는_Steam_보다_앞선다()
        {
            LocalIdentity.RegisterSteamSource(() => new 가짜신원("SteamUser", ready: true));

            var source = LocalIdentity.CreateForPeer(isDebugBuild: true, isBatchMode: false, args: WithName);

            Assert.That(source.RawName, Is.EqualTo("집주인"),
                "Steam 이 켜진 기계에서도 다피어를 확인해야 한다");
        }

        // --- 시험용 대역 ---

        private sealed class 가짜신원 : ILocalIdentitySource
        {
            private readonly string _name;
            internal 가짜신원(string name, bool ready) { _name = name; IsReady = ready; }
            public bool IsReady { get; }
            public string RawName => _name;
            public string StableId => "steam:" + _name;
        }

        private sealed class 던지는신원 : ILocalIdentitySource
        {
            public bool IsReady => throw new System.InvalidOperationException("Steam 이 내려갔다");
            public string RawName => throw new System.InvalidOperationException();
            public string StableId => throw new System.InvalidOperationException();
        }
    }
}
