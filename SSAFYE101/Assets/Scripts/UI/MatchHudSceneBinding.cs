using UnityEngine;

namespace GetOut.UI
{
    /// <summary>마스터 Scene을 수정하지 않고 UI 소유 Prefab과 대상 Scene을 연결한다.</summary>
    public sealed class MatchHudSceneBinding : ScriptableObject
    {
        public const string ResourcePath = "UI/MatchHudSceneBinding";
        [SerializeField] private string gameScenePath;
        [SerializeField] private MatchPhaseHud prefab;

        public string GameScenePath => gameScenePath;
        public MatchPhaseHud Prefab => prefab;
    }
}
