using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace GetOut.UI.Editor
{
    /// <summary>
    /// UI 효과음 연결 검사(S15P21E101-511). EditMode 정적 검사다.
    ///
    /// <para>
    /// 세 가지를 본다 — <b>자산</b>(프리팹·클립 4개·믹서 UI 그룹 라우팅·PCM 임포트),
    /// <b>연결</b>(로비 화면과 인게임 메뉴 공용 버튼 전부에 <see cref="UiSfxButtonHook"/> 이 붙고 뒤로·취소 버튼은 Back 표시),
    /// <b>규칙</b>(<see cref="UiSfxCues"/>). 실제 재생은 Play 모드가 필요하므로 여기서는 하지 않는다.
    /// </para>
    ///
    /// <para>
    /// 배치: <c>-batchmode -nographics -quit -executeMethod GetOut.UI.Editor.UiSfxCheck.Run</c>. 실패는 예외로 던져 종료 코드가 0 이 아니게 한다.
    /// </para>
    /// </summary>
    public static class UiSfxCheck
    {
        private static int _checks;

        [MenuItem("GetOut/UI/Validate UI SFX")]
        public static void Run()
        {
            _checks = 0;
            CheckAssets();
            CheckHooks();
            CheckRules();
            Debug.Log("[UiSfxCheck] PASS: " + _checks + " checks");
        }

        private static void CheckAssets()
        {
            var prefab = Resources.Load<GameObject>(UiSfxPlayer.PrefabResourcePath);
            Check(prefab != null, "Resources/" + UiSfxPlayer.PrefabResourcePath + " 프리팹");
            var player = prefab.GetComponent<UiSfxPlayer>();
            Check(player != null, "UiSfxPlayer 컴포넌트");
            Check(player.Output != null && player.Output.name == "UI" && player.Output.audioMixer != null &&
                  player.Output.audioMixer.name == "GetOutAudioMixer", "믹서 UI 그룹 라우팅");
            foreach (var cue in new[] { UiSfxCue.Click, UiSfxCue.Back, UiSfxCue.Hover, UiSfxCue.Disabled })
            {
                var clip = player.ClipFor(cue);
                Check(clip != null, cue + " 클립 연결");
                Check(clip.channels == 1 && clip.frequency == 48000, cue + " 48kHz mono: " + clip.name);
                Check(clip.length <= 0.12f, cue + " 길이 120ms 이하: " + clip.length.ToString("0.000"));
                var importer = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip)) as AudioImporter;
                Check(importer != null &&
                      importer.defaultSampleSettings.compressionFormat == AudioCompressionFormat.PCM &&
                      importer.defaultSampleSettings.loadType == AudioClipLoadType.DecompressOnLoad,
                    cue + " PCM·DecompressOnLoad: " + clip.name);
            }
        }

        private static void CheckHooks()
        {
            var owner = new GameObject("S511_UiSfxCheck");
            try
            {
                var controller = owner.AddComponent<LobbyUiController>();
                typeof(LobbyUiController).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                    ?.Invoke(controller, null);
                var buttons = owner.GetComponentsInChildren<Button>(true);
                Check(buttons.Length > 0, "로비 버튼 생성");
                var missing = buttons.Where(b => b.GetComponent<UiSfxButtonHook>() == null).Select(b => b.name).ToArray();
                Check(missing.Length == 0, "훅 없는 로비 버튼: " + string.Join(", ", missing));
                Check(Hook(buttons, "Button_Back").Back && Hook(buttons, "Button_Cancel").Back, "Button_Back·Button_Cancel 은 Back");
                Check(!Hook(buttons, "Button_Join").Back && !Hook(buttons, "Button_ConfirmExit").Back, "참가·종료 확인은 Click");

                // 인게임 메뉴·설정·결과 화면이 공유하는 버튼 공장. internal 이라 반사로 부른다.
                var elements = typeof(UiSfxButtonHook).Assembly.GetType("GetOut.UI.InGameMenuElements");
                var action = elements?.GetMethod("Action", BindingFlags.Static | BindingFlags.NonPublic);
                Check(action != null, "InGameMenuElements.Action 접근");
                var menuButton = (Button)action.Invoke(null,
                    new object[] { "S511_Action", owner.transform, (UnityAction)(() => { }), false, false });
                Check(menuButton != null && menuButton.GetComponent<UiSfxButtonHook>() != null, "InGameMenuElements.Action 훅");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(owner);
            }
        }

        private static void CheckRules()
        {
            Check(UiSfxCues.ForActivate(false, true) == UiSfxCue.Disabled, "비활성 클릭은 Disabled");
            Check(UiSfxCues.ForActivate(true, true) == UiSfxCue.Back, "Back 표시는 Back");
            Check(UiSfxCues.ForActivate(true, false) == UiSfxCue.Click, "기본은 Click");
            Check(UiSfxCues.ForActivate(true, false, true) == UiSfxCue.None, "Silent 활성은 조용");
            Check(UiSfxCues.ForFocus(false) == UiSfxCue.None, "비활성 Hover 는 조용");
        }

        private static UiSfxButtonHook Hook(Button[] buttons, string name)
        {
            var button = buttons.FirstOrDefault(b => b.name == name);
            Check(button != null, name + " 존재");
            var hook = button.GetComponent<UiSfxButtonHook>();
            Check(hook != null, name + " 훅");
            return hook;
        }

        private static void Check(bool condition, string name)
        {
            if (!condition) throw new InvalidOperationException("[UiSfxCheck] FAIL: " + name);
            _checks++;
        }
    }
}
