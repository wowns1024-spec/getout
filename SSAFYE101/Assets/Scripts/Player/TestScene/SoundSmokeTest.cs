// S15P21E101-91 검증용 임시 스크립트 — 검증 후 삭제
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
    }
}