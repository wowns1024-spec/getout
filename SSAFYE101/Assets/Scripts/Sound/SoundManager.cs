using UnityEngine;
using UnityEngine.Audio;

namespace GetOut.Sound
{
    // MonoBehaviour — NetworkBehaviour 아님 (Fusion 무참조 원칙, -91)
    // static 금지 (Multi-Peer 피어당 1개)
    public class SoundManager : MonoBehaviour
    {
        [SerializeField] private AudioSource sfx2DSource;

        // 3D 풀 (-389). 감쇠값은 코드가 모른다 — 템플릿 프리팹의 인스펙터가 정본
        [SerializeField] private AudioSource sfx3DTemplate;
        [SerializeField] private AudioMixerGroup sfxGroup;
        [SerializeField] private int poolSize = 16;   // 5인×발소리 2 + 타격·함정·문 동시 5 ≈ 15

        private AudioSource[] pool;
        private float[] startedAt;   // 풀 고갈 시 가장 오래된 것을 뺏기 위한 시작 시각

        private void Awake()
        {
            if (sfx3DTemplate == null)
            {
                Debug.LogError("[SoundManager] Awake: sfx3DTemplate이 없습니다 — 3D 풀 비활성, Play2D만 동작");
                return;
            }
            pool = new AudioSource[poolSize];
            startedAt = new float[poolSize];
            for(int i = 0; i < poolSize; i++)
            {
                pool[i]= Instantiate(sfx3DTemplate, transform);
                pool[i].outputAudioMixerGroup = sfxGroup; // 이 한 줄이 -91 한계 1(믹서 우회)을 푼다
                pool[i].playOnAwake = false;
                pool[i].name = $"Sfx3D_{i}";
            }
            
        }

        public void Play2D(AudioClip clip)
        {
            if (sfx2DSource == null)
            {
                Debug.LogWarning("[SoundManager] Play2D: sfx2DSource 가null입니다");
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
        // 활성 씬에 생겨 Multi-Peer 피어 격리 불가. 풀은 Awake에서 SoundManager 자식으로 만들고 SFX 그룹을 꽂아둔다.
        // 풀이 없을 때 PlayClipAtPoint로 되돌아가지 않는다 — 소리는 나지만 위 세 문제가 조용히 되살아난다.
        // 배선 누락은 경고로 시끄럽게 드러내는 쪽이 낫다.
        public void Play3D(AudioClip clip, Vector3 position)
        {
            if (clip == null)
            {
                Debug.LogError("[SoundManager] Play3D: clip 이 없습니다");
                return;
            }
            if (pool == null)
            {
                Debug.LogError("[SoundManager] Play3D: 풀이 없습니다(템플릿 미배선).");
                return;
            }
            int i = AcquireIndex();          // 칸 번호를 받는다 — 지금 코드는 호출만 하고 결과를 버리고 있어요
            pool[i].transform.position = position;
            pool[i].clip = clip;
            pool[i].Play();
            startedAt[i] = Time.time;
        }

        private int AcquireIndex()
        {
            // 1차: 놀고 있는 칸 찾기
            for (int i = 0; i < pool.Length; i++)
                if (!pool[i].isPlaying) return i;      // ← 찾았으면 그 칸 번호

            // 2차: 다 바쁘면 가장 오래된 칸 — "가장 작은 값 찾기"는 -407의 strongest와 같은 관용구
            int oldest = 0;
            for (int i = 1; i < pool.Length; i++)
                if (startedAt[i] < startedAt[oldest]) oldest = i;
            pool[oldest].Stop();
            return oldest;
        }
    }
}