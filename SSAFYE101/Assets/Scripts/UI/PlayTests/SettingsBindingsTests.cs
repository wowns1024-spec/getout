using System;
using System.IO;
using System.Linq;
using System.Reflection;
using GetOut.Core;
using GetOut.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace GetOut.Tests
{
    public sealed class SettingsBindingsTests : InputTestFixture
    {
        private string _directory, _path;
        private InputActionAsset _asset;
        private PlayerKeyBindings _bindings;
        private UiPreferencesService _service;
        private InGameSettingsRuntimeSource _source;
        private bool _languageReady, _focused;
        private InputSettings _originalSettings;
        private Keyboard _keyboard;
        private Mouse _mouse;
        private sealed class Platform : IUiPreferencesPlatform
        {
            public string[] Qualities => new[] { "PC" };
            public Vector2Int[] Resolutions => new[] { new Vector2Int(1920, 1080) };
            public bool SupportsDisplay => false;
            public UiPreferencesData Read() => new() { quality = "PC", language = "ko", width = 1920, height = 1080, mode = FullScreenMode.Windowed };
            public void ApplyQuality(string quality) { }
            public void ApplyLanguage(string language) { }
            public void ApplyDisplay(UiPreferencesData value) { }
        }
        [SetUp]
        public override void Setup()
        {
            Assert.IsTrue(Application.isPlaying, "입력 런타임 검사는 PlayMode에서 실행해야 합니다.");
            _languageReady = UiLanguage.IsReady;
            _originalSettings = InputSystem.settings;
            // 실제 장치/이벤트와 분리된 입력 런타임을 만들고 종료 시 원래 상태를 복원한다.
            base.Setup();
            _directory = Path.Combine(Path.GetTempPath(), "getout-bindings-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_directory); _path = Path.Combine(_directory, "settings.json");
            var original = Resources.Load<InputActionReference>("UI/InteractionInput");
            Assert.IsNotNull(original?.action?.actionMap?.asset);
            _asset = InputActionAsset.FromJson(original.action.actionMap.asset.ToJson());
            _bindings = new PlayerKeyBindings(_asset);
            _service = CreateService();
            SetReady(true); _focused = true;
            _source = new InGameSettingsRuntimeSource(_service, () => true, () => _focused, 9123, "binding-test");
            _source.OpenSession();
            _keyboard = InputSystem.AddDevice<Keyboard>(); _mouse = InputSystem.AddDevice<Mouse>();
        }
        private static void SetReady(bool value) => typeof(UiLanguage).GetProperty("IsReady").GetSetMethod(true).Invoke(null, new object[] { value });
        private UiPreferencesService CreateService() => new(new Platform(), new UiPreferencesStore(_path), _bindings);
        private PlayerKeyBindings.Entry Entry(string action) => _bindings.Entries.First(e => e.LabelKey == "binding-" + action);
        private void Request(InGameSettingsAction action, string id = null, string token = null) => _source.Request(
            new InGameSettingsRequest(action, "binding-test", _source.CurrentSnapshot.Revision, id, token));
        private void KeyInput(Key key, bool complete = true)
        {
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(key)); InputSystem.Update();
            if (complete) FinishCapture();
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState()); InputSystem.Update();
        }
        private void FinishCapture()
        {
            var operation = (InputActionRebindingExtensions.RebindingOperation)typeof(InGameSettingsRuntimeSource)
                .GetField("_rebind", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(_source);
            if (operation == null) return;
            Assert.IsNotNull(operation.selectedControl, "재지정 입력 후보가 실제로 수집되어야 합니다.");
            operation.Complete();
        }
        [TearDown]
        public override void TearDown()
        {
            try
            {
                _source?.Dispose(); _asset?.Disable();
                if (_asset != null) UnityEngine.Object.DestroyImmediate(_asset);
                if (_directory != null && Directory.Exists(_directory))
                {
                    foreach (string file in Directory.GetFiles(_directory)) File.Delete(file);
                    Directory.Delete(_directory);
                }
            }
            finally
            {
                SetReady(_languageReady); LocalLookSensitivity.Reset();
                // 테스트가 실패해도 장치와 전역 InputSettings를 복원한다.
                base.TearDown();
                Assert.AreSame(_originalSettings, InputSystem.settings);
            }
        }
        [Test]
        public void CatalogUsesCurrentPlayerBindingsAndLocalizedRows()
        {
            Assert.AreEqual(19, _bindings.Entries.Count);
            var rows = _source.CurrentSnapshot.Categories.Single(c => c.Id == "controls").Rows;
            Assert.AreEqual(20, rows.Length);
            Assert.IsTrue(rows.All(r => r.Enabled && !string.IsNullOrEmpty(r.Label) && !string.IsNullOrEmpty(r.Description)));
            Assert.IsTrue(_bindings.Validate(null));
        }
        [Test]
        public void CaptureConsumesPressWithoutDisablingPlayerAction()
        {
            var action = Entry("Interact").Action; action.Enable(); int events = 0;
            using var ui = new InputAction("fixture", InputActionType.Button, "<Keyboard>/f");
            ui.performed += _ => events++; ui.Enable();
            Request(InGameSettingsAction.BeginRebind, Entry("Interact").Id); KeyInput(Key.F);
            Assert.AreEqual("<Keyboard>/f", Entry("Interact").Path); Assert.AreEqual(0, events);
            Assert.IsTrue(action.enabled); Assert.IsNull(_source.CurrentSnapshot.RebindingRowId);
            KeyInput(Key.F); Assert.AreEqual(1, events);
        }
        [Test]
        public void ConflictRequiresConfirmationAndRejectsStaleToken()
        {
            Request(InGameSettingsAction.BeginRebind, Entry("Interact").Id); KeyInput(Key.Q);
            var dialog = _source.CurrentSnapshot.Dialog;
            Assert.IsNotNull(dialog); Assert.IsFalse(File.Exists(_path));
            Request(InGameSettingsAction.SwapKeys, dialog.RowId, "stale"); Assert.AreEqual("<Keyboard>/e", Entry("Interact").Path);
            Request(InGameSettingsAction.SwapKeys, dialog.RowId, dialog.Token);
            Assert.AreEqual("<Keyboard>/q", Entry("Interact").Path); Assert.AreEqual("<Keyboard>/e", Entry("Drop").Path);
            Assert.AreEqual(2, new UiPreferencesStore(_path).Load().bindings.Length);
        }
        [Test]
        public void ConflictCancellationPreservesBindingsAndFile()
        {
            Request(InGameSettingsAction.BeginRebind, Entry("Jump").Id); KeyInput(Key.W);
            var dialog = _source.CurrentSnapshot.Dialog; Request(InGameSettingsAction.CancelConflict, dialog.RowId, dialog.Token);
            Assert.AreEqual("<Keyboard>/space", Entry("Jump").Path); Assert.IsFalse(File.Exists(_path));
        }
        [Test]
        public void EscapeCancelsCaptureWithoutTriggeringMenuCancel()
        {
            int events = 0; using var ui = new InputAction("cancel", InputActionType.Button, "<Keyboard>/escape");
            ui.performed += _ => events++; ui.Enable();
            Request(InGameSettingsAction.BeginRebind, Entry("Interact").Id);
            Assert.IsNotNull(_source.CurrentSnapshot.RebindingRowId);
            // Complete()로 강제 종료하지 않고 Escape 이벤트가 취소했는지 검사한다.
            KeyInput(Key.Escape, complete: false);
            Assert.IsNull(_source.CurrentSnapshot.RebindingRowId); Assert.AreEqual(0, events); Assert.IsFalse(File.Exists(_path));
        }
        [Test]
        public void FocusLossAndClosingReleaseCapture()
        {
            Request(InGameSettingsAction.BeginRebind, Entry("Interact").Id); _focused = false; _source.Refresh(); KeyInput(Key.F);
            Assert.AreEqual("<Keyboard>/e", Entry("Interact").Path);
            _focused = true; _source.Refresh(); Request(InGameSettingsAction.BeginRebind, Entry("Interact").Id);
            _source.CloseSession(); KeyInput(Key.F); Assert.AreEqual("<Keyboard>/e", Entry("Interact").Path); Assert.IsFalse(File.Exists(_path));
        }
        [Test]
        public void MouseButtonBindingPersistsAcrossServiceCreation()
        {
            Request(InGameSettingsAction.BeginRebind, Entry("Interact").Id);
            InputSystem.QueueStateEvent(_mouse, new MouseState().WithButton(MouseButton.Middle)); InputSystem.Update(); FinishCapture();
            Assert.AreEqual("<Mouse>/middleButton", Entry("Interact").Path);
            _bindings.Apply(null); CreateService(); Assert.AreEqual("<Mouse>/middleButton", Entry("Interact").Path);
        }
        [Test]
        public void CompositeMovementAndAlternateKeysParticipateInSwap()
        {
            Assert.IsFalse(_service.ChangeBinding(Entry("Jump").Id, "<Keyboard>/upArrow"));
            Assert.IsTrue(_service.ChangeBinding(Entry("Jump").Id, "<Keyboard>/upArrow", true));
            Assert.AreEqual("<Keyboard>/space", Entry("Move-up-alt").Path);
            Assert.IsTrue(_service.ChangeBinding(Entry("Move-up").Id, "<Keyboard>/i"));
            var move = Entry("Move-up").Action; move.Enable();
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.I)); InputSystem.Update();
            Assert.AreEqual(Vector2.up, move.ReadValue<Vector2>());
        }
        [Test]
        public void SaveFailureRestoresBothBindings()
        {
            var failing = new UiPreferencesService(new Platform(), new UiPreferencesStore(_directory), _bindings);
            Assert.IsFalse(failing.ChangeBinding(Entry("Interact").Id, "<Keyboard>/q", true));
            Assert.AreEqual("<Keyboard>/e", Entry("Interact").Path); Assert.AreEqual("<Keyboard>/q", Entry("Drop").Path);
            Assert.AreEqual("save-error", failing.Error);
        }
        [Test]
        public void ControlsResetPreservesGamepadUiAndAudio()
        {
            string ui = _asset.FindActionMap("UI").SaveBindingOverridesAsJson();
            var gamepad = Entry("Interact").Action; int index = Enumerable.Range(0, gamepad.bindings.Count).First(i => gamepad.bindings[i].path.StartsWith("<Gamepad>"));
            gamepad.ApplyBindingOverride(index, "<Gamepad>/buttonSouth");
            _service.ChangeSensitivity(.7f, true); _service.ChangeBinding(Entry("Interact").Id, "<Keyboard>/f"); _service.SaveVolume(VolumeChannel.Bgm, .8f);
            _service.ResetCategory("controls");
            Assert.AreEqual("<Keyboard>/e", Entry("Interact").Path); Assert.AreEqual(.1f, LocalLookSensitivity.Current);
            Assert.AreEqual(.8f, new UiPreferencesStore(_path).Load().volumes.Single().value);
            Assert.AreEqual("<Gamepad>/buttonSouth", gamepad.bindings[index].effectivePath);
            Assert.AreEqual(ui, _asset.FindActionMap("UI").SaveBindingOverridesAsJson());
        }
        [TestCase("<Keyboard>/escape")] [TestCase("<Keyboard>/f1")] [TestCase("<Keyboard>/*")]
        [TestCase("<Mouse>/delta")] [TestCase("<Gamepad>/buttonSouth")] [TestCase("")]
        public void ReservedAndNonButtonPathsAreRejected(string path)
        {
            Assert.IsFalse(_service.ChangeBinding(Entry("Interact").Id, path)); Assert.IsFalse(File.Exists(_path));
        }
        [Test]
        public void InvalidSavedBindingsRecoverWithoutLosingOtherSettings()
        {
            var data = new Platform().Read(); data.mouseSensitivity = .4f;
            data.bindings = new[] { new UiPreferencesBinding { id = Entry("Interact").Id, path = "<Keyboard>/q" } };
            new UiPreferencesStore(_path).Save(data);
            var restored = CreateService(); Assert.AreEqual("bindings-recovered", restored.Notice);
            Assert.AreEqual("<Keyboard>/e", Entry("Interact").Path); Assert.AreEqual(.4f, LocalLookSensitivity.Current);
        }
        [Test]
        public void FutureVersionBlocksBindingsAndReset()
        {
            const string json = "{\"version\":99}"; File.WriteAllText(_path, json); var service = CreateService();
            Assert.IsFalse(service.ChangeBinding(Entry("Interact").Id, "<Keyboard>/f")); service.ResetCategory("controls");
            Assert.AreEqual(json, File.ReadAllText(_path));
        }
        [Test]
        public void ResetFailurePreservesConfirmedControls()
        {
            _service.ChangeBinding(Entry("Interact").Id, "<Keyboard>/f");
            _service.ChangeSensitivity(.7f, true);
            // 이 테스트의 저장 파일 자리에 디렉터리를 만들어 교체 실패를 재현한다.
            File.Delete(_path); Directory.CreateDirectory(_path);
            try
            {
                _service.ResetCategory("controls");
                Assert.AreEqual("save-error", _service.Error);
                Assert.AreEqual("<Keyboard>/f", Entry("Interact").Path);
                Assert.AreEqual(.7f, LocalLookSensitivity.Current);
            }
            finally { Directory.Delete(_path); }
        }
    }
}
