using System;
using System.Collections.Generic;

namespace GetOut.Network
{
    /// <summary>
    /// 로비 연습 장비 목록. <b>v1 은 고정 목록이고 상태가 없다.</b>
    ///
    /// <para>
    /// 계약(<c>ILobbyLoadoutService</c>)이 v1 반환값을 지정해 뒀다 — 수량은 가득 차
    /// 있고, 쓸 수는 없고, <c>LoadoutChanged</c> 는 발생하지 않는다. UI 는 이 상태로
    /// <b>비활성 HUD 를 완성</b>할 수 있고, 실제 사격·설치가 붙으면 값만 살아나므로
    /// UI 코드가 바뀌지 않는다.
    /// </para>
    ///
    /// <para>
    /// <b>본게임 장비가 아니다.</b> 로비에서 뭘 쐈든 본게임에 영향이 없다 —
    /// "역할별 장비는 본게임 Scene 진입 시 초기화되므로 로비 구성과 무관하다".
    /// </para>
    /// </summary>
    public sealed class LobbyLoadoutCatalog : ILobbyLoadoutService
    {
        /// <summary>
        /// 식별자는 Interaction 의 <c>EquipmentKind</c> · <c>TrapKind</c> 이름을 그대로 쓴다.
        ///
        /// <para>
        /// <b>enum 을 직접 참조하지 않는다.</b> 어셈블리 방향이 Interaction → Network 라
        /// 반대로는 못 본다. 그렇다고 이름을 새로 지으면 같은 물건이 두 어휘를 갖게 되고,
        /// UI 가 아이콘을 찾을 때 어느 쪽을 따를지가 갈린다. <b>문자열로 같은 이름을
        /// 쓰는 것이 참조 없이 어휘를 하나로 두는 방법이다.</b>
        /// </para>
        /// </summary>
        private static readonly string[] WeaponIds =
        {
            "TranquilizerGun", // 마취총 — 집주인 기본 무기
            "TaserGun",        // 테이저건 — 도둑 기본 무기
        };

        /// <summary>
        /// <b>병합된 인게임 지급과 같은 것만 적는다.</b> 계약 12.6 이 「로비 함정 최대
        /// 수량은 인게임 지급 수량과 같다」로 둘을 묶어 놨으므로, 인게임이 주지 않는
        /// 종류를 로비에 띄우면 그 조항을 여기서 깨는 것이 된다.
        ///
        /// <para>
        /// <b>지금은 셋이 맞다.</b> 티켓 190 이 병합돼 <c>Interaction/dev</c> 의
        /// <c>NetworkMatchSpawner</c> 가 <c>foreach (TrapKind)</c> 로 <b>전 종류를
        /// 각 4개씩</b> 지급한다. 종류는 티켓 172 로 <c>TrapKind</c> 에 들어간 셋이다.
        /// </para>
        ///
        /// <para>
        /// <b><c>TrapKind</c> 가 늘면 여기도 늘려야 한다.</b> 저쪽은 <c>foreach</c> 라
        /// 배선 없이 따라가는데 이 목록은 손으로 적은 사본이다. 어셈블리 방향이
        /// Interaction → Network 라 enum 을 볼 수 없어서 그렇다.
        /// </para>
        ///
        /// <para>
        /// 그 사각지대는 <b>Interaction 쪽 테스트가 잡는다</b> —
        /// <c>GetOut.Interaction.Tests</c> 가 <c>GetOut.Network</c> 를 참조해
        /// 「카탈로그 함정 식별자 = <c>TrapKind</c> 에서 <c>None</c> 을 뺀 전부」를 고정한다
        /// (J3 합의 2026-09-03). <c>None</c> 은 「없음」을 뜻하는 0 값이라 지급도 되지 않는다 —
        /// 저쪽 <c>foreach</c> 도 그것만 <c>continue</c> 로 건너뛴다.
        /// <b>대조를 베끼는 쪽이 아니라 바꾸는 쪽에 두는 것이다</b> — enum 을 고치는
        /// 사람의 테스트가 깨져야 그 사람이 안다. 반대로 두면 정작 알아야 할 쪽이 조용하다.
        /// </para>
        /// </summary>
        private static readonly string[] TrapIds =
        {
            "Lego",   // 밟는 순간 발동하고 소모된다
            "Banana", // 넉백 — 밟는 순간 발동하고 소모된다
            "Slime",  // 체류형 둔화 — 소모되지 않고 겹쳐 있는 동안 갱신된다
            "Punch",  // 벽에서 가로로 밀어낸다 — 벽 표면을 쓰는 첫 종류
            "Collapse", // 밟으면 바닥 타일이 꺼진다 — 월드 지오메트리를 바꾸는 첫 종류
            "Flour",    // 천장에서 떨어지고 구름이 시야를 가린다 — 시야 축의 첫 종류
            "Bounce",   // 밟으면 수직으로 쏘아 올린다 — 위(천장 높이)를 자원으로 쓰는 첫 종류
        };

        /// <summary>
        /// <b>⚠️ 규칙에 없는 값이다.</b> <c>GAME_RULES</c> 에도 Interaction 코드에도
        /// 마취총·테이저건의 탄약 수가 정해진 적이 없다.
        ///
        /// <para>
        /// 계약 12.6 은 "로비 탄약과 함정 최대 수량은 인게임 지급 수량과 같다"고 하는데
        /// <b>그 인게임 수량이 아직 없다.</b> v1 은 <c>CanUse == false</c> 라 차감이
        /// 일어나지 않으므로, 이 숫자는 UI 가 자릿수를 잡는 용도로만 쓰인다.
        /// </para>
        ///
        /// <para>실제 수량이 정해지면 <b>이 상수 하나만</b> 고치면 된다.</para>
        /// </summary>
        private const int ProvisionalAmmo = 6;

        /// <summary>
        /// 준비 시간에 <b>종류마다</b> 지급되는 함정 개수다.
        ///
        /// <para>
        /// <b>처음에 잘못된 곳을 봤다.</b> Interaction 의 <c>TrapMaxCarried</c> 를 보고
        /// 2 를 적었는데, 그 값은 <b>종류를 합산한 소지 한도</b>이지 지급 수량이 아니다.
        /// 슬롯 하나가 종류 하나를 나타내므로 여기 들어갈 값은 종류별 수량이고,
        /// <b>합산 한도는 이 계약에 자리가 없다</b> — 한도가 바뀌어도 여기는 안 바뀐다.
        /// </para>
        ///
        /// <para>
        /// <b>4 는 종류마다 4 다.</b> 티켓 190 이 준비 시간 지급을 전 종류 각 4개로
        /// 넓혀 병합됐다 — <c>NetworkMatchSpawner._initialTrapCountPerKind = 4</c>.
        /// </para>
        ///
        /// <para>
        /// <b>GAME_RULES 는 아직 레고 1종 기준이다.</b> 84 행("5. 기본 함정 1종") ·
        /// 259 행("레고 함정 4개를 지급") · 261 행("별도 함정 슬롯은 레고 함정을 최대
        /// 4개까지 보관한다") 세 곳이 어긋나 있고, 개정은 팀 확인 안건이다
        /// (J3 가 190 커밋에 그렇게 적었다). <b>259 행만 고치면 반쪽이다.</b>
        /// </para>
        ///
        /// <para>
        /// <b>⚠️ 이 숫자는 아무도 대조하지 않는다.</b> 식별자 쪽 사각지대는 Interaction
        /// 테스트가 닫지만(<c>TrapIds</c> 참고) 그 계획은 <b>이름만</b> 고정한다.
        /// 저쪽이 <c>_initialTrapCountPerKind</c> 를 바꾸면 로비는 조용히 옛 숫자를
        /// 그리고, 깨지는 테스트가 하나도 없다 — 이번 종류 불일치가 리뷰 없이는
        /// 안 잡혔던 것과 같은 자리다.
        /// </para>
        /// </summary>
        private const int TrapCountPerKind = 4;

        // 배열이 아니라 읽기 전용 뷰로 들고 있는다.
        //
        // IReadOnlyList 로 배열을 그대로 내주면 받는 쪽이 배열로 캐스트해 원소를
        // 갈아끼울 수 있다. 인스턴스가 공유되므로 그 변경이 모든 소비자에게 보인다.
        // 계약 12.6 은 "UI는 수량을 직접 차감하거나 보관하지 않는다" 고 요청하는데,
        // 요청으로 두지 않고 못 하게 만든다.
        private readonly IReadOnlyList<WeaponSlotState> _weapons;
        private readonly IReadOnlyList<TrapSlotState> _traps;

        public LobbyLoadoutCatalog()
        {
            _weapons = Array.AsReadOnly(BuildWeapons());
            _traps = Array.AsReadOnly(BuildTraps());
        }

        public IReadOnlyList<WeaponSlotState> Weapons => _weapons;

        public IReadOnlyList<TrapSlotState> Traps => _traps;

        /// <summary>
        /// <b>v1 에서는 발생하지 않는다.</b> 수량이 줄지 않고 사용 가능 여부도 변하지
        /// 않아서 알릴 변화가 없다.
        ///
        /// <para>
        /// 구독을 버리지 않고 그대로 담아둔다. 실제 사격·설치가 붙어 이 이벤트를
        /// 발행하기 시작하면 <b>구독자 쪽 코드는 그대로 동작한다.</b>
        /// (<c>add {} remove {}</c> 로 비워두면 구독한 줄 알았던 쪽이 영영 못 받는다.)
        /// </para>
        /// </summary>
        // CS0067 을 끈다 — "선언했는데 발행하지 않는다" 는 경고인데, v1 에서 발행하지
        // 않는 것이 계약이다. 경고를 남겨두면 진짜 경고가 묻히고, 발행을 억지로
        // 만들면 계약을 어긴다. 실제 사격·설치가 붙어 발행하기 시작하면 이 줄을 지운다.
#pragma warning disable 67
        public event Action LoadoutChanged;
#pragma warning restore 67

        /// <summary>
        /// <b>SlotIndex 를 자리로 정한다.</b> 계약이 요구하는 다섯 가지 —
        /// 0 부터 시작 · 목록 안에서 고유 · 빈틈 없음 · 오름차순 · 세션 동안 불변 —
        /// 이 배열 위치에서 그대로 따라 나온다.
        ///
        /// <para>
        /// <b>번호를 손으로 적지 않는 이유다.</b> 손으로 적으면 목록에 항목을 끼워 넣을
        /// 때 뒤쪽 번호를 다시 매겨야 하고, 한 줄만 빠뜨려도 규칙이 깨진다.
        /// 위 목록을 고치는 것만으로 규칙이 유지된다.
        /// </para>
        /// </summary>
        private static WeaponSlotState[] BuildWeapons()
        {
            var slots = new WeaponSlotState[WeaponIds.Length];

            for (int i = 0; i < WeaponIds.Length; i++)
            {
                slots[i] = new WeaponSlotState(
                    slotIndex: i,
                    weaponId: WeaponIds[i],
                    currentAmmo: ProvisionalAmmo,
                    maxAmmo: ProvisionalAmmo,
                    canUse: false);
            }

            return slots;
        }

        /// <summary>무기와 같은 방식이다. 두 목록은 번호를 독립적으로 매긴다.</summary>
        private static TrapSlotState[] BuildTraps()
        {
            var slots = new TrapSlotState[TrapIds.Length];

            for (int i = 0; i < TrapIds.Length; i++)
            {
                slots[i] = new TrapSlotState(
                    slotIndex: i,
                    trapId: TrapIds[i],
                    remainingCount: TrapCountPerKind,
                    maxCount: TrapCountPerKind,
                    canPlace: false);
            }

            return slots;
        }
    }
}
