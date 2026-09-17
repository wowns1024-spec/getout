using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using GetOut.Core;
using GetOut.UI;
using NUnit.Framework;
using UnityEngine;

namespace GetOut.Tests
{
    /// <summary>
    /// 설정 화면의 음량 세 줄 검사(-390).
    ///
    /// <para>
    /// <b>재는 것은 「무엇이 Sound 로 나가는가」와 「무엇이 나가지 않는가」다.</b> 음량은 조회로
    /// 값을 확인할 길이 화면밖에 없어서, 못 읽는 상태를 조용히 숨기면 소리가 안 나는 이유를
    /// 사용자도 QA 도 찾을 수 없다. 그 두 갈래를 여기서 고정한다.
    /// </para>
    /// </summary>
    public sealed class SettingsVolumeTests
    {
        private const int Scene = 8181;
        private const string Context = "settings-volume-test";

        private Volume _volume;
        private InGameSettingsRuntimeSource _source;
        private UiPreferencesService _service;
        private string _storePath;

        /// 값을 들고 있는 가짜 Sound. 채널별로 「못 읽는 상태」를 만들 수 있다.
        private sealed class Volume : IVolumeControl
        {
            public readonly Dictionary<VolumeChannel, float> Values = new();
            public readonly HashSet<VolumeChannel> Broken = new();
            public int Sets;

            public bool TryGetVolume(VolumeChannel channel, out float value01)
            {
                value01 = 0;
                if (Broken.Contains(channel)) { return false; }
                return Values.TryGetValue(channel, out value01);
            }

            public bool TrySetVolume(VolumeChannel channel, float value01, out float applied)
            {
                applied = Mathf.Clamp01(value01);
                if (Broken.Contains(channel)) { return false; }
                Values[channel] = applied;
                Sets++;
                return true;
            }
        }

        private sealed class Platform : IUiPreferencesPlatform
        {
            public string[] Qualities { get; } = { "PC" };
            public Vector2Int[] Resolutions { get; } = { new Vector2Int(1920, 1080) };
            public bool SupportsDisplay => false;
            public UiPreferencesData Read() => new UiPreferencesData
            { quality = "PC", language = "ko", width = 1920, height = 1080, mode = FullScreenMode.Windowed };
            public void ApplyQuality(string quality) { }
            public void ApplyLanguage(string language) { }
            public void ApplyDisplay(UiPreferencesData value) { }
        }

        [SetUp]
        public void SetUp()
        {
            LocalSoundControl.ResetForTests();
            _volume = new Volume();
            _volume.Values[VolumeChannel.Master] = .8f;
            _volume.Values[VolumeChannel.Bgm] = .6f;
            _volume.Values[VolumeChannel.Sfx] = 1f;
            LocalSoundControl.Publish(Scene, _volume);

            // 문구 표를 읽으려면 언어가 서 있어야 한다. EditMode 에서는 초기화가 늦을 수 있어
            // 서지 않으면 마지막으로 값만 세운다 — 재는 것이 문구가 아니라 동작이라 그것으로 충분하다.
            UiLanguage.Initialize();
            if (!UiLanguage.IsReady)
            {
                typeof(UiLanguage).GetProperty("IsReady", BindingFlags.Public | BindingFlags.Static)
                    ?.GetSetMethod(true)?.Invoke(null, new object[] { true });
            }

            _storePath = Path.Combine(Path.GetTempPath(), "getout-settings-volume-" + Path.GetRandomFileName() + ".json");
            _service = new UiPreferencesService(new Platform(), new UiPreferencesStore(_storePath));
            _source = new InGameSettingsRuntimeSource(_service, () => true, () => true, Scene, Context);
            _source.OpenSession();
        }

        [TearDown]
        public void TearDown()
        {
            _source?.Dispose();
            LocalSoundControl.ResetForTests();
            if (_storePath != null && File.Exists(_storePath)) { File.Delete(_storePath); }
        }

        private InGameSettingRow Row(string id) =>
            _source.CurrentSnapshot.Categories.First(c => c.Id == "audio").Rows.First(r => r.Id == id);

        private void Change(string id, double value, bool ended = true) =>
            _source.Request(new InGameSettingsRequest(InGameSettingsAction.Change, Context,
                _source.CurrentSnapshot.Revision, id, number: value, ended: ended));

        [Test]
        public void 세_채널을_각자의_값으로_읽는다()
        {
            // Music = BGM 확정(-390). 여기가 어긋나면 음악 슬라이더가 효과음을 줄인다.
            Assert.AreEqual(.8, Row("master").Value, 1e-4);
            Assert.AreEqual(.6, Row("music").Value, 1e-4);
            Assert.AreEqual(1.0, Row("sfx").Value, 1e-4);
            foreach (string id in new[] { "master", "music", "sfx" })
            {
                Assert.AreEqual(InGameSettingKind.Slider, Row(id).Kind, id);
                Assert.IsTrue(Row(id).Enabled, id + " 는 조작할 수 있어야 한다");
                Assert.IsTrue(Row(id).HasValue, id);
                Assert.AreEqual(0, Row(id).Minimum, id);
                Assert.AreEqual(1, Row(id).Maximum, id);
            }
        }

        [Test]
        public void 슬라이더는_그_채널만_바꾼다()
        {
            Change("music", .25);

            Assert.AreEqual(.25f, _volume.Values[VolumeChannel.Bgm], 1e-4f);
            Assert.AreEqual(.8f, _volume.Values[VolumeChannel.Master], 1e-4f, "다른 채널은 그대로다");
            Assert.AreEqual(1f, _volume.Values[VolumeChannel.Sfx], 1e-4f, "다른 채널은 그대로다");
            Assert.AreEqual(.25, Row("music").Value, 1e-4, "손을 뗐으므로 화면도 실제 값으로 맞는다");
        }

        [Test]
        public void 끄는_동안에도_적용되고_다시_그리지는_않는다()
        {
            long before = _source.CurrentSnapshot.Revision;

            Change("master", .3, ended: false);

            Assert.AreEqual(.3f, _volume.Values[VolumeChannel.Master], 1e-4f, "끄는 동안에도 소리는 바로 바뀐다");
            // 매 틱 다시 그리면 Revision 이 올라가 아직 옛 값을 든 화면의 다음 요청이 튕긴다.
            Assert.AreEqual(before, _source.CurrentSnapshot.Revision, "끄는 동안에는 다시 그리지 않는다");
        }

        [Test]
        public void 사운드가_없으면_보이되_못_만진다()
        {
            LocalSoundControl.ResetForTests();
            _source.Refresh();

            foreach (string id in new[] { "master", "music", "sfx" })
            {
                // 숨기지 않는다 — 숨기면 소리가 안 나는 이유를 화면에서 찾을 수 없다.
                Assert.IsFalse(Row(id).Enabled, id);
                Assert.IsFalse(Row(id).HasValue, id);
                Assert.AreEqual(0, Row(id).Value, 1e-4, id + " 는 바닥에 붙어 증상이 보인다");
                Assert.IsNotEmpty(Row(id).DisabledReason ?? "", id + " 에 사유가 붙는다");
            }
        }

        [Test]
        public void 못_읽는_채널만_비활성이_된다()
        {
            _volume.Broken.Add(VolumeChannel.Bgm);
            _source.Refresh();

            Assert.IsFalse(Row("music").Enabled, "못 읽는 채널은 조작할 수 없다");
            Assert.AreEqual(0, Row("music").Value, 1e-4);
            Assert.IsTrue(Row("master").Enabled, "멀쩡한 채널까지 같이 죽지 않는다");
            Assert.IsTrue(Row("sfx").Enabled, "멀쩡한 채널까지 같이 죽지 않는다");
        }

        [Test]
        public void 비활성_줄에_온_요청은_버린다()
        {
            _volume.Broken.Add(VolumeChannel.Sfx);
            _source.Refresh();
            int before = _volume.Sets;

            Change("sfx", .5);

            Assert.AreEqual(before, _volume.Sets, "못 읽는 줄로 온 요청을 Sound 로 보내지 않는다");
        }

        [Test]
        public void 초기화는_받은_기본값으로_되돌린다()
        {
            // 2026-09-17 Player/Sound 수신값. 추정이 아니다.
            Change("master", .1);
            Change("music", .1);
            Change("sfx", .1);

            _source.Request(new InGameSettingsRequest(InGameSettingsAction.ResetCategory, Context,
                _source.CurrentSnapshot.Revision, "audio"));

            Assert.AreEqual(VolumeDefaults.Master, _volume.Values[VolumeChannel.Master], 1e-4f);
            Assert.AreEqual(VolumeDefaults.Bgm, _volume.Values[VolumeChannel.Bgm], 1e-4f);
            Assert.AreEqual(VolumeDefaults.Sfx, _volume.Values[VolumeChannel.Sfx], 1e-4f);
            Assert.AreEqual(.8f, VolumeDefaults.Master, 1e-4f, "Master 0.8");
            Assert.AreEqual(1f, VolumeDefaults.Sfx, 1e-4f, "Sfx 1.0 — 게임플레이 정보를 나르므로 기준값");
            Assert.AreEqual(.6f, VolumeDefaults.Bgm, 1e-4f, "Bgm 0.6 — Sfx 보다 낮아야 묻히지 않는다");
        }

        [Test]
        public void 못_읽는_채널은_초기화에서도_건드리지_않는다()
        {
            Change("master", .1);
            _volume.Broken.Add(VolumeChannel.Bgm);
            _source.Refresh();
            int before = _volume.Sets;

            _source.Request(new InGameSettingsRequest(InGameSettingsAction.ResetCategory, Context,
                _source.CurrentSnapshot.Revision, "audio"));

            // Master·Sfx 둘만 되돌아간다. 못 읽는 채널은 되돌릴 대상이 아니다.
            Assert.AreEqual(VolumeDefaults.Master, _volume.Values[VolumeChannel.Master], 1e-4f);
            Assert.AreEqual(before + 2, _volume.Sets, "못 읽는 채널로는 쓰기를 보내지 않는다");
        }

        [Test]
        public void 읽을_채널이_하나도_없으면_초기화를_열지_않는다()
        {
            LocalSoundControl.ResetForTests();
            _source.Refresh();

            var audio = _source.CurrentSnapshot.Categories.First(c => c.Id == "audio");
            Assert.IsFalse(audio.CanReset, "되돌릴 값이 없으면 초기화를 열지 않는다");
        }

        // --- 저장 (D3) ---

        [Test]
        public void 손을_뗄_때만_저장한다()
        {
            Change("master", .3, ended: false);
            Assert.IsFalse(_service.TryGetSavedVolume(VolumeChannel.Master, out _), "끄는 동안에는 저장하지 않는다");

            Change("master", .35, ended: true);
            Assert.IsTrue(_service.TryGetSavedVolume(VolumeChannel.Master, out float saved));
            Assert.AreEqual(.35f, saved, 1e-4f);
        }

        [Test]
        public void 요청값이_아니라_공급자가_돌려준_값을_저장한다()
        {
            // 가짜 Sound 가 0~1 로 클램프한다. 1.5 를 요청하면 실제로는 1 이 적용된다.
            Change("sfx", 1.5);

            Assert.IsTrue(_service.TryGetSavedVolume(VolumeChannel.Sfx, out float saved));
            Assert.AreEqual(1f, saved, 1e-4f, "클램프된 실제 값이 저장돼야 다음 실행에 같은 소리가 선다");
        }

        [Test]
        public void 저장값은_통로가_새로_설_때_다시_적용된다()
        {
            Change("music", .2);

            // 통로가 갈린다 — Multi-Peer 에서 Fusion 이 씬 오브젝트를 옮기면 일어나는 일이다.
            var fresh = new Volume();
            fresh.Values[VolumeChannel.Master] = .8f;
            fresh.Values[VolumeChannel.Bgm] = .99f;   // 저장값과 다른 시작값
            fresh.Values[VolumeChannel.Sfx] = 1f;
            LocalSoundControl.Publish(Scene, fresh);
            _source.Refresh();

            Assert.AreEqual(.2f, fresh.Values[VolumeChannel.Bgm], 1e-4f, "저장된 채널은 새 통로에 다시 밀린다");
            Assert.AreEqual(.8f, fresh.Values[VolumeChannel.Master], 1e-4f, "저장된 적 없는 채널은 건드리지 않는다");
        }

        [Test]
        public void 같은_통로에는_저장값을_다시_밀지_않는다()
        {
            Change("music", .2);
            _volume.Values[VolumeChannel.Bgm] = .9f;   // 사용자가 방금 움직인 셈
            _source.Refresh();

            Assert.AreEqual(.9f, _volume.Values[VolumeChannel.Bgm], 1e-4f,
                "매 새로고침마다 밀면 방금 움직인 슬라이더가 저장값으로 되돌아간다");
        }

        [Test]
        public void 초기화도_저장된다()
        {
            Change("master", .1);
            _source.Request(new InGameSettingsRequest(InGameSettingsAction.ResetCategory, Context,
                _source.CurrentSnapshot.Revision, "audio"));

            Assert.IsTrue(_service.TryGetSavedVolume(VolumeChannel.Master, out float saved));
            Assert.AreEqual(VolumeDefaults.Master, saved, 1e-4f, "초기화 뒤 다시 켜도 기본값이어야 한다");
        }

        [Test]
        public void 다른_문맥이나_옛_판의_요청은_버린다()
        {
            int before = _volume.Sets;

            _source.Request(new InGameSettingsRequest(InGameSettingsAction.Change, "다른-문맥",
                _source.CurrentSnapshot.Revision, "master", number: .1));
            _source.Request(new InGameSettingsRequest(InGameSettingsAction.Change, Context,
                _source.CurrentSnapshot.Revision - 1, "master", number: .1));

            Assert.AreEqual(before, _volume.Sets);
            Assert.AreEqual(.8f, _volume.Values[VolumeChannel.Master], 1e-4f);
        }
    }
}
