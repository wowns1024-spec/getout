using UnityEngine;

namespace GetOut.Core
{
    // Interaction → Player 방향의 조회 계약 — IIncapacitationQuery(Player → Interaction)의 반대 방향.
    // Player 어셈블리는 Interaction을 참조하지 않으므로, 아바타에 붙은 Interaction 컴포넌트(InteractionInputRelay)가 이 인터페이스로
    // 답하고 Player는 자기 아바타에서 GetComponent<IInteractionStateQuery>()로 읽는다. 값은 복제 상태라 모든 피어에서 읽힌다(한 틱 지연).
    public interface IInteractionStateQuery
    {
        // 이 아바타의 배우가 지금 금고를 조작 중인가(조작 권한자). 금고 2·3단계 입력이 스페이스바(점프 키)라 Player가 조작 중
        // 점프를 무시하는 데 쓴다(사용자 확정 2026-09-07). 조작이 끝나거나 취소되면 거짓으로 돌아온다.
        bool IsOperatingSafe { get; }

        // 이 아바타의 배우가 지금 탈출 자동차에 타고 있는가.
        //
        // 탑승 판정·좌석 배정·출발은 전부 Interaction 이 하는데, 아바타를 좌석으로 옮기는 것은 Player 다 —
        // 아바타 위치는 Player 컨트롤러가 매 틱 덮어쓰기 때문이다. 그래서 「탑승 중」 갈래가 거기 있어야 한다.
        //
        // 이 값이 없던 동안 Player 는 좌석을 읽을 <b>방법이 없었다</b>. 자동차 어댑터는 Interaction 어셈블리에
        // 있고 Player 는 그것을 참조하지 않는다 — 두 파트는 이 계약을 통해서만 만난다(2026-09-16).
        bool IsSeated { get; }

        // 앉을 자리(월드). IsSeated 가 거짓이면 의미가 없다.
        //
        // <b>자세는 복제하지 않는다.</b> 좌석 번호만 복제하고 앵커는 각 피어가 자기 자동차에서 찾는다 —
        // 자동차 자신의 트랜스폼이 이미 복제되므로 자세가 어긋날 수 없고, 출발 연출로 차가 움직이는 1초 동안에도
        // 좌석이 차를 정확히 따라간다. 자세를 따로 복제하면 그 1초가 한 틱씩 밀린다.
        Vector3 SeatPosition { get; }

        Quaternion SeatRotation { get; }

        // 이 아바타가 지금 손에 든 것. 맨손이면 None이다.
        // Player가 손 소켓에 붙일 모델을 고르는 데 쓴다 — HeldItemKind 주석 참조.
        // 복제 상태라 모든 피어에서 읽힌다(한 틱 지연). 확정은 Host.
        HeldItemKind HeldItem { get; }

        // 공격이 승인된 횟수 — Host가 좌클릭을 허가할 때마다 1씩 오른다(255 다음은 0, 래핑한다).
        //
        // Player가 공격 모션을 쏘는 신호다. Fire 비트를 직접 읽지 않는 이유는 거부 사유(쿨다운·잔탄·속박·
        // 돈보따리·탑승·준비 시간 등)의 장부가 전부 Interaction에 있어 Player가 로컬에서 예측할 수 없기 때문이다.
        // 거부되면 이 값이 안 오르므로 헛스윙 모션이 애초에 나지 않는다.
        //
        // 값이 오르는 시점은 <b>허가 직후·명중 판정 전</b>이다 — 빗나간 스윙에도 모션이 나야 한다. 허가된 순간에
        // 탄약과 쿨다운이 이미 찍히므로(WeaponUseRule.TryBeginUse) 이 순번은 "무기를 실제로 썼다"와 같은 뜻이다.
        //
        // 읽는 법은 Health 감소로 피격 모션을 쏘는 것과 같다 — Render()의 ChangeDetector가 값 변경을 잡아
        // 트리거를 쏜다. 복제 상태라 남의 아바타에서도 읽히므로 3인칭 공격 모션이 같은 값으로 돈다.
        // 한 프레임에 두 번 오른 경우(패킷 유실·큰 지연)는 차이(현재 - 이전)가 실제 횟수라 필요하면 셀 수 있다.
        //
        // 함정 설치는 좌클릭이어도 여기 안 실린다 — 스윙이 아니라 홀드다.
        byte AttackSequence { get; }

        // AttackSequence가 마지막으로 오른 그 공격에 쓴 무기. 승인 시점에 같이 실리므로 순번과 한 스냅샷에 도착한다.
        // HeldItem으로 대신하면 신호 도착과 손 변경 시점이 어긋날 수 있다(같은 틱에 무기를 바꾸면 새 손으로 읽힌다).
        // 아직 한 번도 공격하지 않았으면 None이다.
        HeldItemKind AttackWeapon { get; }

        // 그 공격의 재사용 대기(초) — 다음 공격이 허가될 수 있기까지의 시간. 무기마다 다르다.
        //
        // 모션 길이를 규칙에 맞추는 데 쓴다: 재생 속도를 max(1, 클립 길이 / 이 값)으로 두면 클립이 대기 시간 안에
        // 끝나므로 연타에서 스윙이 중간에 잘리지 않고, 우리가 무기 쿨다운을 손대면 모션이 따라온다(상수 복붙이 없다).
        // 아직 한 번도 공격하지 않았으면 0이다.
        //
        // 복제값이 아니라 AttackWeapon과 씬 설정으로 각 피어가 계산한다 — 설정은 모든 피어가 같고,
        // 클라이언트 십자선이 이미 같은 설정에서 사거리를 읽는다.
        float AttackRecoverySeconds { get; }
    }
}
