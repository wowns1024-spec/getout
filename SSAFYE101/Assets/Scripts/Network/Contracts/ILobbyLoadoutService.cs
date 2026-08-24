using System;
using System.Collections.Generic;

namespace GetOut.Network
{
    /// <summary>
    /// 로비 연습 장비 슬롯 하나의 상태.
    ///
    /// 표시 이름과 아이콘은 담지 않는다. UI가 WeaponId로 Sprite와 현지화 이름을
    /// 조회한다. 에셋 소유권이 UI 측에 있어 Network가 Sprite 참조를 보유하면
    /// 아이콘 교체 시 Network 에셋도 함께 수정해야 하기 때문이다.
    ///
    /// 단축키도 담지 않는다. 키 재지정이 출시 범위에 포함되어 있어
    /// 고정 문자열을 넘기면 재지정이 반영되지 않는다. UI가 Unity Input System의
    /// 현재 바인딩을 직접 읽어 표시한다.
    /// </summary>
    public readonly struct WeaponSlotState
    {
        /// <summary>
        /// 슬롯 위치. Weapons 목록 안에서 0부터 시작하는 고유·연속 번호이며
        /// 로비 세션 동안 유지된다. 자세한 규칙은 ILobbyLoadoutService를 참고한다.
        /// </summary>
        public int SlotIndex { get; }

        /// <summary>안정적인 식별자. UI가 이 값으로 아이콘과 이름을 조회한다.</summary>
        public string WeaponId { get; }

        public int CurrentAmmo { get; }

        public int MaxAmmo { get; }

        /// <summary>현재 사격 가능 여부. Host 판정값이다.</summary>
        public bool CanUse { get; }

        public WeaponSlotState(int slotIndex, string weaponId, int currentAmmo, int maxAmmo, bool canUse)
        {
            SlotIndex = slotIndex;
            WeaponId = weaponId;
            CurrentAmmo = currentAmmo;
            MaxAmmo = maxAmmo;
            CanUse = canUse;
        }
    }

    /// <summary>
    /// 로비 연습 함정 한 종류의 상태.
    /// 표시 이름·아이콘·단축키를 담지 않는 이유는 WeaponSlotState와 같다.
    /// </summary>
    public readonly struct TrapSlotState
    {
        /// <summary>
        /// 슬롯 위치. Traps 목록은 Weapons 목록과 독립적으로 번호가 부여된다.
        /// 자세한 규칙은 ILobbyLoadoutService를 참고한다.
        /// </summary>
        public int SlotIndex { get; }

        public string TrapId { get; }

        public int RemainingCount { get; }

        public int MaxCount { get; }

        /// <summary>현재 설치 가능 여부. Host 판정값이다.</summary>
        public bool CanPlace { get; }

        public TrapSlotState(int slotIndex, string trapId, int remainingCount, int maxCount, bool canPlace)
        {
            SlotIndex = slotIndex;
            TrapId = trapId;
            RemainingCount = remainingCount;
            MaxCount = maxCount;
            CanPlace = canPlace;
        }
    }

    /// <summary>
    /// 로비 연습 장비의 현재 수량과 사용 가능 여부를 제공한다.
    ///
    /// 수량은 Host가 확정한다. UI는 자체적으로 차감하거나 보관하지 않는다.
    ///
    /// ── SlotIndex 규칙 ──────────────────────────────────────────────
    ///
    /// 시작 번호   0부터 시작한다.
    ///
    /// 목록 독립   Weapons와 Traps는 각각 독립적으로 번호를 부여한다.
    ///             무기 0번과 함정 0번이 동시에 존재한다.
    ///
    /// 고유성      한 목록 안에서 같은 SlotIndex가 중복되지 않는다.
    ///
    /// 연속성      빈틈이 없다. 항목이 N개면 0부터 N-1까지 모두 존재한다.
    ///
    /// 정렬        목록은 SlotIndex 오름차순으로 전달한다.
    ///             UI는 다시 정렬하지 않아도 된다.
    ///
    /// 안정성      로비 세션 동안 같은 장비는 같은 SlotIndex를 유지한다.
    ///             수량이 변하거나 CanUse·CanPlace가 변해도 번호는 바뀌지 않는다.
    ///
    ///             로비 장비 구성은 최종 역할 확정으로도 변경되지 않는다.
    ///             역할 확정과 동시에 카운트다운 입력 잠금이 시작되고,
    ///             역할별 장비는 본게임 Scene 진입 시 초기화되므로
    ///             로비 구성과 무관하다.
    ///
    ///             따라서 UI는 SlotIndex와 화면 슬롯의 매핑을 로비 진입 시
    ///             한 번 구성해 로비를 벗어날 때까지 그대로 사용할 수 있다.
    ///
    /// ────────────────────────────────────────────────────────────────
    ///
    /// v1 개발 단계에서는 아래 값을 반환한다. 실제 사격·설치 동작이 구현되기
    /// 전까지의 임시 상태이며 최종 상태가 아니다.
    ///   - CurrentAmmo == MaxAmmo, RemainingCount == MaxCount (차감 없음)
    ///   - CanUse == false, CanPlace == false
    ///   - LoadoutChanged 미발생
    /// UI는 이 상태로 비활성 HUD를 완성할 수 있고, 실제 동작이 들어오면
    /// 값만 살아나므로 UI 코드 변경이 없다.
    /// </summary>
    public interface ILobbyLoadoutService
    {
        /// <summary>SlotIndex 오름차순. 로비 세션 동안 구성이 바뀌지 않는다.</summary>
        IReadOnlyList<WeaponSlotState> Weapons { get; }

        /// <summary>SlotIndex 오름차순. 로비 세션 동안 구성이 바뀌지 않는다.</summary>
        IReadOnlyList<TrapSlotState> Traps { get; }

        /// <summary>
        /// 로비 장비의 수량 또는 사용 가능 상태가 변경됐을 때.
        ///
        /// 장비 구성(목록 자체)은 로비 세션 동안 바뀌지 않으므로,
        /// 이 이벤트로 SlotIndex가 재부여되는 일은 없다.
        /// UI는 매핑을 다시 구성하지 않고 값만 갱신하면 된다.
        /// </summary>
        event Action LoadoutChanged;
    }
}
