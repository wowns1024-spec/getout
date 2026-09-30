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
        /// <b>지금은 비어 있는 것이 맞다.</b> 인게임 지급은 <c>NetworkMatchSpawner</c> 하나뿐인데
        /// 로비에는 그것이 없다 — 준비 시간이 없으니 아무도 함정을 받지 않는다. 위 규칙을 그대로
        /// 따르면 목록은 비어야 한다.
        /// </para>
        ///
        /// <para>
        /// <b>이 목록이 <c>TrapKind</c> 를 따라갈 필요는 이제 없다.</b> 예전에는 손으로 적은 사본이라
        /// (어셈블리 방향이 Interaction → Network 라 enum 을 볼 수 없다) 종류가 늘 때 같이 늘려야 했고,
        /// 그 사각지대를 <c>GetOut.Interaction.Tests</c> 가 「카탈로그 함정 식별자 = <c>TrapKind</c> 에서
        /// <c>None</c> 을 뺀 전부」로 막았다(J3 합의 2026-09-03). 목록을 비우면서 그 고정도 「로비는
        /// 함정을 싣지 않는다」로 뒤집었다 — 대조는 여전히 enum 을 소유한 쪽에 있다.
        /// </para>
        ///
        /// <para>
        /// <b>로비에 함정을 되살릴 때는 그 테스트와 계약 12.6 이 함께 움직인다.</b> 둘 중 하나만 고치면
        /// 목록과 근거가 어긋난 채 남는다.
        /// </para>
        /// </summary>
        private static readonly string[] TrapIds =
        {
            // <b>비어 있는 것이 지금의 사실이다</b>(사용자 확정 2026-09-20).
            //
            // 로비에서 함정을 깔지 않기로 했다(2026-09-18) — 축구장 바닥에 표면 분류(TrapSurface)가
            // 없어 설치가 전부 InvalidTrapSurface 로 거부되고, 붕괴는 타일과 낙차까지 요구한다.
            // 자유 칸은 근접 무기(방망이)가 대신 채운다.
            //
            // 위 문단이 이 목록의 규칙("병합된 인게임 지급과 같은 것만 적는다")을 그대로 따른 결과다 —
            // <b>로비에서는 아무도 함정을 지급받지 않는다.</b> 지급은 NetworkMatchSpawner 뿐이고 로비에는
            // 그것이 없다. 일곱 줄을 남겨 두면 UI 가 쓸 수 없는 함정 HUD·휠을 그린다(2026-09-20 실기).
            //
            // <b>되살릴 때는 세 곳이 같이 움직인다.</b>
            //   ① 이 목록
            //   ② LobbyLoadoutCatalogConsistencyTests — 이 목록의 내용을 고정한다.
            //      근거는 계약 12.6("로비 함정 최대 수량은 인게임 지급 수량과 같다")
            //   ③ LobbyLoadoutCatalogTests — 번호 규칙과 「비어 있다」를 고정한다
            //
            // ★ 여기에 원래 「두 곳」이라 적혀 있었고 ③ 이 빠져 있었다. 목록을 비운 커밋이
            //   ③ 을 안 고쳐서 Network 테스트 셋이 09-21 부터 빨간 채로 있었다.
            //   <b>자리를 셀 때는 이 목록을 읽는 시험을 전부 센다</b> — 어셈블리가 갈려 있어
            //   (Interaction.Tests · Network.Tests) 한쪽만 보면 나머지가 안 보인다.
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
