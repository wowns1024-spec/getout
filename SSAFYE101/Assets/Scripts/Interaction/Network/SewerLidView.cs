using Fusion;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 하수구 뚜껑 표시 — 평소엔 덮여 있고, 누군가 홀드하는 동안 진행도만큼 경첩 축으로 젖혀져
    // 안의 검은 구멍이 드러난다. 손을 떼거나 취소되면 도로 덮이고, 끝까지 열렸다면(탈출 확정
    // 직전) 잠시 열린 채 두었다가 닫는다 — 내려간 도둑이 사라진 뒤 뚜껑이 닫히는 순서가 자연스럽다.
    //
    // 판정은 NetworkHoldAuthority가 하고 이 클래스는 복제된 Holder·경과 시간·IsUsed만 읽는다.
    // 사용된 하수구는 닫힌 외형으로 남고(GAME_RULES 185행) 충돌을 없앤다 — 전 피어에서 콜라이더를 끈다.
    [RequireComponent(typeof(NetworkHoldAuthority))]
    public sealed class SewerLidView : NetworkBehaviour
    {
        // 경첩 축 — 테두리 가장자리에 놓인 빈 오브젝트, 뚜껑이 그 아래에 있다. 비워두면 이름으로 찾는다.
        [SerializeField] private Transform _lidPivot;
        // 완전히 열렸을 때 각도(도). 양수가 뚜껑의 먼 끝이 위로 들리는 방향(경첩 x축 회전).
        [SerializeField] private float _openAngleDegrees = 100f;
        [SerializeField] private float _closeSeconds = 0.8f;
        [SerializeField] private float _stayOpenAfterUseSeconds = 1.5f;

        private const string LidPivotName = "LidPivot";
        private const float NearlyOpen01 = 0.8f;

        private NetworkHoldAuthority _hold;
        private Quaternion _closedLocalRotation;
        private float _open01;
        private float _stayOpenUntil = -1f;
        private bool _collidersOff;

        public override void Spawned()
        {
            _hold = GetComponent<NetworkHoldAuthority>();
            if (_lidPivot == null)
            {
                _lidPivot = FindLidPivot(transform);
            }
            if (_lidPivot != null)
            {
                _closedLocalRotation = _lidPivot.localRotation;
            }
        }

        public override void Render()
        {
            if (_lidPivot == null)
            {
                return;
            }
            if (_hold.IsUsed)
            {
                if (!_collidersOff)
                {
                    foreach (Collider collider in GetComponentsInChildren<Collider>(includeInactive: true))
                    {
                        collider.enabled = false;
                    }
                    _collidersOff = true;
                }
                // 열려 있던 뚜껑은 잠시 뒤 닫히고 다시는 열리지 않는다.
                if (Time.time >= _stayOpenUntil)
                {
                    _open01 = Mathf.MoveTowards(_open01, 0f, _closeSeconds > 0f ? Time.deltaTime / _closeSeconds : 1f);
                    _lidPivot.localRotation = _closedLocalRotation * Quaternion.Euler(_openAngleDegrees * Mathf.SmoothStep(0f, 1f, _open01), 0f, 0f);
                    return;
                }
            }
            float target;
            if (_hold.HasHolder)
            {
                float required = _hold.RequiredSeconds;
                target = required > 0f ? Mathf.Clamp01(_hold.ReplicatedElapsedSeconds / required) : 1f;
                if (target >= NearlyOpen01)
                {
                    _stayOpenUntil = Time.time + _stayOpenAfterUseSeconds;
                }
                // 홀드 중엔 진행도를 그대로 따른다 — 손을 떼면 아래 갈래로 넘어가 천천히 닫힌다.
                _open01 = Mathf.Max(_open01, target);
            }
            else
            {
                target = Time.time < _stayOpenUntil ? 1f : 0f;
                float step = _closeSeconds > 0f ? Time.deltaTime / _closeSeconds : 1f;
                _open01 = Mathf.MoveTowards(_open01, target, step);
            }
            float eased = Mathf.SmoothStep(0f, 1f, _open01);
            _lidPivot.localRotation = _closedLocalRotation * Quaternion.Euler(_openAngleDegrees * eased, 0f, 0f);
        }

        private static Transform FindLidPivot(Transform root)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(includeInactive: true))
            {
                if (child.name == LidPivotName)
                {
                    return child;
                }
            }
            return null;
        }
    }
}
