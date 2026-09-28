using UnityEngine;

namespace GetOut.Core
{
    /// <summary>
    /// 애플리케이션 프레임레이트를 60으로 고정한다.
    ///
    /// <para>
    /// <b>왜.</b> 스트리밍(Discord Go Live) 중 게임이 <c>D3D12Core.dll</c> 에서 크래시(0xc0000005)
    /// 하는 사례가 있었다. 실측(2026-09-28, RTX 4070): 프레임 무제한이면 GPU 사용률이 100% 로
    /// 고정되고, 여기에 스트리밍의 GPU 캡처/인코딩이 겹쳐 디바이스 손실(TDR)로 이어지는 조건이 된다.
    /// 프레임을 캡하면 GPU 사용률이 ~39% 로 떨어져 그 조건을 완화한다(그래픽 API 를 Direct3D11 로
    /// 고정한 것과 함께 쓰는 두 번째 방어책이다 — ProjectSettings 의 Windows 그래픽 API 참고).
    /// </para>
    ///
    /// <para>
    /// vSync 를 끄고 명시적 상한을 쓰는 이유는 주사율과 무관하게 60 으로 고정하기 위해서다 —
    /// 고주사율 모니터에서도 GPU 여유가 남게 한다.
    /// </para>
    /// </summary>
    public static class ApplicationFrameRateCap
    {
        private const int TargetFrameRate = 60;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Apply()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = TargetFrameRate;
        }
    }
}
