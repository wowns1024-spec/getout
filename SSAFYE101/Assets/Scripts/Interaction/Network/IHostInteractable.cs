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

        // 이 대상이 붙은 오브젝트의 입력 권한자. 씬 오브젝트(문·돈보따리)는 None이고,
        // 아바타 부착 대상(속박 어댑터)은 그 아바타의 주인이다 — 릴레이가 "요청자 자신에게
        // 붙은 대상"을 후보에서 제외하는 데 쓴다(자기 자신이 항상 최근접이 되는 문제).
        PlayerRef InputAuthority { get; }

        // 십자선이 UI 에 알리는 이름표 — 종류와 식별값(함정 = PlacementId, 바닥 장비 = ItemId, 그 밖엔 0).
        // 판정이 아니다: 후보 자격(IsCandidateFor)이 통과한 대상에만 붙는다.
        InteractableKind Interactable { get; }
        int InteractableId { get; }

        // 지금 이 요청자(역할 포함)의 후보가 될 수 있는가 — 릴레이의 최근접 경쟁에 들어갈 자격이다.
        // 판정이 아니라 탐색 컷이고, 기준은 역할 분리다(사용자 확정 2026-09-06): 내 역할로 어떤 행위도
        // 성립하지 않는 대상은 후보가 아니다 — 집주인에게 금고·하수구·자동차·도둑 전용 장비, 도둑에게
        // 함정·케이블타이, 누구에게나 "묶이지도 기절하지도 않은 동료 아바타". 안 빼면 그 대상이 문·금고
        // 앞에서 E를 가로채고(무응답), 은닉 함정은 거부 사유로 존재가 새어 나간다.
        // 거리·시야·자격의 실제 판정은 여전히 심판이 한다.
        // **모든 피어에서 답해야 한다**(십자선 상태 2026-09-07): 입력 권한자 클라이언트가 같은 질문으로 "E가 먹는 대상이
        // 있는가"를 매 프레임 계산한다. Host 장부만으로 답하던 구현은 복제 상태(설치자·속박·기절)로도 같은 답을 내야 한다.
        bool IsCandidateFor(PlayerRef requester, PlayerRole requesterRole);

        void HostInteractPressed(PlayerRef requester);
        void HostInteractReleased(PlayerRef requester);
    }
}
