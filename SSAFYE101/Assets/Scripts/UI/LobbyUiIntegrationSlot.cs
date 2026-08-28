using UnityEngine;

namespace GetOut.UI
{
    /// <summary>
    /// Network 담당자가 제공하는 얇은 바인더를 붙일 위치를 Inspector에서 식별한다.
    /// 이 컴포넌트는 NetworkObject나 서비스를 소유하지 않는다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LobbyUiIntegrationSlot : MonoBehaviour
    {
        [SerializeField] private LobbyUiController controller;

        [SerializeField, TextArea(3, 6)]
        private string integrationNote =
            "Network 담당 바인더를 이 GameObject에 추가합니다. " +
            "바인더는 GetOut.UI 어셈블리에 두고 Controller 이벤트를 구독합니다. " +
            "실제 연동 시 Local Preview Enabled를 해제합니다.";

        public LobbyUiController Controller => controller;

        public void Configure(LobbyUiController value)
        {
            controller = value;
        }
    }
}
