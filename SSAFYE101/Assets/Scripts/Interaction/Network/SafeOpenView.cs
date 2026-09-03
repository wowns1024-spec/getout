using Fusion;
using GetOut.Interaction;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 금고 문 표시 — 복제된 단계(Stage)가 개방이면 문을 힌지 축으로 젖힌다.
    //
    // 판정은 NetworkSafeAuthority가 하고 이 클래스는 읽기만 한다. "금고가 한 번 열리면
    // 다시 잠기지 않으며"라 닫히는 방향은 없고, 늦게 합류한 피어도 Render 첫 프레임에
    // 열린 자세로 수렴한다(진행도 0→1을 프레임 시간으로 밀어 올리는 방식이라 시작 자세와
    // 무관). 문이 열려야 안쪽 돈(MoneyBagCarryView의 미운반 형태)이 보인다.
    [RequireComponent(typeof(NetworkSafeAuthority))]
    public sealed class SafeOpenView : NetworkBehaviour
    {
        // 힌지 축 오브젝트 — 문 판·다이얼·손잡이가 그 아래에 있다. 비워두면 이름으로 찾는다.
        [SerializeField] private Transform _doorPivot;
        // 열린 각도(도). 양수가 문이 정면(+z) 쪽으로 젖혀지는 방향이다.
        [SerializeField] private float _openYawDegrees = 110f;
        [SerializeField] private float _swingSeconds = 0.6f;

        private const string DoorPivotName = "Door_Pivot";

        private NetworkSafeAuthority _safe;
        private Quaternion _closedLocalRotation;
        private float _openProgress01;

        public override void Spawned()
        {
            _safe = GetComponent<NetworkSafeAuthority>();
            if (_doorPivot == null)
            {
                _doorPivot = FindDoorPivot(transform);
            }
            if (_doorPivot != null)
            {
                _closedLocalRotation = _doorPivot.localRotation;
            }
        }

        public override void Render()
        {
            if (_doorPivot == null)
            {
                return;
            }
            float target = _safe.Stage == SafeStage.Opened ? 1f : 0f;
            float step = _swingSeconds > 0f ? Time.deltaTime / _swingSeconds : 1f;
            _openProgress01 = Mathf.MoveTowards(_openProgress01, target, step);
            float eased = Mathf.SmoothStep(0f, 1f, _openProgress01);
            _doorPivot.localRotation = _closedLocalRotation * Quaternion.Euler(0f, _openYawDegrees * eased, 0f);
        }

        private static Transform FindDoorPivot(Transform root)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(includeInactive: true))
            {
                if (child.name == DoorPivotName)
                {
                    return child;
                }
            }
            return null;
        }
    }
}
