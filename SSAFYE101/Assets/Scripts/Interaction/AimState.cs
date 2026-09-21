using UnityEngine;

namespace GetOut.Interaction
{
    // 십자선 상태 — 입력 권한자 클라이언트가 매 프레임 계산해 UI(십자선 색·아이콘)가 읽는다.
    //
    // 순수 어셈블리(GetOut.Interaction)에 둔다. 계산은 Fusion 쪽(InteractionInputRelay)이 하지만 이 값 자체는
    // bool·enum·float·Vector3 뿐이라 Fusion을 물지 않는다. Network 어셈블리에 두면 UI가 읽으려고 그것을
    // 참조해야 하고, 그러면 UI 계층에 Fusion 타입이 노출된다(계약 v1 불변조건 3 위반). UI는 이 어셈블리만
    // 참조하고 AimStateFeed로 최신값을 읽는다 — 거부 통지(InteractionDenialFeed)와 같은 분담이다.
    // 판정·값은 Interaction, 표시 에셋은 UI(설치 미리보기 TrapPlacementPreview와 같은 분담).
    //
    // Host의 판정과 같은 조준층(AimProbe)·같은 분류표(AimClassification)·같은 명중 효과 규칙(WeaponUseRule.ResolveHit
    // 정적)을 클라이언트 물리와 복제 상태로 돌린 결과다 — 십자선이 초록인데 Host가 빗나감으로 판정하는 어긋남이
    // 지연 말고는 없게 한다. 함정을 든 손은 여기 없다 — 설치 어댑터의 Preview가 맡는다.
    public readonly struct AimState
    {
        public readonly bool IsShown;              // 내 아바타(입력 권한자)에서만 참
        public readonly bool HasInteractable;      // 십자선 아래 내 역할로 E가 성립하는 대상이 있다(E 아이콘)
        public readonly bool HasWeapon;            // 좌클릭이 무기를 쓴다. 거짓 = 함정·도구·빈손(HeldWeapon 무의미)
        public readonly EquipmentKind HeldWeapon;  // 좌클릭이 쏠/휘두를 무기(HasWeapon일 때만)
        public readonly AimWeaponTarget WeaponTarget; // 사거리 안 첫 몸의 유효성(초록/빨강/중립)
        public readonly float TargetDistance;      // 무기 대상까지 거리(없으면 +∞)
        public readonly int TargetActorId;         // 무기 대상 배우(없으면 0)
        public readonly Vector3 AimPoint;          // 십자선이 닿은 지점(대상이 없으면 사거리 끝) — 히트 마커·투사체 연출용

        // E 대상의 종류와 식별값(HasInteractable 일 때만). 회수할 함정이면 PlacedTrap + PlacementId, 바닥 장비면
        // GroundEquipment + ItemId. "누르면 성공하는가"는 여전히 Host 몫이다 — 종류를 준다고 판정이 달라지지 않는다.
        public readonly InteractableKind Interactable;
        public readonly int InteractableId;

        /// <summary>
        /// 바닥 장비 후보의 <b>종류</b> — <see cref="Interactable"/> 가
        /// <see cref="InteractableKind.GroundEquipment"/> 일 때만 뜻이 있다.
        ///
        /// <para>
        /// 별도의 「있음」 깃발을 두지 않는 이유가 있다. <see cref="EquipmentKind"/> 의 0 은
        /// 마취총이라 기본값과 실제 값이 겹치는데, 그 모호함은 종류 칸(<see cref="Interactable"/>)이
        /// 이미 걷어 낸다 — 바닥 장비가 아닌 후보에서는 이 값을 읽지 않는다.
        /// </para>
        ///
        /// <para>
        /// 판정에는 쓰지 않는다. 획득 가능 여부는 여전히 Host 몫이고(역할 제한은
        /// <c>IsCandidateFor</c> 가 후보 단계에서 이미 걸러 낸다), 이 값은 UI 가 「· 장비」 대신
        /// 실제 이름과 용도 안내를 그리기 위한 이름표다.
        /// </para>
        /// </summary>
        public readonly EquipmentKind InteractableEquipment;

        /// <summary>
        /// <b>지금 누르면 왜 안 되는가.</b> <see cref="HoldDenyReason.None"/> 이면 막는 것이 없다.
        ///
        /// <para>
        /// 대상은 잡혔는데 조건이 안 맞는 자리를 위한 칸이다 — 가위 없는 도둑이 묶인 동료를 볼 때가
        /// 그 경우다. 전에는 <see cref="HasInteractable"/> 만 있어 「E 가 되는 대상」과 「돼 보이지만
        /// 안 되는 대상」이 같은 값이었고, 눌러 보기 전에는 이유를 알 길이 없었다.
        /// </para>
        ///
        /// <para>
        /// ⚠️ <b>이것은 안내이지 판정이 아니다.</b> 확정은 Host 가 하고(같은 열거값을
        /// <c>InteractionDenialFeed</c> 로 낸다), 여기 값은 클라이언트가 복제된 사실로 미리 그려 보는
        /// 것이다. 그래서 <b>클라이언트가 확실히 아는 사유만 싣는다</b> — 모르면 <c>None</c> 이고,
        /// 그때는 눌러서 Host 의 답을 받는다. 십자선이 초록인데 Host 가 거부할 수는 있어도
        /// 그 반대(여기서 막았는데 Host 는 허용)는 없어야 한다.
        /// </para>
        ///
        /// <para>문구는 UI 몫이다 — 이 층은 열거값까지만 낸다(<see cref="AimWeaponTarget"/> 과 같은 분담).</para>
        /// </summary>
        public readonly HoldDenyReason InteractableDeny;

        public AimState(bool isShown, bool hasInteractable, bool hasWeapon, EquipmentKind heldWeapon, AimWeaponTarget weaponTarget,
            float targetDistance, int targetActorId, Vector3 aimPoint)
            : this(isShown, hasInteractable, hasWeapon, heldWeapon, weaponTarget, targetDistance, targetActorId, aimPoint,
                InteractableKind.None, 0)
        {
        }

        public AimState(bool isShown, bool hasInteractable, bool hasWeapon, EquipmentKind heldWeapon, AimWeaponTarget weaponTarget,
            float targetDistance, int targetActorId, Vector3 aimPoint, InteractableKind interactable, int interactableId)
            : this(isShown, hasInteractable, hasWeapon, heldWeapon, weaponTarget, targetDistance, targetActorId, aimPoint,
                interactable, interactableId, HoldDenyReason.None)
        {
        }

        public AimState(bool isShown, bool hasInteractable, bool hasWeapon, EquipmentKind heldWeapon, AimWeaponTarget weaponTarget,
            float targetDistance, int targetActorId, Vector3 aimPoint, InteractableKind interactable, int interactableId,
            HoldDenyReason interactableDeny)
            : this(isShown, hasInteractable, hasWeapon, heldWeapon, weaponTarget, targetDistance, targetActorId, aimPoint,
                interactable, interactableId, interactableDeny, default)
        {
        }

        public AimState(bool isShown, bool hasInteractable, bool hasWeapon, EquipmentKind heldWeapon, AimWeaponTarget weaponTarget,
            float targetDistance, int targetActorId, Vector3 aimPoint, InteractableKind interactable, int interactableId,
            HoldDenyReason interactableDeny, EquipmentKind interactableEquipment)
        {
            InteractableEquipment = interactableEquipment;
            InteractableDeny = interactableDeny;
            IsShown = isShown;
            HasInteractable = hasInteractable;
            HasWeapon = hasWeapon;
            HeldWeapon = heldWeapon;
            WeaponTarget = weaponTarget;
            TargetDistance = targetDistance;
            TargetActorId = targetActorId;
            AimPoint = aimPoint;
            Interactable = interactable;
            InteractableId = interactableId;
        }

        public static AimState Hidden => default;
    }
}
