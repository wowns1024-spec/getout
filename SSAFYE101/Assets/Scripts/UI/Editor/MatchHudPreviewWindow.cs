using System;
using System.Linq;
using GetOut.Network;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GetOut.UI.Editor
{
    /// <summary>실제 Network 명령과 분리된 편집기 전용 수동 검증 도구.</summary>
    public sealed class MatchHudPreviewWindow : EditorWindow
    {
        private sealed class PreviewSource : IMatchHudSource
        {
            public MatchPhaseSnapshot CurrentSnapshot { get; private set; } = MatchPhaseSnapshot.NotReady;
            public event Action<MatchPhase> PhaseChanged;
            public void Publish(MatchPhase phase, bool clock, float seconds)
            {
                CurrentSnapshot = new MatchPhaseSnapshot(phase, clock, seconds);
                PhaseChanged?.Invoke(phase);
            }
        }

        private MatchPhaseHud _hud;
        private PreviewSource _source;
        private MatchPhase _phase = MatchPhase.Preparation;
        private bool _hasClock = true;
        private float _seconds = 59.2f;

        [MenuItem("GetOut/UI/Match HUD Preview")]
        public static void Open() => GetWindow<MatchHudPreviewWindow>("HUD 검증");

        private void OnDisable() => Disconnect();

        private void OnGUI()
        {
            EditorGUILayout.HelpBox("오프라인 가짜 공급값 검사입니다. 실제 경기·Host+Client 검증이 아닙니다.\nScene을 열고 Play 후 값을 적용하세요. 시간은 자동으로 감소하지 않습니다.", MessageType.Info);
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if (GUILayout.Button("검증 Scene 열기") && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    // 다른 시작 씬이 고정돼 있으면 의도한 검증 씬으로 Play되지 않으므로 안내한다.
                    if (EditorSceneManager.playModeStartScene != null)
                        EditorUtility.DisplayDialog("Play 시작 Scene 확인", "EditorSceneManager.playModeStartScene이 설정되어 있습니다. 이 설정을 해제하고 현재 검증 Scene에서 Play하세요.", "확인");
                    EditorSceneManager.OpenScene(MatchHudPreviewSetup.ScenePath);
                }
            }
            _phase = (MatchPhase)EditorGUILayout.EnumPopup("국면", _phase);
            _hasClock = EditorGUILayout.Toggle("시계 준비", _hasClock);
            _seconds = EditorGUILayout.FloatField("남은 초 (공급값)", _seconds);
            using (new EditorGUI.DisabledScope(!Application.isPlaying || SceneManager.GetActiveScene().path != MatchHudPreviewSetup.ScenePath))
            {
                if (GUILayout.Button("공급값 적용"))
                {
                    Connect();
                    _source.Publish(_phase, _hasClock, _seconds);
                }
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("한국어")) UiLanguage.SetKorean(true);
                    if (GUILayout.Button("English")) UiLanguage.SetKorean(false);
                }
                if (GUILayout.Button("연결 해제 / 숨김")) Disconnect();
            }
        }

        private void Connect()
        {
            if (_hud != null) return;
            _hud = SceneManager.GetActiveScene().GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<MatchPhaseHud>()).Single();
            _source = new PreviewSource();
            _hud.Bind(_source);
        }

        private void Disconnect()
        {
            if (_hud != null) _hud.Bind(null);
            _hud = null;
            _source = null;
        }
    }
}
