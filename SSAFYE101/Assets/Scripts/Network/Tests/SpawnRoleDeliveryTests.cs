using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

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
        /// <summary>
        /// 받자마자 던지는 수신자. <b>다른 모듈의 구현이 터지는 경우를 대신한다.</b>
        /// </summary>
        private sealed class ThrowingReceiver : ISpawnRoleReceiver
        {
            public void ApplySpawnRole(FinalRole role)
                => throw new InvalidOperationException("수신자가 터졌습니다");
        }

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

        /// <summary>
        /// ★ 이것이 제일 무거운 갈래다. <b>이 함수는 스폰 콜백 안에서 돌고 구현은 남의
        /// 코드다.</b> 예외가 밖으로 나가면 그 사람의 스폰 요청 표시가 남아 같은 경기
        /// 안에서 다시 세워지지 않는다.
        /// </summary>
        [Test]
        public void 한_수신자가_터져도_밖으로_안_나가고_나머지가_받는다()
        {
            LogAssert.Expect(LogType.Error, new Regex("예외를 던졌습니다"));

            var survivor = new RecordingReceiver();

            var receivers = new ISpawnRoleReceiver[] { new ThrowingReceiver(), survivor };

            Assert.DoesNotThrow(() => PlayerSpawner.ApplyRoleToAll(receivers, FinalRole.Homeowner));

            Assert.That(survivor.Received, Is.EqualTo(FinalRole.Homeowner));
        }

        /// <summary>
        /// <b>조용히 삼키지 않는다.</b> 역할이 안 선 이유가 로그에 남아야 한다 —
        /// 안 남기면 다음 사람이 「왜 도둑 외형인가」를 스폰 쪽에서 찾지 못한다.
        /// </summary>
        [Test]
        public void 터진_수신자는_오류로_남는다()
        {
            LogAssert.Expect(LogType.Error, new Regex($"{nameof(ThrowingReceiver)}.*{FinalRole.Thief}"));

            PlayerSpawner.ApplyRoleToAll(new ISpawnRoleReceiver[] { new ThrowingReceiver() }, FinalRole.Thief);
        }

        /// <summary>
        /// 경고를 낼 차례인가의 표. <b>가드가 뒤집히면 여기서 깨진다</b> —
        /// 로그는 아무 테스트도 세지 않으므로 판정을 밖으로 빼서 잰다.
        /// </summary>
        [TestCase(0, FinalRole.Homeowner, false, true, TestName = "역할이_있는데_받을_사람이_없으면_알린다")]
        [TestCase(0, FinalRole.Unassigned, false, false, TestName = "로비_스폰에서는_알리지_않는다")]
        [TestCase(1, FinalRole.Homeowner, false, false, TestName = "받을_사람이_있으면_알리지_않는다")]
        [TestCase(0, FinalRole.Thief, true, false, TestName = "이미_알렸으면_다시_알리지_않는다")]
        public void 경고_조건표(int receiverCount, FinalRole role, bool alreadyWarned, bool expected)
        {
            var should = PlayerSpawner.ShouldWarnNoReceiver(receiverCount, role, alreadyWarned);

            Assert.That(should, Is.EqualTo(expected));
        }
    }
}
