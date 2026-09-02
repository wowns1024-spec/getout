// HealthSmokeTest.cs — Assets/Scripts/Player/TestScene/
// S15P21E101-92 검증용 테스트 씬 상주 도구 — H키: 자해 30 / J키: 수면 3초 / K키: 둔화 0.5×5초
using GetOut.Core;
using GetOut.Player;
using UnityEngine;
using UnityEngine.InputSystem;

public class HealthSmokeTest : MonoBehaviour
{
    private PlayerHealthController target;

    private void Update()
    {
        if (target == null)
        {
            // 스폰된 내 아바타를 찾아 구독 (단일 피어 테스트 한정 — SoundSmokeTest와 같은 유보)
            target = FindObjectOfType<PlayerHealthController>();
            if (target != null)
            {
                target.OnDamaged += (prev, curr) => Debug.Log($"[HP] OnDamaged {prev} → {curr}");
                target.OnIncapacitated += kind => Debug.Log($"[HP] OnIncapacitated: {kind}");
                target.OnRecovered += kind => Debug.Log($"[HP] OnRecovered from: {kind}");
            }
            return;
        }

        if (Keyboard.current.hKey.wasPressedThisFrame)
            target.ApplyDamage(new DamageRequest(30f, transform.position, DamageSourceKind.Trap, 0f));
        if (Keyboard.current.jKey.wasPressedThisFrame)
            target.ApplyIncapacitation(IncapacitationKind.Asleep, 3f, DamageSourceKind.Trap);
        if (Keyboard.current.kKey.wasPressedThisFrame)
            target.ApplyMoveSpeedModifier(0.5f, 5f);
    }
}