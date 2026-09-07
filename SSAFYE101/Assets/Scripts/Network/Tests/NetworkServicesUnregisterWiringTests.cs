using System;
using NUnit.Framework;
using UnityEngine;

namespace GetOut.Network.Tests
{
    /// <summary>
    /// 해제 표면의 <b>배선</b>을 잰다 (S15P21E101-227).
    /// <see cref="RegistrationOwnershipTests"/> 가 판정을 덮고, 여기가 그 판정이
    /// 실제 오브젝트에 붙어 있는지를 덮는다.
    ///
    /// <para>
    /// <b>실제 <see cref="NetworkServices"/> 를 세운다.</b> EditMode 의
    /// <c>AddComponent</c> 는 <c>Awake</c> 를 부르지 않으므로 세션·릴레이·로비가
    /// 전부 <c>null</c> 인 채로 만들어진다. 해제 경로가 그것들을 건드리지 않기
    /// 때문에 성립한다 — <b>Awake 가 필요한 경로는 이 방식으로 못 잰다.</b>
    /// </para>
    ///
    /// <para>
    /// <b>여기서만 보이는 것.</b> 알림이 실제로 나는지는 판정 테스트로 안 잡힌다.
    /// 해제 본문에서 <c>RaiseSpectatorTargetsChanged</c> 를 빼도 판정 9문제는
    /// 전부 통과한다. 그 회귀를 잡는 자리가 이 파일이다.
    /// </para>
    ///
    /// <para>
    /// <b>명부는 비어 있다.</b> 채우려면 로비가 필요하다. 그래서
    /// <c>CanSpectate</c> 의 답이 뒤집히는 것은 여기서 재지 않는다 —
    /// 그쪽은 2026-09-04 에 2피어로 실측했다. 여기가 세는 것은 <b>알림 횟수</b>다.
    /// </para>
    /// </summary>
    public sealed class NetworkServicesUnregisterWiringTests
    {
        private static bool Mine(PlayerId id) => true;

        private static bool Theirs(PlayerId id) => false;

        private GameObject _host;

        private NetworkServices _services;

        private int _notifications;

        [SetUp]
        public void SetUp()
        {
            _host = new GameObject(nameof(NetworkServicesUnregisterWiringTests));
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
    }
}
