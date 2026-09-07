using UnityEngine;

namespace GetOut.Sound
{
    // MonoBehaviour — NetworkBehaviour 아님 (설계 결정: Fusion 무참조)
    // static 멤버 금지 (설계 결정: Multi-Peer 피어당 1개)
    public class SoundManager : MonoBehaviour
    {
       
        [SerializeField] private AudioSource sfx2DSource;
        
        public void Play2D(AudioClip clip)
        {
            if (sfx2DSource == null)
            {
                Debug.LogWarning("[SoundManager] Play2D: sfx2DSource null입니다");
                return;
            }
            if (clip == null)
            {
                Debug.LogWarning("[SoundManager] Play2D: clip이 null입니다");
                return;
            }
            sfx2DSource.PlayOneShot(clip);
        }
        // Play3D — 월드 위치음 (발소리, 함정 비명 등)
        //
        // 1차 구현: AudioSource.PlayClipAtPoint — 임시 AudioSource를 만들어
        // 재생 후 자동 파괴하는 Unity 유틸. 알려진 한계 세 가지:
        //   1. 오디오 믹서를 타지 않는다 — 임시 소스의 outputAudioMixerGroup이
        //      기본값(빈 값)이라 SFX/Master 볼륨을 내려도 이 소리는 그대로 난다
        //   2. 호출마다 GameObject 생성/파괴 — 연타 시 프레임 저하
        //   3. Multi-Peer에서 임시 오브젝트가 "활성 씬"에 생성 — 타 피어 씬에
        //      태어날 수 있어 피어 격리가 보장되지 않는다
        // 셋 다 AudioSource 풀링 전환으로 해결 예정 (S15P21E101-91 댓글 참조)
        public void Play3D(AudioClip clip, Vector3 position)
        {
            if (clip == null)
            {
                Debug.LogWarning("[SoundManager] Play3D: clip이 null입니다");
                return;
            }
            AudioSource.PlayClipAtPoint(clip, position);
        }

        
    }
}