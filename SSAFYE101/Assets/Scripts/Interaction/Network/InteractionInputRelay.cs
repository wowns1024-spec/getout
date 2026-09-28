using System;
using System.Collections.Generic;
using Fusion;
using Fusion.Addons.KCC;
using GetOut.Core;
using GetOut.Network;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 입력 해석 어댑터 — Fusion 입력(PlayerInputData)의 상호작용 버튼을 심판 호출로 옮긴다.
    // 플레이어 아바타 프리팹에 붙는다(입력 권한 오브젝트가 GetInput의 주소다).
    //
    // 경계: 입력 수집(키 → PlayerInputData, 클라이언트)은 Player 담당의
    // CollectInput(NetworkInput)이 맡기로 합의됐고(2026-08-28), 이 클래스는 Host에서
    // 도착한 입력을 "어느 심판에게 무슨 요청인가"로 해석하는 쪽만 맡는다.
    // 판정·상태 확정은 각 심판(NetworkHoldAuthority 계열)이 한다 — 여기는 배달만.
    //
    // 되돌아오는 길도 여기다: 심판이 거부·취소하면 컨텍스트(NotifyDenied)를 거쳐 요청자의
    // 릴레이가 그 클라이언트 한 명에게 RPC로 사유를 보낸다(HostNotifyDenied). 이 컴포넌트가
    // 통로인 이유는 입력 권한자 = 요청자라 RpcTargets.InputAuthority가 곧 수신자이기 때문이다.
    //
    // 버튼 해석(키 배정 확정 2026-09-02, 손 선택 A안 확정 2026-09-06):
    //   Interact(E)  십자선 아래(눈→시선 구 캐스트) 첫 번째 "내 역할로 성립하는 대상"에 눌림·뗌 배달
    //                (역할 분리 2026-09-06 — IHostInteractable.IsCandidateFor). 탑승 중이면 자동차가 출발 홀드로 분기.
    //   Drop(Q)      문맥 분기 — 탑승 중이면 하차, 돈보따리 운반 중이면 내려놓기,
    //                아니면 자유 칸의 일반 장비 드롭. 셋 다 즉시형이라 상승 에지 한 번.
    //   Slot1~4(숫자키) 손에 들 무기 칸 — 1 기본 무기, 2 자유 칸(비어도 고를 수 있다 — 맨손), 3·4 예약(EmptySlot).
    //                함정을 들고 있었으면 집어넣는다. 도구(빠루·가위·락픽)도 들 수는 있지만 좌클릭은 무응답.
    //   함정 휠(G)   종류 선택은 UI가 휠을 그리고 뗌 순간의 결과만 RPC로 보낸다(RequestHoldTrap).
    //                꺼내는 순간이 곧 설치 미리보기(설치 모드)다 — E 진입 단계가 없다(A안).
    //   Fire(좌클릭)  손에 함정이면 설치 확정(배치 시작), 무기면 공격, 도구·빈손이면 NoWeapon.
    //   AltFire(우클릭) 설치 진행 중이면 취소(미리보기는 남는다), 아니면 함정을 집어넣는다(기본 무기로).
    //   가위 전달은 기능이 없다 — Q로 떨구고 상대가 E로 줍는다.
    //   금고 미니게임(조작 권한자만): 1단계 다이얼 추측은 UI가 RequestSafeDialGuess(문자열)로 보낸다 — RPC(입력 권한자 → Host,
    //                틱당 1건). 2단계 자물쇠(타이밍 바)·3단계 연타는 스페이스바(Jump 비트)의 상승 에지를 입력 틱과 함께 금고에
    //                배달한다(HostPressMinigameKey) — 판정은 Host(사용자 확정 2026-09-07). 우클릭은 조작 중이면 조작 모드 이탈.
    //                Jump 비트는 조작 중이 아니면 여기서 읽지 않는다(점프는 Player 몫).
    //   손 바꾸기(숫자키·휠·집어넣기)는 수면·행동 불가·기절·속박 중엔 막힌다(HandSelection.CanChangeHand) — "장비 사용"이다.
    //   돈보따리 운반 중엔 함정을 들 수 없고 들고 있던 함정 손은 기본 무기로 돌아간다(함정 슬롯 잠금, 사용자 확정 2026-09-06).
    //
    // 손(HeldSlot·HeldTrapKind)은 여기 복제된다 — HUD가 "든 것"을 읽는 자리. 확정은 Host. 재고가 바뀌면
    // (드롭·자동 교환·설치 완료·이탈) 매 틱 재검증으로 손을 되돌린다(HandSelection.Revalidate).
    // 숫자키(1~4)는 <b>Player 의 입력 비트로만 온다</b>(계약 v1.2, Slot1~4 = 6~9, Network가 append). 릴레이가
    // 키보드를 직접 읽던 임시 경로는 지웠다(사용자 결정 2026-09-15 — 경로는 하나만). 읽어도 되는 자리인지는
    // 이름으로 정한다(SlotButtonMask). 휠 홀드 비트(G)는 UI만 읽으니 여기서는 안 쓴다. RequestHoldSlot(RPC)은
    // 하네스·UI 가 쓰는 통로라 남는다.
    //
    // 대상 식별은 조준층(AimProbe — 눈→시선 구 캐스트, 거리순 히트) 한 프리미티브로 한다(조준층 통일, 사용자 확정
    // 2026-09-06 밤): 원거리는 두께 0·사거리, 근접은 두께 0.5·2m, E는 두께 0.35·4m. 히트의 분류(대상/통과/막힘)와
    // 고르는 규칙은 코어(AimClassification·AimSelection)에 있고 EditMode가 고정한다. 레지스트리(컨텍스트)는 후보
    // 집합으로 남고 "무엇을 고르나"만 원뿔 최근접에서 십자선 아래 첫 히트로 바뀌었다 — 손맛이 나쁘면 E만 원뿔로
    // 되돌릴 여지를 둔다. 유효 거리·시야 판정은 여전히 각 심판의 규칙 객체가 스냅샷으로 다시 검증한다
    // (클라이언트 조준을 믿지 않는 Host 재검증 문법).
    public sealed class InteractionInputRelay : NetworkBehaviour, IInteractionStateQuery
    {
        // E 조준의 두께(구 캐스트 반경, m)와 사거리(m). 사거리는 심판 유효 거리(3m, 아바타 원점↔대상 원점)보다
        // 넉넉하게 — 여기서 잘리면 무응답(NoTarget)이고, 심판에서 잘리면 "거리 밖" 사유가 나온다. 손맛(두께)은
        // 다중 아바타 하네스에서 조정한다.
        // 임시 — 함정 휠(UI)이 오기 전까지 T(함정 종류 순환)를 여기서 직접 읽는다. ReadTemporaryTrapKey 참조.
        // 숫자키 1~4는 더 이상 여기서 읽지 않는다 — Player 비트만이 손을 바꾼다.
        [SerializeField] private bool _temporaryHandKeys = true;
        [SerializeField] private float _interactCastRadius = 0.35f;
        [SerializeField] private float _interactCastRange = 4f;
        // 눈 = 아바타의 카메라(AimProbe). 피치까지 본다 — 발밑 장비는 내려다봐야 잡힌다(사용자 확정 2026-09-04).
        // Host는 다른 피어의 카메라 자세도 안다: Player의 Pitch·Yaw가 [Networked]라 Render가 매 프레임 적용한다.
        private AimProbe _aim;
        [SerializeField] private InteractionLedgerContext _context;

        // 바닥 유효 위치 측정("전방 우선, 막히면 발밑 폴백") — 드롭 자리(Q). 설치 자리는 조준층이 잰다.
        // 비워두면 Environment 레이어(InteractionLayers). 그마저 없으면 측정 없이 전방 지점을 유효로 본다.
        [SerializeField] private LayerMask _groundLayers;
        [SerializeField] private float _forwardDropDistance = 1f;
        [SerializeField] private float _groundProbeHeight = 1f;
        [SerializeField] private float _groundProbeDepth = 3f;

        // <b>내려놓을 자리를 「주울 때와 같은 눈높이」로 본다.</b> 획득 시야 검사가 쓰는 값과 같아야 한다
        // (ActorSnapshotProbe 의 sightProbeHeight — 장비·문·금고 전부 1m). 여기만 다르면 「놓을 수는 있는데
        // 못 줍는 자리」가 생긴다(IsReachable 주석).
        [SerializeField] private float _dropSightHeight = 1f;

        // <b>팔이 닿는 거리</b>(눈에서 m) — 이 안의 바닥 물건은 앞이 가려도 집는다(NearestReachablePickup).
        // 획득 규칙의 유효 거리(3m, 발밑 기준)보다 짧게 둔다 — 「손을 뻗어 집는다」가 성립하는 만큼만이다.
        [SerializeField] private float _pickupReachRange = 2f;

        // 이 아바타가 사는 씬 — UI가 읽는 정적 표면들의 키다(멀티피어 격리).
        private int SceneHandle => gameObject.scene.handle;

        private IHostInteractable _target;
        private NetworkTrapPlacementAuthority _trapPlacement;
        private NetworkButtons _previousButtons;
        private bool _contextWarned;
        // RPC로 온 손 요청(숫자키·휠)은 틱당 1건만 받는다 — 숫자키 비트의 "한 틱에 한 손"과 같은 규칙.
        // 초과분은 통지 없이 버린다: 거부마다 RpcDenied를 되돌리면 쏟아내는 클라이언트(버그·변조)에 Host가
        // 같은 양을 되쏘는 증폭이 생긴다. 사람 손은 한 틱(≈16ms)에 두 번 못 누르므로 정상 입력은 안 잘린다.
        private int _lastHandRequestTick = -1;

        // 계약 v1.2 요청분 — PlayerInputButton에 append될 자리(Slot1 = 6, Slot2 = 7, Slot3 = 8, Slot4 = 9).
        //
        // 착륙 전에는 이 비트를 읽지 않는다. NetworkButtons는 32비트 묶음이고 enum 값은 비트의 "자리 번호"라,
        // Network가 6번을 Slot1이 아닌 다른 버튼(앉기 등)으로 먼저 append하면 그 키가 조용히 손을 1번으로 바꾼다 —
        // 컴파일도 되고 경고도 없다. 그래서 값이 아니라 **이름**으로 착륙을 확인한다(SlotButtonContract — 순수 규칙,
        // EditMode 고정): enum의 6번 자리 이름이 "Slot1"일 때만 그 비트를 읽는다. Network가 요청대로 append하면
        // 코드 수정 없이 켜지고, 다른 뜻으로 쓰면 꺼진 채로 남는다.
        //
        // <b>이름은 "읽어도 되는가"만 답한다. "오고 있는가"는 답하지 못한다.</b> 이름이 착륙해도 입력 어댑터가
        // 그 비트를 채우지 않으면 값은 영영 0이고, 그러면 숫자키 손 전환은 그냥 안 된다 — 다른 우회로는 없다
        // (2026-09-15 사용자 결정: 경로는 Player 비트 하나만. 비트가 오는지는 하네스 I 가 잰다).
        private const int Slot1Button = 6;
        private const int SlotButtonCount = 4;
        private static readonly int SlotButtonMask =
            SlotButtonContract.DetectMask(typeof(PlayerInputButton), Slot1Button, SlotButtonCount);

        // 손 — 좌클릭의 뜻. 기본값 0 = 기본 무기(경기 시작에 전원 지급). 함정일 때만 종류가 있다.
        [Networked] public byte HeldSlotState { get; private set; }
        [Networked] public byte HeldTrapKindState { get; private set; }
        // 읽는 쪽은 이 세 갈래를 구별하지 않는다 — 예측이 걸려 있으면 예측값, 아니면 정본이다.
        // 예측은 <b>자기 아바타를 보는 클라이언트 피어</b>에서만 산다(아래 예측 묶음 주석).
        public HandSlot HeldSlot => _slotPredicted ? _predictedSlot : (HandSlot)HeldSlotState;
        public TrapKind HeldTrapKind => _slotPredicted ? TrapKind.None : (TrapKind)HeldTrapKindState;
        // 손의 무기 종류 — 클라이언트 십자선이 "좌클릭이 무엇을 쏘는가"를 알아야 하는데 인벤토리는 Host 장부라 복제한다.
        // EquipmentKind에 None이 없어(0 = 마취총) 종류+1을 싣고 0을 "무기 아님"(함정·도구·빈손)으로 쓴다.
        // Host가 매 틱 손·재고에서 다시 계산한다(SyncHeldEquipmentKind).
        // 손 칸에 든 장비 종류(+1, 0 = 없음 — EquipmentKind에 None이 없어서). 무기만이 아니라 도구
        // (빠루·가위·락픽)도 담는다 — 표시(HeldItem)가 도구를 든 손도 그려야 하기 때문이다. 무기인지는
        // 읽는 쪽이 WeaponUseRule.IsWeapon으로 따로 본다(십자선이 이미 그렇게 한다).
        [Networked] public byte HeldEquipmentKindState { get; private set; }
        // 예측 중에는 그 칸에 이미 복제돼 있는 종류를 쓴다 — 칸별 종류가 따로 복제되므로 추측이 아니라 사실이다.
        private byte HeldEquipmentKindNow => _slotPredicted
            ? (_predictedSlot == HandSlot.BasicWeapon ? BasicWeaponKindState : FreeSlotKindState)
            : HeldEquipmentKindState;
        public bool HasHeldEquipment => HeldEquipmentKindNow != 0;
        public EquipmentKind HeldEquipmentKind => (EquipmentKind)(HeldEquipmentKindNow - 1);

        /// <summary>
        /// 가위를 <b>가지고 있는가</b>(Host, 매 틱). 손에 들었는지가 아니라 보유다.
        ///
        /// <para>
        /// 구조 규칙이 보는 것이 보유이기 때문이다 — <c>ScissorsRescueRule</c> 은
        /// <c>actor.Equipment &amp; EquipmentFlags.Scissors</c> 로 판정하고, 손은 안 본다.
        /// 손에 든 것(<see cref="HeldEquipmentKindState"/>)으로 대신 가르면 가위를 가방에 둔 도둑에게
        /// 「가위 필요」라고 적게 된다.
        /// </para>
        ///
        /// <para>
        /// <b>자기 것만 복제한다.</b> 장비 장부는 Host 것이라 클라이언트는 자기 보유도 모른다 —
        /// 함정 수량(<c>TrapCountsState</c>)을 자기 것만 내보낸 것과 같은 이유·같은 방식이다.
        /// 남의 가위 유무는 화면에 쓸 일이 없다.
        /// </para>
        /// </summary>
        [Networked] public NetworkBool HasScissorsState { get; private set; }

        /// <summary>
        /// 케이블타이 보유 수(Host, 매 틱). 집주인 HUD 띠의 케이블타이 칸이 읽는다(UI 요청 2026-09-18).
        ///
        /// <para>
        /// 가위와 같은 사정이다 — 장비 장부는 Host 것이라 클라이언트는 자기 보유도 모른다.
        /// 남의 수량은 화면에 쓸 일이 없으므로 자기 것만 복제한다.
        /// 한도가 <c>_cableTieMaxStack</c> 이라 byte 로 충분하다.
        /// </para>
        /// </summary>
        [Networked] public byte CableTieCountState { get; private set; }

        // 공격 승인 신호 — Player가 공격 모션을 쏘는 자리(IInteractionStateQuery, Core). 순번은 Host가 좌클릭을
        // 허가할 때마다 올리고(HandleAttack), 무기는 그 승인에 쓴 것을 같이 싣는다. 둘 다 복제값이라 한 스냅샷에
        // 같이 도착하고 남의 아바타에서도 읽힌다(3인칭 모션).
        //
        // 왜 사건(RPC)이 아니라 상태인가: 거부·취소 통지는 요청자 한 명에게만 가는 RPC지만, 공격 모션은 모든 피어가
        // 그려야 한다. 피격 모션이 Health 감소를 보고 도는 것과 같은 문법으로 두면 Player 쪽에 새 개념이 안 는다.
        // 순번이 byte 인 이유도 같다 — Player는 "값이 바뀌었다"만 보면 되고, 래핑해도 바뀐 것은 바뀐 것이다.
        [Networked] public byte AttackSequenceState { get; private set; }
        [Networked] public byte AttackWeaponState { get; private set; }
        public byte AttackSequence => _attackPredictionLive ? _exposedAttackSequence : AttackSequenceState;
        public HeldItemKind AttackWeapon =>
            (HeldItemKind)(_attackPredictionLive ? _exposedAttackWeapon : AttackWeaponState);

        // 그 공격의 재사용 대기(초) — Player가 클립 재생 속도를 대기 시간에 맞추는 데 쓴다.
        // 복제하지 않는다: 무기 설정은 씬이 들고 있어 모든 피어가 같고, 십자선이 이미 같은 설정에서 사거리를 읽는다
        // (최대 탄 수를 복제하지 않는 것과 같은 판단). 컨텍스트가 아직 없거나 공격 전이면 0이다.
        public float AttackRecoverySeconds =>
            _context != null && HeldItemMapping.TryToEquipment(AttackWeapon, out EquipmentKind attackKind)
            && WeaponUseRule.IsWeapon(attackKind)
                ? _context.WeaponRule.Settings.ReuseSecondsFor(attackKind)
                : 0f;

        // 케이블타이를 대는 중인가 — 표시 전용(HeldItem 이 읽는다). 복제값이라 남의 손도 모든 피어에서 보인다.
        [Networked] public NetworkBool ApplyingCableTieState { get; private set; }

        // 지금 걸린 행동 불가를 무엇이 걸었나(IncapacitationCause) — 개인 상태 표시(B4a)가 읽는다(-452).
        // 종류·남은 시간은 Player 것이지만 원인은 거는 쪽인 우리만 안다. 장부는 Host 것이라 복제한다.
        [Networked] public byte IncapacitationCauseState { get; private set; }

        // 좌석 번호 + 1 — 0 은 「안 타고 있다」(423). 자세는 복제하지 않는다. 번호만 보내고 앵커는 각 피어가
        // 자기 자동차에서 찾는다 — 자동차 트랜스폼이 이미 복제되므로 출발 연출 1초 동안에도 좌석이 정확히 따라간다.
        [Networked] public byte SeatSlotState { get; private set; }

        // 금고 조작 중인가 — Player가 점프(스페이스바)를 무시할지 묻는 조회(IInteractionStateQuery, Core). 금고 장부는 Host 것이라
        // Host가 매 틱 다시 계산해 복제한다(SyncOperatingSafe) — 클라이언트의 자기 아바타에서도 읽힌다.
        [Networked] public NetworkBool OperatingSafeState { get; private set; }

        // 함정 보유 수량 복제(Host, 매 틱) — 인덱스가 곧 TrapKind 값이다(0번 = None, 안 쓴다).
        //
        // 장부(TrapInventory)는 Host 것만 채워진다. 집주인이 Host 가 아니면 자기 화면이 자기 수량을
        // 모르므로 UI 휠이 그릴 것이 없다 — 그래서 자기 것만 여기로 복제한다. 남의 수량은 UI 가 알 필요가 없다.
        // 한도가 28 이라 byte 로 충분하다. 칸은 종류 수(4)보다 넉넉히 둔다 — 종류가 늘어도 계약이 안 바뀐다.
        private const int TrapCountCapacity = 8;

        [Networked, Capacity(TrapCountCapacity)] private NetworkArray<byte> TrapCountsState { get; }

        // 함정을 쓸 수 있는 역할인가(Host, 매 틱). 수량이 0 인 것과 "애초에 쓸 수 없다"는 다른 화면이라
        // 수량으로 대신하지 않는다.
        [Networked] public NetworkBool CanUseTrapsState { get; private set; }

        // 발행용 스냅샷 — 매 프레임 새로 만들지 않는다(금고 화면의 추측 기록과 같은 문법).
        private readonly List<TrapLoadoutEntry> _loadoutSnapshot = new List<TrapLoadoutEntry>();
        // 조작이 끝난 <b>직후 잠깐</b>도 참으로 둔다 — 마지막 스페이스가 점프로 새지 않게.
        //
        // ★ 단계가 끝나는 순간이 정확히 그 자리다. 2단계 마지막 성공·3단계 게이지 완료는 스페이스를
        // 연타하는 중에 일어나고, 그 틱에 OperatingSafeState 가 내려간다. 사람 손은 거기서 바로 멎지
        // 않으므로 뒤이은 한두 번이 Player 로 흘러 금고 앞에서 펄쩍 뛰었다(사용자 지적 2026-09-18).
        //
        // 유예로 푸는 이유 — 단계 전이는 Host 가 정하고 손이 멎는 시점은 사람이 정한다. 둘을 맞출
        // 방법이 없으니 「끝난 뒤 짧은 창 동안은 여전히 금고의 것」으로 본다. 0.2초는 연타 상한
        // (초당 10회, _openTapMinIntervalTicks 6)의 두 배라 남은 한두 번을 덮는다.
        //
        // <b>점프를 영구히 막지 않는다.</b> 창이 지나면 평소대로 돌아온다 — 조작을 마친 사람이
        // 그 자리에서 못 뛰면 그건 다른 버그다.
        // ★ <b>시간만으로는 못 막는다</b>(실기 2026-09-21: "2단계는 막히는데 3단계 누르다 보니 열리면서
        //   점프함"). 3단계는 <b>연타</b>라 손이 초당 열 번 넘게 오간다 — 0.2초 창은 그중 한두 번만
        //   덮고, 창이 지난 뒤의 다음 누름이 그대로 점프로 나간다. 2단계는 한 박자씩 누르니 창 안에
        //   들어와 막혔던 것이고, 그래서 단계마다 결과가 달랐다.
        //
        //   그래서 <b>손을 뗄 때까지</b> 막는다. 조작이 끝난 순간 걸쇠를 걸고, 스페이스가 <b>한 번이라도
        //   떨어진 것을 본 뒤에</b> 푼다 — 연타 속도와 무관하게 정확하다. 창은 걸쇠를 못 거는 경우
        //   (입력이 안 오는 피어)의 받침으로 남긴다.
        private const float SafeJumpGraceSeconds = 0.2f;

        // 걸쇠가 영영 안 풀리지 않게 두는 상한. 손을 계속 쥐고 있어도 이만큼 지나면 놓아준다 —
        // "조작을 마친 사람이 그 자리에서 못 뛰면 그건 다른 버그다"가 그대로 유효하다.
        private const float SafeJumpLatchMaxSeconds = 2f;

        // ★ <b>떨어진 순간이 아니라 손이 멎은 것을 본 뒤에 푼다</b>(실기 2026-09-22: "연타하고 나서 자꾸
        //   점프가 샌다"). 3단계 연타는 탭 사이마다 스페이스가 떨어진다 — 「한 번이라도 떨어지면」으로
        //   풀면 완료 뒤 첫 탭 사이(50ms)에 걸쇠가 풀리고 다음 탭이 점프로 나간다. 연타 간격(초당 10회,
        //   100ms)보다 긴 시간 동안 <b>연속으로</b> 안 누른 것을 봐야 손이 멎은 것이다.
        private const float SafeJumpSettleSeconds = 0.3f;

        private bool _wasOperatingSafe;
        private float _safeReleasedAt = float.NegativeInfinity;
        private bool _safeJumpLatched;     // 조작이 끝났고 아직 손이 멎지 않았다
        private bool _jumpHeld;            // 이 피어의 이번 틱 스페이스 상태(SampleJumpHeld)
        private float _jumpReleasedAt = float.NegativeInfinity;   // 마지막으로 스페이스가 떨어진 시각

        // 스페이스를 쥐고 있는지 읽는다 — <b>입력 권한자와 상태 권한자 둘 다에서</b>.
        //
        // ★ 입력 권한자에서만 읽으면 <b>클라이언트 아바타의 점프가 Host 에서 샌다</b>(실기 2026-09-22
        //   "여전히 점프한다"). 이동은 Host 가 권한자로 시뮬레이션하고 클라는 예측·정정을 받는데, Host 쪽
        //   릴레이 사본에는 걸쇠가 없어(샘플링을 안 하니 _jumpHeld 가 늘 거짓) Host 가 연타 입력으로
        //   점프를 확정하고 클라는 그 결과로 정정됐다. Host 자기 아바타는 입력 권한자라 걸렸고, 그래서
        //   집주인(Host)으로는 안 새고 도둑(클라)으로만 샜다. Host 는 FixedUpdateNetwork 에서 GetInput 으로
        //   그 아바타의 입력을 받으므로 같은 자리에서 같은 걸쇠를 건다.
        // 리심 틱에서 다시 읽어도 같은 값이라 해는 없지만, 앞으로 나아가는 틱만 보는 편이 뜻이 분명하다.
        private void SampleJumpHeld()
        {
            if (Object == null || Runner == null || !Runner.IsForward
                || (!Object.HasInputAuthority && !Object.HasStateAuthority))
            {
                return;
            }
            if (GetInput(out PlayerInputData input))
            {
                bool held = input.Buttons.IsSet((int)PlayerInputButton.Jump);
                if (_jumpHeld && !held)
                {
                    _jumpReleasedAt = Time.unscaledTime;
                }
                _jumpHeld = held;
            }
            // 전이·해제 판단을 틱에서도 돌린다 — Player 는 FixedUpdateNetwork 에서 IsOperatingSafe 를 읽으므로
            // Render 에서만 걸쇠를 걸면 상태가 내려간 첫 틱의 누름이 걸쇠보다 먼저 지나간다.
            TickSafeJumpGrace();
        }

        // Render(입력 권한자에서만 돈다)에서 매 프레임 부른다 — 점프를 판단하는 그 피어가 여기다.
        private void TickSafeJumpGrace()
        {
            bool operating = OperatingSafeState;
            if (_wasOperatingSafe && !operating)
            {
                _safeReleasedAt = Time.unscaledTime;
                _safeJumpLatched = true;   // 손을 뗄 때까지 막는다
            }
            _wasOperatingSafe = operating;
            if (!_safeJumpLatched)
            {
                return;
            }
            float now = Time.unscaledTime;
            bool settled = !_jumpHeld && now - _jumpReleasedAt >= SafeJumpSettleSeconds
                && now - _safeReleasedAt >= SafeJumpSettleSeconds;
            if (settled || now - _safeReleasedAt >= SafeJumpLatchMaxSeconds)
            {
                _safeJumpLatched = false;
            }
        }

        public bool IsOperatingSafe => OperatingSafeState
            || _safeJumpLatched
            || Time.unscaledTime - _safeReleasedAt < SafeJumpGraceSeconds;

        // 속박 조회(IInteractionStateQuery, Core) — 사실은 Host 의 속박 장부가 들고, 우리는 아바타에 붙은
        // 복제 사본을 그대로 넘긴다. 새 복제 상태를 만들지 않는다 — 개인 상태 표시도 같은 값을 읽는다.
        public bool IsRestrained => RestraintAuthority != null && RestraintAuthority.IsRestrained;

        // 무기 두 칸의 실물·잔탄 복제(Host, 매 틱) — 무기·탄약 HUD 가 읽는 자리(WeaponLoadoutFeed).
        //
        // 탄약 장부(WeaponAmmoLedger)는 Host 것만 채워진다 — 클라이언트는 자기 잔탄도 모른다. 함정 수량과 같은
        // 이유로 자기 배우의 두 칸만 복제한다. 손이 아니라 칸을 복제하는 이유: "맵에서 별도로 획득한 마취총과
        // 테이저건은 드롭, 전달, 자동 교환 후에도 해당 무기 인스턴스의 남은 탄약을 그대로 유지한다" — 든 칸만
        // 보내면 그 유지가 UI 기억에 기대게 된다. 종류는 +1(0 = 빈 칸, EquipmentKind 에 None 이 없어서),
        // 잔탄은 원거리만 실제 값이고 근접·도구는 0 이다(탄약 개념이 없다 — 표시는 UsesAmmo 가 가른다).
        // 기본 무기 ItemId 가 0 이면 아직 지급 전이다 — 표면은 그때 Hidden 이다.
        [Networked] public int BasicWeaponItemIdState { get; private set; }
        [Networked] public byte BasicWeaponKindState { get; private set; }
        [Networked] public byte BasicWeaponAmmoState { get; private set; }
        // 최대 탄약도 복제한다 — 마취총은 명부가 선 뒤 도둑 수 × 3 으로 정해져(Host 장부) 클라이언트
        // 설정값(6)과 다르다. 잔탄만 보내면 HUD 가 3/6·12/6 을 그린다(사용자 지적 2026-09-22).
        [Networked] public byte BasicWeaponMaxAmmoState { get; private set; }
        [Networked] public int FreeSlotItemIdState { get; private set; }
        [Networked] public byte FreeSlotKindState { get; private set; }
        [Networked] public byte FreeSlotAmmoState { get; private set; }
        [Networked] public byte FreeSlotMaxAmmoState { get; private set; }

        // 좌석 조회(IInteractionStateQuery, Core) — Player 가 탑승 중 아바타를 좌석으로 옮기는 자리다.
        // 자리를 못 찾으면 제자리를 답한다 — 아바타가 원점으로 순간이동하는 것보다 그 자리에 서 있는 편이 낫다.
        public bool IsSeated => SeatSlotState > 0;

        public Vector3 SeatPosition => TryGetSeatAnchor(out Transform anchor) ? anchor.position : transform.position;

        public Quaternion SeatRotation => TryGetSeatAnchor(out Transform anchor) ? anchor.rotation : transform.rotation;

        // <b>탄 자리</b> — 자동차 어댑터가 탑승을 허가한 그 순간의 아바타 자리를 적어 둔다.
        //
        // 좌석 장부가 아니라 <b>배우의 복제 상태</b>에 둔다. 좌석은 내리는 순간 비는데 아바타를 옮기는
        // Player 는 바로 그 틱에 이 값을 읽기 때문이다(IInteractionStateQuery.SeatExitPosition 주석).
        [Networked] private Vector3 SeatExitState { get; set; }

        public Vector3 SeatExitPosition => SeatExitState == Vector3.zero ? transform.position : SeatExitState;

        // Host 전용 — 자동차 어댑터(NetworkCarAuthority)가 탑승 확정 직후에 부른다.
        public void HostRememberSeatExit(Vector3 position)
        {
            if (Object != null && Object.HasStateAuthority)
            {
                SeatExitState = position;
            }
        }

        private bool TryGetSeatAnchor(out Transform anchor)
        {
            anchor = null;
            if (SeatSlotState == 0 || Runner == null)
            {
                return false;
            }
            NetworkCarAuthority car = NetworkCarAuthority.FindInRunner(Runner);
            return car != null && car.TryGetSeatAnchor(SeatSlotState - 1, out anchor);
        }

        // 손에 든 것 — Player가 손 소켓에 붙일 모델을 고르는 조회(IInteractionStateQuery, Core).
        // 우리 값 셋(손 칸·장비 종류·함정 종류)을 하나로 접어 낸다. 전부 복제값이라 모든 피어에서 읽힌다.
        public HeldItemKind HeldItem
        {
            get
            {
                // 돈보따리가 가장 먼저다 — 운반 중에는 무기도 함정도 잠기므로(함정 슬롯 잠금·무기 사용
                // 차단) 손에 있을 수 있는 것이 자루뿐이다. 값은 돈보따리 어댑터의 복제 상태라
                // (CarrierActorId) 모든 피어에서 같은 답이 나온다 — 우리가 따로 복제하지 않는 이유다.
                //
                // 손에 안 들리면 운반 중인지 본인이 알 수 없었다(사용자 지적 2026-09-17). 등 뒤에 붙던
                // 자루는 1인칭에서 영영 시야 밖이다.
                if (IsCarryingMoneyBag)
                {
                    return HeldItemKind.MoneyBag;
                }
                // 카바리 — 케이블타이는 일반 칸이 아니라 전용 슬롯에 중첩되어(EquipmentKind 주석) 손 칸에 오를 길이
                // 없다. 그런데 3초 홀드 내내 빈손이면 무엇을 하는 중인지 남의 화면에 안 보인다(사용자 확정 2026-09-16).
                // 대는 동안만 손에 쇥여 준다 — 표시뿐이라 장부도 재고도 건드리지 않는다.
                if (ApplyingCableTieState)
                {
                    return HeldItemKind.CableTie;
                }
                if (HeldSlot == HandSlot.Trap)
                {
                    return HeldItemMapping.FromTrap(HeldTrapKind);
                }
                return HasHeldEquipment ? HeldItemMapping.FromEquipment(HeldEquipmentKind) : HeldItemKind.None;
            }
        }

        // 내가 돈보따리를 나르는 중인가(전 피어). 장부(MoneyBagLedger)는 Host 것이라 묻지 않고
        // 어댑터의 복제 상태를 읽는다 — 어댑터 등록도 모든 피어에서 일어난다(NetworkMoneyBagAuthority.Spawned).
        //
        // 0 을 먼저 거른다 — 「운반자 없음」도 0 이고 입력 권한자가 없는 아바타의 배우 번호도 0 이라,
        // 그냥 비교하면 아무도 안 든 자루가 그 아바타 손에 들린다.
        public bool IsCarryingMoneyBag
        {
            get
            {
                if (_context == null || _context.MoneyBagAuthority == null || Object == null)
                {
                    return false;
                }
                int carrierId = _context.MoneyBagAuthority.CarrierActorId;
                return carrierId != 0 && carrierId == ActorIds.From(Object.InputAuthority);
            }
        }

        public override void Spawned()
        {
            // 컨텍스트·조준층·설치 어댑터는 모든 피어가 쓴다 — Host는 판정에, 입력 권한자는 십자선 상태(Aim)에.
            if (_context == null)
            {
                _context = InteractionLedgerContext.FindInScene(gameObject.scene);
            }
            // 함정 설치 어댑터는 같은 아바타에 붙는다(배선 대장 — 아바타 부착 3종).
            _trapPlacement = GetComponent<NetworkTrapPlacementAuthority>();
            // 조준층 — 프리팹에 없으면 붙인다(눈 찾기뿐이라 자동 부착이 안전하다).
            _aim = AimProbe.GetOrAttach(gameObject);
            // 손에 든 것 3인칭 표시 — 같은 이유로 자동 부착이다(-416). 모든 피어에서 돈다:
            // HeldItem 이 복제 상태라 남의 아바타 손에 든 것이 내 화면에 보여야 한다.
            HeldItemHandView.GetOrAttach(gameObject);
            // 1인칭 팔 — 같은 이유로 자동 부착이다. 안에서 입력 권한자인지 가리고, 아니면 스스로 꺼진다.
            FirstPersonArmsView.GetOrAttach(gameObject);
            // 총구 섬광·탄선 — 같은 이유로 자동 부착이다. 모든 피어에서 돈다:
            // 공격 순번이 복제 상태라 남이 쏘는 것도 내 화면에 보여야 한다.
            MuzzleFlashView.GetOrAttach(gameObject);
            // UI가 보내는 요청을 받는다(입력 권한자만).
            SubscribeUiRequests(true);
            if (!HasStateAuthority)
            {
                return;
            }
            _context?.RegisterRelay(Object.InputAuthority, this);
            HookFeedFailureLog();
        }

        // UI가 보내는 요청(함정 휠·금고 추측)을 받는다. 입력 권한자만 구독하고 자기 씬만 처리한다 —
        // 남의 아바타가 내 UI의 입력을 대신 쏘면 안 된다.
        private void SubscribeUiRequests(bool on)
        {
            if (Object == null || !Object.HasInputAuthority)
            {
                return;
            }
            if (on)
            {
                InteractionInputRequests.HoldTrapRequested += HandleUiHoldTrap;
                InteractionInputRequests.SafeDialGuessRequested += HandleUiSafeDialGuess;
                InteractionInputRequests.ReleaseSafeOperationRequested += HandleUiReleaseSafeOperation;
            }
            else
            {
                InteractionInputRequests.HoldTrapRequested -= HandleUiHoldTrap;
                InteractionInputRequests.SafeDialGuessRequested -= HandleUiSafeDialGuess;
                InteractionInputRequests.ReleaseSafeOperationRequested -= HandleUiReleaseSafeOperation;
            }
        }

        private void HandleUiHoldTrap(int sceneHandle, TrapKind kind)
        {
            if (sceneHandle == SceneHandle) { RequestHoldTrap(kind); }
        }

        private void HandleUiSafeDialGuess(int sceneHandle, string guess)
        {
            if (sceneHandle == SceneHandle) { RequestSafeDialGuess(guess); }
        }

        private void HandleUiReleaseSafeOperation(int sceneHandle)
        {
            if (sceneHandle == SceneHandle) { RequestReleaseSafeOperation(); }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            SubscribeUiRequests(false);
            if (_context != null)
            {
                _context.UnregisterRelay(Object.InputAuthority, this);
            }
            // 내 아바타가 내려가면 십자선도 내린다 — 안 지우면 죽은 값이 화면에 남는다
            // (탈출로 몸이 제거되는 경로가 실제로 있다).
            // 게시자(this)를 넘긴다 — 같은 씬에 새 릴레이가 이미 게시했으면 이 늦은 정리는 그 값을 건드리지 않는다.
            if (Object != null && Object.HasInputAuthority)
            {
                AimStateFeed.Clear(SceneHandle, this);
                TrapLoadoutFeed.Clear(SceneHandle, this);
                WeaponLoadoutFeed.Clear(SceneHandle, this);
                ActorStatusFeed.Clear(SceneHandle, this);
                MoneyBagStatusFeed.Clear(SceneHandle, this);
                TrapWorkFeed.Clear(SceneHandle, this);
                InteractionHoldFeed.Clear(SceneHandle, this);
            }
        }

        // <b>천장 통과 중인가</b>(바운스 패드 -443/-458). Host 가 쓰고 모든 피어가 읽는다.
        //
        // <b>Physics.IgnoreCollision 은 복제되지 않는 로컬 설정</b>이다. 함정 감시는 Host 안에서만 도니까
        // Host 만 통과하고, 입력 권한 클라이언트는 자기 캡슐을 예측하며 <b>천장에 계속 부딪혔다</b> —
        // 두 시뮬레이션이 갈려 매 틱 교정이 들어가고, 그것이 화면에서는 순간이동·고무줄로 보였다
        // (사용자 지적 2026-09-21 "다른 함정은 호스트 클라이언트 고려해서 하고 있다").
        //
        // 그래서 <b>사실만 복제하고 적용은 피어마다</b> 한다 — 뷰가 구멍을 각자 여는 것과 같은 문법이다.
        [Networked] public NetworkBool CeilingPassing { get; set; }

        // <b>통과시킬 높이 띠</b>(월드 y). 함정 감시가 뚫는 천장 타일에서 계산해 함께 복제한다.
        //
        // 예전에는 「허리 위, 반경 3m」로 넓게 잡았다. 그러면 매달린 자리 근처의 <b>2층 벽</b>도 경계
        // 윗면이 허리보다 높아서 통과 대상에 들어간다 — 벽을 뚫고 밀려 나갈 수 있었다(위험 점검
        // 2026-09-21, 사용자 결정 "안전하게 가자"). 이제 <b>그 슬래브 두께 안에 걸친 것만</b> 통과한다.
        [Networked] public float PassBandMinY { get; set; }
        [Networked] public float PassBandMaxY { get; set; }

        private Collider[] _passBody;
        private readonly List<Collider> _passIgnored = new List<Collider>();
        // <b>실측(2026-09-21): 함정이 하나도 없는 맵에서 이미 최대 78 이다.</b> 바닥 타일 4,670 곳에서
        // 같은 상자를 돌려 센 값이라 32 는 <b>평소에도 잘리고 있었다</b>. 그 위에 아래가 더해진다 —
        // 구멍 한 칸마다 테두리 널빤지 실물이 스무 개 가까이 서고
        // (BounceCeilingView.SpawnPlankColliders) 반경 3m 상자가 그것을 통째로 쓸어 담는다 —
        // 같은 질의를 하는 함정 쪽은 이미 128 로 올려 뒀다(NetworkPlacedTrapAuthority.CeilingScratch).
        // 잘리면 널빤지 몇 개가 무시 목록에서 빠져 밀려 나가다 거기에 걸린다.
        private static readonly Collider[] PassScratch = new Collider[256];

        // 머리 주변에서 통과시킬 것 — 천장 타일·구멍 테두리 널빤지, 그리고 함정 실물(주먹 몸통).
        private const float PassRadius = 3f;
        // 발밑에서 이만큼 위부터만 통과 대상으로 본다(허리 높이). 밟고 선 바닥을 지키는 선이다.
        private const float PassFloorGuard = 1f;

        // 통과가 이만큼 이어지면 호스트가 스스로 끈다 — 끌 주체(함정 감시)가 사라졌을 때의 안전판이다.
        // 매달림 1초 + 낙하 여유를 크게 넘는 값이라 정상 흐름을 자르지 않는다.
        private const float CeilingPassWatchdogSeconds = 8f;

        [Networked] private int CeilingPassSinceTick { get; set; }

        private void TickCeilingPass()
        {
            if (CeilingPassing && HasStateAuthority)
            {
                if (CeilingPassSinceTick == 0)
                {
                    CeilingPassSinceTick = Runner.Tick;
                }
                else if (Runner.Tick - CeilingPassSinceTick
                         > Mathf.RoundToInt(CeilingPassWatchdogSeconds * Runner.TickRate))
                {
                    CeilingPassing = false;   // 누수 — 끌 주체가 사라졌다
                    CeilingPassSinceTick = 0;
                }
            }
            else if (!CeilingPassing && HasStateAuthority && CeilingPassSinceTick != 0)
            {
                CeilingPassSinceTick = 0;
            }
            if (CeilingPassing)
            {
                if (_passBody == null)
                {
                    var kept = new List<Collider>();
                    foreach (Collider c in GetComponentsInChildren<Collider>(false))
                    {
                        if (c != null && !c.isTrigger)
                        {
                            kept.Add(c);
                        }
                    }
                    _passBody = kept.ToArray();
                }
                Collider self = GetComponentInChildren<Collider>();   // KCC 아바타는 몸 콜라이더가 자식이다
                float feet = transform.position.y;
                float top = self != null ? self.bounds.max.y : feet + 2f;
                // <b>발밑은 절대 건드리지 않는다.</b> 상자를 발 아래까지 잡으면 서 있는 바닥까지 통과해
                // <b>세상 밖으로 떨어진다</b>(실기 2026-09-21 "맵 밖으로 떨어진다"). 상자는 허리 위부터,
                // 무시 대상도 <b>경계 윗면이 허리보다 높은 것</b>만 고른다 — 천장·위층 바닥·벽에 붙은
                // 함정 몸통이 그것이고, 발판은 어떤 경우에도 빠지지 않는다.
                float waist = feet + PassFloorGuard;
                Vector3 center = new Vector3(transform.position.x, (waist + top) * 0.5f + 0.8f, transform.position.z);
                Vector3 half = new Vector3(PassRadius, Mathf.Max(0.6f, (top - waist) * 0.5f + 1.8f), PassRadius);
                int count = PhysicsBufferWatch.Check(Runner.GetPhysicsScene().OverlapBox(center, half, PassScratch, Quaternion.identity, ~0,
                    QueryTriggerInteraction.Ignore), 256, "천장 통과 무시 목록");
                for (int i = 0; i < count; i++)
                {
                    Collider found = PassScratch[i];
                    if (found == null || found.transform.IsChildOf(transform) || _passIgnored.Contains(found))
                    {
                        continue;
                    }
                    if (found.bounds.max.y <= waist)
                    {
                        continue;   // 발판·낮은 물건 — 밟고 서 있는 것은 통과시키지 않는다
                    }
                    // 천장에 매달린 두꺼운 물건(램프·샹들리에)은 통과시키지 않는다 — 머리를 찧고 끝나는 상대다
                    // (사용자 확정 2026-09-22). 띠가 정해지기 전에는 허리 위 전부를 통과시키던 탓에 램프를 뚫고
                    // 올라가 위층 타일에 구멍을 냈다(실측 T2). 얇은 천장 판·위층 바닥은 그대로 통과한다.
                    if (BounceCeilingView.IsCeilingProp(found))
                    {
                        continue;
                    }
                    if (PassBandMaxY > PassBandMinY
                        && (found.bounds.max.y < PassBandMinY || found.bounds.min.y > PassBandMaxY))
                    {
                        continue;   // 슬래브 띠를 벗어난 것(벽·가구·난간)은 그대로 막는다
                    }
                    NetworkObject owner = found.GetComponentInParent<NetworkObject>();
                    if (owner != null && owner.InputAuthority != PlayerRef.None)
                    {
                        continue;   // 사람 몸은 그대로 — 통과시킬 것은 집과 물건이다
                    }
                    for (int b = 0; b < _passBody.Length; b++)
                    {
                        if (_passBody[b] != null)
                        {
                            Physics.IgnoreCollision(_passBody[b], found, true);
                        }
                    }
                    _passIgnored.Add(found);
                }
                // KCC 아바타(feat/kcc-trial) — KCC 는 Physics.IgnoreCollision 을 안 보므로 제 무시 목록에 넣는다. 목록은
                // 복제되지 않고 틱 이력에서 되감기므로, 매 틱 전부 다시 넣어(있으면 그대로) 되감김 뒤에도 빠지지 않게 한다.
                KCC kccPass = GetComponent<KCC>();
                if (kccPass != null)
                {
                    for (int i = 0; i < _passIgnored.Count; i++)
                    {
                        Collider ignored = _passIgnored[i];
                        if (ignored != null)
                        {
                            kccPass.Data.Ignores.Add(kccPass.Runner, ignored.GetComponentInParent<NetworkObject>(), ignored, true);
                        }
                    }
                }
                return;
            }
            if (_passIgnored.Count == 0)
            {
                return;
            }
            KCC kccRestore = GetComponent<KCC>();
            for (int i = 0; i < _passIgnored.Count; i++)
            {
                Collider other = _passIgnored[i];
                if (other == null || _passBody == null)
                {
                    continue;
                }
                if (kccRestore != null)
                {
                    kccRestore.Data.Ignores.Remove(other);
                }
                for (int b = 0; b < _passBody.Length; b++)
                {
                    if (_passBody[b] != null)
                    {
                        Physics.IgnoreCollision(_passBody[b], other, false);
                    }
                }
            }
            _passIgnored.Clear();
        }

        // 컨텍스트를 <b>못 찾았으면 다시 찾는다.</b> Spawned 한 번으로 끝내면 마침 그 프레임에 씬이 아직 안 선
        // 아바타는 판이 끝날 때까지 죽은 채다 — 장부에 등록이 안 돼 거부 통지·홀드 결과가 이 사람에게 배달되지
        // 않고, 손에 든 것을 장부가 None 으로 읽는다. 홀드 어댑터(NetworkHoldAuthorityBase)는 같은 사고를
        // 실측하고(2026-09-16) 0.5초 간격 재탐색을 달았는데, 같은 아바타에 붙는 이 둘(중계기·설치 어댑터)은
        // 빠져 있었다. 찾기가 씬을 훑는 일이라 null 인 동안만, 간격을 두고 본다.
        private const float ContextProbeSeconds = 0.5f;
        private float _nextContextProbe;

        private void ProbeContextIfMissing()
        {
            if (_context != null || Time.unscaledTime < _nextContextProbe)
            {
                return;
            }
            _nextContextProbe = Time.unscaledTime + ContextProbeSeconds;
            _context = InteractionLedgerContext.FindInScene(gameObject.scene);
            if (_context == null || !HasStateAuthority)
            {
                return;
            }
            _context.RegisterRelay(Object.InputAuthority, this);
            HookFeedFailureLog();
        }

        // 몸 콜라이더가 껐다 켜지면(칸 중심 스냅이 CharacterController 를 그렇게 한다) 유니티는 그 콜라이더의
        // 충돌 무시 짝을 되돌린다. 목록(_passIgnored)은 그대로라 TickCeilingPass 가 "이미 껐다"며 건너뛴다 —
        // 목록대로 한 번 더 끈다. 같은 짝을 다시 끄는 것은 해가 없다. 꺼진 콜라이더는 건너뛴다(유니티가 오류를 낸다).
        public void ReapplyCeilingPassIgnores()
        {
            if (_passBody == null)
            {
                return;
            }
            KCC kcc = GetComponent<KCC>();
            if (kcc != null)
            {
                for (int i = 0; i < _passIgnored.Count; i++)
                {
                    if (_passIgnored[i] != null)
                    {
                        kcc.Data.Ignores.Add(kcc.Runner, _passIgnored[i].GetComponentInParent<NetworkObject>(), _passIgnored[i], true);
                    }
                }
            }
            for (int i = 0; i < _passIgnored.Count; i++)
            {
                Collider other = _passIgnored[i];
                if (other == null || !other.enabled)
                {
                    continue;
                }
                for (int b = 0; b < _passBody.Length; b++)
                {
                    if (_passBody[b] != null && _passBody[b].enabled)
                    {
                        Physics.IgnoreCollision(_passBody[b], other, true);
                    }
                }
            }
        }

        public override void FixedUpdateNetwork()
        {
            ProbeContextIfMissing();
            // 천장 통과는 <b>예측 틱에서도</b> 적용해야 한다 — Host 전용 갈래보다 먼저 둔다.
            TickCeilingPass();
            // 스페이스를 쥐고 있는가 — 금고를 마친 뒤 점프가 새지 않게 쓰는 값(아래 SafeJumpGrace 주석).
            SampleJumpHeld();
            // 내 손의 반응(손 바꾸기·공격 모션)도 Host 를 기다리지 않는다 — 위 예측 묶음 주석.
            TickLocalPredictions();
            // 판정 진입은 Host에서만 — 클라이언트 예측 틱에서 심판을 부르면 판정이 두 곳에서 돈다.
            if (!HasStateAuthority)
            {
                return;
            }
            // 재고 변화(드롭·자동 교환·설치 완료·이탈)는 입력과 무관한 사건이라 입력 도착 전에 손부터 맞춘다.
            RevalidateHand();
            SyncHeldEquipmentKind();
            SyncOperatingSafe();
            SyncTrapCounts();
            SyncWeaponLoadout();
            SyncApplyingCableTie();
            SyncEquipmentCounts();
            SyncSeat();
            SyncIncapacitationCause();
            // 입력 권한자의 입력만 도착한다(Host는 전원 것을 받는다).
            if (GetInput(out PlayerInputData input))
            {
                // 늦게 오는 틱의 빈자리를 이 값으로 메운다(RunnerCallbackRelay.OnInputMissing) — 클라이언트가 걷다가
                // 뒤로 잡아당겨지던 것. Host 갈래라 전원 것을 적는다.
                LastInputCache.Remember(Runner, Object.InputAuthority, in input);
                ProcessInput(in input);
            }
            // 입력이 손·재고·잔탄을 바꿨을 수 있다(SetHand·HandleDrop·획득·HandleAttack). <b>같은 틱의 스냅샷</b>에
            // 실리도록 여기서 한 번 더 맞춘다 — 클라이언트의 십자선(HeldEquipmentKind)과 무기 표면(HeldSlot·잔탄)이
            // 한 틱도 어긋나지 않게(UI 지적 2026-09-15: 틱 앞에서만 맞추면 손을 바꾼 틱에 새 손·옛 종류가 섞여 나갔다).
            // 틱 앞의 동기화는 입력 없는 틱과 RPC 로 바뀐 손을 위해 남긴다. 바뀔 때만 쓰므로 두 번 돌아도 싸다.
            RevalidateHand();
            SyncHeldEquipmentKind();
            SyncOperatingSafe();
            SyncTrapCounts();
            SyncWeaponLoadout();
            SyncApplyingCableTie();
            SyncEquipmentCounts();
            SyncSeat();
            SyncIncapacitationCause();
        }

        // 장비 장부에서 자기 것만 꺼내 복제한다 — 클라이언트는 자기 보유도 모른다(장부는 Host 것).
        //   가위    조준했을 때 「가위 필요」를 클라이언트가 스스로 그리려면 필요하다(AimState.InteractableDeny).
        //   케이블타이  집주인 HUD 띠의 수량 칸(TrapLoadout.CableTieCount).
        // 판정은 여전히 Host 규칙이 한다 — 이 값들은 화면용이다.
        private void SyncEquipmentCounts()
        {
            if (_context == null)
            {
                return;
            }
            int actorId = ActorIds.From(Object.InputAuthority);
            bool has = (_context.Equipment.GetEquipmentFlags(actorId) & EquipmentFlags.Scissors) != 0;
            if (HasScissorsState != has)
            {
                HasScissorsState = has;
            }
            byte ties = (byte)Mathf.Clamp(_context.Equipment.CableTieCount(actorId), 0, byte.MaxValue);
            if (CableTieCountState != ties)
            {
                CableTieCountState = ties;
            }
        }

        // ── 내 손의 반응만 앞당긴다 (클라이언트 예측) ─────────────────────────────────────
        //
        // <b>왜 필요한가.</b> 손 바꾸기와 공격 모션은 Host 가 복제값을 올려야 화면이 움직인다
        // (HeldSlotState·AttackSequenceState). 그래서 호스트는 누른 그 틱에 휘두르는데 클라이언트는
        // <b>왕복 지연을 기다린 뒤에</b> 휘두른다. 판정이 늦는 것은 옳지만 <b>내 손이 늦는 것은 옳지
        // 않다</b> — 남이 확인해 줄 일이 아니다(사용자 지적 2026-09-21).
        //
        // <b>무엇을 앞당기고 무엇을 안 앞당기는가.</b> 여기서 만지는 것은 <b>읽는 값</b>뿐이다. 장부도
        // 판정도 그대로 Host 에 있고, 이 피어에서는 탄약이 줄지도 쿨다운이 찍히지도 않는다. 즉 보이는
        // 것만 앞서고 일어나는 일은 전과 같다. 설치·줍기·떨구기는 <b>일부러</b> 앞당기지 않는다 —
        // 거부될 수 있는 것을 미리 그리면 유령 함정과 유령 아이템이 생긴다.
        //
        // <b>어긋나면 어떻게 되는가.</b> 예측은 정본이 따라잡으면 그 자리에서 꺼지고, 안 따라잡으면
        // 시한이 지나 꺼진다(= Host 가 거부했다). 손은 그때 정본 자리로 되돌아가고, 이미 나간 스윙은
        // 그냥 헛스윙 한 번으로 남는다. 되돌릴 수 없는 것을 예측하지 않았으므로 그것이 전부다.
        //
        // <b>리심에서 두 번 세지 않는다.</b> Runner.IsForward 인 틱에서만 에지를 읽는다.

        // 정본이 따라오기를 기다리는 한도(초). 왕복 지연보다 넉넉하고, 거부됐을 때 손이 되돌아가는
        // 것이 눈에 띄지 않을 만큼은 짧다.
        private const float PredictionHoldSeconds = 0.5f;

        private NetworkButtons _predictedPreviousButtons;

        private bool _slotPredicted;
        private HandSlot _predictedSlot;
        private float _slotPredictedUntil;

        // 예측이 살아 있는 동안 읽히는 값. 정본 순번과 따로 들고 <b>올라가기만</b> 한다 —
        // 내려가면 읽는 쪽이 그것을 또 하나의 「바뀜」으로 보고 스윙을 한 번 더 그린다.
        private bool _attackPredictionLive;
        private byte _exposedAttackSequence;
        private byte _exposedAttackWeapon;
        private byte _lastSeenAttackState;
        private int _attackPending;          // 아직 Host 가 확인해 주지 않은 예측 스윙 수
        private float _attackPendingUntil;
        private float _predictedAttackReadyAt;   // 이 피어가 스스로 재는 재사용 대기

        private void TickLocalPredictions()
        {
            if (HasStateAuthority || Object == null || !Object.HasInputAuthority || Runner == null)
            {
                return;   // Host 는 예측할 것이 없고, 남의 아바타는 예측하면 안 된다
            }
            SettleAttackPrediction();
            SettleSlotPrediction();
            if (!Runner.IsForward || !GetInput(out PlayerInputData input))
            {
                return;   // 리심 틱에서 에지를 다시 읽으면 한 번 누른 것이 여러 번이 된다
            }
            NetworkButtons pressed = input.Buttons.GetPressed(_predictedPreviousButtons);
            _predictedPreviousButtons = input.Buttons;

            for (int i = 0; i < SlotButtonCount; i++)
            {
                if (SlotButtonContract.IsLanded(SlotButtonMask, i) && pressed.IsSet(Slot1Button + i))
                {
                    PredictSlot(i + 1);
                    break;   // 같은 틱에 둘이 오면 작은 번호가 이긴다 — Host 와 같은 규칙
                }
            }
            if (pressed.IsSet((int)PlayerInputButton.Fire))
            {
                PredictAttack();
            }
        }

        // 정본이 예측을 따라잡았거나 시한이 지났으면 예측을 거둔다.
        private void SettleSlotPrediction()
        {
            if (!_slotPredicted)
            {
                return;
            }
            if ((HandSlot)HeldSlotState == _predictedSlot || Time.time >= _slotPredictedUntil)
            {
                _slotPredicted = false;
            }
        }

        private void SettleAttackPrediction()
        {
            if (!_attackPredictionLive)
            {
                _lastSeenAttackState = AttackSequenceState;
                return;
            }
            // Host 가 올린 만큼은 이미 화면에 나간 것으로 친다 — 그만큼 예측을 지운다.
            int advanced = unchecked((byte)(AttackSequenceState - _lastSeenAttackState));
            if (advanced > 0)
            {
                _lastSeenAttackState = AttackSequenceState;
                if (_attackPending >= advanced)
                {
                    _attackPending -= advanced;
                }
                else
                {
                    // 예측보다 많이 올랐다 — 예측하지 않은 공격(다른 경로)이 섞였다. 그 몫은 보여 준다.
                    _exposedAttackSequence = unchecked((byte)(_exposedAttackSequence + (advanced - _attackPending)));
                    _exposedAttackWeapon = AttackWeaponState;
                    _attackPending = 0;
                }
            }
            if (_attackPending > 0 && Time.time >= _attackPendingUntil)
            {
                _attackPending = 0;   // 거부됐다 — 이미 나간 스윙은 그대로 두고 기다리기만 그만둔다
            }
            if (_attackPending == 0 && _exposedAttackSequence == AttackSequenceState)
            {
                _attackPredictionLive = false;   // 정본과 같아졌다 — 예측을 걷는다
            }
        }

        // 숫자키. Host 의 HandSelection.TrySelectSlot 과 같은 규칙을 <b>복제된 사실</b>만으로 돌린다 —
        // 1번은 기본 무기가 있을 때만, 2번은 비어 있어도 고를 수 있다(고르면 맨손이 되고 그 맨손이 대답이다).
        // 3·4번 예약 칸은 예측하지 않는다.
        private void PredictSlot(int slotNumber)
        {
            if (!CanPredictHandChange())
            {
                return;
            }
            HandSlot slot;
            if (slotNumber == 1 && BasicWeaponItemIdState != 0)
            {
                slot = HandSlot.BasicWeapon;
            }
            else if (slotNumber == 2)
            {
                slot = HandSlot.FreeSlot;
            }
            else
            {
                return;
            }
            if (HeldSlot == slot)
            {
                return;   // 이미 그 손이다
            }
            _predictedSlot = slot;
            _slotPredicted = true;
            _slotPredictedUntil = Time.time + PredictionHoldSeconds;
        }

        // 좌클릭. <b>무기를 든 손일 때만</b> 앞당긴다 — 함정 손의 좌클릭은 설치라 예측 대상이 아니고,
        // 도구·맨손은 애초에 모션이 없다. 탄약과 재사용 대기는 이 피어가 아는 만큼만 본다(둘 다 복제값·설정값).
        private void PredictAttack()
        {
            if (HeldSlot == HandSlot.Trap || !HasHeldEquipment || _context == null)
            {
                return;
            }
            EquipmentKind kind = HeldEquipmentKind;
            if (!WeaponUseRule.IsWeapon(kind) || !CanPredictHandChange())
            {
                return;
            }
            // <b>준비 60초에는 예측하지 않는다.</b> 규칙이 "양측의 공격과 피해 판정을 비활성화한다"라
            // Host 가 거부하는데(WeaponUseRule.TryBeginUse 의 PreparationLocked), 예측이 그것을 안 보면
            // <b>클라이언트에서만 모션이 난다</b> — 호스트는 예측이 없어 조용하고 클라만 휘두른다
            // (실기 2026-09-21: "발사는 안 되는데 도둑 쪽 1인칭 발사 모션이 나온다").
            //
            // 경기 시계는 이 피어도 본다 — 국면 브리지가 모든 피어에서 Start 에 붙는다
            // (MatchBridgeInstaller). 연습장은 그 잠금 자체가 없으므로 같이 본다.
            if (_context.MatchElapsedSeconds < 0f && !_context.IsPracticeRange)
            {
                return;
            }
            if (WeaponUseRule.IsRanged(kind) && AmmoOf(HeldSlot) == 0)
            {
                return;   // 빈 총은 Host 가 거부한다 — 헛스윙을 미리 그리지 않는다
            }
            // <b>돈보따리 운반·차 탑승도 Host 가 거부한다</b>(WeaponUseRule.TryBeginUse 의 CarryingMoneyBag·AboardCar).
            // 예측이 이 둘을 안 보면 클라이언트에서만 총구 섬광·휘두름이 나고 탄약은 안 준다(테스터 보고 2026-09-22
            // "돈보따리 들었는데 테이저건 이펙트 나가네, 탄창은 안 줄어드는데"). 기절·속박은 CanPredictHandChange 가
            // 이미 보고, 둘 다 복제값이라 이 피어도 안다. Host 는 예측이 없어 원래 조용했다 — 클라이언트만의 병이다.
            if (IsCarryingMoneyBag || IsSeated)
            {
                return;
            }
            if (Time.time < _predictedAttackReadyAt)
            {
                return;   // 이 피어가 재는 재사용 대기
            }
            float reuse = _context.WeaponRule.Settings.ReuseSecondsFor(kind);
            _predictedAttackReadyAt = Time.time + reuse;
            if (!_attackPredictionLive)
            {
                _exposedAttackSequence = AttackSequenceState;
                _lastSeenAttackState = AttackSequenceState;
                _attackPredictionLive = true;
            }
            _exposedAttackSequence = unchecked((byte)(_exposedAttackSequence + 1));
            _exposedAttackWeapon = (byte)HeldItemMapping.FromEquipment(kind);
            _attackPending++;
            _attackPendingUntil = Time.time + PredictionHoldSeconds;
        }

        // 손을 움직일 수 없는 상태는 이 피어도 안다 — 기절·수면은 Player 컴포넌트가, 속박은 우리
        // 복제 상태가 답한다(ActorStatus 를 발행할 때 쓰는 것과 같은 두 자리다). 규칙 자체는 Host 의
        // HandSelection.CanChangeHand 가 쥐고 있고, 여기서는 <b>확실히 막히는 경우만</b> 거른다 —
        // 놓친 것은 Host 가 거부하고 예측이 시한에 걷힌다.
        private bool CanPredictHandChange()
        {
            if (_restraint != null && _restraint.IsRestrained)
            {
                return false;
            }
            return _incapacitationQuery == null
                   || !_incapacitationQuery.TryGetIncapacitation(out IncapacitationKind kind)
                   || kind == IncapacitationKind.None;
        }

        private byte AmmoOf(HandSlot slot) =>
            slot == HandSlot.BasicWeapon ? BasicWeaponAmmoState : FreeSlotAmmoState;

        private void ProcessInput(in PlayerInputData input)
        {
            // 계약 v1.1: 버튼은 전부 "눌려 있음" 상태로 온다. 상승·하강 에지는 여기서 검출한다.
            NetworkButtons pressed = input.Buttons.GetPressed(_previousButtons);
            NetworkButtons released = input.Buttons.GetReleased(_previousButtons);
            _previousButtons = input.Buttons;

            if (pressed.IsSet((int)PlayerInputButton.Interact))
            {
                BeginInteract();
            }
            else if (released.IsSet((int)PlayerInputButton.Interact))
            {
                ReleaseInteract();
            }
            if (pressed.IsSet((int)PlayerInputButton.Drop))
            {
                HandleDrop();
            }
            if (pressed.IsSet((int)PlayerInputButton.Jump))
            {
                // 스페이스바 = 금고 미니게임 키(조작 중일 때만). 입력 틱을 함께 넘긴다 — 2단계 바 판정의 기준 시각.
                HandleMinigameKey();
            }
            // 숫자키 — 같은 틱에 둘이 오면 작은 번호가 이긴다(한 틱에 한 손). 착륙한 비트만 읽는다.
            // 이것이 숫자키의 유일한 경로다(릴레이가 키보드를 직접 읽던 임시는 2026-09-15 에 지웠다).
            for (int i = 0; i < SlotButtonCount; i++)
            {
                if (SlotButtonContract.IsLanded(SlotButtonMask, i) && pressed.IsSet(Slot1Button + i))
                {
                    HostHoldSlot(i + 1);
                    break;
                }
            }
            if (pressed.IsSet((int)PlayerInputButton.Fire))
            {
                // 좌클릭 = 손에 함정이면 설치 확정, 아니면 든 무기로 공격.
                HandleFire();
            }
            if (pressed.IsSet((int)PlayerInputButton.AltFire))
            {
                // 우클릭 = 설치 진행 중이면 취소, 아니면 함정 집어넣기.
                HandleAltFire();
            }
        }

        // --- Interact(E) ---

        private void BeginInteract()
        {
            if (_context == null)
            {
                WarnNoContext();
                return;
            }
            // 역할이 후보를 가른다(역할 분리 2026-09-06). 미확정이면 심판들이 스냅샷 실패로 무시하는 것과 같은 길 — 무응답.
            if (!_context.TryGetRole(ActorIds.From(Object.InputAuthority), out PlayerRole role))
            {
                return;
            }
            _target = FindAimedInteractable(role);
            if (_target != null)
            {
                _target.HostInteractPressed(Object.InputAuthority);
            }
            else
            {
                HostNotifyDenied(InteractionDenial.Input(InputDenyReason.NoTarget));
            }
        }

        private void ReleaseInteract()
        {
            if (_target == null)
            {
                return;
            }
            // 누르고 있는 사이 대상이 사라졌을 수 있다 — 회수 완료로 디스폰된 함정, 주운 바닥 장비.
            // 파괴된 컴포넌트에 뗌을 배달하면 Object가 없는 NetworkBehaviour를 건드린다.
            if (_target is Component component && component == null)
            {
                _target = null;
                return;
            }
            // 완료 후의 해제, 시작 거부 후의 해제는 심판이 무시한다(멱등). 즉시형은 뗌이 사건이 아니다.
            _target.HostInteractReleased(Object.InputAuthority);
            _target = null;
        }

        // --- Drop(Q) — 문맥 분기 ---

        // 순서가 규칙이다: 탑승 중이면 Q는 하차뿐("탑승한 도둑은 … 일반 장비를 사용할 수
        // 없지만 자동차가 출발하기 전에는 자유롭게 하차할 수 있다"). 돈보따리는 일반 칸이
        // 아닌 목표물 슬롯이라 장비보다 먼저 묻는다 — 들고 있으면 그것부터 내려놓는다.
        private void HandleDrop()
        {
            if (_context == null)
            {
                WarnNoContext();
                return;
            }
            int actorId = ActorIds.From(Object.InputAuthority);

            if (_context.CarSeats.IsAboard(actorId))
            {
                _context.CarAuthority?.HostRequestDisembark(Object.InputAuthority);
                return;
            }

            bool hasGround = TryProbeGround(out Vector3 dropPoint);

            if (_context.MoneyBag.CarrierId == actorId && _context.MoneyBagAuthority != null)
            {
                _context.MoneyBagAuthority.HostRequestDropVoluntarily(Object.InputAuthority, hasGround, dropPoint);
                return;
            }

            if (_context.EquipmentManager != null && _context.Equipment.TryGetDroppableItem(actorId, out EquipmentItem item))
            {
                _context.EquipmentManager.HostDropEquipment(Object.InputAuthority, item.Kind, hasGround, dropPoint);
                return;
            }
            HostNotifyDenied(InteractionDenial.Input(InputDenyReason.NothingToDrop));
        }

        // --- Fire(좌클릭) — 손에 함정이면 설치, 무기면 공격 ---

        // 손(HeldSlot)이 뜻을 가른다. 함정을 꺼내는 순간이 설치 미리보기라 별도 모드 토글이 없다(A안 2026-09-06).
        // 종류는 손의 HeldTrapKind, 지점은 설치 어댑터가 조준층으로 잰다(ITrapSiteSource 실물 = 어댑터 자신).
        // 설치 시작 판정 자체는 어댑터·코어가 지점 사실로 한다 — 여기는 배달만.
        // --- 공격(무기 사용) ---
        //
        // 담당 공백을 Interaction이 맡았다(2026-09-04). 허가·탄약·효과는 코어 WeaponUseRule, 명중 판정은
        // 여기서 조준층으로: 원거리는 눈→시선 광선(두께 0, 391행의 실물 투사체는 후속 — 발사 원점·방향은 이 층),
        // 근접은 눈→시선 구 캐스트(두께 MeleeCastRadius) 안 첫 유효 몸. 적용은 피해자 아바타의 IDamageable(Player 계약)로.
        private static readonly AimHit[] AimHits = new AimHit[32];
        private static readonly AimHitKind[] AimKinds = new AimHitKind[32];
        private static readonly float[] AimDistances = new float[32];

        private void HandleFire()
        {
            if (_context == null)
            {
                WarnNoContext();
                return;
            }
            if (HeldSlot == HandSlot.Trap)
            {
                HandlePlaceTrap();
                return;
            }
            int actorId = ActorIds.From(Object.InputAuthority);
            if (HandSelection.TryGetHeldWeapon(_context.Equipment, actorId, HeldSlot, out EquipmentItem weapon))
            {
                HandleAttack(actorId, in weapon);
                return;
            }
            HostNotifyDenied(InteractionDenial.WeaponUse(WeaponUseDenyReason.NoWeapon));
        }

        private void HandleAttack(int actorId, in EquipmentItem weapon)
        {
            if (!ActorSnapshotProbe.TryBuild(Runner, _context, Object.InputAuthority, transform.position, transform,
                    InteractionLayers.Resolve(default), 1f, _context.MatchElapsedSeconds, out ActorSnapshot attacker))
            {
                return;
            }
            WeaponUseVerdict verdict = _context.WeaponRule.TryBeginUse(in attacker, in weapon, Runner.SimulationTime);
            if (!verdict.Allowed)
            {
                HostNotifyDenied(InteractionDenial.WeaponUse(verdict.Reason));
                return;
            }
            // 승인됐다 — 이 자리에서 탄약과 쿨다운이 이미 찍혔다(TryBeginUse). 명중 판정 <b>앞에서</b> 순번을 올린다:
            // 뒤로 미루면 빗나간 스윙에 모션이 안 난다(J2 요청 2026-09-15). 무기를 먼저 싣고 순번을 올리지만
            // 둘은 같은 틱의 한 스냅샷으로 나가므로 읽는 쪽에서는 동시다. 거부는 위에서 돌아갔으니 여기 안 온다.
            AttackWeaponState = (byte)HeldItemMapping.FromEquipment(weapon.Kind);
            AttackSequenceState = unchecked((byte)(AttackSequenceState + 1));
            if (_aim == null)
            {
                _aim = AimProbe.GetOrAttach(gameObject);
            }
            // <b>대기방 축구공</b>은 피해자가 아니라 맞고 날아가는 물건이다(사용자 요청 2026-09-21).
            // 명중 판정 앞에 두되 흐름을 끊지 않는다 — 공을 맞혀도 스윙은 평소대로 이어진다.
            // 본게임 씬에는 공이 없어 ActiveCount 가 0 이고, 그러면 물리 질의 없이 바로 돌아선다.
            if (LobbyBall.ActiveCount > 0 && !WeaponUseRule.IsRanged(weapon.Kind))
            {
                LobbyBall.TryKick(Runner.GetPhysicsScene(), _aim.Origin, _aim.Direction,
                    weapon.Kind == EquipmentKind.BaseballBat);
            }
            NetworkObject victim = WeaponUseRule.IsRanged(weapon.Kind)
                ? FindRangedVictim(_context.WeaponRule.Settings.RangeFor(weapon.Kind))
                : FindMeleeVictim(_context.WeaponRule.Settings.RangeFor(weapon.Kind), _context.WeaponRule.Settings.MeleeCastRadius,
                    attacker.Role, weapon.Kind);
            if (victim == null)
            {
                return; // 빗나감 — 탄약은 이미 소모됐다(392행)
            }
            ApplyHit(attacker.Role, in weapon, victim);
        }

        // 눈에서 시선 방향으로 광선(두께 0). 첫 히트가 몸이면 명중, 환경이면 빗나감 — 관통하지 않는다(393행).
        // 발사자 자신의 콜라이더는 조준층이 뺀다(394행). 첫 몸이 면역(속박)이어도 거기서 멈춘다 — "속박된 면역 대상을
        // 향해 발사해 적중하더라도 탄약은 정상적으로 소비한다"(240행)라 투사체는 몸을 고르지 않는다(AimClassification.Ranged).
        private NetworkObject FindRangedVictim(float range)
        {
            int pick = RangedPick(range, out _);
            return pick >= 0 ? AvatarOf(AimHits[pick].Collider) : null;
        }

        // 원거리 광선의 선택 — 버퍼(AimHits·AimKinds·AimDistances)를 채우고 고른 히트의 색인(없으면 -1)을 돌려준다.
        private int RangedPick(float range, out int count)
        {
            int raw = _aim.CastAll(0f, range, ~0, QueryTriggerInteraction.Ignore, AimHits);
            int kept = 0;
            for (int i = 0; i < raw; i++)
            {
                NetworkObject avatar = AvatarOf(AimHits[i].Collider);
                if (avatar != null && IsOutOfMatch(avatar.InputAuthority))
                {
                    continue; // 경기에서 빠진 몸은 대상도 가림도 아니다 — 총알이 지나간다
                }
                AimHits[kept] = AimHits[i];
                AimKinds[kept] = AimClassification.Ranged(avatar != null, IsCarShell(AimHits[i].Collider));
                AimDistances[kept] = AimHits[i].Distance;
                kept++;
            }
            count = kept;
            int pick = AimSelection.SelectFirst(AimKinds, count);
            return IsPickThroughCarValid(pick) ? pick : -1;
        }

        // 눈에서 시선 방향으로 구 캐스트(두께 MeleeCastRadius, 사거리 = 무기별 원점 간 거리) — "한 번 휘둘렀을 때 판정 순서상
        // 가장 먼저 맞은 유효 대상 한 명"(402행). 유효 = 명중 효과가 성립한다(속박 면역·규칙 미정·역할 미확정 제외).
        // 무효한 몸은 건너뛰고 그 뒤의 유효한 몸을 친다 — 휘두름을 낭비하지 않는다. 환경(Environment — 벽·바닥과 문
        // 프리팹의 콜라이더 2026-09-06)이 중심 광선을 먼저 막으면 없음 — 시야 검사를 캐스트가 대체한다(AimClassification.Melee).
        // 가림은 중심 광선이 정하고 두께는 고르는 여유만 준다(문틀 스침 문제 — AimSelection 주석).
        // reach = 사거리(공격자 원점 → 상대 원점, 무기별 — WeaponSettings.RangeFor). 캐스트는 그 길이만큼 쏘고(눈이 원점보다 앞이고
        // 접점이 원점보다 앞이라 이 길이면 사거리 안의 몸을 다 본다), 원점 거리가 사거리 밖인 몸은 목록에서 뺀다.
        private NetworkObject FindMeleeVictim(float reach, float castRadius, PlayerRole attackerRole, EquipmentKind weaponKind)
        {
            int pick = MeleePick(reach, castRadius, attackerRole, weaponKind, out _, out _);
            return pick >= 0 ? AvatarOf(AimHits[pick].Collider) : null;
        }

        // 근접 구 캐스트의 선택 — 중심 광선으로 가림 거리를 재고, 두께 목록(버퍼에 남는다)에서 가려지지 않은 첫 유효한 몸.
        private int MeleePick(float reach, float castRadius, PlayerRole attackerRole, EquipmentKind weaponKind, out float occlusion, out int count)
        {
            int center = ClassifyMelee(_aim.CastAll(0f, reach, ~0, QueryTriggerInteraction.Ignore, AimHits), attackerRole, weaponKind, reach);
            occlusion = AimSelection.OcclusionDistance(AimKinds, AimDistances, center);
            count = ClassifyMelee(_aim.CastAll(castRadius, reach, ~0, QueryTriggerInteraction.Ignore, AimHits), attackerRole, weaponKind, reach);
            int pick = AimSelection.SelectFirst(AimKinds, AimDistances, count, occlusion);
            return IsPickThroughCarValid(pick) ? pick : -1;
        }

        // 근접 목록 분류 — 몸은 유효성으로, 환경은 막힘으로. 사거리는 공격자 원점에서 상대 원점까지의 거리로 잰다(다른 규칙의 유효
        // 거리와 같은 잣대; 사용자 확정 2026-09-07 — 프라이팬 2.0, 야구방망이는 더 길게). 사거리 밖의 몸은 목록에서 뺀다 — 대상도,
        // 십자선의 "면역(빨강)" 표시도 아니다(그냥 안 닿는 것 = 중립). 실측(두께 0.5): 두께·캡슐 반경이 더해져 이전 눈→구 중심 2.0m가
        // 몸 원점 3.25m까지 닿았던 것을 이 잣대로 바꿨다.
        private int ClassifyMelee(int count, PlayerRole attackerRole, EquipmentKind weaponKind, float reach)
        {
            int kept = 0;
            for (int i = 0; i < count; i++)
            {
                NetworkObject avatar = AvatarOf(AimHits[i].Collider);
                bool isBody = avatar != null;
                if (isBody && (IsOutOfMatch(avatar.InputAuthority)
                        || Vector3.Distance(transform.position, avatar.transform.position) > reach))
                {
                    continue; // 경기에서 빠진 몸(탈출자)과 사거리 밖의 몸은 뺀다 — 대상도 가림도 아니다
                }
                bool valid = isBody && TryResolveHit(attackerRole, weaponKind, avatar, out _, out _);
                AimHits[kept] = AimHits[i];
                AimKinds[kept] = AimClassification.Melee(isBody, valid, IsCarShell(AimHits[i].Collider));
                AimDistances[kept] = AimHits[i].Distance;
                kept++;
            }
            return kept;
        }

        // 경기에서 빠진 배우인가 — 개인 결과가 확정된 사람(탈출·체포·이탈). "주행 연출을 위해 아바타가
        // 남아 있어도 탈출 결과 확정 이후에는 충돌·전투·상호작용 대상에서 제외한다"(GAME_RULES 194행).
        //
        // <b>자동차 탈출자는 몸이 잠시 남는다</b> — 주행 연출이 끝나야 아바타를 내리므로(NetworkMatchAuthority) 그 사이
        // 떠나는 차를 쏴서 맞힐 수 있었다(사용자 지적 2026-09-07). 출발 순간 좌석 목록이 비워져 "탑승 중"도 아니라
        // 넉백까지 들어갔다. 결과는 이미 확정돼 승패가 바뀌지는 않지만 판정에 남아 있는 것 자체가 규칙 위반이다.
        //
        // 복제된 개인 결과를 읽으므로 Host(명중)와 클라이언트(십자선)가 같은 답을 낸다.
        private bool IsOutOfMatch(PlayerRef player)
        {
            NetworkMatchAuthority match = _context != null ? _context.MatchAuthority : null;
            return match != null
                && match.TryGetOutcome(ActorIds.From(player), out PersonalOutcome outcome)
                && outcome != PersonalOutcome.Undetermined;
        }

        // 히트한 콜라이더가 속한 아바타 — 피해를 받을 수 있는(IDamageable, Player 계약) 네트워크 오브젝트만 몸이다.
        // <b>자동차 껍데기인가.</b> 탈출차 루트에 상자 콜라이더 하나가 차 전체를 감싸고 있어
        // (EscapeCar.prefab) 그것이 조준을 막으면 탑승자에게는 아무것도 닿지 않는다.
        private static bool IsCarShell(Collider collider)
        {
            return collider != null && collider.GetComponentInParent<NetworkCarAuthority>() != null;
        }

        // <b>차를 뚫고 고른 몸이면 탑승자여야 한다.</b>
        //
        // 껍데기를 통과로 바꾸면 차를 엄폐물로 쓴 사람까지 뚫린다 — 그건 규칙에 없다. 고른 몸
        // 앞에 껍데기가 있었으면 그 몸이 <b>타고 있는 사람</b>일 때만 유효하다.
        //
        // 탑승 사실은 Host 는 장부에서, 다른 피어는 피해자 아바타의 복제 좌석 번호(IsSeated)에서
        // 읽는다 — 십자선과 판정이 같은 답을 내야 하는데 장부는 Host 것이다.
        private bool IsPickThroughCarValid(int pick)
        {
            if (pick <= 0)
            {
                return true;   // 못 골랐거나 첫 히트 — 앞을 가린 것이 없다
            }
            bool throughCar = false;
            for (int i = 0; i < pick; i++)
            {
                if (IsCarShell(AimHits[i].Collider))
                {
                    throughCar = true;
                    break;
                }
            }
            if (!throughCar)
            {
                return true;
            }
            NetworkObject avatar = AvatarOf(AimHits[pick].Collider);
            return avatar != null && IsAboardBody(avatar);
        }

        private bool IsAboardBody(NetworkObject avatar)
        {
            if (HasStateAuthority && _context != null)
            {
                return _context.CarSeats.IsAboard(ActorIds.From(avatar.InputAuthority));
            }
            InteractionInputRelay relay = avatar.GetComponent<InteractionInputRelay>();
            return relay != null && relay.IsSeated;
        }

        private static NetworkObject AvatarOf(Collider collider)
        {
            if (collider == null)
            {
                return null;
            }
            NetworkObject networkObject = collider.GetComponentInParent<NetworkObject>();
            return networkObject != null && networkObject.GetComponent<IDamageable>() != null ? networkObject : null;
        }

        // 피해자 사실(역할·상태·속박·탑승)을 읽어 명중 효과를 정한다. 거짓 = 역할 미확정·면역·무효 적중.
        // Host는 장부(진실)를, 입력 권한자 클라이언트(십자선)는 복제 상태를 읽는다 — 역할은 컨텍스트가 명부 폴백으로 전
        // 피어에서 답하고, 상태이상은 Player 복제 상태, 속박은 피해자 아바타의 속박 어댑터 복제값. 탑승은 클라이언트가
        // 모르지만 넉백 유무에만 쓰여 유효성(Applies)에는 영향이 없다.
        private bool TryResolveHit(PlayerRole attackerRole, EquipmentKind weaponKind, NetworkObject victim,
            out int victimId, out WeaponHitEffect effect)
        {
            victimId = ActorIds.From(victim.InputAuthority);
            if (!_context.TryGetRole(victimId, out PlayerRole victimRole))
            {
                effect = default;
                return false;
            }
            _context.IncapacitationSource.TryGetIncapacitation(victimId, out IncapacitationKind victimState);
            bool restrained;
            bool aboard;
            if (HasStateAuthority)
            {
                restrained = _context.Restraints.IsRestrained(victimId);
                aboard = _context.CarSeats.IsAboard(victimId);
            }
            else
            {
                NetworkRestraintAuthority restraint = victim.GetComponent<NetworkRestraintAuthority>();
                restrained = restraint != null && restraint.IsRestrained;
                aboard = false;
            }
            WeaponSettings settings = _context.WeaponRule.Settings;
            effect = WeaponUseRule.ResolveHit(in settings, weaponKind, attackerRole, victimRole, victimState, aboard, restrained);
            return effect.Applies;
        }

        private void ApplyHit(PlayerRole attackerRole, in EquipmentItem weapon, NetworkObject victim)
        {
            // 준비 시간에는 맞아도 아무 일이 없다 — 「양측의 공격과 피해 판정을 비활성화한다」(GAME_RULES 343행)
            // 중 <b>피해 판정 쪽</b>을 여기서 지킨다. 쏘는 동작만 WeaponUseRule 이 열어 뒀다
            // (팀 요청 2026-09-18 — 시작 전에 조작을 익힐 자리).
            //
            // ★ <b>탄약·쿨다운보다 뒤, 효과 적용보다 앞</b>이 이 자리다. 앞에 두면 쏜 티도 안 나고
            //   (연출·소리가 명중 경로와 엮여 있다), 뒤에 두면 피해가 이미 들어간 뒤다.
            if (_context != null && _context.MatchElapsedSeconds < 0f)
            {
                return;
            }
            if (!TryResolveHit(attackerRole, weapon.Kind, victim, out int victimId, out WeaponHitEffect effect))
            {
                return;
            }
            IDamageable damageable = victim.GetComponent<IDamageable>();
            if (damageable == null)
            {
                Debug.LogWarning("[InteractionInputRelay] 피해자 아바타에 IDamageable이 없다 — 공격 효과가 적용되지 않는다", this);
                return;
            }
            HoldCancelReason cancelReason = HoldCancelReason.Damaged;
            // 기절보다 낮은 단계(테이저·마취)는 체력 층이 버리므로 원인·취소도 같이 건너뛴다(Context.AcceptsStatus 주석).
            if (effect.Incapacitation != IncapacitationKind.None && _context.AcceptsStatus(victimId, effect.Incapacitation))
            {
                damageable.ApplyIncapacitation(effect.Incapacitation, effect.IncapacitationSeconds, DamageSourceKind.OwnerAttack);
                // 무엇에 당했는지는 여기서만 안다 — Player 에게 넘기는 DamageSourceKind 는 OwnerAttack
                // 하나라 마취총과 테이저가 같은 값이 된다(개인 상태 표시 B4a, -452).
                _context.IncapacitationCauses.NoteApplied(victimId, effect.Incapacitation, CauseOfWeapon(weapon.Kind));
                cancelReason = effect.Incapacitation == IncapacitationKind.Asleep ? HoldCancelReason.Sleep : HoldCancelReason.Incapacitated;
            }
            if (effect.Damage > 0f || effect.KnockbackMeters > 0f)
            {
                // <b>천장에 매달린 동안에는 밀리지 않는다</b>(사용자 결정 2026-09-18). 그 1초는 천장 타일과의
                // 충돌을 꺼 둔 구간이라, 옆으로 밀면 머리가 위층 바닥을 가로지르고 충돌을 되살릴 때 튕겨
                // 나온다. 피해는 그대로다 — 못 때린다는 뜻이 아니라 안 밀린다는 뜻이다.
                bool hanging = _context.LaunchHang.IsHanging(victimId, _context.MatchElapsedSeconds);
                float knockbackPower = hanging ? 0f : effect.KnockbackMeters * _context.KnockbackSpeedPerMeter;
                damageable.ApplyDamage(new DamageRequest(effect.Damage, transform.position, DamageSourceKind.OwnerAttack, knockbackPower));
                if (knockbackPower > 0f)
                {
                    cancelReason = HoldCancelReason.Knockback;
                }
            }
            // 피격·넉백·상태이상은 순간 사건이라 진행 중이던 홀드·금고 조작·설치를 지금 끊는다
            // (164·184·298·322행, 금고 절) — 컨텍스트 공용 입구 한 곳.
            _context.HostCancelActorActions(victim.InputAuthority, cancelReason);
            // "테이저건에 맞으면 … 돈보따리를 즉시 떨어뜨린다"(138행) / "마취총에 맞아 수면 상태가 되면 즉시 떨어뜨린다".
            if (effect.MoneyBagDrop.HasValue && _context.MoneyBag.CarrierId == victimId && _context.MoneyBagAuthority != null)
            {
                _context.MoneyBagAuthority.HostForceDrop(victimId, effect.MoneyBagDrop.Value, victim.transform.position);
            }
        }

        // 컨텍스트의 행위 취소 입구가 부른다 — 설치 어댑터는 이 아바타에만 붙어 있어 릴레이가 길을 안다.
        public void HostCancelPlacement(HoldCancelReason reason)
        {
            _trapPlacement?.HostAbandonPlacement(reason);
        }

        private void HandlePlaceTrap()
        {
            if (_trapPlacement == null || _context == null)
            {
                return;
            }
            TrapKind kind = HeldTrapKind;
            if (!HandSelection.CanHoldTrap(_context.TrapInventory, _context.MoneyBag, ActorIds.From(Object.InputAuthority), kind,
                    out InputDenyReason reason))
            {
                HostNotifyDenied(InteractionDenial.Input(reason));
                return;
            }
            // 지점(시선 광선·표면·포즈)은 설치 어댑터가 재고 잠근다 — 여기서 따로 재면 두 측정이 된다.
            _trapPlacement.HostBeginPlacement(kind);
        }

        // --- AltFire(우클릭) — 설치 취소 / 함정 집어넣기 ---

        // 진행 중(확정 뒤 2초 자동 진행)이면 취소만 하고 미리보기는 남긴다 — 다시 좌클릭하면 된다. 취소는 상태와
        // 무관하게 받는다(행위가 아니라 접는 것이다). 진행 중이 아니면 함정을 집어넣는다(기본 무기로) — 이건 손
        // 바꾸기라 상태 문을 지난다. 무기를 들었을 때 우클릭은 아무 뜻이 없다.
        private void HandleAltFire()
        {
            if (_trapPlacement != null && _trapPlacement.IsPlacing)
            {
                _trapPlacement.HostAbandonPlacement(HoldCancelReason.Abandoned);
                return;
            }
            // 금고 조작 중이면 우클릭 = 조작 모드 이탈 — 취소와 같이 상태와 무관하게 받는다(행위가 아니라 접는 것).
            if (_context != null && TryGetOperatedSafe(out NetworkSafeAuthority operatedSafe))
            {
                operatedSafe.HostRequestReleaseOperation(Object.InputAuthority);
                return;
            }
            if (HeldSlot != HandSlot.Trap || _context == null)
            {
                return;
            }
            if (!HandSelection.CanChangeHand(_context.IncapacitationSource, _context.Restraints, ActorIds.From(Object.InputAuthority),
                    out InputDenyReason locked))
            {
                HostNotifyDenied(InteractionDenial.Input(locked));
                return;
            }
            SetHand(HandSlot.BasicWeapon, TrapKind.None);
        }

        // --- 손 선택 (Host 확정) ---

        // 숫자키. 자유 칸은 비어 있어도 고른다 — 고르면 맨손이 되고, 그 맨손이 곧 대답이다.
        // 기본 무기 칸과 예약 칸은 여전히 비면 손을 그대로 두고 EmptySlot을 알린다.
        private void HostHoldSlot(int slotNumber)
        {
            if (_context == null)
            {
                WarnNoContext();
                return;
            }
            int actorId = ActorIds.From(Object.InputAuthority);
            if (!HandSelection.CanChangeHand(_context.IncapacitationSource, _context.Restraints, actorId, out InputDenyReason locked))
            {
                HostNotifyDenied(InteractionDenial.Input(locked));
                return;
            }
            if (!HandSelection.TrySelectSlot(_context.Equipment, actorId, slotNumber, out HandSlot slot, out InputDenyReason reason))
            {
                HostNotifyDenied(InteractionDenial.Input(reason));
                return;
            }
            SetHand(slot, TrapKind.None);
        }

        // 함정 휠의 결과. 보유 0이면(도둑·빈손 집주인) NoTrapCarried — 역할 검사가 따로 없어도 도둑은 여기서 막힌다.
        // 돈보따리 운반 중이면 CarryingMoneyBag(함정 슬롯 잠금).
        private void HostHoldTrap(TrapKind kind)
        {
            if (_context == null)
            {
                WarnNoContext();
                return;
            }
            int actorId = ActorIds.From(Object.InputAuthority);
            if (!HandSelection.CanChangeHand(_context.IncapacitationSource, _context.Restraints, actorId, out InputDenyReason locked))
            {
                HostNotifyDenied(InteractionDenial.Input(locked));
                return;
            }
            if (!HandSelection.CanHoldTrap(_context.TrapInventory, _context.MoneyBag, actorId, kind, out InputDenyReason reason))
            {
                HostNotifyDenied(InteractionDenial.Input(reason));
                return;
            }
            SetHand(HandSlot.Trap, kind);
        }

        // 손이 함정에서 떠나거나 종류가 바뀌면 진행 중이던 설치는 끊는다 — 미리보기가 사라지는데 타이머만 돌 수 없다.
        private void SetHand(HandSlot slot, TrapKind kind)
        {
            TrapKind next = slot == HandSlot.Trap ? kind : TrapKind.None;
            if (_trapPlacement != null && _trapPlacement.IsPlacing && (slot != HandSlot.Trap || next != HeldTrapKind))
            {
                _trapPlacement.HostAbandonPlacement(HoldCancelReason.Abandoned);
            }
            HeldSlotState = (byte)slot;
            HeldTrapKindState = (byte)next;
        }

        // 재고·상태가 바뀐 뒤 손이 아직 성립하는지 — 자유 칸이 비면 기본 무기로, 돈보따리를 들면 함정 손은 기본
        // 무기로(함정 슬롯 잠금), 든 함정 종류가 떨어지면 다음 보유 종류로(설치 완료 직후 미리보기가 자연스럽게
        // 다음 종류로 넘어간다), 어느 종류도 없으면 기본 무기로.
        private void RevalidateHand()
        {
            if (_context == null || HeldSlot == HandSlot.BasicWeapon)
            {
                return;
            }
            int actorId = ActorIds.From(Object.InputAuthority);
            TrapKind kind = HeldTrapKind;
            HandSlot slot = HandSelection.Revalidate(_context.Equipment, _context.TrapInventory, _context.MoneyBag, actorId, HeldSlot, ref kind);
            if (slot != HeldSlot || kind != HeldTrapKind)
            {
                SetHand(slot, kind);
            }
        }

        // --- 손 선택 요청 (요청자 → Host) ---

        // 함정 휠(UI)이 G를 뗀 순간 고른 종류를 보낸다. 숫자키도 Player 비트가 착륙하기 전까지는 이 길로 검증한다.
        // 입력 권한자만 부를 수 있다 — 남의 손을 바꾸는 요청은 Fusion이 소스에서 거른다. Host 본인의 아바타면
        // RPC가 로컬로 바로 실행된다.
        public void RequestHoldTrap(TrapKind kind)
        {
            if (Object == null || !Object.HasInputAuthority)
            {
                return;
            }
            RpcHoldTrap((byte)kind);
        }

        public void RequestHoldSlot(int slotNumber)
        {
            if (Object == null || !Object.HasInputAuthority)
            {
                return;
            }
            RpcHoldSlot((byte)slotNumber);
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RpcHoldTrap(byte kind)
        {
            if (!TryTakeHandRequestSlot())
            {
                return;
            }
            HostHoldTrap((TrapKind)kind);
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RpcHoldSlot(byte slotNumber)
        {
            if (!TryTakeHandRequestSlot())
            {
                return;
            }
            HostHoldSlot(slotNumber);
        }

        // 이 틱의 손 요청 자리 하나를 가져간다. 두 번째부터는 거짓 — 호출자는 조용히 버린다.
        private bool TryTakeHandRequestSlot()
        {
            int tick = Runner.Tick;
            if (tick == _lastHandRequestTick)
            {
                return false;
            }
            _lastHandRequestTick = tick;
            return true;
        }

        // --- 금고 미니게임 입력 ---

        // 1단계 다이얼 추측(문자열) — 조작 권한자 클라이언트의 UI가 부른다. 입력 권한자만 부를 수 있고(남의 손으로 못 보낸다),
        // Host 본인이면 로컬 실행. 형식은 Host가 다시 검사한다. 2·3단계는 RPC가 아니라 스페이스바 입력 비트다(HandleMinigameKey).
        public void RequestSafeDialGuess(string guess)
        {
            if (Object == null || !Object.HasInputAuthority || string.IsNullOrEmpty(guess) || guess.Length > SafeGuessMaxLength)
            {
                return;
            }
            RpcSafeDialGuess(guess);
        }

        // 조작 이탈(UI의 Esc·닫기) — 우클릭과 같은 곳으로 들어간다. 조작 중이 아니면 Host가 멱등 무시한다.
        // 틱당 1건 제한을 걸지 않는다: 나가기는 증폭시켜도 결과가 같고(멱등), 급할 때 막히면 안 되는 입력이다.
        public void RequestReleaseSafeOperation()
        {
            if (Object == null || !Object.HasInputAuthority)
            {
                return;
            }
            RpcReleaseSafeOperation();
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RpcReleaseSafeOperation()
        {
            if (TryGetOperatedSafe(out NetworkSafeAuthority safe))
            {
                safe.HostRequestReleaseOperation(Object.InputAuthority);
            }
        }

        private const int SafeGuessMaxLength = 16;

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RpcSafeDialGuess(NetworkString<_16> guess)
        {
            if (TryTakeMinigameRequestSlot() && TryGetOperatedSafe(out NetworkSafeAuthority safe))
            {
                safe.HostSubmitDialGuess(Object.InputAuthority, guess.ToString());
            }
        }

        // 스페이스바(Jump) 상승 에지 — 조작 중인 금고가 있으면 이 입력 틱과 함께 배달한다. 2단계는 Host가 그 틱의 바 위치로
        // 판정하고(SafeLockBar), 3단계는 연타 탭(양·간격은 금고 설정). 조작 중이 아니면 아무 일도 없다 — 점프는 Player 몫.
        private void HandleMinigameKey()
        {
            if (_context != null && TryGetOperatedSafe(out NetworkSafeAuthority safe))
            {
                safe.HostPressMinigameKey(Object.InputAuthority, Runner.Tick);
            }
        }

        // 손 요청과 같은 규칙 — 틱당 1건, 초과분은 통지 없이 버린다.
        private int _lastMinigameRequestTick = -1;

        private bool TryTakeMinigameRequestSlot()
        {
            int tick = Runner.Tick;
            if (tick == _lastMinigameRequestTick)
            {
                return false;
            }
            _lastMinigameRequestTick = tick;
            return true;
        }

        // 이 배우가 조작 권한을 가진 금고 — 없으면 거짓. 권한자 아닌 요청은 여기서 끝난다(금고 쪽 검증과 이중).
        private bool TryGetOperatedSafe(out NetworkSafeAuthority safe)
        {
            safe = null;
            if (_context == null)
            {
                return false;
            }
            int actorId = ActorIds.From(Object.InputAuthority);
            IReadOnlyList<IHostInteractable> interactables = _context.Interactables;
            for (int i = 0; i < interactables.Count; i++)
            {
                if (interactables[i] is NetworkSafeAuthority candidate && candidate.OperatorActorId == actorId)
                {
                    safe = candidate;
                    return true;
                }
            }
            return false;
        }

        // --- 거부·취소 통지 (Host → 요청자 한 명) ---

        // Host가 부른다. 요청자가 Host 본인이면 네트워크를 타지 않고 바로 피드에 올린다 —
        // 아래 RPC는 InvokeLocal=false라 Host 자신에게는 오지 않는다(로비 거절 통지와 같은 문법).
        public void HostNotifyDenied(in InteractionDenial denial)
        {
            if (!HasStateAuthority)
            {
                return;
            }
            if (Object.InputAuthority == Runner.LocalPlayer)
            {
                InteractionDenialFeed.Publish(SceneHandle, in denial);
                return;
            }
            RpcDenied((byte)denial.Kind, denial.Code);
        }

        // 입력 권한자(= 요청자) 한 명에게만 간다. 값 두 바이트가 곧 UI 계약이다.
        [Rpc(RpcSources.StateAuthority, RpcTargets.InputAuthority, InvokeLocal = false)]
        private void RpcDenied(byte kind, byte code)
        {
            InteractionDenialFeed.Publish(SceneHandle, new InteractionDenial((InteractionDenialKind)kind, code));
        }

        // 함정 작업 결과 — 거부 통지와 같은 길(Host → 입력 권한자). 순번은 Host 가 이 배우 기준으로 붙인다: 같은 종류의
        // 작업이 연달아 끝나도 UI 가 한 번씩 세고, 늦게 구독해도 "이미 본 결과"를 가릴 수 있다.
        private int _trapWorkSequence;

        public void HostNotifyTrapWork(TrapWorkKind kind, TrapKind trap, int placementId, TrapWorkOutcome outcome,
            HoldDenyReason denyReason, HoldCancelReason cancelReason)
        {
            if (!HasStateAuthority)
            {
                return;
            }
            int sequence = ++_trapWorkSequence;
            if (Object.InputAuthority == Runner.LocalPlayer)
            {
                TrapWorkFeed.Raise(SceneHandle, new TrapWorkResult(sequence, kind, trap, placementId, outcome, denyReason, cancelReason));
                return;
            }
            RpcTrapWork(sequence, (byte)kind, (byte)trap, placementId, (byte)outcome, (byte)denyReason, (byte)cancelReason);
        }

        // 홀드 결과(421) — 요청자 한 명에게만 간다. Host 자신이면 RPC 없이 바로 올린다(거부 통지와 같은 문법).
        public void HostNotifyHoldResult(in InteractionHoldResult result)
        {
            if (!HasStateAuthority || Object == null)
            {
                return;
            }
            if (Object.InputAuthority == Runner.LocalPlayer)
            {
                InteractionHoldFeed.Raise(SceneHandle, in result);
                return;
            }
            RpcHoldResult(result.AttemptId, (byte)result.Target, result.TargetId, (byte)result.Outcome,
                (byte)result.DenyReason, (byte)result.CancelReason);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.InputAuthority, InvokeLocal = false)]
        private void RpcHoldResult(int attemptId, byte target, int targetId, byte outcome, byte denyReason, byte cancelReason)
        {
            InteractionHoldFeed.Raise(SceneHandle, new InteractionHoldResult(attemptId, (InteractableKind)target, targetId,
                (HoldOutcome)outcome, (HoldDenyReason)denyReason, (HoldCancelReason)cancelReason));
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.InputAuthority, InvokeLocal = false)]
        private void RpcTrapWork(int sequence, byte kind, byte trap, int placementId, byte outcome, byte denyReason, byte cancelReason)
        {
            TrapWorkFeed.Raise(SceneHandle, new TrapWorkResult(sequence, (TrapWorkKind)kind, (TrapKind)trap, placementId,
                (TrapWorkOutcome)outcome, (HoldDenyReason)denyReason, (HoldCancelReason)cancelReason));
        }

        // 피드 구독자(UI)가 던지면 코어는 UnityEngine을 몰라 삼키기만 한다 — 로그는 여기서 붙인다.
        private static bool _feedFailureHooked;

        private static void HookFeedFailureLog()
        {
            if (_feedFailureHooked)
            {
                return;
            }
            _feedFailureHooked = true;
            InteractionDenialFeed.SubscriberFailed += exception =>
                Debug.LogException(exception);
        }

        // --- 바닥 측정 ---

        // 전방 우선, 막히면 발밑. 둘 다 없으면 거짓 — 코어가 NoValidGround로 거부한다
        // ("유효한 위치를 확보할 수 없으면 요청을 거부하고 운반 상태를 유지한다").
        private bool TryProbeGround(out Vector3 point)
        {
            Vector3 forward = transform.position + transform.forward * _forwardDropDistance;
            // 레이어가 없으면(TagManager 미수신·단독 검증) 전 레이어로 잰다 — 아바타 뿌리는
            // 캡슐 중심 높이라 그대로 쓰면 실물이 허공에 뜬다(실측 2026-09-02).
            int mask = InteractionLayers.Resolve(_groundLayers).value;
            if (mask == 0)
            {
                mask = ~0;
            }
            if (TryRaycastDown(forward, mask, out point) && IsReachable(point))
            {
                return true;
            }
            return TryRaycastDown(transform.position, mask, out point);
        }

        private static readonly RaycastHit[] ReachHits = new RaycastHit[8];

        // 내려놓을 자리에서 <b>실물의 트리거 한가운데</b>까지의 높이. 바닥 장비 프리팹의 줍기 트리거가
        // 실물 원점 위 0.15m 에 있다(GroundItem.prefab, SphereCollider center y). 조준층이 그 구를
        // 잡느냐가 곧 줍을 수 있느냐이므로, 놓기 검사도 같은 점을 겨눈다.
        private const float DropTargetHeight = 0.15f;

        // 전방 지점이 벽 안이면 하향 광선이 벽 콜라이더 안에서 출발해 벽을 뚫고 그 아래 바닥에 닿는다 —
        // 실물이 벽 속에 떨어진다("벽·가구 내부 … 놓을 수 없다", GAME_RULES 142행). 아바타에서 지점까지
        // 무엇이 막지 않는지 한 번 더 본다(전 레이어, 트리거 제외, 자기 콜라이더 무시). 막히면 발밑 폴백.
        //
        // ★ <b>줍기를 막는 그 선을 그대로 본다</b>(사용자 지적 2026-09-19: "템이 저렇게 리스폰되면
        // 주울 수가 없어").
        //
        // <b>실측이 자리를 특정했다</b>(2026-09-19 실기, FeedLog + 같은 캐스트 재현):
        // 물건은 눈에서 1.44m 에 제대로 잡히는데 그 앞 <b>0.42m 에 kitchen_table_010</b>(실체)이 있어
        // 조준층이 가림으로 접었다 — 콘솔에 <c>Input:NoTarget</c> 만 반복해서 찍혔다. 즉 탁자 밑에 놓인 것이다.
        //
        // <b>선의 양 끝이 중요하다.</b> 예전에는 발밑 → 지점+0.25m 였고 그 선은 탁자 밑을 그냥 지나간다.
        // 눈 → 지점+1m 으로 올려도 마찬가지다 — 그 선은 이번엔 상판 <b>위</b>로 지나간다(첫 수정이 이래서
        // 안 들었다). 줍기를 실제로 막는 선은 <b>눈 → 실물의 트리거 한가운데</b>이므로 그것을 본다.
        //
        // 이제 「내가 놓을 수 있으면 그 자리에서 다시 주울 수 있다」가 성립한다. 막히면 발밑 폴백이라
        // 물건이 사라지지도 않는다.
        private bool IsReachable(Vector3 point)
        {
            Vector3 from = transform.position + Vector3.up * _dropSightHeight;
            Vector3 delta = point + Vector3.up * DropTargetHeight - from;
            float length = delta.magnitude;
            if (length <= 0.001f)
            {
                return true;
            }
            int count = PhysicsBufferWatch.Check(Runner.GetPhysicsScene().Raycast(from, delta / length, ReachHits, length, ~0, QueryTriggerInteraction.Ignore), 8, "팔 닿는 거리 검사");
            for (int i = 0; i < count; i++)
            {
                if (!ReachHits[i].transform.IsChildOf(transform))
                {
                    return false;
                }
            }
            return true;
        }

        private static readonly RaycastHit[] GroundHits = new RaycastHit[8];

        // 마스크 밖 면을 바닥으로 볼 최소 기울기. 서 있을 수 있는 경사(45°)까지만 받는다.
        private const float FloorNormalDot = 0.7f;

        // 바닥 = 마스크 레이어(기본 Environment) 또는 Terrain. 마당·도로는 Environment가 아니라
        // 지형까지 바닥으로 보지 않으면 집 밖에서는 아무것도 내려놓을 수 없다(실측 2026-09-04).
        //
        // ★ <b>규약 밖의 바닥도 바닥이다</b>(사용자 지적 2026-09-21: "축구장에서 도구 줍고 버리면 사라지더라").
        // 대기방(Lobby.unity)은 에셋팩 스타디움으로 세운 씬이라 바닥이 전부 Default 레이어다 — 씬 안에
        // Environment(레이어 3)가 <b>하나도 없다</b>. 그러면 여기서 바닥을 못 찾아 놓기가 NoValidGround로
        // 막히고, 실물이 안 생기니 손에 든 것이 사라진 것처럼 보인다.
        //
        // 그래서 <b>마스크로 아무것도 못 찾았을 때만</b> 위를 보는 단단한 면(법선 y ≥ 0.7, 약 45°)을
        // 바닥으로 받는다. 마스크 바닥이 하나라도 있으면 예전 그대로라 본게임은 한 줄도 달라지지 않고,
        // 법선 조건이 벽면을 거르며, 벽 속으로 넣는 것은 이전대로 IsReachable이 막는다.
        private bool TryRaycastDown(Vector3 from, int mask, out Vector3 point)
        {
            Vector3 origin = from + Vector3.up * _groundProbeHeight;
            // 러너의 물리 씬 — 멀티피어 모드에서 전역 Physics는 다른 씬을 본다.
            int count = PhysicsBufferWatch.Check(Runner.GetPhysicsScene().Raycast(origin, Vector3.down, GroundHits, _groundProbeHeight + _groundProbeDepth,
                ~0, QueryTriggerInteraction.Ignore), 8, "발밑 지점 검사");
            float best = float.MaxValue;
            float bestSolid = float.MaxValue;
            Vector3 solidPoint = default;
            point = default;
            for (int i = 0; i < count; i++)
            {
                Collider hit = GroundHits[i].collider;
                if (hit == null || hit.transform.IsChildOf(transform))
                {
                    continue;   // 내 몸은 바닥이 아니다
                }
                if (LobbyBall.ActiveCount > 0 && hit.GetComponentInParent<LobbyBall>() != null)
                {
                    continue;   // 굴러다니는 공은 바닥이 아니다 — 위에 놓으면 공만 굴러가고 물건이 뜬다
                }
                bool isFloor = ((1 << hit.gameObject.layer) & mask) != 0 || hit is TerrainCollider;
                if (isFloor)
                {
                    if (GroundHits[i].distance < best)
                    {
                        best = GroundHits[i].distance;
                        point = GroundHits[i].point;
                    }
                }
                else if (GroundHits[i].distance < bestSolid && GroundHits[i].normal.y >= FloorNormalDot)
                {
                    bestSolid = GroundHits[i].distance;
                    solidPoint = GroundHits[i].point;
                }
            }
            // <b>둘 중 가까운 쪽이 바닥이다.</b>
            //
            // 예전에는 마스크 바닥이 하나라도 있으면 그것을 무조건 썼다. 그런데 지형은
            // 레이어와 무관하게 바닥으로 치므로(위 isFloor), <b>지형 위에 얹힌 판</b>이
            // 마스크에 없으면 판을 건너뛰고 저 아래 지형을 고른다.
            //
            // 축구장이 그 모양이었다 — 잔디판은 y 1.73, 지형은 y 0. 그래서 대기방에서
            // 버린 물건이 <b>잔디 밑 1.7m에 묻혔다</b>(2026-09-21 실측 로그:
            // "바닥측정 자리=(1823.65, 0.00, ...)"). 장부도 스폰도 정상이라 사라진 것처럼
            // 보였을 뿐이다.
            //
            // 거리로 고르면 실내는 예전 그대로다(지형이 없다). 야외도 그대로다(지형이
            // 곧 가장 가까운 바닥이다). 달라지는 것은 이 경우뿐이다.
            if (bestSolid < best)
            {
                point = solidPoint;
                return true;
            }
            return best < float.MaxValue;
        }

        // --- 십자선 상태 (입력 권한자 피어, 매 프레임) ---

        // UI가 읽는다: 십자선 아래 E 대상이 있는가, 손의 무기로 지금 쏘면/휘두르면 맞는가(초록/빨강/중립). Host의 E 후보
        // 탐색·명중 판정과 같은 조준층·분류표·명중 효과 규칙을 클라이언트 물리와 복제 상태로 돌린다 — 지연 말고는 Host와
        // 어긋나지 않게. 함정 손은 설치 어댑터의 Preview가 맡는다. 다른 피어에서는 Hidden.
        public AimState Aim { get; private set; }

        public override void Render()
        {
            ProbeContextIfMissing();
            if (Object == null || !Object.HasInputAuthority)
            {
                return;
            }
            TickSafeJumpGrace();
            ReadTemporaryTrapKey();
            Aim = ComputeAimState();
            // UI가 읽는 자리로 흘린다 — UI는 Fusion을 물지 않는 GetOut.Interaction만 참조한다.
            AimStateFeed.Publish(SceneHandle, Aim, this);
            PublishTrapLoadout();
            PublishWeaponLoadout();
            PublishTrapWork();
            PublishInteractionHold();
            PublishActorStatus();
            PublishMoneyBagStatus();
        }

        // 내 배우의 상태(행동 불가 종류·기절 남은 시간·속박)를 UI 가 읽는 자리 — 개인 상태 표시(B4a)용(445).
        //
        // 정본은 Player 의 IIncapacitationQuery(같은 아바타의 컴포넌트, Core 계약)와 속박 어댑터의 복제값이다.
        // UI 는 둘 다 닿을 어셈블리가 없어 여기서 접어 낸다. 속박은 별도 장부의 사실이라 그대로 싣는다 —
        // 속박은 무기한 기절(KnockedOut)로 오므로 종류만으로는 평범한 15초 기절과 구분되지 않는다.
        private void PublishActorStatus()
        {
            if (_incapacitationQuery == null)
            {
                _incapacitationQuery = GetComponent<IIncapacitationQuery>();
            }
            if (_incapacitationQuery == null)
            {
                return;   // Player 컴포넌트가 없는 프리팹(단독 검증) — 발행하지 않는다
            }
            IncapacitationKind kind = IncapacitationKind.None;
            if (!_incapacitationQuery.TryGetIncapacitation(out kind))
            {
                kind = IncapacitationKind.None;
            }
            // <b>표시용 질의다.</b> TryGetKnockoutRemaining 은 케이블타이 규칙의 판정식이라 기절에만
            // 참을 주고, 그것을 여기서 쓰면 테이저·수면에는 남은 시간이 영영 오지 않는다
            // (그래서 행동 불가 알약에 숫자가 안 떴다 — 2026-09-21 확인).
            bool hasRemaining = _incapacitationQuery.TryGetIncapacitationRemaining(out float remaining);
            bool restrained = IsRestrained;
            // 탑승 여부는 우리 복제 상태(좌석 번호)에서 그대로 나온다 — 좌석 장부는 Host 것이라 묻지 않는다.
            ActorStatusFeed.Publish(SceneHandle,
                new ActorStatusState(true, kind, hasRemaining, hasRemaining ? remaining : 0f, restrained,
                    (IncapacitationCause)IncapacitationCauseState, IsSeated),
                this);
        }

        private IIncapacitationQuery _incapacitationQuery;
        private NetworkRestraintAuthority _restraint;

        // 지연 조회 — 같은 아바타의 컴포넌트지만 Awake 순서를 가정하지 않는다. 속박 어댑터가 없는
        // 프리팹(단독 검증)에서는 null 이고, 그때 IsRestrained 는 거짓이다.
        private NetworkRestraintAuthority RestraintAuthority
            => _restraint != null ? _restraint : (_restraint = GetComponent<NetworkRestraintAuthority>());

        // 돈보따리가 어디 있고 내가 나르는 중인가를 UI 가 읽는 자리 — 도둑 HUD 의 보따리 슬롯(-454).
        //
        // 값의 정본은 돈보따리 어댑터의 복제 상태다(LocationState·CarrierActorId). 어댑터 등록이 모든
        // 피어에서 일어나므로 클라이언트에서도 읽힌다 — 우리가 따로 복제할 값을 만들지 않는 이유다.
        //
        // <b>어댑터가 아직 없으면 발행하지 않는다.</b> 스폰 전·경기 밖에서 「금고 안」이나 「안 들었다」로
        // 답하면 UI 가 그것을 사실로 그린다. 미수신과 없음은 다른 화면이다(MoneyBagStatusState 주석).
        private void PublishMoneyBagStatus()
        {
            NetworkMoneyBagAuthority bag = _context != null ? _context.MoneyBagAuthority : null;
            if (bag == null || Object == null)
            {
                return;
            }
            int carrierId = bag.CarrierActorId;
            MoneyBagStatusFeed.Publish(SceneHandle,
                new MoneyBagStatusState(true, bag.Location,
                    carrierId != 0 && carrierId == ActorIds.From(Object.InputAuthority), carrierId),
                this);
        }

        // 무기 종류 → 원인. 상태를 거는 무기는 둘뿐이고, 근접은 상태를 걸지 않는다(피해만).
        private static IncapacitationCause CauseOfWeapon(EquipmentKind weapon)
        {
            switch (weapon)
            {
                case EquipmentKind.TranquilizerGun: return IncapacitationCause.TranquilizerGun;
                case EquipmentKind.TaserGun: return IncapacitationCause.TaserGun;
                default: return IncapacitationCause.Unknown;
            }
        }

        // 지금 걸린 행동 불가의 원인 복제(Host, 매 틱) — 바뀔 때만 쓴다.
        //
        // 장부가 「적어 둔 종류가 지금 종류와 같을 때만」 답하므로(IncapacitationCauseLedger), 상태가
        // 풀리거나 다른 것으로 바뀌면 여기서도 Unknown 이 된다. Host 가 쓰는 이유는 장부가 Host 것이기
        // 때문이고, UI 는 이 복제값을 릴레이의 발행으로 읽는다.
        private void SyncIncapacitationCause()
        {
            if (_incapacitationQuery == null)
            {
                _incapacitationQuery = GetComponent<IIncapacitationQuery>();
            }
            IncapacitationKind kind = IncapacitationKind.None;
            if (_incapacitationQuery != null && !_incapacitationQuery.TryGetIncapacitation(out kind))
            {
                kind = IncapacitationKind.None;
            }
            byte cause = _context != null
                ? (byte)_context.IncapacitationCauses.CauseOf(ActorIds.From(Object.InputAuthority), kind)
                : (byte)IncapacitationCause.Unknown;
            if (IncapacitationCauseState != cause)
            {
                IncapacitationCauseState = cause;
            }
        }

        // 내가 붙들고 있는 홀드의 진행을 UI 가 읽는 자리(입력 권한자 피어, 매 프레임) — 아홉 번째 표면.
        //
        // 금고 진입·하수구 탈출·자동차 출발·케이블타이 속박·가위 구조·함정 회수가 전부 같은 심판
        // (NetworkHoldAuthorityBase)를 물려받으므로, 기믹별로 묻지 않고 「내가 예약자인 심판」 하나를 찾아 그대로 낸다.
        // 분자(경과)와 분모(총 시간)를 <b>같은 심판 하나에서</b> 읽으므로 두 값이 다른 홀드의 것으로 섞일 수 없다.
        //
        // 함정 <b>설치</b>는 여기 안 나온다 — 그것만 홀드 심판이 아니라 설치 어댑터가 따로 재고 있고
        // (좌클릭 확정 뒤 2초), 그쪽은 TrapWorkFeed 가 이미 난다.
        private void PublishInteractionHold()
        {
            InteractionHoldResult last = InteractionHoldFeed.Get(SceneHandle).LastResult;
            NetworkHoldAuthorityBase held = NetworkHoldAuthorityBase.FindHeldBy(Runner, Object.InputAuthority);
            if (held == null)
            {
                InteractionHoldFeed.Publish(SceneHandle,
                    new InteractionHold(true, InteractableKind.None, 0, 0f, 0f, 0, in last), this);
                return;
            }
            InteractionHoldFeed.Publish(SceneHandle,
                new InteractionHold(true, held.Interactable, held.InteractableId,
                    held.ReplicatedElapsedSeconds, held.ReplicatedTotalSeconds, held.AttemptId, in last), this);
        }

        // 내 함정 작업(설치·회수)의 진행을 UI 가 읽는 자리(입력 권한자 피어, 매 프레임). 경과는 Host 가 복제한 값이다 —
        // 설치는 내 설치 어댑터(IsPlacing·PlacementElapsed), 회수는 내가 예약자(Holder)인 실물 함정(ReplicatedElapsedSeconds).
        // 결과(LastResult)는 Raise 가 남긴 것을 그대로 잇는다.
        // 진행 막대를 띄울 만한 최소 길이. 이보다 짧은 홀드는 게이지 없이 결과만 남는다.
        // 0.2초는 사람이 「찼다」를 읽을 수 있는 하한 언저리이고, 즉시 설치(0.01)와 충분히 떨어져 있다.
        private const float MinTrapGaugeSeconds = 0.2f;

        private void PublishTrapWork()
        {
            int actorId = ActorIds.From(Object.InputAuthority);
            if (_context == null || !_context.TryGetRole(actorId, out PlayerRole role) || !TrapPlacementRule.CanUseTraps(role))
            {
                TrapWorkFeed.Publish(SceneHandle, TrapWork.Hidden, this);
                return;
            }
            TrapWorkResult last = TrapWorkFeed.Get(SceneHandle).LastResult;
            TrapPlacementSettings settings = _context.TrapPlacementSettings;
            // 설치 게이지는 <b>기다릴 시간이 있을 때만</b> 낸다.
            //
            // 설치가 즉시가 되면서(홀드 0.01초) 게이지가 한 틱만 떴다 지는 깜빡임이 됐다 — 읽을 수
            // 없는 표시는 없느니만 못하다(사용자 지적 2026-09-18 "즉시니까 UI 도 안 뜨게").
            //
            // 값으로 가른다. 홀드를 다시 늘리면 게이지도 저절로 돌아온다 — 여기에 「즉시인가」를
            // 따로 적어 두면 값과 표시가 두 곳에서 갈린다.
            //
            // 결과 알림(NotifyWork 의 Completed·Denied)은 그대로다. 사라지는 것은 진행 막대뿐이고,
            // 「설치됐다·거부됐다」는 즉시 설치에서도 남아야 한다.
            if (_trapPlacement != null && _trapPlacement.IsPlacing
                && settings.PlaceHoldSeconds >= MinTrapGaugeSeconds)
            {
                TrapWorkFeed.Publish(SceneHandle, new TrapWork(true, TrapWorkKind.Placing, HeldTrapKind, 0,
                    _trapPlacement.PlacementElapsed, settings.PlaceHoldSeconds, in last), this);
                return;
            }
            NetworkPlacedTrapAuthority retrieving = NetworkPlacedTrapAuthority.FindHeldBy(Runner, Object.InputAuthority);
            if (retrieving != null)
            {
                TrapWorkFeed.Publish(SceneHandle, new TrapWork(true, TrapWorkKind.Retrieving, retrieving.Kind, retrieving.PlacementId,
                    retrieving.ReplicatedElapsedSeconds, settings.RetrieveHoldSeconds, in last), this);
                return;
            }
            TrapWorkFeed.Publish(SceneHandle, new TrapWork(true, TrapWorkKind.None, TrapKind.None, 0, 0f, 0f, in last), this);
        }

        // 무기·탄약 HUD 가 읽는 자리(입력 권한자 피어, 매 프레임). 복제된 두 칸을 표시값으로 접어 낸다.
        // 기본 무기가 아직 지급 전(ItemId 0)이면 Hidden 을 발행한다 — 이전 판의 값이 남아 있어도 덮인다.
        // 최대 탄 수는 복제하지 않는다 — 탄 수 설정은 코드 상수라 모든 피어가 같고, 십자선이 이미 같은 설정에서
        // 사거리를 읽는다(TrapLoadout.MaxCarried 와 같은 판단).
        private void PublishWeaponLoadout()
        {
            if (_context == null || BasicWeaponItemIdState == 0)
            {
                WeaponLoadoutFeed.Publish(SceneHandle, WeaponLoadout.Hidden, this);
                return;
            }
            WeaponSettings settings = _context.WeaponRule.Settings;
            EquipmentSlotView basic = SlotViewOf(BasicWeaponItemIdState, BasicWeaponKindState, BasicWeaponAmmoState, BasicWeaponMaxAmmoState, true);
            EquipmentSlotView free = SlotViewOf(FreeSlotItemIdState, FreeSlotKindState, FreeSlotAmmoState, FreeSlotMaxAmmoState, false);
            WeaponLoadoutFeed.Publish(SceneHandle, new WeaponLoadout(true, HeldSlot, in basic, in free), this);
        }

        private static EquipmentSlotView SlotViewOf(int itemId, byte kindState, byte ammoState, byte maxAmmoState, bool isBasicIssue)
        {
            if (itemId == 0 || kindState == 0)
            {
                return EquipmentSlotView.Empty;
            }
            var item = new EquipmentItem(itemId, (EquipmentKind)(kindState - 1), isBasicIssue);
            return EquipmentSlotView.Of(in item, ammoState, maxAmmoState);
        }

        // 무기 두 칸 복제(Host, 틱 앞과 입력 처리 뒤) — 바뀔 때만 쓴다. 잔탄은 장부에서 읽는다 — Host 가 발사를
        // 승인해 소모한 <b>같은 틱</b>의 끝에 이 값이 따라간다(FixedUpdateNetwork 끝의 동기화). 클라이언트는 이 값만
        // 본다(발사 입력 횟수로 빼지 않는다).
        private void SyncWeaponLoadout()
        {
            int actorId = ActorIds.From(Object.InputAuthority);
            EquipmentItem basic = default;
            bool hasBasic = _context != null && _context.Equipment.TryGetBasicWeapon(actorId, out basic);
            SlotStateOf(hasBasic, in basic, out int basicId, out byte basicKind, out byte basicAmmo, out byte basicMax);
            if (BasicWeaponItemIdState != basicId) { BasicWeaponItemIdState = basicId; }
            if (BasicWeaponKindState != basicKind) { BasicWeaponKindState = basicKind; }
            if (BasicWeaponAmmoState != basicAmmo) { BasicWeaponAmmoState = basicAmmo; }
            if (BasicWeaponMaxAmmoState != basicMax) { BasicWeaponMaxAmmoState = basicMax; }

            EquipmentItem free = default;
            bool hasFree = _context != null && _context.Equipment.TryGetDroppableItem(actorId, out free);
            SlotStateOf(hasFree, in free, out int freeId, out byte freeKind, out byte freeAmmo, out byte freeMax);
            if (FreeSlotItemIdState != freeId) { FreeSlotItemIdState = freeId; }
            if (FreeSlotKindState != freeKind) { FreeSlotKindState = freeKind; }
            if (FreeSlotAmmoState != freeAmmo) { FreeSlotAmmoState = freeAmmo; }
            if (FreeSlotMaxAmmoState != freeMax) { FreeSlotMaxAmmoState = freeMax; }
        }

        private void SlotStateOf(bool has, in EquipmentItem item, out int itemId, out byte kind, out byte ammo, out byte maxAmmo)
        {
            if (!has || item.ItemId == 0)
            {
                itemId = 0;
                kind = 0;
                ammo = 0;
                maxAmmo = 0;
                return;
            }
            itemId = item.ItemId;
            kind = (byte)((int)item.Kind + 1);
            // 근접·도구는 장부가 int.MaxValue 를 답한다 — 탄약 개념이 없으니 0 으로 눕힌다.
            bool ranged = WeaponUseRule.IsRanged(item.Kind);
            ammo = ranged
                ? (byte)Mathf.Clamp(_context.WeaponAmmo.Remaining(in item), 0, byte.MaxValue)
                : (byte)0;
            maxAmmo = ranged
                ? (byte)Mathf.Clamp(_context.WeaponAmmo.Capacity(item.Kind), 0, byte.MaxValue)
                : (byte)0;
        }

        // 함정 휠이 읽는 자리(입력 권한자 피어, 매 프레임). 복제된 수량을 목록으로 접어 낸다 —
        // 수량 0인 종류는 넣지 않는다. 무엇을 그릴지는 UI가 정하고 여기는 사실만 낸다.
        private void PublishTrapLoadout()
        {
            _loadoutSnapshot.Clear();
            int total = 0;
            for (int kind = 1; kind < TrapCountCapacity; kind++)
            {
                int count = TrapCountsState[kind];
                if (count <= 0)
                {
                    continue;
                }
                _loadoutSnapshot.Add(new TrapLoadoutEntry((TrapKind)kind, count));
                total += count;
            }
            TrapLoadoutFeed.Publish(SceneHandle, new TrapLoadout(
                CanUseTrapsState,
                _loadoutSnapshot,
                HeldSlot == HandSlot.Trap ? HeldTrapKind : TrapKind.None,
                total,
                _context != null ? _context.TrapMaxCarried : 0,
                CableTieCountState), this);
        }

        // T의 종류 순환은 함정 휠(UI)이 오기 전의 임시다. 정식은 G 길게(휠, 떼면 확정)이고 휠이 오면 이 자리를
        // 대신한다. RequestHoldTrap 자체는 임시가 아니다 — 비트는 "휠을 누르고 있다"만 담을 수 있고 어떤 종류를
        // 골랐는지는 못 담아서 종류는 앞으로도 RPC로 온다.
        //
        // 숫자키(1~4)는 여기서 읽지 않는다. 한때 계약 v1.2 비트가 비어 있는 동안 키보드를 직접 읽어
        // RequestHoldSlot 으로 보내는 우회로가 있었고(비트 도착을 보고 스스로 꺼지는 구조, 티켓-375), 2026-09-15
        // 사용자 결정으로 지웠다 — 경로는 Player 의 입력 비트 하나만. 비트가 안 오면 숫자키는 안 되는 것이 맞다.
        private void ReadTemporaryTrapKey()
        {
            if (!_temporaryHandKeys)
            {
                return;
            }
            if (Input.GetKeyDown(KeyCode.T))
            {
                // 재고 장부는 Host에만 있어 여기서는 보유 여부를 모른다 — 다음 종류를 그냥 보내고
                // 안 가진 종류면 Host가 CanHoldTrap으로 거른다(거부 통지가 나간다).
                RequestHoldTrap(NextTrapKind(HeldSlot == HandSlot.Trap ? HeldTrapKind : TrapKind.None));
            }
        }

        private static TrapKind NextTrapKind(TrapKind kind)
        {
            switch (kind)
            {
                case TrapKind.Lego: return TrapKind.Banana;
                case TrapKind.Banana: return TrapKind.Slime;
                default: return TrapKind.Lego;
            }
        }

        private AimState ComputeAimState()
        {
            if (_context == null || _aim == null || !_context.TryGetRole(ActorIds.From(Object.InputAuthority), out PlayerRole role))
            {
                return AimState.Hidden;
            }
            IHostInteractable aimed = FindAimedInteractable(role);
            bool interactable = aimed != null;
            bool hasWeapon = HeldSlot != HandSlot.Trap && HasHeldEquipment && WeaponUseRule.IsWeapon(HeldEquipmentKind);
            EquipmentKind weapon = hasWeapon ? HeldEquipmentKind : default;
            AimWeaponTarget target = AimWeaponTarget.None;
            float distance = float.PositiveInfinity;
            int targetId = 0;
            Vector3 aimPoint = _aim.Origin + _aim.Direction * _interactCastRange;
            if (hasWeapon)
            {
                WeaponSettings settings = _context.WeaponRule.Settings;
                int pick;
                int count;
                float occlusion;
                bool effective;
                if (WeaponUseRule.IsRanged(weapon))
                {
                    pick = RangedPick(settings.RangeFor(weapon), out count);
                    occlusion = float.PositiveInfinity;
                    effective = pick >= 0 && TryResolveHit(role, weapon, AvatarOf(AimHits[pick].Collider), out targetId, out _);
                    aimPoint = _aim.Origin + _aim.Direction * settings.RangeFor(weapon);
                }
                else
                {
                    pick = MeleePick(settings.RangeFor(weapon), settings.MeleeCastRadius, role, weapon, out occlusion, out count);
                    effective = pick >= 0; // 근접 선택은 유효한 몸만 고른다
                    if (pick >= 0)
                    {
                        targetId = ActorIds.From(AvatarOf(AimHits[pick].Collider).InputAuthority);
                    }
                    aimPoint = _aim.Origin + _aim.Direction * settings.RangeFor(weapon);
                }
                target = AimCrosshair.Resolve(pick, effective, AimKinds, AimDistances, count, occlusion);
                if (pick >= 0)
                {
                    distance = AimHits[pick].Distance;
                    aimPoint = AimHits[pick].Point;
                }
                else if (count > 0 && AimHits[0].Distance <= occlusion)
                {
                    aimPoint = AimHits[0].Point;
                }
            }
            // 바닥 장비만 종류를 싣는다 — UI 가 「· 장비」 대신 실제 이름을 그린다. 실물 어댑터의 Kind 는
            // 복제되는 값이라 입력 권한자 클라이언트에서 그대로 읽는다.
            EquipmentKind groundKind = aimed is NetworkGroundItemAuthority ground ? ground.Kind : default;
            return new AimState(true, interactable, hasWeapon, weapon, target, distance, targetId, aimPoint,
                aimed != null ? aimed.Interactable : InteractableKind.None, aimed != null ? aimed.InteractableId : 0,
                InteractableDenyOf(aimed, role), groundKind);
        }

        /// <summary>
        /// 조준한 대상을 <b>지금 누르면 왜 안 되는가</b> — 십자선이 미리 그릴 사유.
        ///
        /// <para>
        /// <b>클라이언트가 확실히 아는 것만 낸다.</b> 여기서 <c>None</c> 을 냈는데 Host 가 거부하는 것은
        /// 괜찮다(눌러서 답을 받는다). 반대로 여기서 막았는데 Host 는 허용하는 일은 없어야 한다 —
        /// 그러면 되는 상호작용을 화면이 가로막는다. 그래서 확실한 한 가지만 본다.
        /// </para>
        ///
        /// <para>
        /// ⚠️ <b>가위는 손이 아니라 보유다.</b> <c>ScissorsRescueRule</c> 이
        /// <c>Equipment &amp; EquipmentFlags.Scissors</c> 로 판정하므로 여기도 보유
        /// (<see cref="HasScissorsState"/>)를 본다. 손에 든 것으로 가르면 가위를 가방에 둔 도둑에게
        /// 「가위 필요」라고 적게 된다.
        /// </para>
        ///
        /// <para>
        /// 집주인이 묶인 대상을 볼 때는 사유를 내지 않는다 — 그쪽은 케이블타이 쪽 홀드라 조건이 다르고
        /// (기절 중·미속박), 그 값들은 클라이언트가 확실히 알지 못한다.
        /// </para>
        /// </summary>
        private HoldDenyReason InteractableDenyOf(IHostInteractable aimed, PlayerRole role)
        {
            if (aimed == null || aimed.Interactable != InteractableKind.RestrainedPlayer)
            {
                return HoldDenyReason.None;
            }
            if (role != PlayerRole.Thief)
            {
                return HoldDenyReason.None;   // 집주인의 케이블타이 갈래 — 여기서 판단하지 않는다
            }
            return HasScissorsState ? HoldDenyReason.None : HoldDenyReason.MissingEquipment;
        }

        // 손의 장비 종류 복제(Host, 매 틱) — 손이 바뀌거나 재고가 바뀌면 값이 따라간다. 바뀔 때만 쓴다.
        // 무기만 담던 것을 도구까지로 넓혔다(표시용 HeldItem이 빠루를 든 손도 그려야 한다).
        private void SyncHeldEquipmentKind()
        {
            byte state = 0;
            if (_context != null && HeldSlot != HandSlot.Trap
                && HandSelection.TryGetHeldItem(_context.Equipment, ActorIds.From(Object.InputAuthority), HeldSlot, out EquipmentItem item))
            {
                state = (byte)((int)item.Kind + 1);
            }
            if (HeldEquipmentKindState != state)
            {
                HeldEquipmentKindState = state;
            }
        }

        // 함정 보유 수량·자격 복제(Host, 매 틱) — 바뀔 때만 쓴다.
        // 쓸 수 없는 역할이면 수량을 0으로 눕힌다. 남의 인벤토리를 읽지 않는다(자기 배우 것만).
        //
        // <b>연습장(로비)에서는 역할과 무관하게 거짓이다</b>(사용자 요청 2026-09-20 "아예 감추려고").
        // 09-18 에 도둑 쪽은 역할로 막혔지만 집주인은 띠가 그대로 떴다 — 함정을 지급하는 것은
        // NetworkMatchSpawner 뿐이고 로비에는 그것이 없어서 <b>수량 0인 빈 띠</b>가 걸려 있었다.
        // 로비에서 함정을 깔지 않기로 한 결정(축구장 바닥에 표면 분류가 없다)이 UI 에도 닿게 한다.
        private void SyncTrapCounts()
        {
            int actorId = ActorIds.From(Object.InputAuthority);
            bool canUse = _context != null
                && !_context.IsPracticeRange
                && _context.TryGetRole(actorId, out PlayerRole role)
                && TrapPlacementRule.CanUseTraps(role);
            if (CanUseTrapsState != canUse)
            {
                CanUseTrapsState = canUse;
            }
            // 0번은 TrapKind.None 이라 늘 0이다. 정의되지 않은 칸도 장부가 0으로 답한다.
            for (int kind = 1; kind < TrapCountCapacity; kind++)
            {
                int count = canUse && _context != null
                    ? _context.TrapInventory.CountOf(actorId, (TrapKind)kind)
                    : 0;
                byte state = (byte)Mathf.Clamp(count, 0, byte.MaxValue);
                if (TrapCountsState[kind] != state)
                {
                    TrapCountsState.Set(kind, state);
                }
            }
        }

        // 케이블타이를 대는 중인가 복제(Host, 매 틱) — 바뀔 때만 쓴다.
        //
        // 속박 심판은 한 창구로 두 행위를 받는다(집주인=케이블타이 적용, 도둑=가위 구조). 갈라내는 것은
        // 심판과 같은 기준인 <b>요청자 역할</b>이다(ResolveRule) — 구조 중인 도둑은 이미 가위를 손에 들고 있다.
        //
        // 누른 것이 아니라 <b>홀드가 실제로 시작된 것</b>을 본다(Holder) — 거부당했거나 피해로 끊긴 뒤에도
        // E 를 계속 누르고 있을 수 있고, 그때까지 손에 들려 있으면 거짓말이 된다.
        private void SyncApplyingCableTie()
        {
            NetworkRestraintAuthority restraint = _target as NetworkRestraintAuthority;
            bool applying = restraint != null
                && restraint.Holder == Object.InputAuthority
                && _context != null
                && _context.TryGetRole(ActorIds.From(Object.InputAuthority), out PlayerRole role)
                && role == PlayerRole.Homeowner;
            if (ApplyingCableTieState != applying)
            {
                ApplyingCableTieState = applying;
            }
        }

        // 좌석 번호 복제(Host, 매 틱) — 바뀔 때만 쓴다(423).
        //
        // 장부(CarSeats)가 아니라 <b>자동차 어댑터</b>에 묻는다 — 앵커를 찾는 쪽도 같은 어댑터라
        // 번호와 앵커가 한 곳에서 나와야 어긋나지 않는다.
        private void SyncSeat()
        {
            byte slot = 0;
            NetworkCarAuthority car = NetworkCarAuthority.FindInRunner(Runner);
            if (car != null && car.TryGetSeatIndex(ActorIds.From(Object.InputAuthority), out int seatIndex))
            {
                slot = (byte)(seatIndex + 1);
            }
            if (SeatSlotState != slot)
            {
                SeatSlotState = slot;
            }
        }

        // 금고 조작 여부 복제(Host, 매 틱) — 바뀔 때만 쓴다.
        private void SyncOperatingSafe()
        {
            bool operating = _context != null && TryGetOperatedSafe(out _);
            if (OperatingSafeState != operating)
            {
                OperatingSafeState = operating;
            }
        }

        // --- 후보 탐색 ---

        // 시작 시점의 상호작용 대상 하나 — 십자선 아래(눈→시선 구 캐스트, 두께 _interactCastRadius) 첫 번째 후보.
        // 배우당 동시 홀드 하나 원칙(소모형 장비 이중 소모 방지)이 눌림 1회=대상 1개 구조로 자연 성립한다.
        //
        // 히트마다 뿌리의 IHostInteractable을 찾아 분류한다(AimClassification.Interact):
        //   후보(내 역할로 성립 — IsCandidateFor)면 대상. 안 빼면 그 대상이 문·금고 앞에서 E를 가로채고, 은닉 함정은
        //   거부 사유로 존재가 샌다(역할 분리 2026-09-06).
        //   다른 플레이어의 몸은 통과("몸으로 막기 무효" — 문 앞에 선 동료 너머로 문이 열린다).
        //   트리거(함정 감지 구·줍기 구)는 통과 — 후보가 아닌 트리거가 뒤를 가리면 안 된다. 트리거를 캐스트에 넣는 이유는
        //   설치된 함정·바닥 장비·돈보따리의 콜라이더가 트리거뿐이기 때문이다(E로 회수·줍기).
        //   그 밖의 고정 콜라이더(벽·바닥·문짝(Environment)·후보 아닌 물체)는 막는다 — 시야 검사를 캐스트가 대체한다.
        //   단 가림은 중심 광선(두께 0)이 정하고 두께는 고르는 여유만 준다 — 구의 가장자리가 문 옆 벽을 스친 것을
        //   가림으로 보면 문 앞에서 E가 죽는다(실측 2026-09-06, AimSelection 주석).
        // 다른 층의 대상이 x·z만 겹쳐 잡히던 문제(원뿔 시절의 높이 차 한도)는 광선이 바닥·천장에 막히는 것으로 해소된다.
        private IHostInteractable FindAimedInteractable(PlayerRole role)
        {
            if (_aim == null)
            {
                _aim = AimProbe.GetOrAttach(gameObject);
            }
            int center = ClassifyInteract(_aim.CastAll(0f, _interactCastRange, ~0, QueryTriggerInteraction.Collide, AimHits), role);
            float occlusion = AimSelection.OcclusionDistance(AimKinds, AimDistances, center);
            int count = ClassifyInteract(_aim.CastAll(_interactCastRadius, _interactCastRange, ~0, QueryTriggerInteraction.Collide, AimHits), role);
            int pick = AimSelection.SelectFirst(AimKinds, AimDistances, count, occlusion);
            return pick >= 0 ? CandidateOf(AimHits[pick].Collider, role) : NearestReachablePickup(role, count);
        }

        // <b>팔이 닿는 거리의 바닥 물건은 가림에 접히지 않는다</b>(사용자 요청 2026-09-19: "그냥 주울 수 있게 해줘").
        //
        // 조준층은 앞을 막는 실체가 있으면 그 뒤의 후보를 전부 접는다. 문·금고처럼 <b>떨어져서 조작하는</b>
        // 대상에는 맞는 규칙인데, 바닥에 떨어진 물건은 사람이 <b>손을 뻗어</b> 집는 것이라 같은 규칙을 쓰면
        // 가구 밑에 들어간 순간 영영 못 줍는 물건이 된다.
        //
        // 실측(2026-09-19 실기): 프라이팬은 눈에서 1.44m 에 제대로 잡히는데 그 앞 <b>0.42m 에 식탁 상판</b>이
        // 있어 조준층이 접었고, 콘솔에는 <c>Input:NoTarget</c> 만 반복해서 찍혔다.
        //
        // <b>획득 규칙은 이미 이 해석과 같다.</b> 그쪽 시야 검사는 벽·바닥(Environment)만 장애물로 보고
        // 가구(Default)는 보지 않는다 — 바닥 장비 프리팹의 시야 마스크가 비어 있어 Environment 로 풀린다.
        // 즉 규칙은 「탁자 밑으로 손을 뻗어 집는다」를 허용하는데 <b>조준층만 막고 있었다.</b>
        //
        // 그래서 후보가 접혔을 때 한 번 더, <b>팔 닿는 거리 안의 손으로 집는 물건</b>만 본다.
        // 문·금고·자동차·설치된 함정·구조 대상은 그대로 가림을 지킨다 — 벽 너머로 문을 열면 안 된다.
        private IHostInteractable NearestReachablePickup(PlayerRole role, int count)
        {
            IHostInteractable best = null;
            float bestDistance = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                if (AimDistances[i] > _pickupReachRange || AimDistances[i] >= bestDistance)
                {
                    continue;
                }
                IHostInteractable candidate = CandidateOf(AimHits[i].Collider, role);
                if (candidate == null || !IsHandPickup(candidate.Interactable) || !HasClearReach(AimHits[i].Point))
                {
                    continue;
                }
                best = candidate;
                bestDistance = AimDistances[i];
            }
            return best;
        }

        // 손을 뻗어 집는 물건 — 바닥 장비와 돈보따리. 둘 다 즉시형이고 트리거 하나가 곧 그 물건이다.
        private static bool IsHandPickup(InteractableKind kind)
        {
            return kind == InteractableKind.GroundEquipment || kind == InteractableKind.MoneyBag;
        }

        // <b>눈보다 위로 솟은 것은 못 넘는다 — 낮은 것만 손을 뻗어 넘는다.</b>
        //
        // 처음에는 레이어로 갈랐다(Environment 면 막고 Default 면 통과). <b>실측에서 틀렸다</b>
        // (2026-09-19, Game Main): 바닥은 Environment 인데 <b>천장(midceil)과 칸막이 벽(Partitions_001)이
        // Default 였다.</b> 그 기준이면 칸막이 너머 물건이 집힌다 — 열어서는 안 되는 문이다.
        //
        // 레이어로는 못 가른다(가구도 칸막이도 Default). 그래서 <b>높이</b>로 가른다 —
        // 사람은 <b>탁자·침대처럼 눈 아래에 있는 것</b> 너머로는 손을 뻗지만, <b>벽·칸막이·천장처럼
        // 눈 위로 솟은 것</b> 너머로는 못 뻗는다. 그것이 이 함수의 전부다.
        //
        //   막는다   벽·칸막이·천장·키 큰 장(경계 윗면이 눈보다 위)
        //   넘는다   식탁·침대·낮은 선반(경계 윗면이 눈보다 아래)
        //
        // 내 몸은 뺀다(조준층이 자기 콜라이더를 빼는 것과 같은 이유). 트리거도 뺀다 — 함정 감지 구나
        // 다른 물건의 줍기 구가 길을 막으면 안 된다.
        private bool HasClearReach(Vector3 point)
        {
            Vector3 from = _aim != null ? _aim.Origin : transform.position + Vector3.up * _dropSightHeight;
            Vector3 delta = point - from;
            float length = delta.magnitude;
            if (length <= 0.01f)
            {
                return true;
            }
            int count = PhysicsBufferWatch.Check(Runner.GetPhysicsScene().Raycast(from, delta / length, ReachHits, length, ~0,
                QueryTriggerInteraction.Ignore), 8, "팔 닿는 거리 검사");
            for (int i = 0; i < count; i++)
            {
                Collider hit = ReachHits[i].collider;
                if (hit == null || hit.transform.IsChildOf(transform))
                {
                    continue;
                }
                // <b>땅은 못 넘는 것이 아니다 — 물건 밑에 있지 위에 있지 않다.</b>
                // 지형의 경계 상자는 맵 전체(실측 241m)라 높이로 재면 무조건 「솟은 것」이 된다.
                // 마당에 떨어진 물건을 주울 때 지면을 스친 히트 하나로 막히면 안 된다.
                if (hit is TerrainCollider)
                {
                    continue;
                }
                if (hit.bounds.max.y > from.y)
                {
                    return false;
                }
            }
            return true;
        }

        private int ClassifyInteract(int count, PlayerRole role)
        {
            for (int i = 0; i < count; i++)
            {
                Collider collider = AimHits[i].Collider;
                IHostInteractable candidate = CandidateOf(collider, role);
                AimKinds[i] = AimClassification.Interact(candidate != null, TrapSiteProbe.IsPlayerBody(collider), collider.isTrigger);
                AimDistances[i] = AimHits[i].Distance;
            }
            return count;
        }

        // 히트한 콜라이더가 속한 "내 역할의 후보" — 없으면 null.
        private IHostInteractable CandidateOf(Collider collider, PlayerRole role)
        {
            IHostInteractable candidate = collider.GetComponentInParent<IHostInteractable>();
            if (candidate == null)
            {
                return null;
            }
            // 멀티 피어 에디터 검증에서는 다른 피어의 오브젝트가 섞일 수 있다 — 내 러너 것만. 요청자 자신에게 붙은
            // 대상(자기 아바타의 속박 어댑터)은 조준층이 자기 콜라이더를 빼므로 오지 않지만, 규칙으로도 막아 둔다.
            if (candidate.Runner != Runner || candidate.InputAuthority == Object.InputAuthority)
            {
                return null;
            }
            // 경기에서 빠진 사람에게 붙은 대상(탈출자의 속박 어댑터)은 후보가 아니다 — 상호작용 판정에서도 제외한다.
            if (candidate.InputAuthority != PlayerRef.None && IsOutOfMatch(candidate.InputAuthority))
            {
                return null;
            }
            // <b>설치된 함정은 뿌리에 붙은 콜라이더로만 고른다</b>(실측 2026-09-20).
            //
            // 함정 프리팹은 뿌리에 감지 구 하나를 두고, 그 밖의 형상은 자식에 둔다 — 밀가루의 낙하 기둥
            // (FallColumn, 반지름 0.645·높이 3m)과 주먹의 타격 구역(StrikeZone)이 그렇다. 그 자식들도
            // GetComponentInParent 로 같은 함정을 답하므로, 2층에서 바닥붕괴를 보고 눌러도 천장에서
            // 바닥까지 내려온 밀가루 기둥이 <b>더 가까운 후보</b>로 먼저 잡혀 밀가루가 회수됐다.
            //
            // 자식 형상은 감지·연출용이고 「이 함정을 집는 자리」가 아니다. 후보에서 빼면 트리거는
            // 그대로 통과(Passable)가 되어 뒤에 있는 진짜 대상이 잡힌다.
            //
            // <b>예외는 자기가 집는 자리라고 밝힌 자식뿐이다</b>(TrapPickupVolume). 바닥붕괴는 뿌리의
            // 감지 구를 토큰 크기로 재우고 감지를 자식 상자에 넘겨서, 이 규칙만 두면 조준이 맞을
            // 콜라이더가 없어져 회수가 안 됐다(사용자 지적 2026-09-21). 옵트인이라 표시를 붙이지 않은
            // 밀가루 기둥·주먹 타격 구역은 예전 그대로 빠진다.
            // 설치된 함정은 <b>회수 상자(TrapPickupVolume)만</b> 조준 대상이다. 예전에는 뿌리에 붙은 감지 트리거 구도 세서,
            // 슬라임(1.38)·밀가루(1.15) 같은 큰 구 옆에 서면 시선이 그 구를 먼저 지나 엉뚱한 함정이 잡혔다(사용자 실기
            // 2026-09-27 "천장 밀가루를 회수하려는데 발밑 슬라임이 회수된다"). 상자는 스폰 때 모든 함정에 생긴다
            // (NetworkPlacedTrapAuthority.EnsurePickupVolume).
            if (candidate.Interactable == InteractableKind.PlacedTrap && collider.GetComponent<TrapPickupVolume>() == null)
            {
                return null;
            }
            return candidate.IsCandidateFor(Object.InputAuthority, role) ? candidate : null;
        }

        private void WarnNoContext()
        {
            if (!_contextWarned)
            {
                _contextWarned = true;
                Debug.LogWarning("[InteractionInputRelay] 장부 컨텍스트가 씬에 없다 — 상호작용 입력이 배달되지 않는다(배선 필요)");
            }
        }
    }
}
