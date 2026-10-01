using System.Collections;
using System.Reflection;
using GetOut.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;

namespace GetOut.Tests
{
    /// <summary>
    /// 결과 화면이 떠 있는 동안 <b>EventSystem 을 만들어 켜는가.</b>
    ///
    /// <para>
    /// <b>재는 것은 「경기가 끝난 뒤 로비로 돌아갈 수 있는가」다.</b> 본게임 씬에는 EventSystem 이 없다 —
    /// 로비가 만드는 것은 씬과 함께 사라지고, 인게임 메뉴·금고는 제 화면이 열린 동안만 켠다.
    /// 결과 화면이 제 것을 세우지 않으면 <b>화면은 멀쩡히 뜨는데 「파티 로비로 돌아가기」도
    /// 「경기 나가기」도 눌리지 않고</b>, 로그도 예외도 남지 않는다(Network 결함 보고 2026-09-17).
    /// </para>
    ///
    /// <para>
    /// 🔴 <b>EditMode 가 재지 못하는 것이 있다.</b> 이 모드에는 EventSystem 등록부가 살아 있지 않아
    /// <c>EventSystem.current</c> 를 세울 수 없다(「Failed setting EventSystem.current to unknown
    /// EventSystem」). 그래서 <b>여기서는 「무엇이 만들어지고 켜지는가」까지만 재고</b>,
    /// 실제 초점 이동과 클릭 전달은 <b>실기(E5)와 Network 의 재현 절차</b>가 본다.
    /// 그래도 이 검사가 값이 있는 이유는 <b>이번 결함이 「아무것도 만들어지지 않았다」였기 때문</b>이다.
    /// </para>
    /// </summary>
    public sealed class ResultScreenEventsTests
    {
        private const string EventsName = "ResultScreenEvents";
        private GameObject _host;

        private static void SetEvents(ResultScreenRuntime runtime, bool shown) =>
            typeof(ResultScreenRuntime)
                .GetMethod("SetEvents", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(runtime, new object[] { shown });

        private static Transform Events(Component runtime) => runtime.transform.Find(EventsName);

        private ResultScreenRuntime NewRuntime()
        {
            _host = new GameObject("ResultScreenRuntimeFixture");
            return _host.AddComponent<ResultScreenRuntime>();
        }

        /// <summary>
        /// 제품 코드가 <c>EventSystem.current</c> 를 세우는데 EditMode 에서는 그것이 Error 로그를 낸다.
        /// 위 주석의 이유로 여기서 잴 수 있는 값이 아니므로 그 로그로 검사를 실패시키지 않는다.
        ///
        /// <para>
        /// <b><c>[SetUp]</c> 에 두면 듣지 않는다</b> — 테스트 프레임워크가 검사 시작 때 되돌린다.
        /// 그래서 본문 첫 줄에서 켠다.
        /// </para>
        /// </summary>
        private static void IgnoreEditModeEventSystemError() => LogAssert.ignoreFailingMessages = true;

        [TearDown]
        public void TearDown()
        {
            if (_host != null) { Object.DestroyImmediate(_host); }
            LogAssert.ignoreFailingMessages = false;
        }

        [Test]
        public void 화면이_뜨면_EventSystem_을_만들어_켠다()
        {
            IgnoreEditModeEventSystemError();
            var runtime = NewRuntime();

            SetEvents(runtime, true);

            Transform events = Events(runtime);
            Assert.IsNotNull(events, "아무것도 만들지 않는 것이 이번 결함이었다");
            Assert.IsNotNull(events.GetComponent<EventSystem>(), "이름만 있고 EventSystem 이 없으면 소용없다");
            Assert.IsTrue(events.gameObject.activeSelf, "꺼진 채로 두면 없는 것과 같다");
        }

        [Test]
        public void 화면이_내려가면_끈다()
        {
            IgnoreEditModeEventSystemError();
            var runtime = NewRuntime();

            SetEvents(runtime, true);
            SetEvents(runtime, false);

            Assert.IsFalse(Events(runtime).gameObject.activeSelf,
                "켜 둔 채로 두면 경기가 다시 시작돼도 결과 화면 쪽이 입력을 물고 있다");
        }

        [Test]
        public void 여러_번_떠도_한_벌만_만든다()
        {
            IgnoreEditModeEventSystemError();
            var runtime = NewRuntime();

            SetEvents(runtime, true);
            SetEvents(runtime, false);
            SetEvents(runtime, true);

            int count = 0;
            foreach (Transform child in runtime.transform)
            {
                if (child.name == EventsName) { count++; }
            }

            Assert.AreEqual(1, count, "뜰 때마다 쌓이면 EventSystem 이 여럿이 되어 입력이 갈린다");
        }

        [Test]
        public void 뜨지_않았으면_만들지_않는다()
        {
            IgnoreEditModeEventSystemError();
            var runtime = NewRuntime();

            SetEvents(runtime, false);

            Assert.IsNull(Events(runtime), "결과가 없는 동안에는 남의 입력을 건드리지 않는다");
        }

        // 등록부가 동작하는 Play Mode에서 복원 순서와 비활성 계층을 검사한다.
        // 기존 EditMode 검사와 달리 오류 로그를 무시하지 않는다.
        [UnityTest]
        public IEnumerator 화면_정리는_활성_이전입력만_복원하고_새화면_입력을_보존한다()
        {
            yield return new EnterPlayMode();
            LogAssert.ignoreFailingMessages = false;
            const BindingFlags fields = BindingFlags.NonPublic | BindingFlags.Instance;
            foreach (var type in new[] { typeof(SpectatorHudRuntime), typeof(InGameMenuRuntime), typeof(ResultScreenRuntime) })
            foreach (var mode in new[] { "normal", "inactive", "parent-inactive", "destroyed", "superseded", "own-inactive" })
            {
                var parent = new GameObject("PreviousEventsParent");
                var previous = new GameObject("PreviousEvents", typeof(EventSystem)).GetComponent<EventSystem>();
                previous.transform.SetParent(parent.transform);
                var selection = new GameObject("PreviousSelection");
                var host = new GameObject("RestorationFixture");
                var runtime = (MonoBehaviour)host.AddComponent(type);
                previous.enabled = false;
                var own = new GameObject("OwnedEvents", typeof(EventSystem)).GetComponent<EventSystem>();
                own.transform.SetParent(host.transform);
                EventSystem newer = null;
                try
                {
                    type.GetField("_events", fields).SetValue(runtime, own.gameObject);
                    type.GetField("_previousEvents", fields).SetValue(runtime, previous);
                    type.GetField("_previousEnabled", fields).SetValue(runtime, true);
                    type.GetField("_previousSelection", fields).SetValue(runtime, selection);
                    EventSystem.current = own;
                    if (mode == "inactive") previous.gameObject.SetActive(false);
                    if (mode == "parent-inactive") parent.SetActive(false);
                    if (mode == "destroyed") Object.DestroyImmediate(previous.gameObject);
                    if (mode == "superseded")
                    {
                        own.enabled = false;
                        newer = new GameObject("NewerEvents", typeof(EventSystem)).GetComponent<EventSystem>();
                        EventSystem.current = newer;
                    }
                    if (mode == "own-inactive") host.SetActive(false);
                    else type.GetMethod("RestoreEvents", fields).Invoke(runtime, null);

                    Assert.IsFalse(own.gameObject.activeSelf, type.Name + ": " + mode);
                    if (mode == "normal" || mode == "own-inactive")
                    {
                        Assert.AreSame(previous, EventSystem.current, type.Name + ": 이전 입력 복원");
                        Assert.AreSame(selection, previous.currentSelectedGameObject, type.Name + ": 이전 선택 복원");
                    }
                    if (mode == "superseded")
                    {
                        Assert.AreSame(newer, EventSystem.current, type.Name + ": 새 화면 입력 보존");
                        Assert.IsFalse(previous.enabled, type.Name + ": 이전 입력 재활성화 금지");
                    }
                    LogAssert.NoUnexpectedReceived();
                }
                finally
                {
                    Object.DestroyImmediate(host);
                    Object.DestroyImmediate(parent);
                    Object.DestroyImmediate(selection);
                    if (newer != null) Object.DestroyImmediate(newer.gameObject);
                }
            }
            yield return new ExitPlayMode();
        }
    }
}
