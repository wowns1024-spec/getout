using UnityEngine;
using UnityEngine.SceneManagement;

namespace GetOut.UI
{
    /// <summary>
    /// 본게임 씬에 개인 상태 화면 한 벌을 둔다(B4a). Scene·Prefab 에 컴포넌트를 저장하지 않는다.
    ///
    /// <para>
    /// 여기서 만드는 것은 <b>런타임뿐</b>이다. 화면은 공급이 설 때 런타임이 만든다 —
    /// 그래서 아바타가 없는 동안에는 <c>PersonalStatusHudView</c> 가 씬에 존재하지 않는다.
    /// </para>
    /// </summary>
    public static class PersonalStatusInstaller
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => SceneManager.sceneLoaded -= Loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            SceneManager.sceneLoaded -= Loaded;
            SceneManager.sceneLoaded += Loaded;
            for (int i = 0; i < SceneManager.sceneCount; i++) { Loaded(SceneManager.GetSceneAt(i), LoadSceneMode.Additive); }
        }

        private static void Loaded(Scene scene, LoadSceneMode mode)
        {
            var binding = Resources.Load<MatchHudSceneBinding>(MatchHudSceneBinding.ResourcePath);
            if (binding == null || !scene.isLoaded || scene.path != binding.GameScenePath) { return; }
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.GetComponentInChildren<PersonalStatusRuntime>(true) != null) { return; }
            }

            var rootObject = new GameObject("PersonalStatusRuntime");
            SceneManager.MoveGameObjectToScene(rootObject, scene);
            rootObject.AddComponent<PersonalStatusRuntime>();
        }
    }
}
