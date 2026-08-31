using Fusion;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 입력 릴레이가 배달하는 공통 창구 — 홀드형(누름=시작, 뗌=취소)과 즉시형(누름=실행,
    // 뗌=무시)이 같은 문으로 입력을 받는다. 릴레이는 종류를 모른다 — 무엇을 할지는
    // 각 어댑터가 정하고, 판정은 그 뒤의 코어 규칙 객체가 한다.
    //
    // NetworkBehaviour가 구현하면 Runner·transform은 상속 멤버로 충족된다.
    // 구현체는 InteractionLedgerContext의 레지스트리에 스스로 등록한다(Host 전용) —
    // 릴레이가 매 눌림마다 씬을 뒤지지 않게 하는 구조.
    public interface IHostInteractable
    {
        NetworkRunner Runner { get; }
        Transform transform { get; }

        void HostInteractPressed(PlayerRef requester);
        void HostInteractReleased(PlayerRef requester);
    }
}
