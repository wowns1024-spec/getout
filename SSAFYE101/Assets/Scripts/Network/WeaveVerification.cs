using Fusion;
using UnityEngine;

namespace GetOut.Network
{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    /// <summary>
    /// S15P21E101-19 검증 전용 임시 컴포넌트.
    ///
    /// GetOut.Network 어셈블리가 NetworkProjectConfig의 AssembliesToWeave에 등록되어
    /// 실제로 IL 위빙되는지 눈으로 확인하기 위한 것이다. 등록이 누락되면 컴파일과
    /// 스폰은 정상인데 SyncTick이 증가하지 않고 RPC도 도달하지 않으므로, 그 차이가
    /// 드러나는 최소 표면만 남겼다.
    ///
    /// 검증이 끝나면 제거하거나 테스트 전용 어셈블리로 옮긴다.
    /// </summary>
    public class WeaveVerification : NetworkBehaviour
    {
        // Host(StateAuthority)만 값을 확정하므로 setter를 외부에 열지 않는다.
        [Networked] public int SyncTick { get; private set; }

        [Networked] public int RpcEchoCount { get; private set; }

        [SerializeField] private bool _logToConsole = true;

        // 로그 폭주를 막기 위한 로컬 캐시. 네트워크 상태가 아니라 표시용이다.
        private int _lastLoggedTick = -1;

        public override void FixedUpdateNetwork()
        {
            // 클라이언트는 상태를 직접 확정하지 않는다. 증가는 Host에서만 일어난다.
            if (HasStateAuthority == false)
            {
                return;
            }

            SyncTick += 1;
        }

        public override void Render()
        {
            if (_logToConsole == false || SyncTick == _lastLoggedTick)
            {
                return;
            }

            _lastLoggedTick = SyncTick;

            // 위빙이 누락된 경우 이 값이 갱신되지 않고 0에 머문다.
            Debug.Log($"[WeaveVerification] SyncTick={SyncTick} RpcEchoCount={RpcEchoCount} " +
                      $"hasStateAuthority={HasStateAuthority} localPlayer={Runner.LocalPlayer}");
        }

        /// <summary>
        /// 클라이언트는 결과를 확정하지 않고 요청만 보낸다. 실제 증가는 Host에서 처리한다.
        /// 메서드 이름이 "Rpc"로 시작하지 않으면 위버가 예외를 던진다 (Fusion 제약).
        /// </summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RpcRequestEcho()
        {
            RpcEchoCount += 1;
        }
    }
#endif
}
