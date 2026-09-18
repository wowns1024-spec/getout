using GetOut.Core;
using GetOut.Network;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GetOut.UI
{
    /// <summary>기존 Scene 연결 정보를 읽으며 마스터 Scene에 객체를 직렬화하지 않는다.</summary>
    public sealed class InGameMenuInstaller : MonoBehaviour
    {
        private float _nextCheck;
        private InGameMenuRuntime _runtime;
        private NetworkServices _services;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => SceneManager.sceneLoaded -= Loaded;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartInstaller()
        {
            SceneManager.sceneLoaded -= Loaded; SceneManager.sceneLoaded += Loaded;
            for (int i=0;i<SceneManager.sceneCount;i++) Loaded(SceneManager.GetSceneAt(i),LoadSceneMode.Additive);
        }
        private static void Loaded(Scene scene, LoadSceneMode mode)
        {
            var path=Resources.Load<TextAsset>("UI/InGameMenuScene");
            if(path==null || !scene.isLoaded || scene.path!=path.text.Trim()) return;
            foreach(var root in scene.GetRootGameObjects()) if(root.GetComponent<InGameMenuInstaller>()!=null) return;
            var go=new GameObject("InGameMenuInstaller"); SceneManager.MoveGameObjectToScene(go,scene); go.AddComponent<InGameMenuInstaller>();
        }
        private void Update()
        {
            if(Time.unscaledTime<_nextCheck) return; _nextCheck=Time.unscaledTime+.1f;
            var services=NetworkServices.Instance;
            if(_runtime!=null && _services!=services) { Destroy(_runtime.gameObject); _runtime=null; }
            if(_runtime!=null) return;
            // 아바타가 없어도 관전 중이면 메뉴를 세운다 — 관전자의 유일한 나가기 통로다.
            if(services==null || !InGameMenuNetworkContext.HasSeat(gameObject.scene.handle)) return;
            var context=new InGameMenuNetworkContext(services,gameObject.scene);
            if(!context.Ready) return;
            var root=new GameObject("InGameMenuRuntime");root.transform.SetParent(transform,false);
            _services=services;_runtime=root.AddComponent<InGameMenuRuntime>(); _runtime.Initialize(context);
        }
    }
}
