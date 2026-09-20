using GetOut.Core;
using UnityEngine;
using UnityEngine.Audio;

namespace GetOut.UI
{
    /// <summary>UI 효과음 종류. <c>Assets/Asset/UXUI/UX SOUND</c> 의 파일과 1:1 이다.</summary>
    public enum UiSfxCue { None, Click, Back, Hover, Disabled }

    /// <summary>
    /// 입력 사건을 어떤 소리로 낼지 정하는 순수 규칙(S15P21E101-511).
    ///
    /// <para>
    /// <b>상태 판정은 여기서 하지 않는다.</b> 눌리는지(<c>IsInteractable</c>)는 Selectable 이 이미 알고 있고,
    /// 뒤로·취소 계열인지는 버튼을 만든 쪽이 표시한다. 이 클래스는 그 두 사실을 소리 이름으로 바꾸기만 하므로
    /// Unity 없이 EditMode 테스트로 고정할 수 있다.
    /// </para>
    /// </summary>
    public static class UiSfxCues
    {
        /// <summary>같은 소리를 이 간격(초) 안에 다시 요청하면 겹치지 않게 버린다. 연타·같은 프레임 중복 호출 대비.</summary>
        public const float RepeatGuardSeconds = 0.03f;

        /// <summary>
        /// 클릭·Submit. 눌리지 않는 버튼은 <see cref="UiSfxCue.Disabled"/>, 뒤로·취소 표시 버튼은 <see cref="UiSfxCue.Back"/>,
        /// 그 외 <see cref="UiSfxCue.Click"/>. <paramref name="silent"/> 는 <b>활성 상태에서만</b> 소리를 끈다 —
        /// 콜백이 상태 전이 뒤에 직접 내는 버튼(SettingsBack→HandleBack)용이며, Disabled 소리는 그대로 난다.
        /// </summary>
        public static UiSfxCue ForActivate(bool interactable, bool back, bool silent = false)
        {
            if (!interactable) return UiSfxCue.Disabled;
            if (silent) return UiSfxCue.None;
            return back ? UiSfxCue.Back : UiSfxCue.Click;
        }

        /// <summary>포인터 진입·키보드 Focus 이동. 눌리지 않는 버튼은 조용하다 — 비활성 위를 지나갈 때마다 울리면 소음이다.</summary>
        public static UiSfxCue ForFocus(bool interactable) => interactable ? UiSfxCue.Hover : UiSfxCue.None;

        /// <summary>재생 여부. <see cref="UiSfxCue.None"/> 은 항상 거짓, 같은 소리의 짧은 반복은 거짓.</summary>
        public static bool ShouldPlay(UiSfxCue cue, UiSfxCue lastCue, double lastTime, double now)
        {
            if (cue == UiSfxCue.None) return false;
            return cue != lastCue || now - lastTime >= RepeatGuardSeconds;
        }
    }

    /// <summary>
    /// UI 효과음 재생기. <c>Resources/UI/UiSfxPlayer</c> 프리팹(믹서 UI 그룹·클립 4개)을 첫 요청 때 한 번 세우고
    /// 씬 수명과 분리한다(<see cref="UiPreferencesBootstrap"/> 과 같은 방식).
    ///
    /// <para>
    /// <b>UI 소리는 로컬 전용이라 static 으로 둔다.</b> <c>GetOut.Sound.SoundManager</c> 가 static 을 금지하는 이유는
    /// Multi-Peer 에서 3D 게임플레이 소리가 피어별로 나야 하기 때문인데, 버튼 소리는 조작한 사람 것 하나뿐이다.
    /// </para>
    ///
    /// <para>
    /// <b>음량.</b> 믹서 UI 그룹은 Master 아래라 Master 슬라이더는 그대로 먹는다. UI 그룹의 노출 파라미터는
    /// Sound 소유이고 -390 범위 밖이라 여기서는 <b>SFX 슬라이더 저장값</b>을 곱한다 — 사용자는 효과음을 줄이면
    /// 버튼 소리도 줄어들기를 기대한다.
    /// </para>
    /// </summary>
    public sealed class UiSfxPlayer : MonoBehaviour
    {
        public const string PrefabResourcePath = "UI/UiSfxPlayer";

        [SerializeField] private AudioMixerGroup output;
        [SerializeField] private AudioClip click;
        [SerializeField] private AudioClip back;
        [SerializeField] private AudioClip hover;
        [SerializeField] private AudioClip disabled;

        private AudioSource _source;
        private UiSfxCue _lastCue;
        private double _lastTime;
        private static bool _missing;

        public static UiSfxPlayer Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { Instance = null; _missing = false; }

        /// <summary>소리를 낸다. Play 모드가 아니면(EditMode 검사·테스트) 조용히 무시한다.</summary>
        public static void Play(UiSfxCue cue)
        {
            if (cue == UiSfxCue.None || !Application.isPlaying) return;
            var player = Instance != null ? Instance : Install();
            if (player != null) player.PlayCue(cue);
        }

        private static UiSfxPlayer Install()
        {
            if (_missing) return null;
            var prefab = Resources.Load<GameObject>(PrefabResourcePath);
            if (prefab == null || prefab.GetComponent<UiSfxPlayer>() == null)
            {
                // 한 번만 알리고 이후 요청은 버린다. 소리가 없다고 UI 가 멈추면 안 된다.
                _missing = true;
                Debug.LogWarning("[UiSfx] Resources/" + PrefabResourcePath + " 프리팹이 없어 UI 효과음을 끕니다.");
                return null;
            }
            var root = Instantiate(prefab);
            root.name = "UiSfxPlayer";
            DontDestroyOnLoad(root);
            return root.GetComponent<UiSfxPlayer>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.loop = false;
            _source.spatialBlend = 0f;
            _source.spatialize = false;
            _source.reverbZoneMix = 0f;
            _source.dopplerLevel = 0f;
            _source.priority = 32;
            // 메뉴가 AudioListener.pause 로 게임 소리를 멈춰도 메뉴 자신의 버튼 소리는 나야 한다.
            _source.ignoreListenerPause = true;
            _source.outputAudioMixerGroup = output;
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        public AudioMixerGroup Output => output;

        public AudioClip ClipFor(UiSfxCue cue)
        {
            switch (cue)
            {
                case UiSfxCue.Click: return click;
                case UiSfxCue.Back: return back;
                case UiSfxCue.Hover: return hover;
                case UiSfxCue.Disabled: return disabled;
                default: return null;
            }
        }

        public void PlayCue(UiSfxCue cue)
        {
            var clip = ClipFor(cue);
            if (clip == null || _source == null) return;
            double now = Time.unscaledTimeAsDouble;
            if (!UiSfxCues.ShouldPlay(cue, _lastCue, _lastTime, now)) return;
            _lastCue = cue;
            _lastTime = now;
            _source.PlayOneShot(clip, Volume());
        }

        private static float Volume()
        {
            var service = UiPreferencesBootstrap.Service;
            if (service != null && service.TryGetSavedVolume(VolumeChannel.Sfx, out float saved)) return Mathf.Clamp01(saved);
            return VolumeDefaults.For(VolumeChannel.Sfx);
        }
    }
}
