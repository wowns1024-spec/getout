using System;
using System.Collections.Generic;
using Fusion;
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
    //   Interact(E)  내 역할로 성립하는 대상 중 가장 가까운 것에 눌림·뗌 배달(역할 분리 2026-09-06 —
    //                IHostInteractable.IsCandidateFor). 탑승 중이면 자동차가 출발 홀드로 분기.
    //   Drop(Q)      문맥 분기 — 탑승 중이면 하차, 돈보따리 운반 중이면 내려놓기,
    //                아니면 자유 칸의 일반 장비 드롭. 셋 다 즉시형이라 상승 에지 한 번.
    //   Slot1~4(숫자키) 손에 들 무기 칸 — 1 기본 무기, 2 자유 칸, 3·4 예약(빈 칸 = EmptySlot).
    //                함정을 들고 있었으면 집어넣는다. 도구(빠루·가위·락픽)도 들 수는 있지만 좌클릭은 무응답.
    //   함정 휠(G)   종류 선택은 UI가 휠을 그리고 뗌 순간의 결과만 RPC로 보낸다(RequestHoldTrap).
    //                꺼내는 순간이 곧 설치 미리보기(설치 모드)다 — E 진입 단계가 없다(A안).
    //   Fire(좌클릭)  손에 함정이면 설치 확정(배치 시작), 무기면 공격, 도구·빈손이면 NoWeapon.
    //   AltFire(우클릭) 설치 진행 중이면 취소(미리보기는 남는다), 아니면 함정을 집어넣는다(기본 무기로).
    //   가위 전달은 기능이 없다 — Q로 떨구고 상대가 E로 줍는다.
    //   손 바꾸기(숫자키·휠·집어넣기)는 수면·행동 불가·기절·속박 중엔 막힌다(HandSelection.CanChangeHand) — "장비 사용"이다.
    //   돈보따리 운반 중엔 함정을 들 수 없고 들고 있던 함정 손은 기본 무기로 돌아간다(함정 슬롯 잠금, 사용자 확정 2026-09-06).
    //
    // 손(HeldSlot·HeldTrapKind)은 여기 복제된다 — HUD가 "든 것"을 읽는 자리. 확정은 Host. 재고가 바뀌면
    // (드롭·자동 교환·설치 완료·이탈) 매 틱 재검증으로 손을 되돌린다(HandSelection.Revalidate).
    // 숫자키 비트는 계약 v1.2 요청분(Slot1~4 = 6~9, Network가 append)이다. 착륙 전에는 그 비트를 읽지 않는다 —
    // 이름으로 착륙을 확인한다(SlotButtonMask). 그동안은 RequestHoldSlot(RPC)이 숫자키의 길이다. 휠 홀드 비트(G)는
    // UI만 읽으니 여기서는 쓰지 않는다.
    //
    // 대상 식별은 후보 탐색까지만 한다: 컨텍스트 레지스트리에서 가장 가까운 상호작용
    // 대상(IHostInteractable — 홀드형·즉시형 공통 창구)을 고르되, 유효 거리·시야 판정은
    // 각 심판의 규칙 객체가 스냅샷으로 다시 검증한다(클라이언트 조준을 믿지 않는
    // Host 재검증 문법). 시선 조준 방식은 시선 방향 공개(Player 몫)가 착륙하면 재론.
    public sealed class InteractionInputRelay : NetworkBehaviour
    {
        // 후보 탐색 반경 — 판정 기준이 아니라 탐색 컷이다. 심판 유효 거리보다 넉넉하게
        // 잡아야 "거리 밖" 거부 사유가 심판에서 나온다(여기서 잘리면 무응답이 된다).
        [SerializeField] private float _candidateRadius = 6f;
        // 조준 원뿔(도). 아바타 정면 기준 이 각도 안의 대상만 후보다 — "보고 있는 것"만 집는다
        // (사용자 확정 2026-09-04: 금고를 안 보고 열리면 안 된다). 정면에 가장 가까운 것을 고른다.
        [SerializeField] private float _aimConeDegrees = 45f;
        // 후보 높이 차 한도(m). 탐색 반경은 수평으로 재므로 다른 층의 대상이 같은 x·z 근처에 있으면
        // 후보로 잡힌다(통합 실험 2차: 지하 Door_021 위 1층 Door_011, 지하 Door_013 위 현관 L). 층 간격이
        // 3.6~4.6m이고 아바타 위치는 캡슐 중심(바닥 +1.0)이라 지하→1층 문 루트는 2.6, 같은 층 바닥 대상은 1.0이다.
        // 2.0이면 같은 층(발밑·탁자 위·계단 중간)은 남고 다른 층은 0.6 여유로 걸러진다.
        [SerializeField] private float _candidateMaxHeightDifference = 2f;
        // 눈 = 아바타의 카메라. 피치까지 본다 — 발밑 장비는 내려다봐야 잡힌다(사용자 확정 2026-09-04).
        // Host는 다른 피어의 카메라 자세도 안다: Player의 Pitch·Yaw가 [Networked]라 Render가 매 프레임 적용한다.
        private Transform _eye;
        // 대상 오브젝트의 원점은 바닥이다. 바닥~이 높이 사이 어느 점이든 원뿔에 들어오면 조준한 것으로 본다.
        private const float AimTargetHeight = 1.5f;
        [SerializeField] private InteractionLedgerContext _context;

        // 바닥 유효 위치 측정("전방 우선, 막히면 발밑 폴백") — 드롭 자리와 임시 설치 자리.
        // 비워두면 Environment 레이어(InteractionLayers). 그마저 없으면 측정 없이 전방 지점을 유효로 본다.
        [SerializeField] private LayerMask _groundLayers;
        [SerializeField] private float _forwardDropDistance = 1f;
        [SerializeField] private float _groundProbeHeight = 1f;
        [SerializeField] private float _groundProbeDepth = 3f;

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
        // 컴파일도 되고 경고도 없다. 그래서 값이 아니라 **이름**으로 착륙을 확인한다: enum의 6번 자리 이름이
        // "Slot1"일 때만 그 비트를 읽는다(DetectSlotButtons, 도메인 로드 때 한 번). Network가 요청대로 append하면
        // 코드 수정 없이 켜지고, 다른 뜻으로 쓰면 꺼진 채로 남는다. 착륙 전 숫자키는 RequestHoldSlot(RPC)로 온다.
        private const int Slot1Button = 6;
        private const int SlotButtonCount = 4;
        private static readonly int SlotButtonMask = DetectSlotButtons();

        private static int DetectSlotButtons()
        {
            int mask = 0;
            for (int i = 0; i < SlotButtonCount; i++)
            {
                if (Enum.GetName(typeof(PlayerInputButton), Slot1Button + i) == "Slot" + (i + 1))
                {
                    mask |= 1 << i;
                }
            }
            return mask;
        }

        // 손 — 좌클릭의 뜻. 기본값 0 = 기본 무기(경기 시작에 전원 지급). 함정일 때만 종류가 있다.
        [Networked] public byte HeldSlotState { get; private set; }
        [Networked] public byte HeldTrapKindState { get; private set; }
        public HandSlot HeldSlot => (HandSlot)HeldSlotState;
        public TrapKind HeldTrapKind => (TrapKind)HeldTrapKindState;

        public override void Spawned()
        {
            if (!HasStateAuthority)
            {
                return;
            }
            if (_context == null)
            {
                _context = InteractionLedgerContext.FindInScene(gameObject.scene);
            }
            // 함정 설치 어댑터는 같은 아바타에 붙는다(배선 대장 — 아바타 부착 3종).
            _trapPlacement = GetComponent<NetworkTrapPlacementAuthority>();
            _context?.RegisterRelay(Object.InputAuthority, this);
            HookFeedFailureLog();
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (_context != null)
            {
                _context.UnregisterRelay(Object.InputAuthority, this);
            }
        }

        public override void FixedUpdateNetwork()
        {
            // 판정 진입은 Host에서만 — 클라이언트 예측 틱에서 심판을 부르면 판정이 두 곳에서 돈다.
            if (!HasStateAuthority)
            {
                return;
            }
            // 재고 변화(드롭·자동 교환·설치 완료·이탈)는 입력과 무관한 사건이라 입력 도착 전에 손부터 맞춘다.
            RevalidateHand();
            // 입력 권한자의 입력만 도착한다(Host는 전원 것을 받는다). 이 틱에 없으면 끝.
            if (!GetInput(out PlayerInputData input))
            {
                return;
            }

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
            // 숫자키 — 같은 틱에 둘이 오면 작은 번호가 이긴다(한 틱에 한 손). 착륙한 비트만 읽는다.
            for (int i = 0; i < SlotButtonCount; i++)
            {
                if ((SlotButtonMask & (1 << i)) != 0 && pressed.IsSet(Slot1Button + i))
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
            _target = FindNearestInteractable(role);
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
        // 종류는 손의 HeldTrapKind, 포즈는 [테스트전용] 전방 바닥 지점(조준 공급자 ITrapSiteSource 실물이
        // 착륙하면 그쪽으로). 설치 시작 판정 자체는 어댑터·코어가 지점 사실로 다시 한다 — 여기는 배달만.
        // --- 공격(무기 사용) ---
        //
        // 담당 공백을 Interaction이 맡았다(2026-09-04). 허가·탄약·효과는 코어 WeaponUseRule, 명중 판정은
        // 여기서 물리로: 원거리는 눈(카메라) 위치·방향으로 즉발 광선(391행의 실물 투사체는 후속), 근접은
        // 정면 부채꼴 안 가장 가까운 아바타. 적용은 피해자 아바타의 IDamageable(Player 계약)로 넘긴다.
        private static readonly RaycastHit[] ShotHits = new RaycastHit[16];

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
            if (_eye == null)
            {
                Camera cam = GetComponentInChildren<Camera>(true);
                _eye = cam != null ? cam.transform : transform;
            }
            NetworkObject victim = WeaponUseRule.IsRanged(weapon.Kind)
                ? FindRangedVictim(_context.WeaponRule.Settings.RangeFor(weapon.Kind))
                : FindMeleeVictim(_context.WeaponRule.Settings.MeleeRange, _context.WeaponRule.Settings.MeleeArcDegrees,
                    attacker.Role, in weapon);
            if (victim == null)
            {
                return; // 빗나감 — 탄약은 이미 소모됐다(392행)
            }
            ApplyHit(attacker.Role, in weapon, victim);
        }

        // 눈에서 시선 방향으로 광선. 첫 충돌이 아바타면 명중, 환경이면 빗나감 — 관통하지 않는다(393행).
        // 발사자 자신의 콜라이더는 무시한다(394행). 첫 몸이 면역(속박)이어도 거기서 멈춘다 — "속박된 면역 대상을
        // 향해 발사해 적중하더라도 탄약은 정상적으로 소비한다"(240행)라 투사체는 몸을 고르지 않는다.
        private NetworkObject FindRangedVictim(float range)
        {
            int count = Runner.GetPhysicsScene().Raycast(_eye.position, _eye.forward, ShotHits, range, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            NetworkObject victim = null;
            bool blocked = false;
            float blockDistance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                Transform hit = ShotHits[i].transform;
                if (hit.IsChildOf(transform))
                {
                    continue;
                }
                NetworkObject avatar = hit.GetComponentInParent<NetworkObject>();
                bool isAvatar = avatar != null && avatar.GetComponent<IDamageable>() != null;
                if (isAvatar)
                {
                    if (ShotHits[i].distance < best)
                    {
                        best = ShotHits[i].distance;
                        victim = avatar;
                    }
                }
                else if (ShotHits[i].distance < blockDistance)
                {
                    blocked = true;
                    blockDistance = ShotHits[i].distance;
                }
            }
            return victim != null && (!blocked || best < blockDistance) ? victim : null;
        }

        // 정면 부채꼴(반경·좌우 합계 각) 안에서 가장 가까운 "유효" 아바타 — "한 번 휘둘렀을 때 판정 순서상 가장 먼저
        // 맞은 유효 대상 한 명"(402행). 유효 = 눈에서 몸까지 환경이 막지 않고(Environment 레이어 — 벽·바닥과, 문
        // 프리팹의 콜라이더도 이 레이어에 둔다 2026-09-06), 명중 효과가 성립한다(속박 면역·규칙 미정 제외).
        // 최근접이 면역이면 그 뒤의 유효 대상을 친다 — 휘두름을 낭비하지 않는다.
        private NetworkObject FindMeleeVictim(float range, float arcDegrees, PlayerRole attackerRole, in EquipmentItem weapon)
        {
            Vector3 origin = transform.position;
            Vector3 forward = _eye.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 1e-4f)
            {
                forward = transform.forward;
            }
            float halfArc = arcDegrees * 0.5f;
            float best = range * range;
            LayerMask sightMask = InteractionLayers.Resolve(default);
            NetworkObject victim = null;
            foreach (PlayerRef player in Runner.ActivePlayers)
            {
                if (player == Object.InputAuthority || !Runner.TryGetPlayerObject(player, out NetworkObject avatar) || avatar == null)
                {
                    continue;
                }
                Vector3 to = avatar.transform.position - origin;
                to.y = 0f;
                if (to.sqrMagnitude > best || Vector3.Angle(forward, to) > halfArc)
                {
                    continue;
                }
                // 시야 — 스냅샷과 같은 기준(플레이어 몸 제외, 환경 장애물). 눈에서 상대 몸통(캡슐 중심)까지.
                if (!ActorSnapshotProbe.HasLineOfSight(Runner, _eye.position, avatar.transform.position, avatar.transform, transform, sightMask))
                {
                    continue;
                }
                if (!TryResolveHit(attackerRole, in weapon, avatar, out _, out _))
                {
                    continue;
                }
                best = to.sqrMagnitude;
                victim = avatar;
            }
            return victim;
        }

        // 피해자 사실(역할·상태·속박·탑승)을 장부에서 읽어 명중 효과를 정한다. 거짓 = 역할 미확정·면역·무효 적중.
        private bool TryResolveHit(PlayerRole attackerRole, in EquipmentItem weapon, NetworkObject victim,
            out int victimId, out WeaponHitEffect effect)
        {
            victimId = ActorIds.From(victim.InputAuthority);
            if (!_context.TryGetRole(victimId, out PlayerRole victimRole))
            {
                effect = default;
                return false;
            }
            _context.IncapacitationSource.TryGetIncapacitation(victimId, out IncapacitationKind victimState);
            effect = _context.WeaponRule.ResolveHit(
                weapon.Kind, attackerRole, victimId, victimRole, victimState, _context.CarSeats.IsAboard(victimId));
            return effect.Applies;
        }

        private void ApplyHit(PlayerRole attackerRole, in EquipmentItem weapon, NetworkObject victim)
        {
            if (!TryResolveHit(attackerRole, in weapon, victim, out int victimId, out WeaponHitEffect effect))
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
            if (effect.Incapacitation != IncapacitationKind.None)
            {
                damageable.ApplyIncapacitation(effect.Incapacitation, effect.IncapacitationSeconds, DamageSourceKind.OwnerAttack);
                cancelReason = effect.Incapacitation == IncapacitationKind.Asleep ? HoldCancelReason.Sleep : HoldCancelReason.Incapacitated;
            }
            if (effect.Damage > 0f || effect.KnockbackMeters > 0f)
            {
                float knockbackPower = effect.KnockbackMeters * _context.KnockbackSpeedPerMeter;
                damageable.ApplyDamage(new DamageRequest(effect.Damage, transform.position, DamageSourceKind.OwnerAttack, knockbackPower));
                if (effect.KnockbackMeters > 0f)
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
            if (!TryProbeGround(out Vector3 point))
            {
                HostNotifyDenied(InteractionDenial.Input(InputDenyReason.NoValidGround));
                return;
            }
            Quaternion facing = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            _trapPlacement.HostBeginPlacement(kind, point, facing);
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

        // 숫자키. 빈 칸이면 손은 그대로고 EmptySlot을 알린다 — "눌렀는데 아무 일도 없다"를 통지로.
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
                InteractionDenialFeed.Publish(in denial);
                return;
            }
            RpcDenied((byte)denial.Kind, denial.Code);
        }

        // 입력 권한자(= 요청자) 한 명에게만 간다. 값 두 바이트가 곧 UI 계약이다.
        [Rpc(RpcSources.StateAuthority, RpcTargets.InputAuthority, InvokeLocal = false)]
        private void RpcDenied(byte kind, byte code)
        {
            InteractionDenialFeed.Publish(new InteractionDenial((InteractionDenialKind)kind, code));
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

        // 전방 지점이 벽 안이면 하향 광선이 벽 콜라이더 안에서 출발해 벽을 뚫고 그 아래 바닥에 닿는다 —
        // 실물이 벽 속에 떨어진다("벽·가구 내부 … 놓을 수 없다", GAME_RULES 142행). 아바타에서 지점까지
        // 무엇이 막지 않는지 한 번 더 본다(전 레이어, 트리거 제외, 자기 콜라이더 무시). 막히면 발밑 폴백.
        private bool IsReachable(Vector3 point)
        {
            Vector3 from = transform.position;
            Vector3 delta = point + Vector3.up * 0.25f - from;
            float length = delta.magnitude;
            if (length <= 0.001f)
            {
                return true;
            }
            int count = Runner.GetPhysicsScene().Raycast(from, delta / length, ReachHits, length, ~0, QueryTriggerInteraction.Ignore);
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

        // 바닥 = 마스크 레이어(기본 Environment) 또는 Terrain. 마당·도로는 Environment가 아니라
        // 지형까지 바닥으로 보지 않으면 집 밖에서는 아무것도 내려놓을 수 없다(실측 2026-09-04).
        private bool TryRaycastDown(Vector3 from, int mask, out Vector3 point)
        {
            Vector3 origin = from + Vector3.up * _groundProbeHeight;
            // 러너의 물리 씬 — 멀티피어 모드에서 전역 Physics는 다른 씬을 본다.
            int count = Runner.GetPhysicsScene().Raycast(origin, Vector3.down, GroundHits, _groundProbeHeight + _groundProbeDepth,
                ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            point = default;
            for (int i = 0; i < count; i++)
            {
                Collider hit = GroundHits[i].collider;
                bool isFloor = ((1 << hit.gameObject.layer) & mask) != 0 || hit is TerrainCollider;
                if (isFloor && GroundHits[i].distance < best)
                {
                    best = GroundHits[i].distance;
                    point = GroundHits[i].point;
                }
            }
            return best < float.MaxValue;
        }

        // --- 후보 탐색 ---

        // 시작 시점에 가장 가까운 상호작용 대상 하나 — 컨텍스트 레지스트리에서 고른다
        // (어댑터들이 Spawned에서 스스로 등록, 매 눌림 씬 검색 없음). 배우당 동시 홀드
        // 하나 원칙(소모형 장비 이중 소모 방지)이 눌림 1회=대상 1개 구조로 자연 성립한다.
        // 바닥 원점에서 AimTargetHeight까지의 수직 구간 중 시선에 가장 가까운 점이 원뿔 안이면 조준.
        // 문(경첩 바닥점)·금고(밑면)·바닥 장비(바닥)가 원점 높이가 달라도 한 기준으로 통한다.
        private bool IsAimedAt(Vector3 eyePos, Vector3 aim, Vector3 targetFloor)
        {
            float best = float.MaxValue;
            for (float h = 0f; h <= AimTargetHeight + 0.01f; h += 0.25f)
            {
                Vector3 to = targetFloor + Vector3.up * h - eyePos;
                if (to.sqrMagnitude < 1e-4f)
                {
                    return true;
                }
                best = Mathf.Min(best, Vector3.Angle(aim, to));
            }
            return best <= _aimConeDegrees;
        }

        private IHostInteractable FindNearestInteractable(PlayerRole role)
        {
            IHostInteractable nearest = null;
            float radiusSqr = _candidateRadius * _candidateRadius;
            if (_eye == null)
            {
                Camera cam = GetComponentInChildren<Camera>(true);
                _eye = cam != null ? cam.transform : transform;
            }
            Vector3 eyePos = _eye.position;
            Vector3 aim = _eye.forward;
            // 원뿔 안에서는 가까운 것 우선 — 각도 우선이면 금고 옆에서 서쪽을 보다가 4m 뒤 하수구가
            // 잡혀 거리 초과가 난다(실측 2026-09-04).
            float bestSqr = float.MaxValue;
            var candidates = _context.Interactables;
            for (int i = 0; i < candidates.Count; i++)
            {
                IHostInteractable candidate = candidates[i];
                // 멀티 피어 에디터 검증에서는 다른 피어의 등록이 섞일 수 있다 — 내 러너 것만.
                if (candidate.Runner != Runner)
                {
                    continue;
                }
                // 요청자 자신에게 붙은 대상(자기 아바타의 속박 어댑터)은 제외 — 거리 0이라
                // 항상 최근접이 되어 다른 모든 대상을 가려버린다. 씬 오브젝트는 None이라 통과.
                if (candidate.InputAuthority == Object.InputAuthority)
                {
                    continue;
                }
                // 내 역할로 지금 아무 행위도 성립하지 않는 대상(집주인에게 금고, 도둑에게 은닉 함정, 묶이지도
                // 기절하지도 않은 동료 아바타)은 최근접 경쟁에서 뺀다 — 안 빼면 그 대상이 문·금고 앞에서 E를
                // 가로채고, 은닉 함정은 거부 사유로 존재가 샌다(역할 분리 2026-09-06).
                if (!candidate.IsCandidateFor(Object.InputAuthority, role))
                {
                    continue;
                }
                Vector3 to = candidate.transform.position - transform.position;
                if (Mathf.Abs(to.y) > _candidateMaxHeightDifference)
                {
                    continue;
                }
                to.y = 0f;
                if (to.sqrMagnitude > radiusSqr)
                {
                    continue;
                }
                if (!IsAimedAt(eyePos, aim, candidate.transform.position))
                {
                    continue;
                }
                if (to.sqrMagnitude < bestSqr)
                {
                    bestSqr = to.sqrMagnitude;
                    nearest = candidate;
                }
            }
            return nearest;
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
