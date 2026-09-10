using Fusion;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 자동차 출발 연출 — 출발이 확정되면 차가 떠난다.
    //
    // HasDeparted는 복제되는데 구독자가 없어 출발이 확정돼도 차가 제자리였다.
    // 판정·장부는 건드리지 않는 표시 전용 층이다.
    //
    //   Host   출발 틱부터 일정 시간 전방으로 뿌리를 옮긴다 — NetworkTransform이 복제하고,
    //          좌석 앵커가 뿌리 아래라 Player가 붙여 둔 탑승자도 함께 간다.
    //   전원   이동 시간이 끝나면 렌더러를 끈다. 오브젝트는 남긴다 — HasDeparted·좌석
    //          배열(떠난 탑승자)을 UI·결과 화면이 읽는다.
    //
    // 이동 시간은 전 피어가 출발 틱(복제)에서 각자 계산하므로 늦게 붙은 피어도 같은
    // 시점에 같은 상태를 본다.
    [RequireComponent(typeof(NetworkCarAuthority))]
    public sealed class EscapeCarDepartureView : NetworkBehaviour
    {
        [SerializeField] private float _departSpeedMetersPerSecond = 8f;
        [SerializeField] private float _departSeconds = 4f;
        // 비워두면 자식 렌더러 전체.
        [SerializeField] private Renderer[] _renderers;

        private NetworkCarAuthority _car;

        // 출발 연출이 도는 시간 — 탈출자 아바타 제거를 이 시간 뒤로 미루는 쪽(NetworkMatchAuthority)이 읽는다.
        // 값이 두 곳에 있으면 차는 떠났는데 사람만 먼저 사라지거나 그 반대가 된다.
        public float DepartSeconds => _departSeconds;

        public override void Spawned()
        {
            _car = GetComponent<NetworkCarAuthority>();
            if (_renderers == null || _renderers.Length == 0)
            {
                _renderers = GetComponentsInChildren<Renderer>(includeInactive: true);
            }
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || !_car.HasDeparted)
            {
                return;
            }
            if (ElapsedSinceDeparture() < _departSeconds)
            {
                transform.position += transform.forward * (_departSpeedMetersPerSecond * Runner.DeltaTime);
            }
        }

        public override void Render()
        {
            SetVisible(!_car.HasDeparted || ElapsedSinceDeparture() < _departSeconds);
        }

        private float ElapsedSinceDeparture()
        {
            if (!_car.HasDeparted || Runner == null)
            {
                return 0f;
            }
            return (Runner.Tick - _car.DepartedTick) * Runner.DeltaTime;
        }

        private void SetVisible(bool visible)
        {
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] != null && _renderers[i].enabled != visible)
                {
                    _renderers[i].enabled = visible;
                }
            }
        }
    }
}
