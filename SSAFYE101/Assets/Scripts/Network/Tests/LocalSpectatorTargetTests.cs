using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GetOut.Network.Tests
{
    /// <summary>
    /// 관전 대상 게시판 테스트 (-495). 순수 동작(Set·Get·Changed·Clear·같은 값 스킵·씬 격리·
    /// 게시자 소유권)을 씬 없이 본다. 정적 상태라 매 테스트 앞에
    /// <see cref="LocalSpectatorTarget.ResetForTests"/>.
    /// </summary>
    public class LocalSpectatorTargetTests
    {
        private const int SceneA = 11;
        private const int SceneB = 22;

        private readonly List<(int scene, PlayerId id)> _events = new();

        /// <summary>게시자 자리. 실제로는 UI 컴포넌트가 <c>this</c> 를 넘긴다.</summary>
        private object _ui;

        [SetUp]
        public void SetUp()
        {
            LocalSpectatorTarget.ResetForTests();
            _events.Clear();
            _ui = new object();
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
            LocalSpectatorTarget.Set(SceneA, _ui, new PlayerId(3));
            Assert.AreEqual(new PlayerId(3), LocalSpectatorTarget.Get(SceneA));
        }

        [Test]
        public void 값이_바뀌면_Changed_가_씬과_대상을_싣고_온다()
        {
            LocalSpectatorTarget.Set(SceneA, _ui, new PlayerId(3));

            Assert.AreEqual(1, _events.Count);
            Assert.AreEqual(SceneA, _events[0].scene);
            Assert.AreEqual(new PlayerId(3), _events[0].id);
        }

        [Test]
        public void 같은_값을_다시_게시하면_알리지_않는다()
        {
            LocalSpectatorTarget.Set(SceneA, _ui, new PlayerId(3));
            LocalSpectatorTarget.Set(SceneA, _ui, new PlayerId(3));

            Assert.AreEqual(1, _events.Count, "같은 값 재게시는 Changed 를 다시 부르지 않아야 한다");
        }

        [Test]
        public void Clear_하면_None_이_되고_None_을_싣고_알린다()
        {
            LocalSpectatorTarget.Set(SceneA, _ui, new PlayerId(3));
            _events.Clear();

            LocalSpectatorTarget.Clear(SceneA, _ui);

            Assert.AreEqual(PlayerId.None, LocalSpectatorTarget.Get(SceneA));
            Assert.AreEqual(1, _events.Count);
            Assert.AreEqual(PlayerId.None, _events[0].id);
        }

        [Test]
        public void 이미_없는데_Clear_하면_알리지_않는다()
        {
            LocalSpectatorTarget.Clear(SceneA, _ui);   // 처음부터 None
            Assert.AreEqual(0, _events.Count, "None → None 은 변화가 아니다");
        }

        [Test]
        public void Set_에_None_을_넣으면_지우지_않고_오류로_알린다()
        {
            LogAssert.Expect(LogType.Error, new Regex("유효한 대상만"));

            LocalSpectatorTarget.Set(SceneA, _ui, new PlayerId(3));
            _events.Clear();

            LocalSpectatorTarget.Set(SceneA, _ui, PlayerId.None);   // 제거는 Clear 하나로만 한다

            Assert.AreEqual(new PlayerId(3), LocalSpectatorTarget.Get(SceneA),
                "Set(None) 이 지우면 가드를 안 지나는 두 번째 제거 문이 생긴다");
            Assert.AreEqual(0, _events.Count, "아무것도 안 바꿨으면 알리지도 않는다");
        }

        [Test]
        public void 씬핸들이_다르면_서로_섞이지_않는다()
        {
            LocalSpectatorTarget.Set(SceneA, _ui, new PlayerId(3));
            LocalSpectatorTarget.Set(SceneB, _ui, new PlayerId(7));

            Assert.AreEqual(new PlayerId(3), LocalSpectatorTarget.Get(SceneA));
            Assert.AreEqual(new PlayerId(7), LocalSpectatorTarget.Get(SceneB));
        }

        [Test]
        public void 다른_씬을_게시하면_그_씬의_핸들과_대상을_싣고_알린다()
        {
            LocalSpectatorTarget.Set(SceneA, _ui, new PlayerId(3));
            _events.Clear();

            LocalSpectatorTarget.Set(SceneB, _ui, new PlayerId(7));

            Assert.AreEqual(1, _events.Count);
            Assert.AreEqual(SceneB, _events[0].scene, "다른 씬을 게시했는데 A 의 핸들이 실려선 안 된다");
            Assert.AreEqual(new PlayerId(7), _events[0].id);
        }

        // ── 게시자 소유권 (J2 리뷰 2026-09-21) ────────────────────────────────
        // 씬 핸들만으로는 「같은 씬 안에서 게시자가 사라졌다 다시 서는 경우」를 못 막는다.
        // 씬 재로드는 핸들이 바뀌어 안전하므로, 여기서는 핸들을 고정한 채로 본다.

        [Test]
        public void 옛_게시자의_늦은_Clear_는_새_게시자의_값을_지우지_않는다()
        {
            var oldUi = new object();
            var newUi = new object();

            LocalSpectatorTarget.Set(SceneA, oldUi, new PlayerId(3));
            LocalSpectatorTarget.Set(SceneA, newUi, new PlayerId(7));   // 같은 씬, 새 게시자
            _events.Clear();

            LocalSpectatorTarget.Clear(SceneA, oldUi);                  // 늦게 도착한 옛 정리

            Assert.AreEqual(new PlayerId(7), LocalSpectatorTarget.Get(SceneA),
                "옛 게시자의 늦은 Clear 가 새 게시를 지웠다");
            Assert.AreEqual(0, _events.Count, "지우지 않았으면 알리지도 않아야 한다");
        }

        [Test]
        public void 같은_값으로_재게시해도_소유권은_새_게시자에게_간다()
        {
            var oldUi = new object();
            var newUi = new object();

            LocalSpectatorTarget.Set(SceneA, oldUi, new PlayerId(3));
            LocalSpectatorTarget.Set(SceneA, newUi, new PlayerId(3));   // 값은 같고 게시자만 바뀐다
            _events.Clear();

            LocalSpectatorTarget.Clear(SceneA, oldUi);

            Assert.AreEqual(new PlayerId(3), LocalSpectatorTarget.Get(SceneA),
                "값이 같다고 알림만 건너뛰어야 한다 — 소유권까지 옛 게시자에게 남으면 늦은 Clear 가 통과한다");

            LocalSpectatorTarget.Clear(SceneA, newUi);
            Assert.AreEqual(PlayerId.None, LocalSpectatorTarget.Get(SceneA),
                "새 게시자는 자기 게시를 지울 수 있어야 한다");
        }

        [Test]
        public void 소유자가_아닌_Clear_는_아무것도_하지_않는다()
        {
            var other = new object();

            LocalSpectatorTarget.Set(SceneA, _ui, new PlayerId(3));
            _events.Clear();

            LocalSpectatorTarget.Clear(SceneA, other);

            Assert.AreEqual(new PlayerId(3), LocalSpectatorTarget.Get(SceneA));
            Assert.AreEqual(0, _events.Count);
        }

        [Test]
        public void 지우는_문은_Clear_하나다_비소유자는_옆문으로도_못_지운다()
        {
            LogAssert.Expect(LogType.Error, new Regex("유효한 대상만"));

            var other = new object();

            LocalSpectatorTarget.Set(SceneA, _ui, new PlayerId(3));
            _events.Clear();

            LocalSpectatorTarget.Clear(SceneA, other);                  // 앞문 — 소유자가 아니라 막힌다
            LocalSpectatorTarget.Set(SceneA, other, PlayerId.None);     // 옆문 — 아예 없앴다

            Assert.AreEqual(new PlayerId(3), LocalSpectatorTarget.Get(SceneA),
                "비소유자가 어느 쪽으로도 남의 게시를 지울 수 없어야 한다");
            Assert.AreEqual(0, _events.Count);

            LocalSpectatorTarget.Clear(SceneA, _ui);                    // 소유자만 지운다

            Assert.AreEqual(PlayerId.None, LocalSpectatorTarget.Get(SceneA));
            Assert.AreEqual(1, _events.Count);
            Assert.AreEqual(PlayerId.None, _events[0].id);
        }
    }
}
