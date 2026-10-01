using System;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using GetOut.Network;
using GetOut.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Tables;

namespace GetOut.Tests
{
    public sealed class LobbyLocalizationTests
    {
        private const BindingFlags Flags = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;
        private bool _ready, _initializing, _korean;
        private GameObject _owner;
        private LobbyUiController _ui;
        [SetUp]
        public void SetUp()
        {
            _ready = UiLanguage.IsReady; _korean = UiLanguage.IsKorean;
            _initializing = (bool)typeof(UiLanguage).GetField("_initializing", Flags).GetValue(null);
            // 문구/뷰 단위 검사는 Addressables 초기화를 시작하지 않는다.
            typeof(UiLanguage).GetField("_initializing", Flags).SetValue(null, true);
            typeof(UiLanguage).GetProperty("IsReady").GetSetMethod(true).Invoke(null, new object[] { false });
            _owner = new GameObject("LobbyLocalizationFixture");
            _ui = _owner.AddComponent<LobbyUiController>();
            if (typeof(LobbyUiController).GetField("view", Flags).GetValue(_ui) == null)
                typeof(LobbyUiController).GetMethod("Awake", Flags).Invoke(_ui, null);
        }
        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_owner);
            typeof(UiLanguage).GetField("_initializing", Flags).SetValue(null, _initializing);
            typeof(UiLanguage).GetField("_isKorean", Flags).SetValue(null, _korean);
            typeof(UiLanguage).GetProperty("IsReady").GetSetMethod(true).Invoke(null, new object[] { _ready });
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
