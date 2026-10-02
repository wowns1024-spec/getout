using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using GetOut.Network;
using GetOut.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace GetOut.Tests
{
    public sealed class LobbyLocalizationTests
    {
        private const BindingFlags Flags = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;
        private bool _ready, _initializing, _korean;
        private Delegate[] _languageSubscribers;
        private GameObject _owner;
        private LobbyUiController _ui;
        [SetUp]
        public void SetUp()
        {
            Assert.IsTrue(Application.isPlaying, "UI 수명주기 검사는 PlayMode에서 실행해야 합니다.");
            _languageSubscribers = LanguageSubscribers();
            _ready = UiLanguage.IsReady; _korean = UiLanguage.IsKorean;
            _initializing = (bool)typeof(UiLanguage).GetField("_initializing", Flags).GetValue(null);
            // 문구/뷰 단위 검사는 Addressables 초기화를 시작하지 않는다.
            typeof(UiLanguage).GetField("_initializing", Flags).SetValue(null, true);
            typeof(UiLanguage).GetProperty("IsReady").GetSetMethod(true).Invoke(null, new object[] { false });
            _owner = new GameObject("LobbyLocalizationFixture");
            _ui = _owner.AddComponent<LobbyUiController>();
            Assert.IsNotNull(typeof(LobbyUiController).GetField("view", Flags).GetValue(_ui),
                "Unity의 Awake 호출로 UI가 초기화되어야 합니다.");
        }
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            try
            {
                // 런타임 파괴가 OnDisable/OnDestroy와 구독 해제까지 마친 뒤 전역 값을 복원한다.
                if (_owner != null) UnityEngine.Object.Destroy(_owner);
                yield return null;
                CollectionAssert.AreEqual(_languageSubscribers, LanguageSubscribers(),
                    "파괴된 UI의 언어 이벤트 구독이 다음 검사에 남으면 안 됩니다.");
            }
            finally
            {
                typeof(UiLanguage).GetField("_initializing", Flags).SetValue(null, _initializing);
                typeof(UiLanguage).GetField("_isKorean", Flags).SetValue(null, _korean);
                typeof(UiLanguage).GetProperty("IsReady").GetSetMethod(true).Invoke(null, new object[] { _ready });
            }
        }
        private static Delegate[] LanguageSubscribers() =>
            ((Delegate)typeof(UiLanguage).GetField("Changed", Flags).GetValue(null))?.GetInvocationList()
            ?? Array.Empty<Delegate>();

        [UnityTest]
        public IEnumerator DestroyingUiReleasesLanguageSubscriptionsBeforeNextView()
        {
            for (int iteration = 0; iteration < 3; iteration++)
            {
                _ui.PresentNetworkMessage("종료 전 안내", "Before closing");
                UnityEngine.Object.Destroy(_owner);
                yield return null;
                CollectionAssert.AreEqual(_languageSubscribers, LanguageSubscribers());
                Assert.DoesNotThrow(() => UiLanguage.SetKorean(!UiLanguage.IsKorean));
                _owner = new GameObject("LobbyLocalizationFixture");
                _ui = _owner.AddComponent<LobbyUiController>();
                Language(false);
                _ui.PresentNetworkMessage("다음 안내", "Next notice");
                Assert.AreEqual("Next notice", Label("ToastLabel").text);
            }
        }
        private void Language(bool korean) => typeof(LobbyUiController).GetMethod("SetLanguage", Flags).Invoke(_ui, new object[] { korean });
        private TMP_Text Label(string name) => _owner.GetComponentsInChildren<TMP_Text>(true).Single(t => t.name == name);

        [Test]
        public void BothTablesHaveMatchingKeysAndValidFormatArguments()
        {
            var ko = Resources.Load<StringTable>("UI/LobbyKo"); var en = Resources.Load<StringTable>("UI/LobbyEn");
            Assert.IsNotNull(ko); Assert.IsNotNull(en); Assert.AreSame(ko.SharedData, en.SharedData);
            foreach (var key in ko.SharedData.Entries)
            {
                string korean = ko.GetEntry(key.Id)?.LocalizedValue, english = en.GetEntry(key.Id)?.LocalizedValue;
                Assert.IsNotEmpty(korean, key.Key); Assert.IsNotEmpty(english, key.Key);
                string[] Indices(string value) => Regex.Matches(value, @"\{(\d+)\}").Cast<Match>().Select(m => m.Groups[1].Value).Distinct().OrderBy(i => i).ToArray();
                CollectionAssert.AreEqual(Indices(korean), Indices(english), key.Key);
                int count = Indices(korean).Select(int.Parse).DefaultIfEmpty(-1).Max() + 1;
                var arguments = Enumerable.Range(0, count).Select(i => (object)("value" + i)).ToArray();
                Assert.AreEqual(string.Format(korean, arguments), LobbyText.Get(key.Key, true, arguments));
                Assert.AreEqual(string.Format(english, arguments), LobbyText.Get(key.Key, false, arguments));
            }
        }
        [Test]
        public void EditingTableChangesExistingViewWithoutChangingCode()
        {
            var entry = Resources.Load<StringTable>("UI/LobbyKo").GetEntry("lobby.create-room"); string previous = entry.Value;
            try
            {
                entry.Value = "번역 표 편집 확인"; Language(true);
                Assert.IsTrue(_owner.GetComponentsInChildren<TMP_Text>(true).Any(t => t.text == entry.Value));
            }
            finally { entry.Value = previous; }
        }
        [Test]
        public void ActiveExitToastChangesLanguageWithoutChangingReason()
        {
            Language(true); _ui.PresentLobbyExited(LobbyExitReason.HostLeft);
            Assert.AreEqual("방장이 나가서 파티가 종료되었습니다.\n메인 화면으로 돌아왔습니다.", Label("ToastLabel").text);
            Language(false);
            Assert.AreEqual("The host left, so the party has ended.\nReturned to the main menu.", Label("ToastLabel").text);
            Assert.IsTrue(Label("ToastLabel").gameObject.activeInHierarchy);
        }
        private T ViewPart<T>(string name)
        {
            object view = typeof(LobbyUiController).GetField("view", Flags).GetValue(_ui);
            return (T)view.GetType().GetProperty(name).GetValue(view);
        }

        private sealed class IdentityRetryBackend : ISessionBackend
        {
            public int JoinCalls { get; private set; }
            public string LastCode { get; private set; }
            public Task<SessionStartOutcome> StartHostAsync(string code) =>
                Task.FromResult(SessionStartOutcome.Success);
            public Task<SessionStartOutcome> StartClientAsync(string code)
            {
                LastCode = code;
                return Task.FromResult(++JoinCalls == 1
                    ? SessionStartOutcome.IdentityAlreadyInRoom : SessionStartOutcome.Success);
            }
        }

        [Test]
        public void IdentityFailurePreservesCodeAndLanguageThenAllowsRetryAfterCooldown()
        {
            var status = ViewPart<TMP_Text>("JoinStatusBody");
            var code = ViewPart<TMP_InputField>("JoinCodeInput");
            var submit = ViewPart<Button>("JoinSubmitButton");
            _ui.SetLocalPreviewEnabled(false);
            var backend = new IdentityRetryBackend();
            double now = 0;
            var session = new SessionCoordinator(backend, () => "K7XM29", () => now);
            _ui.JoinRoomRequested += session.RequestJoinRoom;
            session.JoinRoomStateChanged += _ui.PresentJoinRoomState;
            session.JoinRoomCompleted += _ui.PresentJoinRoomCompleted;
            session.SessionAvailabilityChanged += () =>
                _ui.PresentSessionAvailability(session.CanCreateRoom, session.CanRequestJoin);
            _ui.PresentSessionAvailability(session.CanCreateRoom, session.CanRequestJoin);
            ViewPart<Button>("JoinRoomButton").onClick.Invoke();
            code.text = "K7XM29";
            Language(true);
            Assert.IsTrue(submit.interactable);
            submit.onClick.Invoke();

            Assert.AreEqual("같은 계정의 접속 정보가 이 방에 남아 있습니다. 다른 실행 창을 확인하거나 잠시 후 다시 시도해 주세요.", status.text);
            Assert.AreEqual("K7XM29", code.text);
            Assert.IsTrue(code.interactable);
            Assert.IsFalse(submit.interactable);
            Assert.IsTrue(status.gameObject.activeInHierarchy);
            Assert.LessOrEqual(status.GetPreferredValues(status.text,
                status.rectTransform.rect.width, float.PositiveInfinity).y,
                status.rectTransform.rect.height, "한국어 안내가 본문 영역에 들어가야 합니다.");

            Language(false);
            Assert.AreEqual("This account still has connection information in this room. Check other running game windows, or wait a moment and try again.", status.text);
            Assert.AreEqual("K7XM29", code.text);
            Assert.IsFalse(submit.interactable);
            Assert.LessOrEqual(status.GetPreferredValues(status.text,
                status.rectTransform.rect.width, float.PositiveInfinity).y,
                status.rectTransform.rect.height, "영어 안내가 본문 영역에 들어가야 합니다.");
            // UI 이벤트가 중복으로 전달돼도 Network의 기존 쿨다운을 우회하지 않는다.
            submit.onClick.Invoke();
            Assert.AreEqual(1, backend.JoinCalls);
            now = SessionCoordinator.JoinFailureCooldownSeconds;
            session.Tick();
            Assert.IsTrue(submit.interactable);
            submit.onClick.Invoke();
            Assert.AreEqual(2, backend.JoinCalls);
            Assert.AreEqual("K7XM29", backend.LastCode);
            Assert.IsTrue(session.IsInLobby);
            Assert.IsFalse(submit.interactable);
        }

        [TestCase(JoinRoomFailure.NetworkError, "lobby.the-connection-failed-check-your-network-and-try-again")]
        [TestCase(JoinRoomFailure.RoomFull, "lobby.that-room-is-full-please-enter-a-different-room")]
        [TestCase((JoinRoomFailure)999, "lobby.could-not-join-the-room-please-try-again-in")]
        public void OtherJoinFailuresKeepTheirOwnLocalizedMessage(JoinRoomFailure failure, string key)
        {
            var status = ViewPart<TMP_Text>("JoinStatusBody");
            foreach (bool korean in new[] { true, false })
            {
                Language(korean);
                _ui.PresentJoinRoomCompleted(new JoinRoomResult(failure, true, true));
                Assert.AreEqual(LobbyText.Get(key, korean), status.text);
                Assert.AreNotEqual(LobbyText.Get("lobby.identity-already-in-room", korean), status.text);
            }
        }

        [Test]
        public void ExternalBilingualMessageStillChangesLanguage()
        {
            Language(true); _ui.PresentNetworkMessage("외부 안내", "External notice");
            Assert.AreEqual("외부 안내", Label("ToastLabel").text);
            Language(false); Assert.AreEqual("External notice", Label("ToastLabel").text);
        }
        [Test]
        public void RequestRejectionReformatsLocalizedPartsOnLanguageChange()
        {
            Language(true);
            _ui.PresentRequestRejected(new LobbyRequestRejection(LobbyRequestKind.StartGame, RequestRejectionReason.NotHost));
            Assert.AreEqual("경기 시작 요청이 거절되었습니다. 방장 권한이 필요합니다.", Label("ToastLabel").text);
            Language(false); Assert.AreEqual("Start match was rejected. Host permission is required.", Label("ToastLabel").text);
        }
        [Test]
        public void TransitionOverlayChangesLanguageWhileVisible()
        {
            Language(true); _ui.PresentGameSceneTransitionRequested(); Language(false);
            Assert.AreEqual("Moving to the match…", Label("LoadingLabel").text);
        }
        [Test]
        public void PlayerNameIsAnArgumentAndNotAFormatOrRichTextTemplate()
        {
            const string name = "{0}<b>Player</b>";
            Assert.AreEqual(name + " (나)", LobbyText.Get("lobby.self-name", true, name));
            Assert.AreEqual(name + " (You)", LobbyText.Get("lobby.self-name", false, name));
            Assert.IsFalse(Label("ToastLabel").richText);
        }
        [Test]
        public void MissingOrMalformedTranslationFallsBackWithoutThrowing()
        {
            var entry = Resources.Load<StringTable>("UI/LobbyKo").GetEntry("lobby.create-room"); string previous = entry.Value;
            try
            {
                entry.Value = ""; Assert.AreEqual("Create Room", LobbyText.Get("lobby.create-room", true));
                entry.Value = "{9}"; Assert.AreEqual("Create Room", LobbyText.Get("lobby.create-room", true));
                Assert.AreEqual("lobby.test-missing", LobbyText.Get("lobby.test-missing", false));
            }
            finally { entry.Value = previous; }
        }
    }
}
