using System.Collections.Generic;
using NUnit.Framework;

namespace GetOut.Network.Tests
{
    /// <summary>
    /// 관전 대상 게시판 테스트 (-495). 순수 동작(Set·Get·Changed·Clear·같은 값 스킵·씬 격리)을
    /// 씬 없이 본다. 정적 상태라 매 테스트 앞에 <see cref="LocalSpectatorTarget.ResetForTests"/>.
    /// </summary>
    public class LocalSpectatorTargetTests
    {
        private const int SceneA = 11;
        private const int SceneB = 22;

        private readonly List<(int scene, PlayerId id)> _events = new();

        [SetUp]
        public void SetUp()
        {
            LocalSpectatorTarget.ResetForTests();
            _events.Clear();
            LocalSpectatorTarget.Changed += (scene, id) => _events.Add((scene, id));
        }

        [TearDown]
        public void TearDown() => LocalSpectatorTarget.ResetForTests();

        [Test]
        public void 게시가_없으면_None_이다()
        {
            Assert.AreEqual(PlayerId.None, LocalSpectatorTarget.Get(SceneA));
        }

        [Test]
        public void 게시하면_그_값을_돌려준다()
        {
            LocalSpectatorTarget.Set(SceneA, new PlayerId(3));
            Assert.AreEqual(new PlayerId(3), LocalSpectatorTarget.Get(SceneA));
        }

        [Test]
        public void 값이_바뀌면_Changed_가_씬과_대상을_싣고_온다()
        {
            LocalSpectatorTarget.Set(SceneA, new PlayerId(3));

            Assert.AreEqual(1, _events.Count);
            Assert.AreEqual(SceneA, _events[0].scene);
            Assert.AreEqual(new PlayerId(3), _events[0].id);
        }

        [Test]
        public void 같은_값을_다시_게시하면_알리지_않는다()
        {
            LocalSpectatorTarget.Set(SceneA, new PlayerId(3));
            LocalSpectatorTarget.Set(SceneA, new PlayerId(3));

            Assert.AreEqual(1, _events.Count, "같은 값 재게시는 Changed 를 다시 부르지 않아야 한다");
        }

        [Test]
        public void Clear_하면_None_이_되고_None_을_싣고_알린다()
        {
            LocalSpectatorTarget.Set(SceneA, new PlayerId(3));
            _events.Clear();

            LocalSpectatorTarget.Clear(SceneA);

            Assert.AreEqual(PlayerId.None, LocalSpectatorTarget.Get(SceneA));
            Assert.AreEqual(1, _events.Count);
            Assert.AreEqual(PlayerId.None, _events[0].id);
        }

        [Test]
        public void 이미_없는데_Clear_하면_알리지_않는다()
        {
            LocalSpectatorTarget.Clear(SceneA);   // 처음부터 None
            Assert.AreEqual(0, _events.Count, "None → None 은 변화가 아니다");
        }

        [Test]
        public void 무효값_게시는_대상을_지운다()
        {
            LocalSpectatorTarget.Set(SceneA, new PlayerId(3));
            LocalSpectatorTarget.Set(SceneA, PlayerId.None);

            Assert.AreEqual(PlayerId.None, LocalSpectatorTarget.Get(SceneA));
        }

        [Test]
        public void 씬핸들이_다르면_서로_섞이지_않는다()
        {
            LocalSpectatorTarget.Set(SceneA, new PlayerId(3));
            LocalSpectatorTarget.Set(SceneB, new PlayerId(7));

            Assert.AreEqual(new PlayerId(3), LocalSpectatorTarget.Get(SceneA));
            Assert.AreEqual(new PlayerId(7), LocalSpectatorTarget.Get(SceneB));
        }

        [Test]
        public void 다른_씬을_게시하면_그_씬의_핸들과_대상을_싣고_알린다()
        {
            LocalSpectatorTarget.Set(SceneA, new PlayerId(3));
            _events.Clear();

            LocalSpectatorTarget.Set(SceneB, new PlayerId(7));

            Assert.AreEqual(1, _events.Count);
            Assert.AreEqual(SceneB, _events[0].scene, "다른 씬을 게시했는데 A 의 핸들이 실려선 안 된다");
            Assert.AreEqual(new PlayerId(7), _events[0].id);
        }
    }
}
