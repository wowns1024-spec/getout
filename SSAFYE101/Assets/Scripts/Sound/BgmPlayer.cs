using System;
using System.Collections;
using System.Collections.Generic;
using GetOut.Core;
using UnityEngine;

namespace GetOut.Sound
{
    // MonoBehaviour — NetworkBehaviour 아님 (Fusion 무참조 원칙, -91)
    // static 금지 (Multi-Peer 피어당 1개) — SoundManager와 같은 원칙
    //
    // 이 컴포넌트는 곡만 고른다 (-481). 국면·금고·전투 판정은 전부 아바타가 하고 BgmState 하나로
    // 합쳐 온다 — GetOut.Sound는 GetOut.Core만 참조하므로 MatchPhase를 읽을 방법이 애초에 없다.
    //
    // 재생 갈래가 둘이다. 기본은 sourceA/B 크로스페이드고, layered로 표시한 곡들은 한 묶음으로
    // 동시에 틀어놓고 볼륨만 여닫는다 — 같은 BPM·길이면 그래야 마디가 저절로 맞는다.
    public class BgmPlayer : MonoBehaviour
    {
        // BgmState ↔ AudioClip 짝. RolePart(-432)와 같은 꼴 — 인스펙터에서 짝을 배선한다.
        [Serializable]
        private struct BgmClip
        {
            public BgmState state;
            public AudioClip clip;

            // 체크된 곡들은 한 묶음으로 동시에 재생되고 볼륨만 바뀐다 — 갈아타도 재생 위치가
            // 이어지므로 마디가 밀리지 않는다. <b>같은 BPM·길이일 때만 의미가 있다.</b>
            // 어긋나면 체크를 풀면 된다 — 그 곡만 원래 크로스페이드로 돌아간다.
            public bool layered;
        }

        // 두 소스를 번갈아 쓴다 — 크로스페이드는 나가는 곡과 들어오는 곡이 한때 같이 울려야 하므로
        // 소스가 둘 필요하다. 믹서 그룹(BGM)·Loop는 인스펙터가 정본이고 코드는 누락만 알린다
        // (SoundManager.SetupPool의 그룹 검사와 같은 규칙, -91 한계 1).
        [SerializeField] private AudioSource sourceA;
        [SerializeField] private AudioSource sourceB;

        // layered 곡 하나당 하나씩 쓴다. 곡이 소스보다 많으면 Awake에서 에러 한 번 찍고
        // 남는 곡은 크로스페이드 갈래로 떨어뜨린다 — 조용해지는 것보다 마디가 밀리는 편이 낫다.
        [SerializeField] private AudioSource[] layerSources;

        // 게시자가 없는 씬(인트로·로비)에서 틀 곡. 아바타는 Intro·Lobby를 게시하지 않는다.
        [SerializeField] private BgmState defaultState = BgmState.Lobby;
        [SerializeField] private float crossfadeSeconds = 0.8f;

        // 곡이 다 올라왔을 때의 볼륨. 믹서 BGM 그룹은 사용자 설정 슬라이더(-390)가 쓰는 자리라
        // 곡 자체의 기본 크기는 여기서 정한다 — 믹서를 내려서 맞추면 슬라이더의 최대치가 같이
        // 내려가 사용자가 되올릴 수 없다. 발소리 클립 볼륨을 클립 쪽에서 맞추는 것과 같은 결.
        [SerializeField] private float maxVolume = 0.3f;

        [SerializeField] private BgmClip[] clips;

        private AudioSource active;        // sourceA/B 중 마지막으로 곡을 실은 쪽. 레이어로 넘어가도 지우지 않는다 —
                                           // 다음 크로스페이드가 반대쪽(이미 조용해진 쪽)을 고르게 하려고
        private bool ready;                // 배선 검증 통과 — 거짓이면 이 컴포넌트는 조용히 논다
        private bool started;              // Start를 지났는가 — 재활성 경로를 가르는 데 쓴다

        private BgmState requestedState;   // 마지막으로 요청받은 상태 — 같은 상태 재게시를 여기서 거른다
        private bool hasRequest;
        private BgmState playingState;     // 실제로 울리고 있는 곡의 상태. 요청과 갈릴 수 있다(클립 미배선)
        private bool hasPlaying;

        // 레이어 묶음. 세 배열은 같은 길이·같은 순서다 — Awake에서 한 번 배정하고 바뀌지 않는다.
        private AudioSource[] layerSlots = Array.Empty<AudioSource>();
        private AudioClip[] layerClips = Array.Empty<AudioClip>();
        private BgmState[] layerStates = Array.Empty<BgmState>();
        private bool layersRunning;        // 묶음이 지금 돌고 있는가 — 돌고 있으면 재생 위치를 건드리지 않는다

        // 페이드 계획. managed는 이 컴포넌트가 볼륨을 쥐는 소스 전부(sourceA·sourceB·레이어들)이고
        // 나머지 셋은 그와 같은 길이다. 매번 새로 잡으므로 할당이 없다.
        private AudioSource[] managed = Array.Empty<AudioSource>();
        private float[] fadeFrom = Array.Empty<float>();
        private float[] fadeTo = Array.Empty<float>();
        private bool[] stopAfter = Array.Empty<bool>();

        private Coroutine fade;
        private readonly HashSet<BgmState> warnedMissingClip = new();

        private void Awake()
        {
            if (sourceA == null || sourceB == null)
            {
                Debug.LogError("[BgmPlayer] Awake: sourceA/sourceB 미배선 — BGM 비활성", this);
                return;
            }
            if (ReferenceEquals(sourceA, sourceB))
            {
                Debug.LogError("[BgmPlayer] Awake: 두 소스가 같습니다 — 크로스페이드 불가, BGM 비활성", this);
                return;
            }

            Verify(sourceA);
            Verify(sourceB);

            // 0 이면 영영 무음이고 1 을 넘으면 AudioSource 가 어차피 깎는다 — 눈에 띄게 알린다
            if (maxVolume <= 0f || maxVolume > 1f)
                Debug.LogError($"[BgmPlayer] maxVolume {maxVolume} 은 0~1 밖입니다 — 클램프합니다", this);
            maxVolume = Mathf.Clamp01(maxVolume);

            BuildLayerGroup();
            BuildManaged();

            // 볼륨만은 코드가 정본 — 페이드가 쓰는 값이다. 시작은 전부 무음.
            for (int i = 0; i < managed.Length; i++) managed[i].volume = 0f;
            ready = true;
        }

        // layered 곡을 layerSources 에 하나씩 배정한다. 배정은 여기서 한 번만 하고 바뀌지 않는다 —
        // 재생 중에 배정이 흔들리면 「지금 어느 소스가 어느 곡인지」가 갈려 볼륨을 엉뚱한 데 건다.
        private void BuildLayerGroup()
        {
            var usable = new List<AudioSource>();
            if (layerSources != null)
            {
                for (int i = 0; i < layerSources.Length; i++)
                {
                    AudioSource s = layerSources[i];
                    if (s == null)
                    {
                        Debug.LogError($"[BgmPlayer] layerSources[{i}] 비어 있음 — 건너뜁니다", this);
                        continue;
                    }
                    if (ReferenceEquals(s, sourceA) || ReferenceEquals(s, sourceB) || usable.Contains(s))
                    {
                        Debug.LogError($"[BgmPlayer] layerSources[{i}]({s.name}) 가 다른 자리와 겹칩니다 — 건너뜁니다", this);
                        continue;
                    }
                    Verify(s);
                    usable.Add(s);
                }
            }

            var slots = new List<AudioSource>();
            var slotClips = new List<AudioClip>();
            var slotStates = new List<BgmState>();
            var overflow = new List<BgmState>();

            if (clips != null)
            {
                for (int i = 0; i < clips.Length; i++)
                {
                    if (!clips[i].layered || clips[i].clip == null) continue;   // 클립 없는 짝은 소스를 먹지 않는다
                    if (slotStates.Contains(clips[i].state)) continue;          // ClipOf 와 같게 — 먼저 배선된 짝이 이긴다

                    if (slots.Count >= usable.Count) { overflow.Add(clips[i].state); continue; }

                    slots.Add(usable[slots.Count]);
                    slotClips.Add(clips[i].clip);
                    slotStates.Add(clips[i].state);
                }
            }

            if (overflow.Count > 0)
                Debug.LogError($"[BgmPlayer] layered 곡이 layerSources({usable.Count}개)보다 많습니다 — " +
                               $"{string.Join(", ", overflow)} 는 크로스페이드로 재생합니다", this);

            layerSlots = slots.ToArray();
            layerClips = slotClips.ToArray();
            layerStates = slotStates.ToArray();
        }

        private void BuildManaged()
        {
            managed = new AudioSource[2 + layerSlots.Length];
            managed[0] = sourceA;
            managed[1] = sourceB;
            for (int i = 0; i < layerSlots.Length; i++) managed[2 + i] = layerSlots[i];

            fadeFrom = new float[managed.Length];
            fadeTo = new float[managed.Length];
            stopAfter = new bool[managed.Length];
        }

        private void OnEnable()
        {
            LocalBgm.Changed += OnBgmChanged;
            LocalBgm.Cleared += OnBgmCleared;

            // 첫 활성은 Start가 맡는다(아래). 다시 켜진 경우에는 Start가 오지 않으므로 여기서 복구한다 —
            // OnDisable이 소리를 끊어 놨기 때문에 그냥 두면 영영 조용하다.
            if (started) ApplyInitial();
        }

        private void OnDisable()
        {
            LocalBgm.Changed -= OnBgmChanged;
            LocalBgm.Cleared -= OnBgmCleared;
            if (!ready) return;

            // 비활성이면 코루틴이 멈춘다 — 그대로 두면 페이드 중이던 볼륨에 곡이 얼어붙은 채 계속 울린다.
            fade = null;
            active = null;
            hasRequest = false;
            hasPlaying = false;
            layersRunning = false;
            for (int i = 0; i < managed.Length; i++) Silence(managed[i]);
        }

        private void Start()
        {
            started = true;
            ApplyInitial();
        }

        private void ApplyInitial()
        {
            if (!ready) return;

            // 이미 게시자가 있으면 그 상태로 시작한다. 게시는 값이 바뀔 때만 오므로 다음 Changed를
            // 기다리면 경기 도중 켜진 경우 몇 분 동안 로비 곡이 흐른다.
            Apply(LocalBgm.TryGet(gameObject.scene.handle, out BgmState published) ? published : defaultState);
        }

        // Multi-Peer라 여러 피어의 게시가 같은 static 이벤트로 온다 — 자기 씬 것만 받는다.
        // 핸들을 캐시하지 않는 이유: Fusion이 세션 시작에 씬 오브젝트를 러너 씬으로 옮기므로
        // Awake 시점 핸들은 금방 낡는다(-390 실기: -6684 → -29130). 게시는 그 이동 뒤에만 오므로
        // 매번 지금 핸들을 읽으면 맞는다.
        private void OnBgmChanged(int sceneHandle, BgmState state)
        {
            if (!ready) return;
            if (sceneHandle != gameObject.scene.handle) return;
            Apply(state);
        }

        // 아바타가 사라졌다 — 관전 중에는 BGM이 없다(설계 확정).
        private void OnBgmCleared(int sceneHandle)
        {
            if (!ready) return;
            if (sceneHandle != gameObject.scene.handle) return;
            StopAll();
        }

        private void Apply(BgmState state)
        {
            if (hasRequest && requestedState == state) return;   // 같은 상태가 다시 옴 — 아무것도 하지 않는다
            requestedState = state;
            hasRequest = true;

            AudioClip clip = ClipOf(state);
            if (clip == null)
            {
                // 끊지 않는다 — 배선이 빠졌다고 정적이 되는 것보다 앞 곡이 이어지는 편이 낫다.
                // playingState를 갱신하지 않으므로 이전 상태로 돌아오면 그 곡이 그대로 이어진다.
                if (warnedMissingClip.Add(state))
                    Debug.LogWarning($"[BgmPlayer] {state} 클립 미배선 — 현재 곡을 유지합니다", this);
                return;
            }

            if (hasPlaying && playingState == state) return;   // 클립 없는 상태를 지나 되돌아온 경우

            playingState = state;
            hasPlaying = true;

            if (TryGetLayer(state, out AudioSource layer)) PlayLayered(layer);
            else PlayCrossfaded(clip);
        }

        // 레이어 갈래. 묶음이 이미 돌고 있으면 <b>재생 위치를 건드리지 않고 볼륨만 교차한다</b> —
        // 이것이 이 기능의 핵심이다. 묶음 밖에서 들어온 경우에만 0초부터 다시 시작한다
        // (탈출→침입 전이는 없으므로 되돌아오며 위치가 튈 일이 없다).
        private void PlayLayered(AudioSource target)
        {
            if (!layersRunning) StartLayerGroup();
            layersRunning = true;

            PlanFromNow();
            for (int i = 0; i < layerSlots.Length; i++)
                Want(layerSlots[i], ReferenceEquals(layerSlots[i], target) ? maxVolume : 0f);
            // sourceA/B는 계획에 넣지 않았다 — 울리던 곡이 있으면 같이 페이드아웃되고 멈춘다
            BeginFade();
        }

        // 동시 시작이 생명이다 — 한 프레임만 어긋나도 마디가 밀린다. 그래서 클립·볼륨·위치를 먼저
        // 다 맞춰 두고 Play()만 연달아 부른다(사이에 다른 일을 끼우지 않는다). 그래도 드리프트가
        // 들리면 PlayScheduled로 같은 dspTime을 찍는 것이 다음 수단이다.
        private void StartLayerGroup()
        {
            for (int i = 0; i < layerSlots.Length; i++)
            {
                layerSlots[i].clip = layerClips[i];
                layerSlots[i].volume = 0f;
                layerSlots[i].time = 0f;   // 다시 들어오면 0초부터
            }
            for (int i = 0; i < layerSlots.Length; i++)
                layerSlots[i].Play();
        }

        // 크로스페이드 갈래. 레이어 묶음에서 나오는 길이기도 하다 — 계획에 넣지 않은 레이어 소스들이
        // 같이 페이드아웃·정지한다.
        private void PlayCrossfaded(AudioClip clip)
        {
            layersRunning = false;

            AudioSource incoming = ReferenceEquals(active, sourceA) ? sourceB : sourceA;
            incoming.clip = clip;
            incoming.volume = 0f;
            incoming.Play();
            active = incoming;

            PlanFromNow();
            Want(incoming, maxVolume);
            BeginFade();
        }

        private void StopAll()
        {
            hasRequest = false;
            hasPlaying = false;
            layersRunning = false;

            PlanFromNow();   // 아무것도 Want하지 않는다 = 전부 0으로 내리고 멈춘다
            BeginFade();
        }

        // 계획을 <b>지금 볼륨</b>에서 새로 잡는다. 앞 페이드가 중간에 끊겼으면 양쪽 다 어중간한
        // 볼륨이라, 0과 maxVolume에서 출발한다고 가정하면 그 순간 튄다.
        // 기본값은 「0으로 내리고 멈춘다」 — 살릴 소스만 Want로 지정한다.
        private void PlanFromNow()
        {
            for (int i = 0; i < managed.Length; i++)
            {
                fadeFrom[i] = managed[i].volume;
                fadeTo[i] = 0f;
                stopAfter[i] = true;
            }
        }

        // 이 소스는 살린다. volume 0으로 Want하는 것은 「들리지 않지만 계속 돌려라」는 뜻이다 —
        // 레이어 묶음의 대기 곡이 바로 그것이고, 멈추면 마디가 어긋난다.
        private void Want(AudioSource source, float volume)
        {
            for (int i = 0; i < managed.Length; i++)
            {
                if (!ReferenceEquals(managed[i], source)) continue;
                fadeTo[i] = volume;
                stopAfter[i] = false;
                return;
            }
        }

        private void BeginFade()
        {
            if (fade != null) StopCoroutine(fade);
            fade = StartCoroutine(FadeRoutine());
        }

        private IEnumerator FadeRoutine()
        {
            float seconds = Mathf.Max(0f, crossfadeSeconds);

            // unscaled — 일시정지(timeScale 0)로 음악이 얼어붙으면 안 된다
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.Clamp01(t / seconds);
                for (int i = 0; i < managed.Length; i++)
                    managed[i].volume = Mathf.Lerp(fadeFrom[i], fadeTo[i], k);
                yield return null;
            }

            for (int i = 0; i < managed.Length; i++)
            {
                managed[i].volume = fadeTo[i];
                if (stopAfter[i]) Silence(managed[i]);
            }
            fade = null;
        }

        private bool TryGetLayer(BgmState state, out AudioSource source)
        {
            for (int i = 0; i < layerStates.Length; i++)
            {
                if (layerStates[i] != state) continue;
                source = layerSlots[i];
                return true;
            }
            source = null;
            return false;
        }

        private AudioClip ClipOf(BgmState state)
        {
            if (clips == null) return null;
            for (int i = 0; i < clips.Length; i++)
                if (clips[i].state == state) return clips[i].clip;   // 같은 상태가 둘이면 먼저 배선된 짝이 이긴다
            return null;
        }

        private static void Silence(AudioSource source)
        {
            if (source == null) return;
            source.volume = 0f;
            source.Stop();
            source.clip = null;
        }

        // 그룹·Loop·PlayOnAwake는 인스펙터가 정본이라 덮어쓰지 않는다 — 배선 누락은 시끄럽게 드러낸다
        private void Verify(AudioSource source)
        {
            if (source.outputAudioMixerGroup == null)
                Debug.LogError($"[BgmPlayer] {source.name}: 믹서 그룹 없음 — BGM 볼륨 슬라이더가 먹지 않는다", this);
            if (!source.loop)
                Debug.LogError($"[BgmPlayer] {source.name}: Loop 꺼짐 — 곡이 한 번 돌고 멈춘다", this);
            if (source.playOnAwake)
                Debug.LogWarning($"[BgmPlayer] {source.name}: Play On Awake 켜짐 — 첫 프레임에 배선된 클립이 새어 나온다", this);
        }
    }
}
