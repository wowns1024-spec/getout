using System.Collections.Generic;
using NUnit.Framework;

namespace GetOut.Network.Tests
{
    /// <summary>
    /// 스폰 스냅샷에 실을 역할을 수신자에게 넘기는 자리의 테스트.
    ///
    /// <para>
    /// <b>찾는 일과 넣는 일을 가른 덕에 이 표가 선다.</b> 찾는 쪽은
    /// <c>GetComponentsInChildren</c> 이라 씬과 프리팹이 있어야 돌지만,
    /// <see cref="PlayerSpawner.ApplyRoleToAll"/> 은 유니티 타입을 받지 않는다.
    /// </para>
    ///
    /// <para>
    /// <b>「수신자가 없으면 아무 일도 안 한다」를 여기서 잡는 이유.</b> 그 갈래는
    /// 실측으로는 「아무 일도 안 일어난다」라서 통과와 미실행이 구분되지 않는다
    /// — 예외가 나는지 아닌지로만 갈린다.
    /// </para>
    /// </summary>
    public sealed class SpawnRoleDeliveryTests
    {
        /// <summary>받은 값을 그대로 적어 두는 수신자. 몇 번 불렸는지도 센다.</summary>
        private sealed class RecordingReceiver : ISpawnRoleReceiver
        {
            public FinalRole Received { get; private set; } = FinalRole.Unassigned;

            public int CallCount { get; private set; }

            public void ApplySpawnRole(FinalRole role)
            {
                Received = role;
                CallCount++;
            }
        }

        [Test]
        public void 수신자_전원이_같은_역할을_받는다()
        {
            var first = new RecordingReceiver();
            var second = new RecordingReceiver();

            PlayerSpawner.ApplyRoleToAll(new ISpawnRoleReceiver[] { first, second }, FinalRole.Homeowner);

            Assert.That(first.Received, Is.EqualTo(FinalRole.Homeowner));
            Assert.That(second.Received, Is.EqualTo(FinalRole.Homeowner));
        }

        [Test]
        public void 한_수신자는_한_번만_불린다()
        {
            var receiver = new RecordingReceiver();

            PlayerSpawner.ApplyRoleToAll(new ISpawnRoleReceiver[] { receiver }, FinalRole.Thief);

            Assert.That(receiver.CallCount, Is.EqualTo(1));
        }

        /// <summary>
        /// 로비 스폰의 갈래다. <b>안 부르는 것이 아니라 <see cref="FinalRole.Unassigned"/>
        /// 로 부른다</b> — 받는 쪽이 「아직 안 왔다」와 「이 오브젝트는 안 갖는다」를
        /// 가르지 않아도 되게 하려는 것이다.
        /// </summary>
        [Test]
        public void 미확정_역할도_그대로_전달된다()
        {
            var receiver = new RecordingReceiver();

            PlayerSpawner.ApplyRoleToAll(new ISpawnRoleReceiver[] { receiver }, FinalRole.Unassigned);

            Assert.That(receiver.CallCount, Is.EqualTo(1));
            Assert.That(receiver.Received, Is.EqualTo(FinalRole.Unassigned));
        }

        /// <summary>
        /// 아바타 쪽 구현이 아직 없는 동안의 갈래다. <b>스폰이 깨지지 않아야 한다.</b>
        /// </summary>
        [Test]
        public void 수신자가_없으면_아무_일도_하지_않는다()
        {
            Assert.DoesNotThrow(
                () => PlayerSpawner.ApplyRoleToAll(new ISpawnRoleReceiver[0], FinalRole.Thief));
        }

        /// <summary>
        /// <c>GetComponentsInChildren</c> 은 null 을 돌려주지 않지만,
        /// <b>이 함수는 그 호출부 하나만 믿고 서 있지 않는다</b> — 공개 함수라 테스트와
        /// 다음 호출부가 같은 보장을 받아야 한다.
        /// </summary>
        [Test]
        public void 목록이_없어도_터지지_않는다()
        {
            Assert.DoesNotThrow(
                () => PlayerSpawner.ApplyRoleToAll(null, FinalRole.Homeowner));
        }

        /// <summary>
        /// 목록 가운데가 비어 있어도 뒤가 받는다. <b>앞에서 멈추면 한 아바타만 갈린다.</b>
        /// </summary>
        [Test]
        public void 빈_칸이_있어도_나머지가_받는다()
        {
            var receiver = new RecordingReceiver();

            var receivers = new List<ISpawnRoleReceiver> { null, receiver };

            PlayerSpawner.ApplyRoleToAll(receivers, FinalRole.Thief);

            Assert.That(receiver.Received, Is.EqualTo(FinalRole.Thief));
        }
    }
}
