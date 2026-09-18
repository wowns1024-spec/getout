using GetOut.Interaction;
using GetOut.Network;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GetOut.UI
{
    /// <summary>
    /// 경기 중 내 결과가 확정되면 관전 화면을 켠다(B7). Scene/Prefab 에 컴포넌트를 저장하지 않는다.
    ///
    /// <para>
    /// <b>본인 HUD 는 여기서 지우지 않는다.</b> 아바타가 디스폰되면
    /// <c>PlayerLookController</c> 가 <c>LocalAvatarCamera.SetReady(scene, false)</c> 를 부르고,
    /// 전투·목표·상호작용 HUD 가 전부 그 값에 걸려 있어 스스로 내려간다. 커서 잠금도 같은 자리에서
    /// 풀린다. <b>같은 일을 두 곳에서 하면 한쪽만 고쳐도 고쳤다고 쓰게 된다.</b>
    /// </para>
    ///
    /// <para>
    /// <b>⚠️ 관전 카메라는 아직 없다.</b> 아바타가 사라지면 그 피어에는 렌더링할 카메라가 없고,
    /// 남의 아바타에 카메라를 붙이는 것은 UI 가 할 수 있는 일이 아니다(<c>GetOut.UI</c> 는
    /// <c>GetOut.Player</c> 를 참조하지 않는다). 지금 켜지는 것은 <b>명부·대상 전환 HUD 뿐</b>이고
    /// 그 뒤 화면은 Player 가 관전 카메라를 내줄 때까지 비어 있다.
    /// </para>
    /// </summary>
    public sealed class SpectatorEntryInstaller : MonoBehaviour
    {
        private SpectatorHudRuntime _runtime;
        private NetworkServices _services;
        private MatchId _matchId;
        private float _nextCheck;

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
            var path = Resources.Load<TextAsset>("UI/CombatHealthScene");
            if (path == null || !scene.isLoaded || scene.path != path.text.Trim()) { return; }
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.GetComponent<SpectatorEntryInstaller>() != null) { return; }
            }
            var rootObject = new GameObject("SpectatorEntryInstaller");
            SceneManager.MoveGameObjectToScene(rootObject, scene);
            rootObject.AddComponent<SpectatorEntryInstaller>();
        }

        private void Update()
        {
            var services = NetworkServices.Instance;
            var matchId = services != null && services.TryGetCurrentMatchId(out var current) ? current : MatchId.None;

            // 서비스나 경기가 갈리면 버린다. 지난 판의 관전 대상이 다음 판에 남지 않게 한다.
            // 결과 화면과 달리 여기는 경기 중 화면이라, 번호를 못 읽게 된 것도 「이 판이 아니다」로 본다.
            if (_runtime != null && (services != _services || matchId != _matchId))
            {
                Destroy(_runtime.gameObject);
                _runtime = null;
            }

            var state = MatchOutcomeFeed.Get(gameObject.scene.handle);
            bool spectating = SpectatorEntryRules.ShouldSpectate(state);

            if (!spectating)
            {
                // 켜져 있었으면 끄기만 한다. 버리지 않는 이유는 같은 판에서 다시 켜질 수 있어서가 아니라
                // (결과는 되돌아오지 않는다), 경기 종료 뒤 결과 화면이 뜨는 동안 명부 조회가 살아 있어야
                // 하기 때문이다. 실제 정리는 위의 경기 전환에서 한다.
                _runtime?.SetPresentation(false, false, false);
                return;
            }

            if (_runtime == null)
            {
                if (Time.unscaledTime < _nextCheck) { return; }
                _nextCheck = Time.unscaledTime + .1f;
                // 경기 문맥이 있어야 대상 id 를 만들 수 있다. 없으면 다음 간격에 다시 본다.
                if (services == null || !matchId.IsValid) { return; }

                _services = services;
                _matchId = matchId;
                var host = new GameObject("SpectatorHudRuntime");
                host.transform.SetParent(transform, false);
                _runtime = host.AddComponent<SpectatorHudRuntime>();
                _runtime.Initialize(services, matchId.ToNetworkValue().ToString());
            }

            // 관전은 아바타가 없는 상태라 1인칭 입력이 없다 — 여기서 입력을 따로 막지 않는다.
            _runtime.SetPresentation(true, true, true);
        }

        private void OnDisable() => _runtime?.SetPresentation(false, false, false);
    }
}
