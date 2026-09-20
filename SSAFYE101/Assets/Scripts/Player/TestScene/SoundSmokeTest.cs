// S15P21E101-91 검증용 임시 스크립트 — 검증 후 삭제
using GetOut.Core;
using GetOut.Sound;
using UnityEngine;
using UnityEngine.InputSystem;

public class SoundSmokeTest : MonoBehaviour
{
    [SerializeField] private SoundManager soundManager;
    [SerializeField] private AudioClip testClip;

    private void Update()
    {
        if (Keyboard.current.tKey.wasPressedThisFrame)
        {
            soundManager.Play2D(testClip);
            soundManager.Play3D(testClip, transform.position + Vector3.forward * 5f);
        }
        if (Keyboard.current.yKey.wasPressedThisFrame)
        {
            
            if (!LocalSoundControl.TryGet(gameObject.scene.handle, out var vc))
            {
                Debug.LogWarning("[SoundSmokeTest] LocalSoundControl에 등록된 컨트롤 없음 — SoundManager Awake에서 Publish 안 됨?");
                return;
            }
            bool ok = vc.TrySetVolume(VolumeChannel.Master, 0.1f, out var applied);

            vc.TryGetVolume(VolumeChannel.Master, out var readBack);
            Debug.Log($"[SoundSmokeTest] TrySetVolume={ok}, applied={applied}, readBack={readBack}");
        }
    }
}