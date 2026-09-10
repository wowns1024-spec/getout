using System;
using NUnit.Framework;
using UnityEngine;

namespace GetOut.Network.Tests
{
    /// <summary>
    /// <b>실제 <see cref="NetworkServices"/> 오브젝트를 세워 공개 표면의 배선을
    /// 잰다.</b> 지금 덮는 것은 등록 해제(S15P21E101-227)와 관전 판정 준비
    /// 여부(S15P21E101-234)다.
    ///
    /// <para>
    /// <b>이 틀이 성립하는 이유.</b> EditMode 의 <c>AddComponent</c> 는
    /// <c>Awake</c> 를 부르지 않으므로 세션·릴레이·로비가 전부 <c>null</c> 인
    /// 채로 만들어진다. 여기서 재는 경로들이 그것들을 건드리지 않기 때문에
    /// 성립한다 — <b>Awake 가 필요한 경로는 이 방식으로 못 잰다.</b>
    /// </para>
    ///
    /// <para>
    /// <b>판정 테스트와 나뉘는 선.</b> <see cref="RegistrationOwnershipTests"/>
    /// 가 판정을 덮고, 여기가 그 판정이 실제 오브젝트에 붙어 있는지를 덮는다.
    /// 알림이 실제로 나는지는 판정 테스트로 안 잡힌다 — 해제 본문에서
    /// <c>RaiseSpectatorTargetsChanged</c> 를 빼도 판정 9문제는 전부 통과한다.
    /// 그 회귀를 잡는 자리가 이 파일이다.
    /// </para>
    ///
    /// <para>
    /// <b>명부는 비어 있다.</b> 채우려면 로비가 필요하다. 그래서
    /// <c>CanSpectate</c> 의 답이 뒤집히는 것은 여기서 재지 않는다 —
    /// 그쪽은 2026-09-04 에 2피어로 실측했다. 여기가 세는 것은
    /// <b>알림 횟수</b>와 <b>준비 여부 값</b>이다.
    /// </para>
    ///
    /// <para>
    /// <b>새 배선을 얹을 때 이 파일에 얹는다.</b> 틀을 복사해 새 파일을 만들면
    /// SetUp·TearDown 이 두 곳으로 갈라지고, 한쪽만 고치게 된다.
    /// </para>
    /// </summary>
    public sealed class NetworkServicesWiringTests
    {
        private static bool Mine(PlayerId id) => true;

        private static bool Theirs(PlayerId id) => false;

        private GameObject _host;

        private NetworkServices _services;

        private int _notifications;

        [SetUp]
        public void SetUp()
        {
            _host = new GameObject(nameof(NetworkServicesWiringTests));
            _services = _host.AddComponent<NetworkServices>();
            _notifications = 0;
            _services.SpectatorTargetsChanged += Count;
        }

        [TearDown]
        public void TearDown()
        {
            if (_services != null) { _services.SpectatorTargetsChanged -= Count; }

            if (_host != null) { UnityEngine.Object.DestroyImmediate(_host); }
        }

        private void Count() => _notifications++;

        [Test]
        public void 등록하면_알림이_난다()
        {
            _services.RegisterSpectatorTargetCheck(Mine);

            Assert.That(_notifications, Is.EqualTo(1));
        }

        [Test]
        public void 내_것으로_해제하면_알림이_난다()
        {
            _services.RegisterSpectatorTargetCheck(Mine);

            _services.UnregisterSpectatorTargetCheck(Mine);

            Assert.That(_notifications, Is.EqualTo(2), "등록 1 + 해제 1");
        }

        [Test]
        public void 메서드_그룹으로_해제해도_풀린다()
        {
            // 등록 지점과 해제 지점이 다르면 델리게이트 객체가 서로 다르다.
            // 참조 비교로 짜면 여기서 알림이 1회에 멈춘다.
            var registered = (Func<PlayerId, bool>)Mine;
            var candidate = (Func<PlayerId, bool>)Mine;
            Assert.That(ReferenceEquals(registered, candidate), Is.False, "전제: 두 객체가 달라야 한다");

            _services.RegisterSpectatorTargetCheck(registered);

            _services.UnregisterSpectatorTargetCheck(candidate);

            Assert.That(_notifications, Is.EqualTo(2));
        }

        [Test]
        public void 남의_것으로는_해제되지_않는다()
        {
            _services.RegisterSpectatorTargetCheck(Mine);

            _services.UnregisterSpectatorTargetCheck(Theirs);

            Assert.That(_notifications, Is.EqualTo(1), "등록 1회에서 멈춰야 한다");
        }

        [Test]
        public void null_로는_해제되지_않는다()
        {
            _services.RegisterSpectatorTargetCheck(Mine);

            _services.UnregisterSpectatorTargetCheck(null);

            Assert.That(_notifications, Is.EqualTo(1));
        }

        [Test]
        public void 두_번_해제해도_알림은_한_번이다()
        {
            _services.RegisterSpectatorTargetCheck(Mine);
            _services.UnregisterSpectatorTargetCheck(Mine);

            _services.UnregisterSpectatorTargetCheck(Mine);

            Assert.That(_notifications, Is.EqualTo(2), "두 번째 해제는 비울 것이 없다");
        }

        [Test]
        public void 등록도_안_했는데_해제하면_아무_일도_없다()
        {
            _services.UnregisterSpectatorTargetCheck(Mine);

            Assert.That(_notifications, Is.EqualTo(0));
        }

        // ── 관전 판정 준비 여부 (S15P21E101-234) ──────────────────

        [Test]
        public void 꽂기_전에는_준비가_거짓이다()
        {
            Assert.That(_services.IsSpectatorTargetCheckReady, Is.False);
        }

        [Test]
        public void 꽂으면_준비가_참이_된다()
        {
            _services.RegisterSpectatorTargetCheck(Mine);

            Assert.That(_services.IsSpectatorTargetCheckReady, Is.True);
        }

        [Test]
        public void 해제하면_준비가_다시_거짓이_된다()
        {
            _services.RegisterSpectatorTargetCheck(Mine);

            _services.UnregisterSpectatorTargetCheck(Mine);

            Assert.That(_services.IsSpectatorTargetCheckReady, Is.False);
        }

        [Test]
        public void 남의_것으로_해제해도_준비가_유지된다()
        {
            // 소유자 검사가 막았으면 상태도 안 바뀌어야 한다.
            // 여기가 등록 해제와 준비 여부가 맞물리는 자리다.
            _services.RegisterSpectatorTargetCheck(Mine);

            _services.UnregisterSpectatorTargetCheck(Theirs);

            Assert.That(_services.IsSpectatorTargetCheckReady, Is.True);
        }

        [Test]
        public void null_로_해제해도_준비가_유지된다()
        {
            _services.RegisterSpectatorTargetCheck(Mine);

            _services.UnregisterSpectatorTargetCheck(null);

            Assert.That(_services.IsSpectatorTargetCheckReady, Is.True);
        }

        [Test]
        public void 교체해도_준비는_참이다()
        {
            _services.RegisterSpectatorTargetCheck(Mine);

            _services.RegisterSpectatorTargetCheck(Theirs);

            Assert.That(_services.IsSpectatorTargetCheckReady, Is.True);
        }

        [Test]
        public void null_을_넣으면_준비가_거짓이_된다()
        {
            // 기존 해제 방식이다. 여전히 동작해야 한다 — Interaction 이 아직 이것을 쓴다.
            _services.RegisterSpectatorTargetCheck(Mine);

            _services.RegisterSpectatorTargetCheck(null);

            Assert.That(_services.IsSpectatorTargetCheckReady, Is.False);
        }

        [Test]
        public void 준비가_바뀔_때마다_알림이_난다()
        {
            // 준비 여부에 별도 알림을 만들지 않는 근거다.
            // 값이 바뀌는 자리가 곧 알림이 나는 자리여야 UI 가 알림에서 다시 읽을 수 있다.
            _services.RegisterSpectatorTargetCheck(Mine);
            Assert.That(_notifications, Is.EqualTo(1), "거짓 -> 참");

            _services.UnregisterSpectatorTargetCheck(Mine);
            Assert.That(_notifications, Is.EqualTo(2), "참 -> 거짓");
        }

        [Test]
        public void 준비가_참이어도_대상이_있다는_뜻은_아니다()
        {
            // 이 값이 없애려는 혼동을 값 자체가 만들지 않는지 본다.
            // 명부가 비어 있으므로 준비가 참이어도 관전할 사람은 없다.
            _services.RegisterSpectatorTargetCheck(Mine);

            Assert.That(_services.IsSpectatorTargetCheckReady, Is.True);
            Assert.That(_services.CanSpectate(new PlayerId(1)), Is.False, "명부가 비어 있다");
        }

        // ─── 파티 복귀 (S15P21E101-259) ─────────────────────────────

        /// <summary>
        /// <b>러너가 없으면 복귀는 거짓이고 던지지 않는다.</b>
        ///
        /// <para>
        /// 여기서 잴 수 있는 것이 이것뿐이다. 복귀 판정은 <c>NetworkRunner.SceneInfo</c> 를
        /// 읽고, 그 값은 <c>Awake</c> 를 지나 세션이 서야 존재한다 —
        /// 이 틀에서는 첫 가드에서 반환한다. <b>판정 자체는 2피어 실측이 검증 수단이다.</b>
        /// </para>
        ///
        /// <para>
        /// 그래도 이 한 줄이 값을 한다. 가드를 지우거나 순서를 바꿔
        /// <c>_sessionBackend.ActiveRunner</c> 를 검사 없이 읽으면 여기서 터진다.
        /// 그 사고는 파티 복귀를 부르는 화면이 없는 동안에는 아무도 못 만난다.
        /// </para>
        /// </summary>
        [Test]
        public void 러너가_없으면_복귀는_거짓이고_던지지_않는다()
        {
            Assert.That(_services.ReturnPartyToLobby(), Is.False);
        }

        /// <summary>
        /// <b>씬 번호를 꽂아도 답이 바뀌지 않는다.</b> 기준만 서고 러너는 여전히 없다.
        ///
        /// <para>
        /// 순서 사고를 잡는 자리다 — 씬 기준을 세우는 것과 러너를 확인하는 것이
        /// 뒤바뀌면, 러너 없이 부른 호출이 「로비에 있다」로 답할 수 있다.
        /// </para>
        /// </summary>
        [Test]
        public void 씬을_꽂아도_러너가_없으면_복귀는_거짓이다()
        {
            _services.SetNetworkScene(0, spawnPlayers: false);

            Assert.That(_services.ReturnPartyToLobby(), Is.False);
        }
    }
}
