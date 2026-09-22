using GetOut.Core;
using UnityEngine;
using UnityEngine.Audio;          // AudioMixer 다시 필요


namespace GetOut.Sound
{
    // MonoBehaviour — NetworkBehaviour 아님 (Fusion 무참조 원칙, -91)
    // static 금지 (Multi-Peer 피어당 1개)
    public class SoundManager : MonoBehaviour, IVolumeControl, ISfxPlayer
    {
        [SerializeField] private AudioSource sfx2DSource;

        // 3D 풀 (-389). 감쇠값은 코드가 모른다 — 템플릿 프리팹의 인스펙터가 정본
        [SerializeField] private AudioSource sfx3DTemplate;
        // 5인×발소리 2 + 타격 5 + 스윙·기절(-496) 5 ≈ 20, 여유 포함 24.
        // 함정·문은 아직 이 풀을 쓰지 않는다 — 배선 전이다(J3 배선표 2026-09-21).
        [SerializeField] private int poolSize = 24;

        private AudioSource[] pool;
        private float[] startedAt;   // 풀 고갈 시 가장 오래된 것을 뺏기 위한 시작 시각

        // 볼륨 API (-390). 믹서에 노출한 파라미터 이름은 여기 한 곳 — Awake에서 존재를 확인한다
        [SerializeField] private AudioMixer mixer;
        private const string MasterParam = "MasterVolume";
        private const string SfxParam = "SfxVolume";
        private const string BgmParam = "BgmVolume";
        private int publishedSceneHandle;   // 마지막으로 게시한 씬. 0 = 미게시
        private int publishedSfxSceneHandle;   // SFX 통로는 따로 — 볼륨 API가 죽어도 발소리는 살아야 한다 (-477)
        private bool volumeApiReady;        // mixer·파라미터 검증 통과 여부


        private void Awake()
        {
            SetupPool();        // 둘은 무관 — 풀이 실패해도 볼륨 API는 살아야 하고, 반대도 같다
            SetupVolumeApi();
        }
        private void SetupPool()
        {
            // 길이 0 배열은 null이 아니라 Play3D의 pool == null 검사를 통과하고, AcquireIndex 2차 루프에서 pool[0]으로 터진다 (J1 리뷰 ②)
            if (poolSize <= 0)
            {
                Debug.LogError($"[SoundManager] SetupPool: poolSize가 0 이하입니다({poolSize}) — 3D 풀 비활성");
                return;
            }
            if (sfx3DTemplate == null)
            {
                Debug.LogError("[SoundManager] SetupPool: sfx3DTemplate이 없습니다 — 3D 풀 비활성, Play2D만 동작");
                return;
            }
            pool = new AudioSource[poolSize];
            startedAt = new float[poolSize];
            for (int i = 0; i < poolSize; i++)
            {
                // 부모 = this → 피어 씬 안 (-91 한계 3). 그룹·PlayOnAwake·감쇠는 템플릿 프리팹이 정본 — 덮어쓰지 않고 그룹 누락만 확인 (-91 한계 1)
                pool[i] = Instantiate(sfx3DTemplate, transform);
                if (i == 0 && pool[i].outputAudioMixerGroup == null)
                    Debug.LogError("[SoundManager] SetupPool: 템플릿에 믹서 그룹 없음 — SFX 볼륨이 먹지 않는다");
                pool[i].name = $"Sfx3D_{i}";
            }
            EnsureSfxPublished();   // 풀이 선 순간 게시 — Awake 시점 핸들로 먼저, 러너 씬으로 옮겨지면 Update가 옮겨 게시한다
        }
        // 볼륨 API 등록 (-390). 믹서와 노출 파라미터 셋을 먼저 확인하고, 다 있을 때만 게시한다.
        // SetFloat은 이름이 틀려도 조용히 false만 돌려주므로 여기서 잡지 않으면 슬라이더가 소리 없이 헛돈다(-389 그룹 검사와 같은 이유).
        private void SetupVolumeApi()
        {
            if (mixer == null)
            {
                Debug.LogError("[SoundManager] Awake: mixer 미배선 — 볼륨 API 비활성");
                return;
            }

            bool ok = true;
            foreach (var name in new[] { MasterParam, SfxParam, BgmParam })
            {
                if (!mixer.GetFloat(name, out _))
                {
                    Debug.LogError($"[SoundManager] Awake: 믹서에 노출 파라미터 '{name}' 없음 — 믹서 창 Exposed Parameters 확인");
                    ok = false;
                }
            }
            if (!ok) return;

            volumeApiReady = true;
            EnsurePublished();   // Awake 시점 핸들로 먼저 게시 — 러너 씬으로 옮겨지면 Update가 옮겨 게시한다

        }
        // Multi-Peer: Fusion이 세션 시작 시 씬 오브젝트를 러너 씬으로 옮긴다 — Awake보다 뒤.
        // Awake 시점 핸들로 게시하면 UI가 러너 씬 핸들로 조회할 때 못 찾는다(-390 실기: -6684 → -29130).
        // 그래서 "지금 씬 ≠ 게시한 씬"일 때마다 옮겨 게시한다. 정수 비교 하나라 매 프레임 비용은 무시.
        private void EnsurePublished()
        {
            if (!volumeApiReady) return;
            int now = gameObject.scene.handle;
            if (now == publishedSceneHandle) return;
            if (publishedSceneHandle != 0)
                LocalSoundControl.Clear(publishedSceneHandle, this);
            LocalSoundControl.Publish(now, this);
            publishedSceneHandle = now;
        }
        // SFX 게시 (-477). EnsurePublished와 같은 "지금 씬 ≠ 게시한 씬" 패턴이지만 핸들도 가드도 따로 둔다.
        // 볼륨 API와 분리한다 — 믹서 파라미터 이름이 틀리면 volumeApiReady가 거짓인데,
        // 그것 때문에 발소리까지 죽을 이유가 없다.
        // 가드가 pool인 이유: Play3D가 풀 없이는 경고만 찍고 돌아간다 — 못 낼 소리를 낼 수 있다고 게시하지 않는다.
        private void EnsureSfxPublished()
        {
            if (pool == null) return;
            int now = gameObject.scene.handle;
            if (now == publishedSfxSceneHandle) return;
            if (publishedSfxSceneHandle != 0)
                LocalSfx.Clear(publishedSfxSceneHandle, this);
            LocalSfx.Publish(now, this);
            publishedSfxSceneHandle = now;
        }
        private void Update()
        {
            EnsurePublished();
            EnsureSfxPublished();
        }
        public void Play2D(AudioClip clip)
        {
            if (sfx2DSource == null)
            {
                Debug.LogWarning("[SoundManager] Play2D: sfx2DSource가 null입니다");
                return;
            }
            if (clip == null)
            {
                Debug.LogWarning("[SoundManager] Play2D: clip이 없습니다");
                return;
            }
            sfx2DSource.PlayOneShot(clip);
        }

        // 3D 원샷 — 풀에서 스피커를 하나 꺼내 위치에 놓고 튼다 (-389).
        // PlayClipAtPoint를 버린 이유(-91 한계 3건): 임시 소스가 믹서 그룹 없이 Master 직행 / 호출마다 생성·파괴 /
        // 활성 씬에 생겨 Multi-Peer 피어 격리 불가. 풀은 Awake에서 SoundManager 자식으로 만들고 그룹·감쇠는 템플릿 프리팹에 배선돼 있다
        // 풀이 없을 때 PlayClipAtPoint로 되돌아가지 않는다 — 소리는 나지만 위 세 문제가 조용히 되살아난다.
        // 배선 누락은 경고로 시끄럽게 드러내는 쪽이 낫다.
        public void Play3D(AudioClip clip, Vector3 position)
        {
            if (clip == null)
            {
                Debug.LogWarning("[SoundManager] Play3D: clip이 없습니다");
                return;
            }
            if (pool == null)
            {
                Debug.LogError("[SoundManager] Play3D: 풀이 없습니다(템플릿 미배선).");
                return;
            }
            int i = AcquireIndex();    // 빈 칸, 없으면 가장 오래된 칸
            pool[i].transform.position = position;
            pool[i].clip = clip;
            pool[i].Play();
            startedAt[i] = Time.time;
        }

        private int AcquireIndex()
        {
            // 1차: 놀고 있는 칸 찾기
            for (int i = 0; i < pool.Length; i++)
                if (!pool[i].isPlaying) return i;

            // 2차: 다 바쁘면 가장 오래된 칸을 끊고 재사용 — 풀 고갈 정책
            int oldest = 0;
            for (int i = 1; i < pool.Length; i++)
                if (startedAt[i] < startedAt[oldest]) oldest = i;
            pool[oldest].Stop();
            return oldest;
        }
        private void OnDestroy()
        {
            if (publishedSceneHandle != 0)
                LocalSoundControl.Clear(publishedSceneHandle, this);   // 본인 등록만 지움 — ReferenceEquals 가드는 등록소 쪽
            if (publishedSfxSceneHandle != 0)
                LocalSfx.Clear(publishedSfxSceneHandle, this);
        }
        // IVolumeControl
        public bool TrySetVolume(VolumeChannel channel, float value01, out float applied)
        {
            var param = ParamOf(channel);
            if (param == null) {
                Debug.LogError($"[SoundManager] 매핑 없는 채널 {channel}");
                applied = 0f;
                return false; 
            }
            applied = float.IsFinite(value01) ? Mathf.Clamp01(value01) : 0f;
            if (mixer == null) return false;
            return mixer.SetFloat(param, VolumeMapping.ToDecibel(applied));
        }

        public bool TryGetVolume(VolumeChannel channel, out float value01)
        {
            value01 = 0f;
            var param = ParamOf(channel);
            if (param == null)
            {
                Debug.LogError($"[SoundManager] 매핑 없는 채널 {channel}");
 
                return false;
            }
            if (mixer == null || !mixer.GetFloat(param, out float db)) 
                return false;
            value01 = VolumeMapping.ToNormalized(db);
            return true;
        }

        private static string ParamOf(VolumeChannel channel) => channel switch
        {
            VolumeChannel.Master => MasterParam,
            VolumeChannel.Sfx => SfxParam,
            VolumeChannel.Bgm => BgmParam,
            _ => null,   // enum이 늘었는데 여기 안 고친 실수 — 호출부가 LogError 후 false
        };
    }
}