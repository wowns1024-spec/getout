using System;
using System.IO;
using System.Linq;
using System.Reflection;
using GetOut.Core;
using GetOut.UI;
using NUnit.Framework;
using UnityEngine;

namespace GetOut.Tests
{
    public sealed class SettingsSensitivityTests
    {
        private string _directory, _path;
        private UiPreferencesService _service;
        private InGameSettingsRuntimeSource _source;
        private bool _languageReady;
        private sealed class Platform : IUiPreferencesPlatform
        {
            public string[] Qualities => new[] { "PC" };
            public Vector2Int[] Resolutions => new[] { new Vector2Int(1920, 1080) };
            public bool SupportsDisplay => false;
            public UiPreferencesData Read() => new()
            { quality = "PC", language = "ko", width = 1920, height = 1080, mode = FullScreenMode.Windowed };
            public void ApplyQuality(string quality) { }
            public void ApplyLanguage(string language) { }
            public void ApplyDisplay(UiPreferencesData value) { }
        }
        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(Path.GetTempPath(), "getout-sensitivity-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_directory);
            _path = Path.Combine(_directory, "settings.json");
            _languageReady = UiLanguage.IsReady;
            SetLanguageReady(true);
            _service = CreateService();
            _source = new InGameSettingsRuntimeSource(_service, () => true, () => true, 9122, "sensitivity-test");
            _source.OpenSession();
        }
        private static void SetLanguageReady(bool ready) => typeof(UiLanguage).GetProperty("IsReady")
            .GetSetMethod(true).Invoke(null, new object[] { ready });
        private UiPreferencesService CreateService() => new(new Platform(), new UiPreferencesStore(_path), new PlayerKeyBindings(null));
        private InGameSettingRow Row => _source.CurrentSnapshot.Categories.Single(c => c.Id == "controls").Rows.Single(r => r.Id == "sensitivity");
        private void Change(double value, bool ended = true) => _source.Request(new InGameSettingsRequest(
            InGameSettingsAction.Change, "sensitivity-test", _source.CurrentSnapshot.Revision, "sensitivity", number: value, ended: ended));
        [TearDown]
        public void TearDown()
        {
            _source?.Dispose(); LocalLookSensitivity.Reset(); SetLanguageReady(_languageReady);
            // 이 테스트가 만든 전용 디렉터리의 파일만 정리한다.
            foreach (string file in Directory.GetFiles(_directory)) File.Delete(file);
            Directory.Delete(_directory);
        }
        [Test]
        public void 기존_범위와_기본값으로_감도_조절과_초기화를_연다()
        {
            Assert.IsTrue(Row.Enabled); Assert.IsTrue(Row.HasValue);
            Assert.AreEqual(.01, Row.Minimum, 1e-6); Assert.AreEqual(1, Row.Maximum);
            Assert.AreEqual(.1, Row.Value, 1e-6);
            var category = _source.CurrentSnapshot.Categories.Single(c => c.Id == "controls");
            Assert.IsTrue(category.CanReset); Assert.IsNotEmpty(category.ResetDescription);
            Assert.IsNotEmpty(Row.Description);
            Assert.IsFalse(category.Rows.Single(r => r.Id == "bindings").Enabled);
        }
        [Test]
        public void 드래그는_즉시_적용하되_종료때만_저장한다()
        {
            long revision = _source.CurrentSnapshot.Revision;
            Change(.3, false); Change(.4, false);
            Assert.AreEqual(.4, LocalLookSensitivity.Current, 1e-6);
            Assert.AreEqual(.4, Row.Value, 1e-6);
            Assert.AreEqual("0.40", Row.ValueLabel);
            Assert.AreEqual(revision, _source.CurrentSnapshot.Revision);
            Assert.IsFalse(File.Exists(_path));
            Change(.4);
            Assert.AreEqual(.4, new UiPreferencesStore(_path).Load().mouseSensitivity, 1e-6);
            Assert.AreEqual("saved", _service.Notice);
        }
        [Test]
        public void 저장값은_설정화면을_열기전_새서비스에서_복원된다()
        {
            Change(.37); LocalLookSensitivity.Reset();
            CreateService();
            Assert.AreEqual(.37, LocalLookSensitivity.Current, 1e-6);
        }
        [Test]
        public void 드래그중_닫으면_마지막_저장값으로_돌아간다()
        {
            Change(.3); Change(.8, false); _source.CloseSession();
            Assert.AreEqual(.3, LocalLookSensitivity.Current, 1e-6);
            Assert.AreEqual(.3, new UiPreferencesStore(_path).Load().mouseSensitivity, 1e-6);
        }
        [Test]
        public void 초기화는_감도만_기본값으로_저장한다()
        {
            _service.SaveVolume(VolumeChannel.Bgm, .7f); Change(.8);
            _source.Request(new InGameSettingsRequest(InGameSettingsAction.ResetCategory,
                "sensitivity-test", _source.CurrentSnapshot.Revision, "controls"));
            var saved = new UiPreferencesStore(_path).Load();
            Assert.AreEqual(.1, saved.mouseSensitivity, 1e-6);
            Assert.AreEqual(.7, saved.volumes.Single(v => v.channel == "Bgm").value, 1e-6);
            Assert.AreEqual("PC", saved.quality); Assert.AreEqual("ko", saved.language);
        }
        [TestCase(double.NaN)] [TestCase(double.PositiveInfinity)] [TestCase(-1)] [TestCase(0)] [TestCase(1.1)]
        public void 잘못된_입력은_적용하거나_저장하지_않는다(double value)
        {
            Change(value); Assert.AreEqual(.1, LocalLookSensitivity.Current, 1e-6); Assert.IsFalse(File.Exists(_path));
        }
        [TestCase(.01)] [TestCase(1)]
        public void 범위_양끝을_저장하고_복원한다(double value)
        {
            Change(value); CreateService(); Assert.AreEqual(value, LocalLookSensitivity.Current, 1e-6);
        }
        [Test]
        public void 이전_v1_파일은_감도_기본값과_다른설정을_복원한다()
        {
            File.WriteAllText(_path, "{\"version\":1,\"quality\":\"PC\",\"language\":\"en\",\"width\":1920,\"height\":1080,\"mode\":3}");
            var loaded = new UiPreferencesStore(_path).Load();
            Assert.AreEqual(.1, loaded.mouseSensitivity, 1e-6); Assert.AreEqual("en", loaded.language);
            CreateService(); Assert.AreEqual(.1, LocalLookSensitivity.Current, 1e-6);
        }
        [Test]
        public void 감도만_손상되면_다른_설정은_유지한다()
        {
            var data = new Platform().Read(); data.mouseSensitivity = -10;
            new UiPreferencesStore(_path).Save(data);
            var loaded = new UiPreferencesStore(_path).Load();
            Assert.AreEqual(.1, loaded.mouseSensitivity, 1e-6); Assert.AreEqual("PC", loaded.quality);
        }
        [Test]
        public void 저장실패는_실제감도를_확정값으로_복구하고_오류를_표시한다()
        {
            // 디렉터리 경로로 저장을 시도해 사용자 파일이나 권한을 바꾸지 않고 실패를 만든다.
            var failing = new UiPreferencesService(new Platform(), new UiPreferencesStore(_directory), new PlayerKeyBindings(null));
            Assert.IsFalse(failing.ChangeSensitivity(.9f, true));
            Assert.AreEqual(.1, LocalLookSensitivity.Current, 1e-6); Assert.AreEqual("save-error", failing.Error);
        }
        [Test]
        public void 미래버전_파일은_보존하고_감도저장을_차단한다()
        {
            const string json = "{\"version\":99}"; File.WriteAllText(_path, json);
            var service = CreateService();
            Assert.IsFalse(service.ChangeSensitivity(.7f, true));
            Assert.AreEqual(json, File.ReadAllText(_path)); Assert.IsFalse(service.CanSave);
        }
        [Test]
        public void 오래된_UI요청은_감도를_변경하지_못한다()
        {
            var stale = new InGameSettingsRequest(InGameSettingsAction.Change, "sensitivity-test",
                _source.CurrentSnapshot.Revision, "sensitivity", number: .9);
            _source.Refresh(); _source.Request(stale);
            Assert.AreEqual(.1, LocalLookSensitivity.Current, 1e-6);
        }
    }
}
