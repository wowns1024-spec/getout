using UnityEngine;

namespace GetOut.Network
{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    /// <summary>
    /// 경기 국면과 시계를 화면에 띄우는 창. <b>읽기만 한다.</b>
    ///
    /// <para>
    /// <b>바꾸는 버튼이 없다.</b> Task 170 때는 시계가 없어 가짜 경과 초를 밀어 국면을
    /// 옮겼는데, 그 우회로가 실제 경로의 결함을 덮었다 (클라이언트가 백엔드를 못 찾는
    /// 문제를 2피어 검증이 통과시켰다). 시계가 생긴 지금은 밀 이유가 없다.
    /// </para>
    ///
    /// <para>
    /// <b>읽는 창은 남긴다.</b> 국면이 바뀌었는지를 추측으로 판단하면 복제가 안 되는
    /// 것과 전이가 안 되는 것을 구분하지 못한다. 본게임 HUD 가 생기면 지운다.
    /// </para>
    ///
    /// <para>키 입력을 쓰지 않는다 — 이 프로젝트는 새 Input System 이다.</para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MatchPhaseProbe : MonoBehaviour
    {
        /// <summary>마지막으로 본 국면. 바뀐 순간을 로그로 남기려고 들고 있다.</summary>
        private MatchPhase _lastSeenPhase = MatchPhase.Preparation;

        /// <summary>국면이 바뀐 시각. 화면에서 사라진 전이를 나중에 짚기 위한 것이다.</summary>
        private float _lastChangeAtSeconds;

        /// <summary>
        /// 그때 시계가 돌고 있었는가.
        ///
        /// <para>
        /// 시계가 없으면 경과가 0 으로 오는데, 그걸 그대로 남기면 「정각 0초에 전이했다」로
        /// 읽힌다. 이 창은 국면과 시계를 가르려고 있는 것이라 그 둘이 헷갈리면 안 된다.
        /// </para>
        /// </summary>
        private bool _lastChangeHadClock;

        private void Update()
        {
            var services = NetworkServices.Instance;

            if (services == null) { return; }

            if (services.CurrentMatchPhase == _lastSeenPhase) { return; }

            _lastSeenPhase = services.CurrentMatchPhase;
            _lastChangeHadClock = services.TryGetMatchElapsedSeconds(out _lastChangeAtSeconds);

            var whenText = _lastChangeHadClock ? $"본게임 경과 {_lastChangeAtSeconds:0.00}초" : "시계 없음";

            Debug.Log($"[MatchPhaseProbe] 국면이 {_lastSeenPhase} 로 바뀌었다. {whenText}");
        }

        private void OnGUI()
        {
            var services = NetworkServices.Instance;

            // 기존 디버그 GUI 두 개를 피한다 — SessionServiceDebugGUI (10,10,460,400) ·
            // LobbyServiceDebugGUI (480,10,420,520). 겹치면 글씨가 포개져 아무것도 못 읽는다.
            GUILayout.BeginArea(new Rect(10f, 420f, 460f, 200f), GUI.skin.box);

            if (services == null)
            {
                GUILayout.Label("NetworkServices 가 없다");
                GUILayout.EndArea();

                return;
            }

            var hasClock = services.TryGetMatchElapsedSeconds(out var matchElapsed);

            GUILayout.Label($"국면        {services.CurrentMatchPhase}");
            GUILayout.Label($"백엔드      {(services.IsMatchPhaseReady ? "준비됨" : "없음")}");
            GUILayout.Label($"시계        {(hasClock ? "돈다" : "없음")}");
            GUILayout.Label($"본게임 경과  {matchElapsed:0.00}초");
            var lastChangeText = _lastChangeHadClock ? $"{_lastChangeAtSeconds:0.00}초" : "시계 없음";

            GUILayout.Label($"마지막 전이  {_lastSeenPhase} @ {lastChangeText}");

            // 차단 사유가 있을 때만 보여준다. 없을 때 "-" 를 띄우면 차단 여부가
            // 매번 눈에 걸려 정작 있을 때 안 보인다.
            var blockReason = services.MatchStartBlockReason;

            if (string.IsNullOrEmpty(blockReason) == false)
            {
                GUILayout.Label($"시작 차단   {blockReason}");
            }

            // 스폰 입구. 이 씬에는 씬 전환이 없어 Host 가 스스로 스폰하지 않는다.
            // 국면을 옮기는 것이 아니라 백엔드를 세우기만 한다 — 시계는 스스로 돈다.
            if (services.IsMatchPhaseReady == false)
            {
                if (GUILayout.Button("경기 백엔드 세우기")) { services.DebugBeginMatchBackend(); }
            }

            GUILayout.EndArea();
        }
    }
#endif
}
