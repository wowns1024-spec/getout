using UnityEngine;

namespace GetOut.Network
{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    /// <summary>
    /// S15P21E101-170 검증 전용 임시 컴포넌트.
    ///
    /// <para>
    /// <b>국면을 바꿀 사람이 아직 없어서 만들었다.</b> 시계는 Task 171, 조기 종료 통보는
    /// Task 174 다. 그전까지 "Host 가 바꾸면 클라가 같은 값을 본다" 를 확인할 방법이 없다.
    /// </para>
    ///
    /// <para>
    /// <b>화면에 값을 띄우는 것이 요점이다.</b> 국면이 바뀌었는지를 추측으로 판단하면
    /// 복제가 안 되는 것과 전이가 안 되는 것을 구분하지 못한다. 두 피어의 화면에
    /// 같은 숫자가 떠야 복제된 것이다.
    /// </para>
    ///
    /// <para>
    /// 키 입력을 쓰지 않고 <c>OnGUI</c> 버튼만 쓴다 — 이 프로젝트는 새 Input System 이라
    /// <c>Input.GetKeyDown</c> 이 예외를 던진다.
    /// </para>
    ///
    /// <para>Task 171 이 실제 시계를 붙이면 이 컴포넌트는 지운다.</para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MatchPhaseProbe : MonoBehaviour
    {
        /// <summary>실제 시계를 흉내 낸 값. 준비 시작부터의 초다.</summary>
        private float _fakeSessionElapsedSeconds;

        /// <summary>마지막으로 본 국면. 바뀐 순간을 로그로 남기려고 들고 있다.</summary>
        private MatchPhase _lastSeenPhase = MatchPhase.Preparation;

        private void Update()
        {
            var services = NetworkServices.Instance;

            if (services == null) { return; }

            // 실제 배선과 같은 모양으로 매 프레임 부른다.
            // 한 틱에 한 단계만 올라가는 규칙이 여기서 그대로 드러난다.
            services.TryAdvanceMatchPhase(_fakeSessionElapsedSeconds);

            if (services.CurrentMatchPhase != _lastSeenPhase)
            {
                _lastSeenPhase = services.CurrentMatchPhase;

                Debug.Log($"[MatchPhaseProbe] 국면이 {_lastSeenPhase} 로 바뀌었다. " +
                          $"가짜 경과 {_fakeSessionElapsedSeconds:0.0}초");
            }
        }

        private void OnGUI()
        {
            var services = NetworkServices.Instance;

            // 기존 디버그 GUI 두 개를 피한다 — SessionServiceDebugGUI (10,10,460,400) ·
            // LobbyServiceDebugGUI (480,10,420,520). 겹치면 글씨가 포개져 아무것도 못 읽는다.
            GUILayout.BeginArea(new Rect(10f, 420f, 460f, 336f), GUI.skin.box);

            if (services == null)
            {
                GUILayout.Label("NetworkServices 가 없다");
                GUILayout.EndArea();

                return;
            }

            var matchElapsed = MatchPhaseRules.ToMatchElapsedSeconds(_fakeSessionElapsedSeconds);

            GUILayout.Label($"국면        {services.CurrentMatchPhase}");
            GUILayout.Label($"백엔드      {(services.IsMatchPhaseReady ? "준비됨" : "없음")}");
            GUILayout.Label($"세션 경과    {_fakeSessionElapsedSeconds:0.0}초");
            GUILayout.Label($"본게임 경과  {matchElapsed:0.0}초");

            if (services.IsMatchPhaseReady == false)
            {
                if (GUILayout.Button("경기 백엔드 세우기")) { services.DebugBeginMatchBackend(); }
            }

            if (GUILayout.Button("+10초")) { _fakeSessionElapsedSeconds += 10f; }
            if (GUILayout.Button("준비 끝 (60초)")) { _fakeSessionElapsedSeconds = 60f; }
            if (GUILayout.Button("탈출 개방 (본게임 300초)")) { _fakeSessionElapsedSeconds = 360f; }
            if (GUILayout.Button("경찰 도착 (본게임 360초 초과)")) { _fakeSessionElapsedSeconds = 420.1f; }
            if (GUILayout.Button("조기 종료")) { services.TryEndMatch(); }
            if (GUILayout.Button("경과 되돌리기 (0초)")) { _fakeSessionElapsedSeconds = 0f; }

            GUILayout.EndArea();
        }
    }
#endif
}
