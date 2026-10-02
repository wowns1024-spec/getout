#if UNITY_EDITOR || DEVELOPMENT_BUILD
// HealthSmokeTest.cs — Assets/Scripts/Player/TestScene/
// S15P21E101-92 검증용 — H: 자해 30 / J: 수면 3초 / K: 둔화 0.5×5초 / L: 조회 계약 로그
using GetOut.Core;
using GetOut.Player;
using UnityEngine;
using UnityEngine.InputSystem;

public class HealthSmokeTest : MonoBehaviour
{
    private PlayerHealthController target;
    private IIncapacitationQuery query;   // J3 소비 경로 재현 — 같은 객체의 인터페이스 시점

    private void Update()
    {
        if (target == null)
        {
            target = FindObjectOfType<PlayerHealthController>();
            if (target != null)
            {
                target.OnDamaged += (prev, curr) => Debug.Log($"[HP] OnDamaged {prev} → {curr}");
                target.OnIncapacitated += kind => Debug.Log($"[HP] OnIncapacitated: {kind}");
                target.OnRecovered += kind => Debug.Log($"[HP] OnRecovered from: {kind}");

                query = target as IIncapacitationQuery;   // 획득 직후 — 획득과 캐스팅을 한 곳에
            }
            return;
        }

        if (Keyboard.current.hKey.wasPressedThisFrame)
            target.ApplyDamage(new DamageRequest(30f, transform.position, DamageSourceKind.Trap, 0f));
        if (Keyboard.current.jKey.wasPressedThisFrame)
            target.ApplyIncapacitation(IncapacitationKind.Asleep, 3f, DamageSourceKind.Trap);
        if (Keyboard.current.kKey.wasPressedThisFrame)
            target.ApplyMoveSpeedModifier(0.5f, 5f);
        if (Keyboard.current.lKey.wasPressedThisFrame)   // 키 감지는 Update — H/J/K와 같은 열
            LogQueryResult();
        if (Keyboard.current.nKey.wasPressedThisFrame)
            target.ApplyDamage(new DamageRequest(0f,
                target.transform.position + new Vector3(1f, 0f, 0f),   // 내 동쪽 1m에서 폭발
                DamageSourceKind.Trap, 5f));
        if (Keyboard.current.mKey.wasPressedThisFrame)
            target.ApplyDamage(new DamageRequest(30f,
                target.transform.position + new Vector3(1f, 0f, 0f),   // 동쪽 1m에서
                DamageSourceKind.Trap, 5f));                            // 피해 30 + 넉백 5
                                                                        // 데미지 0, 넉백만
        if (Keyboard.current.bKey.wasPressedThisFrame)
            target.ApplyIncapacitation(IncapacitationKind.Disabled, 3f, DamageSourceKind.Trap); // b:테이저 3초
    }

    private void LogQueryResult()   // 행동만 — 언제 불릴지는 모름
    {
        if (query == null)
        {
            Debug.LogWarning("[Query] IIncapacitationQuery 캐스팅 실패 또는 컨트롤러 미획득");
            return;
        }

        bool incapOk = query.TryGetIncapacitation(out IncapacitationKind kind);
        bool koOk = query.TryGetKnockoutRemaining(out float remaining);

        Debug.Log($"[Query] Incap: {incapOk} / kind={kind} | Knockout: {koOk} / remaining={remaining:F2}");
        Debug.Log($"[Query] SpeedMultiplier: {target.CurrentSpeedMultiplier:F2}");
    }
}
#endif