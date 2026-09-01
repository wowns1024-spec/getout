
using System;
using UnityEngine;

namespace GetOut.Sound
{
    // MonoBehaviour — NetworkBehaviour 아님 (설계 결정: Fusion 무참조)
    // static 멤버 금지 (설계 결정: Multi-Peer 피어당 1개)
    public class SoundManager : MonoBehaviour
    {
        // 2D 재생용 AudioSource 필드
        //         [SerializeField] private AudioSource sfx2DSource;
        //         씬에서 SoundManager와 같은 오브젝트에 AudioSource를 붙여 연결
        [SerializeField] private AudioSource sfx2DSource;
        // Play2D — UI음, 로컬 전용음 (내 숨소리 등)
        //         public void Play2D(AudioClip clip)
        //         sfx2DSource.PlayOneShot(clip) 사용
        //         힌트: Play()가 아니라 PlayOneShot()인 이유 — 아래 예측 질문
        public void Play2D(AudioClip clip)
        {
            if (clip == null)
            {
                Debug.LogWarning("[SoundManager] Play2D: clip이 null입니다");
                return;
            }
            sfx2DSource.PlayOneShot(clip);
        }
        //Play3D — 월드 위치음 (발소리, 함정 비명 등)
        //         public void Play3D(AudioClip clip, Vector3 position)
        //         1차 구현: AudioSource.PlayClipAtPoint(clip, position)
        //         (Unity 내장 static 유틸 — 임시 AudioSource를 그 위치에 만들어
        //          재생 후 자동 파괴. 풀링 결정 전까지의 최소 구현)
        public void Play3D(AudioClip clip, Vector3 position)
        {
            if (clip == null)
            {
                Debug.LogWarning("[SoundManager] Play2D: clip이 null입니다");
                return;
            }
            AudioSource.PlayClipAtPoint(clip, position);
        }

        
    }
}