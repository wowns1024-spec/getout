using Fusion;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 문 개폐 연출 — 복제된 IsOpen을 읽어 경첩을 목표 각도로 돌린다.
    //
    // 판정·장부는 건드리지 않는 표시 전용 층이다(바닥 장비 외형 뷰·함정 은닉 뷰와 같은 성격).
    // 어댑터 주석의 "문 실물의 회전은 IsOpen을 구독하는 뷰의 몫"이 이 클래스다.
    //
    // 회전 대상이 문짝 자신이 아니라 경첩(빈 부모)인 이유: 문짝 메시의 피벗은 대개
    // 한가운데라 그대로 돌리면 제자리에서 빙그르 돈다. 경첩 위치에 빈 오브젝트를 두고
    // 문짝을 그 자식으로 밀어 두면 실제로 여닫히는 궤적이 나온다.
    [RequireComponent(typeof(NetworkDoorAuthority))]
    public sealed class DoorHingeView : NetworkBehaviour
    {
        [SerializeField] private Transform _hinge;

        // 열림 각도. 음수 = 문짝이 안쪽으로 젖혀진다 — "문은 당겨 여는 방향"(확정 사항).
        // 바깥으로 열려야 하는 문은 이 값의 부호만 뒤집는다.
        [SerializeField] private float _openAngle = -90f;

        // 연출 속도. 판정은 즉시형이라 이 값은 보이는 속도일 뿐 판정과 무관하다.
        [SerializeField] private float _degreesPerSecond = 360f;

        private NetworkDoorAuthority _door;
        // 닫힌 자세를 통째로 들고 여기서부터 합성한다. 오일러 y만 들고 다시 만들면
        // 문틀 기울기(x·z)가 매 프레임 지워진다 — 오프라인 검증 스텁(티켓-106)이
        // 쓰던 방식이 이쪽이라 그대로 따른다.
        private Quaternion _closedRotation;
        private float _currentAngle;
        private bool _ready;

        public override void Spawned()
        {
            _door = GetComponent<NetworkDoorAuthority>();
            if (_hinge == null)
            {
                Debug.LogWarning("[DoorHingeView] 경첩 참조가 비어 있다 — 문이 판정만 하고 움직이지 않는다");
                return;
            }
            // 닫힌 자세를 기준으로 잡는다. 문마다 벽 방향이 달라 절대 각도를 못 쓴다.
            _closedRotation = _hinge.localRotation;
            // 늦게 들어온 피어는 이미 열린 문을 만난다 — 닫힘에서 출발해 돌아가는 연출
            // 대신 현재 상태에서 시작한다.
            _currentAngle = _door.IsOpen ? _openAngle : 0f;
            _hinge.localRotation = _closedRotation * Quaternion.Euler(0f, _currentAngle, 0f);
            _ready = true;
        }

        // 판정 틱이 아니라 Render에서 따라간다 — 보간 프레임에서도 매끄럽게 움직이고,
        // 늦게 들어온 피어는 첫 프레임에 현재 상태로 수렴한다.
        public override void Render()
        {
            if (!_ready)
            {
                return;
            }
            float target = _door.IsOpen ? _openAngle : 0f;
            if (Mathf.Approximately(_currentAngle, target))
            {
                return;
            }
            _currentAngle = Mathf.MoveTowards(_currentAngle, target, _degreesPerSecond * Time.deltaTime);
            _hinge.localRotation = _closedRotation * Quaternion.Euler(0f, _currentAngle, 0f);
        }
    }
}
