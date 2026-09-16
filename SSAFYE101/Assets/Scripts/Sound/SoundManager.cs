using UnityEngine;


namespace GetOut.Sound
{
    // MonoBehaviour — NetworkBehaviour 아님 (Fusion 무참조 원칙, -91)
    // static 금지 (Multi-Peer 피어당 1개)
    public class SoundManager : MonoBehaviour
    {
        [SerializeField] private AudioSource sfx2DSource;

        // 3D 풀 (-389). 감쇠값은 코드가 모른다 — 템플릿 프리팹의 인스펙터가 정본
        [SerializeField] private AudioSource sfx3DTemplate;
        [SerializeField] private int poolSize = 16;   // 5인×발소리 2 + 타격·함정·문 동시 5 ≈ 15

        private AudioSource[] pool;
        private float[] startedAt;   // 풀 고갈 시 가장 오래된 것을 뺏기 위한 시작 시각

        private void Awake()
        {
            // 길이 0 배열은 null이 아니라 Play3D의 pool == null 검사를 통과하고, AcquireIndex 2차 루프에서 pool[0]으로 터진다 (J1 리뷰 ②)
            if (poolSize <= 0)
            {
                Debug.LogError($"[SoundManager] Awake: poolSize가 0 이하입니다({poolSize}) — 3D 풀 비활성");
                return;
            }
            if (sfx3DTemplate == null)
            {
                Debug.LogError("[SoundManager] Awake: sfx3DTemplate이 없습니다 — 3D 풀 비활성, Play2D만 동작");
                return;
            }
            pool = new AudioSource[poolSize];
            startedAt = new float[poolSize];
            for (int i = 0; i < poolSize; i++)
            {
                pool[i] = Instantiate(sfx3DTemplate, transform);
                // outputAudioMixerGroup·playOnAwake 덮어쓰기 삭제 — 프리팹 값을 믿는다.
                // 대신 프리팹에서 그룹이 빠졌는지만 확인한다 (믹서 우회가 조용히 되살아나는 것을 막는다, -91 한계 1)
                if (i == 0 && pool[i].outputAudioMixerGroup == null)
                {
                    Debug.LogError("[SoundManager] Awake: 템플릿에 믹서 그룹 없음 — SFX 볼륨이 먹지 않는다");
                }
                pool[i].name = $"Sfx3D_{i}";
            }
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
    }
}