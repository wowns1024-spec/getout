using System;
using Fusion;
using GetOut.Core;
using GetOut.Network;
using UnityEngine;

namespace GetOut.Player
{
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PlayerInputAdapter))]  //GameObject에 PlayerInputAdapter가 없을시 자동으로 붙여줌+adapter만 벗겨내는것도 막아줌
                                                    //->Spawned()의 GetComponent<PlayerInputAdapter>()가 null을 반환할 경로가 에디터 수준에서 차단

    public class PlayerMovementController : NetworkBehaviour, IBeforeAllTicks
    {
        [SerializeField] private PlayerMovementSettings settings;
        //[Networked] 프로퍼티 두 개
        //         Stamina, VerticalVelocity
        //         (접지는 더 이상 예외가 아니다 — 매 틱 재조회에서 [Networked] Grounded 로 바뀌었다.
        //          아래 Grounded 선언부 주석이 이유다.)
        [Networked] private float Stamina { get; set; }
        [Networked] private float VerticalVelocity { get; set; }
        [Networked] private float TimeSinceRun { get; set; }
        [Networked] private NetworkButtons PreviousButtons { get; set; }

        [Networked] private Vector3 KnockbackVelocity { get; set; }   // 신규 — 틱을 넘는 속도이므로 필수

        // <b>접지도 틱을 넘는 값이라 복제한다.</b>
        //
        // 예전에는 매 틱 controller.isGrounded 를 그대로 읽었다. 그런데 그 값은 <b>롤백되지 않는다</b> —
        // [Networked] 가 아니라 CharacterController 내부 상태다. 게다가 BeforeAllTicks 가 리심마다
        // 컨트롤러를 껐다 켜는데(아래 주석), 토글은 그 내부 접지를 <b>초기화한다.</b> 그래서 클라이언트는
        // 되감을 때마다 「공중에 있다」로 시작해 중력·점프 갈래를 호스트와 다르게 굴렸다.
        //
        // 실측(2026-09-20 점프 17회): 클라이언트 아바타 Y 가 점프 중 최대 <b>0.23m</b> 위아래로 튕겼고
        // (방향 뒤집힘 중앙 11회), 리심이 없는 호스트는 0.028m·0.5회로 사실상 없었다. 그 차이가
        // "점프할 때 끊긴다"의 정체다.
        //
        // 값을 복제하면 리심이 <b>호스트가 그 틱에 봤던 접지</b>로 되돌려 주므로 같은 갈래를 탄다.
        // 뜻은 예전과 같다 — 원래 주석대로 "지난 Move 의 결과"다.
        [Networked] private NetworkBool Grounded { get; set; }

        private Vector3 LastGroundedPosition { get; set; }   // 낙하 복귀 지점. 접지 틱마다 갱신
        private float GroundedStreak { get; set; }          // 연속 접지 시간
        private Vector3 CandidateGroundPos { get; set; }    // 이번 접지 구간의 시작 위치


        private CharacterController controller;
        private float groundedStepOffset;  // 접지 시 복원할 원래 단차 높이 (-449)
        private NetworkTransform networkTransform;   // 낙하 복귀 텔레포트용 — Spawned에서 캐싱
        private bool lastOverGround;                 // OnGUI 표시용 — FUN에서 갱신 (OnGUI는 프레임당 여러 번 돌아 레이캐스트 금지)
        private PlayerHealthController health;

        [Networked] private Vector2 AnimMoveDir { get; set; }
        [Networked] private NetworkBool AnimIsRunning { get; set; }
        [Networked] private NetworkBool AnimIsGrounded { get; set; }
        [Networked] private float PendingLaunch { get; set; }   // 틱을 넘는 값 — KnockbackVelocity와 같은 이유
        [Networked] private float HangRemaining { get; set; }   // 틱을 넘는 값 — PendingLaunch와 같은 이유. 리심 롤백 대상

        private Animator animator;
        private static readonly int HorId = Animator.StringToHash("Hor");
        private static readonly int VertId = Animator.StringToHash("Vert");
        private static readonly int StateId = Animator.StringToHash("State");
        private static readonly int IsJumpId = Animator.StringToHash("IsJump");
        private static readonly int VertSpeedId = Animator.StringToHash("VertSpeed");
        private static readonly int HitId = Animator.StringToHash("Hit");
        private static readonly int IsDownId = Animator.StringToHash("IsDown");
        private static readonly int AttackId = Animator.StringToHash("Attack");
        private static readonly int AttackSpeedId = Animator.StringToHash("AttackSpeed");
        // 공격 승인 신호(-412). 같은 오브젝트의 Interaction 컴포넌트가 구현한다.
        // 남의 컴포넌트라 ChangeDetector가 못 보므로 Render에서 직접 비교한다 (-414)
        private IInteractionStateQuery interaction;
        private byte lastAttackSequence;

        // 발소리 (-477). 이동 거리를 누적해 임계를 넘을 때마다 한 번.
        // 애니메이션 이벤트는 클립마다 심어야 해서 이번 범위 밖.
        //
        // 바닥 재질별로 짝을 배선한다 (-483). RolePart(-432)·BgmClip(-481)과 같은 꼴 —
        // 인스펙터에서 「이 태그에 이 클립들」을 짝지어 둔다.
        [Serializable]
        private struct FloorFootstep
        {
            // 빈 문자열이면 태그 없는 바닥의 기본값이다. 실내 바닥은 씬에 구워져 있어 태그가 없고,
            // 실내는 전부 나무로 간다(기획 2026-09-21) — 68개에 태그를 일괄로 박는 것보다
            // 기본값 하나가 낫다. 새 바닥을 놓을 때마다 태그를 기억하지 않아도 된다.
            public string tag;

            // 걷기·달리기를 따로 둔다 (-477). 같은 재질이어도 발 디디는 세기가 달라 소리가 다르다.
            public AudioClip[] walkClips;
            public AudioClip[] runClips;   // 비워두면 walkClips를 쓴다
        }

        // 같은 tag가 둘이면 먼저 배선된 것이 이긴다 — BgmPlayer.ClipOf와 같은 규약.
        // 태그 문자열의 정본은 GetOut.Core.FloorTags다.
        [SerializeField] private FloorFootstep[] footsteps;
        [SerializeField] private float walkStepDistance = 2.2f;
        [SerializeField] private float runStepDistance = 3.0f;
        private float stepAccumulated;
        private Vector3 lastFootstepPosition;
        private string currentFloorTag;   // 마지막으로 밟은 바닥. OnControllerColliderHit이 채운다

        // 스태미나 게시(UI 요청). PlayerHealthController의 LocalPlayerHealth 게시와 같은 규약.
        private ChangeDetector _changeDetector;
        private int mySceneHandle;   // 파괴 후 gameObject 접근은 NRE (-306)
        private bool isLocalAvatar;  // Spawned에서 한 번 계산
        private float lastPublishedStamina;   // 게시 임계값 비교용 (-475 후속)
        // 배속 계산용. 상수 대신 클립에서 길이를 읽는다 — 클립을 갈아도 코드가 안 바뀌게
        [SerializeField] private AnimationClip attackSwingClip;

        // 스윙음 (-496). 무기별로 나눈다 — 팬과 방망이는 휘두르는 소리가 다르다.
        // 원거리(마취총·테이저건)는 PlayAttack이 이미 걸러내므로 여기에 칸을 두지 않는다.
        [SerializeField] private AudioClip panSwingClip;
        [SerializeField] private AudioClip batSwingClip;

        // 기절음 (-496).
        //
        // <b>왜 이 컴포넌트인가.</b> PlayerHealthController 는 [Networked] 장부라 로컬 연출을
        // 얹지 않는다(PlayerBgmReporter 주석과 같은 가름). 그렇다고 PlayerBgmReporter 처럼
        // 컴포넌트를 새로 빼지도 않았다 — 그쪽이 독립한 이유는 「게시자는 피어당 하나」라
        // 로컬 아바타에서만 돌아야 했고 전투 판정용 링 버퍼를 들고 있어서인데, 기절음은
        // 반대다. 전 피어에서 나야 하고 들고 다닐 상태가 하나도 없다. 여기는 이미 health 를
        // 쥐고 PlayHitReaction 을 그쪽에서 받고 있으며 발소리로 LocalSfx 통로까지 열어 둔
        // 곳이라, 컴포넌트를 더 붙여 health·씬 핸들을 다시 캐싱할 값을 치를 이유가 없다.
        [SerializeField] private AudioClip knockedOutClip;

        [Networked] private NetworkBool WasSeated { get; set; } // 지난 틱 탑승 여부. CC 토글을 착석·하차 전이에만 돌린다 (-429, J1 리뷰 ②③)

        private void Awake()
        {
            // controller 캐싱은 여기 남겨도 된다.
            // 네트워크와 무관한 로컬 컴포넌트 참조이기 때문.
            controller = GetComponent<CharacterController>();
            groundedStepOffset = controller.stepOffset;
            animator = GetComponentInChildren<Animator>();
        }

        public override void Spawned()
        {
            if (settings == null)
            {
                Debug.LogError("[PlayerMovementController] settings 미배선 — 이동·스태미나 전부 죽는다", this);
                return;
            }

            health = GetComponent<PlayerHealthController>();
            // 기절음 구독 (-496). isLocalAvatar 로 가르지 않는다 — OnIncapacitated 는
            // ChangeDetector 기반이라 전 피어에서 발화하고, 기절음도 전 피어에서 들려야 한다.
            if (health != null) health.OnIncapacitated += OnIncapacitated;

            interaction = GetComponent<IInteractionStateQuery>();
            if (interaction == null)
                Debug.LogError("[Attack] IInteractionStateQuery 없음 — 공격 모션 불가", this);
            else lastAttackSequence = interaction.AttackSequence;

            networkTransform = GetComponent<NetworkTransform>();
            if (networkTransform == null)
                Debug.LogError("[Fall] NetworkTransform 없음 — 낙하 복귀 텔레포트 불가", this);

            if (HasStateAuthority)
            {
                Stamina = settings.MaxStamina;
                LastGroundedPosition = transform.position;
            }

            lastFootstepPosition = transform.position;
            VerifyFootsteps();   // 배선 오타는 조용히 기본값으로 떨어지므로 스폰 때 검사한다 (-483)
            VerifyCombatClips(); // 미배선은 예외 없이 그 소리만 사라지므로 스폰 때 검사한다 (-496)

            _changeDetector = GetChangeDetector(ChangeDetector.Source.SimulationState);
            mySceneHandle = gameObject.scene.handle;
            isLocalAvatar = HasInputAuthority;

            if (isLocalAvatar)
                LocalPlayerStamina.Publish(mySceneHandle, this, Stamina, settings.MaxStamina);
            lastPublishedStamina = Stamina;

            //내 아바타일 때만 입력 제공자로 등록
            //         Object.HasInputAuthority 검사 필수
            //         GetComponent<PlayerInputAdapter>() 로 어댑터를 찾고
            //         NetworkServices.Instance.SetInputProvider(adapter.CollectInput)
            if (Object.HasInputAuthority)
            {
                var adapter = GetComponent<PlayerInputAdapter>();
                NetworkServices.Instance.SetInputProvider(adapter.CollectInput);
                adapter.EnableActions();

            }
            if (!HasStateAuthority)
            {
                // CharacterController는 생성 시점(프리팹 기본 좌표 -3.5, 0, -10) 위치를 내부 캐시한다.
                // Client 복제 스폰은 NetworkTransform이 그 캐시가 생긴 "뒤에" transform을 옮기므로,
                // 첫 Move()가 캐시 기준으로 계산해 스폰 위치를 덮어씀 — 계측: Move 직후 (-2.42, 0.00, -10.00).
                // 껐다 켜서 현재 transform으로 재초기화. 죽은 코드 아님 — 지우면 Client 아바타가 다시 낙하한다.
                // Host는 제외(!HasStateAuthority): onBeforeSpawned(PlayerSpawner.ApplySpawnPose)가 Awake보다
                // 앞이라 CC가 처음부터 맞는 위치를 캐시 — 같은 기법이 그쪽에 이미 있다.
                controller.enabled = false;
                controller.enabled = true;
            }
        }

        //Despawned 추가
        //         public override void Despawned(NetworkRunner runner, bool hasState)
        //         내 아바타였다면 SetInputProvider(null) 로 해제
        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            UnsubscribeHealth();

            if (isLocalAvatar) LocalPlayerStamina.Clear(mySceneHandle, this);

            // 권한 조건 밖: 파괴 순서에 따라 Object 접근이 실패할 수 있고,
            // 어댑터의 actionsEnabled 가드가 남의 액션을 건드리지 않음을 보장한다(-306)
            GetComponent<PlayerInputAdapter>()?.DisableActions();

            if (Object.HasInputAuthority)
                NetworkServices.Instance?.SetInputProvider(null);
        }

        private void OnDestroy()
        {
            // isLocalAvatar 가드보다 앞이다 — 구독은 전 피어에 걸려 있어 남의 아바타도 풀어야 한다
            UnsubscribeHealth();

            if (!isLocalAvatar) return;
            LocalPlayerStamina.Clear(mySceneHandle, this);
        }

        // Despawned·OnDestroy 두 곳에서 불린다 — PlayerBgmReporter.Cleanup 과 같은 모양.
        // health 를 비워 두 번째 호출을 무해하게 만든다(-= 자체도 두 번 불려 안전하다).
        private void UnsubscribeHealth()
        {
            if (health == null) return;
            health.OnIncapacitated -= OnIncapacitated;
            health = null;
        }

        // Health 의 Render 안에서 불린다 — 구독자 예외가 게시자 쪽으로 새면 그 변경 감지 루프가
        // 통째로 끊기므로 가볍게 둔다(PlayerBgmReporter.OnDamaged 와 같은 이유).
        //
        // KnockedOut 일 때만 재생한다. OnIncapacitated 는 None→무언가 말고도 <c>curr &gt; prev</c> 인
        // 상태 상승에서 다시 발화하므로, Disabled(테이저) 중에 속박이 걸리면 한 번 더 온다.
        // Disabled·Asleep 은 짧고 흔해서 6.28초 스팅어를 매번 깔면 시끄럽고 저희끼리 겹친다 —
        // 여기서 걸러 두면 Disabled→KnockedOut 상승만 통과해 의도한 한 번이 남는다.
        private void OnIncapacitated(IncapacitationKind kind)
        {
            if (kind != IncapacitationKind.KnockedOut) return;
            if (knockedOutClip == null) return;

            // 발소리(PlayFootstepIfDue)와 같은 문법 — TryGet 실패는 조용히 버리고 씬 핸들은 캐싱하지 않는다
            if (!LocalSfx.TryGet(gameObject.scene.handle, out var sfx)) return;
            sfx.Play3D(knockedOutClip, transform.position);
        }
        public void ApplyKnockback(Vector3 sourcePosition, float power)
        {
            if (!Object.HasStateAuthority) return;
            Vector3 dir = transform.position - sourcePosition;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;  // TODO: 같은 위치 폭발 — 방향 불능. 무시할지 임의 방향일지 결정·주석
            KnockbackVelocity += dir.normalized * power;   // += : 연속 피격 누적 (점프와 동일 선택)
        }
        // 외부 수직 임펄스 요청 (-428, J3 바운스 패드).
        // 세기는 호출자(Interaction)가 정한다 — ApplyKnockback의 power와 같은 태도로 상한 클램프 없음.
        // 참고: JumpImpulse 4.5f가 일반 점프. 60Hz에서 upwardSpeed 50이면 틱당 약 0.83m 변위라
        //       얇은 콜라이더는 통과할 수 있다(천장 관통 기믹이면 의도, 벽이면 버그) — 실기에서 J3와 값 조율.
        // 넉백과 달리 Max: 겹친 패드는 가장 센 것 하나만 먹는다(누적하면 두 배로 날아감).
        public void ApplyLaunch(float upwardSpeed)
        {
            if (!Object.HasStateAuthority) return;
            if (upwardSpeed <= 0f) return;
            PendingLaunch = Mathf.Max(PendingLaunch, upwardSpeed);

        }
        // 천장 매달리기 요청 (-458, J3 바운스 패드). 지금부터 seconds 동안 수직 속도 0.
        // ApplyLaunch의 Max와 달리 덮어쓴다 — 이미 매달린 중 재요청이면 시간을 갱신한다(J3 계약 명시).
        public void ApplyHang(float seconds)
        {
            if (!Object.HasStateAuthority) return;
            if (seconds <= 0f) return;
            HangRemaining = seconds;
        }
        // 리심(되감기) 구간이 시작되기 전 한 번 불린다.
        // [Networked] 상태와 transform은 롤백되지만 CharacterController 내부 위치는 복제 대상이 아니라
        // 롤백되지 않는다 — 되돌린 좌표에서 Move를 부르면 CC가 기억하는 지난 자리에서 스윕이 시작돼
        // 차이가 매 정정마다 누적된다(J1 실측: 틱당 최대 32.8m, 정상 상한 0.156m의 210배 — -307).
        // 껐다 켜서 현재 transform으로 재초기화. Photon의 NetworkCharacterController도 같은 지점에서
        // 같은 처리를 한다. -295(스폰 시 CC 캐시)와 같은 원인의 상시 버전.
        public void BeforeAllTicks(bool resimulation, int tickCount)
        {
            if (!resimulation) return;


            controller.enabled = false;
            controller.enabled = true;
        }
        public override void FixedUpdateNetwork()
        {
            // 낙하 복귀는 틱의 첫 행동 — 같은 틱에 Move를 돌리지 않는다 (텔레포트 위치를 스윕이 흔들지 않게)
            if (HasStateAuthority && transform.position.y < settings.KillFloorY)
            {
                RecoverFromFall();
                return;
            }

            // 탑승 중 갈래 (-429). 좌석 위치는 Interaction이 정하고 아바타를 옮기는 것은 Player다
            // (IInteractionStateQuery.IsSeated 주석: "아바타 위치는 Player 컨트롤러가 매 틱 덮어쓰기 때문").
            
            // 계산기를 통째로 건너뛴다 — intent만 잠그면 좌석은 공중이라 isGrounded가 거짓이고,
            // 중력이 매 틱 누적돼 내릴 때 그 속도로 땅에 꽂힌다. Render의 VertSpeedId(280행)가
            // VerticalVelocity를 읽으므로 차 안에서 낙하 모션도 난다.
            
            // SeatRotation은 쓰지 않는다: PlayerLookController가 매 틱 몸통 yaw를 덮어쓰고(113줄),
            // 조수석·뒷좌석에서 운전석 NPC와 다른 탑승자를 봐야 하므로 시점은 플레이어 것이다. J3 공유 필요.
            if (interaction != null && interaction.IsSeated)
            {
                // CC 토글은 착석 첫 틱에만. 좌석 중에는 Move를 부르지 않으므로 그 사이 캐시가 읽히지 않는다.
                // 매 틱 껐다 켜면 OnTriggerExit가 매 틱 나가 트랩 겹침 판정을 흔든다 (J1 리뷰 ②③)
                if (!WasSeated) controller.enabled = false;
                transform.position = interaction.SeatPosition;
                if (!WasSeated) controller.enabled = true;

                WasSeated = true;
                VerticalVelocity = 0f; KnockbackVelocity = Vector3.zero; PendingLaunch = 0f; HangRemaining = 0f;
                AnimIsGrounded = true;
                AnimMoveDir = Vector2.zero;
                AnimIsRunning = false;

                return;   // 계산기·Move 건너뜀
            }

            // 하차 전이 — 좌석 중 차가 움직여 CC 캐시가 뒤처져 있다. 아래 Move가 옛 자리에서 스윕을 시작하지 않게 재초기화
            //
            // 여기서 <b>탄 자리로 되돌린다</b> (-469). 안 하면 내린 사람이 좌석 자리에 그대로 서서 차 안에 박힌다
            // (IInteractionStateQuery.SeatExitPosition 주석: "하차할 땐 E 눌렀던 위치에서 다시 내리게끔").
            // 읽는 때가 바로 이 틱이다 — 좌석은 이미 비었지만 그 값은 배우의 복제 상태라 남아 있다.
            // CC를 끈 사이에 옮기는 이유는 착석 쪽(244행)과 같다: CC가 켜진 채로 transform.position을 대입하면
            // 내부 캐시와 어긋난다 (-307).
            //
            // <b>권한을 보지 않는 것은 착석 쪽과 같은 규칙이다.</b> 좌석 자세는 복제하지 않고 각 피어가 자기
            // 자동차에서 앵커를 찾아 매 틱 옮긴다(SeatPosition 주석) — 그래서 이 아바타의 CC 캐시는 모든 피어에서
            // 똑같이 뒤처져 있고, 재초기화도 모든 피어가 해야 한다. 위치 대입이 피어마다 돌아도 어긋나지 않는다:
            // SeatExitState가 복제 상태라 모두 같은 좌표를 쓴다(InteractionInputRelay). 오히려 권한으로 막으면
            // 클라이언트의 예측 아바타가 호스트 좌표를 받을 때까지 좌석에 남아 차 안에서 Move 스윕을 시작한다.
            //
            // interaction 가드: WasSeated는 복제 상태라 착석 갈래(interaction != null)를 거치지 않고도 참으로
            // 도착할 수 있다. 그때도 CC 재초기화는 그대로 필요하므로 위치만 건너뛴다 — interaction 없으면
            // 원래대로 도는 jumpBlocked·isRestrained와 같은 원칙.
            if (WasSeated)
            {
                controller.enabled = false;
                if (interaction != null) transform.position = interaction.SeatExitPosition;
                controller.enabled = true;
                WasSeated = false;
            }
            // 입력 수신
            //         if (GetInput(out PlayerInputData data)) { ... }
            //         실패하면 입력 없이 진행 — 아래 참고
            MoveIntent intent = default; // 먼저 선언, 입력 없으면 전부 0/false

            if (GetInput(out PlayerInputData data))
            {
                // 2D 입력축과 버튼 에지 판정은 순수 변환 함수에서 일관되게 처리한다.
                intent = PlayerInputMapper.ToMoveIntent(data, PreviousButtons);
                // 다음 틱 비교용으로 저장
                PreviousButtons = data.Buttons;

            }

            // 금고 조작 중엔 점프 의도만 지운다 (-417). Jump 비트는 Host 금고 미니게임이 읽어야 하므로
            // 어댑터에서 지우지 않고 소비자인 여기서 가린다. FUN 안이라 리심 틱에서도 그 틱의 값으로 판정된다.
            // interaction 없으면 원래대로 점프 — health null과 같은 원칙.
            bool jumpBlocked = interaction != null
                && interaction.IsOperatingSafe;
            if (jumpBlocked) intent.jumpPressed = false;

            // MoveState 조립
            //         new MoveState(...) — 필드 순서 확인 필요
            //         isGrounded 는 controller.isGrounded 를 그대로
            MoveState state = default;

            state.stamina = Stamina;
            state.verticalVelocity = VerticalVelocity;
            state.isGrounded = Grounded;   // 복제·롤백되는 값 — 위 Grounded 주석
            state.timeSinceRun = TimeSinceRun;
            state.knockbackVelocity = KnockbackVelocity;
            state.pendingLaunch = PendingLaunch;
            state.hangRemaining = HangRemaining;
            // 속박 사실은 Interaction 쪽 복제 값이다 (-494). 계산기가 이 값으로 행동불능 차단을 풀고
            // 기어가기 속도로 바꾼다. interaction 없으면 false — health null과 같은 원칙(위 jumpBlocked 주석).
            state.isRestrained = interaction != null && interaction.IsRestrained;

            float speedMultiplier = health != null ? health.CurrentSpeedMultiplier : 1f;
            // 행동불능 판정 — -92의 조회 계약을 자가 소비. health 없는 프리팹에서도 이동은 살아야 하므로 null이면 false
            bool movementBlocked = health != null
                && health.TryGetIncapacitation(out IncapacitationKind kind)
                && HealthRules.BlocksMovement(kind);

            // Calculator 호출
            state = PlayerMovementCalculator.Calculate(state, intent, settings, Runner.DeltaTime,
                                                       speedMultiplier, movementBlocked, out Vector3 displacement, out bool isRunning);            // 결과를 [Networked] 에 되돌려 담기
            Stamina = state.stamina;
            VerticalVelocity = state.verticalVelocity;
            TimeSinceRun = state.timeSinceRun;
            KnockbackVelocity = state.knockbackVelocity;
            PendingLaunch = state.pendingLaunch;
            HangRemaining = state.hangRemaining;

            // 공중에서는 단차 오르기를 끈다 (-449, J3 요청). 붕괴 함정으로 발밑이 사라진 순간 이미 비접지인데
            // stepOffset 0.3이 살아 있으면, 넉백으로 밀려가는 동안(바나나 약 41m/s) 구멍 건너편 타일 모서리를
            // 계단으로 밟고 올라서 떨어지지 않는다. 4m 타일 통과가 약 0.1초인데 0.3m 낙하에는 0.25초가 필요하다(J3 계측).
            // Move 앞에 둔다 — stepOffset은 이번 Move의 스윕이 읽는 값이라 뒤에 두면 한 틱 늦는다.
            // state.isGrounded(= 위에서 담은 controller.isGrounded) 자체가 지난 Move의 결과라 판정은 한 틱 뒤처지지만, 60Hz에서 한 틱은
            // 넉백 41m/s 기준 약 0.7m — 타일 한 변 2~4m 안이라 수용 가능.
            controller.stepOffset = Grounded ? groundedStepOffset : 0f;

            controller.Move(transform.TransformDirection(displacement)
                + state.knockbackVelocity * Runner.DeltaTime);

            // 이번 Move 의 결과를 남긴다 — 다음 틱이 state.isGrounded 로 읽고, 리심이 이 값을 되돌린다.
            Grounded = controller.isGrounded;
            lastOverGround = controller.isGrounded && IsCenterOverGround();

            if (HasStateAuthority)
            {
                if (lastOverGround)
                {
                    if (GroundedStreak == 0f) CandidateGroundPos = transform.position;   // 구간 시작점 기록
                    GroundedStreak += Runner.DeltaTime;
                    if (GroundedStreak >= settings.SafeGroundConfirmSeconds)
                    {
                        LastGroundedPosition = CandidateGroundPos;   // "1초 전에 서 있던 곳"이 안전 지점
                        GroundedStreak = 0f;                         // 다음 구간
                    }
                }
                else GroundedStreak = 0f;                            // 공중·모서리면 구간 리셋
            }
            AnimMoveDir = new Vector2(intent.moveX, intent.moveZ);  // ← 차단(movementBlocked)됐으면 intent가 default라 자동으로 0
            AnimIsRunning = isRunning;
            AnimIsGrounded = Grounded;
        }
        private bool IsCenterOverGround()
        {
            Vector3 origin = transform.position + controller.center;
            float length = controller.height * 0.5f + 0.3f;
            // Multi-Peer: 아바타는 런너의 물리 씬에 있다. Physics.Raycast(기본 씬)는 아무것도 못 맞힘 (-55)
            return Runner.GetPhysicsScene().Raycast(origin, Vector3.down, length, ~0, QueryTriggerInteraction.Ignore);
        }
        private void RecoverFromFall()
        {
            if (networkTransform == null) return;   // Spawned에서 이미 에러 로그 — 여기서 매 틱 예외 방지
            Vector3 target = LastGroundedPosition + Vector3.up * 0.5f;
            Debug.LogWarning($"[Fall] Y {transform.position.y:F1} 추락 — {target}로 복귀. 씬에 바닥/스폰 포인트 확인 필요");
            controller.enabled = false;
            networkTransform.Teleport(target);   // 보간 끊고 스냅 — transform 대입은 클라·렌더 보간이 되돌림
            controller.enabled = true;
            VerticalVelocity = 0f; KnockbackVelocity = Vector3.zero; PendingLaunch = 0f; HangRemaining = 0f;
        }
        public override void Render()
        {
            // 스태미나 게시 — 값이 실제로 바뀐 틱에만. animator/interaction 가드보다 앞에 둔다(그 둘이 없어도 게시는 나가야 함).
            // 달리는 동안 매 틱 바뀌므로 MaxStamina의 1% 이상 변했을 때만 게시한다(E 리뷰 ①).
            // 단 0 또는 Max에 도달했을 때는 무조건 게시 — 안 그러면 막대가 가득/빈 직전에서 멈춘 채 안 고쳐진다.
            // 경계에서 한 번만 — 같은 값이 반복되면 안 나간다.
            if (isLocalAvatar)
            {
                foreach (var change in _changeDetector.DetectChanges(this))
                {
                    if (change != nameof(Stamina)) continue;
                    float delta = Mathf.Abs(Stamina - lastPublishedStamina);
                    bool atBoundary = (Stamina <= 0f || Stamina >= settings.MaxStamina)
                                      && !Mathf.Approximately(Stamina, lastPublishedStamina);
                    if (delta >= settings.MaxStamina * 0.01f || atBoundary)
                    {
                        LocalPlayerStamina.Publish(mySceneHandle, this, Stamina, settings.MaxStamina);
                        lastPublishedStamina = Stamina;
                    }
                }
            }

            if (animator == null) return;
            animator.SetFloat(HorId, AnimMoveDir.x, 0.1f, Time.deltaTime);
            animator.SetFloat(VertId, AnimMoveDir.y, 0.1f, Time.deltaTime);
            animator.SetFloat(StateId, AnimIsRunning ? 1f : 0f, 0.1f, Time.deltaTime);
            animator.SetBool(IsJumpId, !AnimIsGrounded);
            animator.SetFloat(VertSpeedId, VerticalVelocity);
            //       damping 없이 그대로 — 부호가 바뀌는 순간이 중요하므로 보간하면 전환이 늦는다
            bool isDown = health != null
                && health.TryGetIncapacitation(out IncapacitationKind kind)
                && HealthRules.BlocksMovement(kind);
            animator.SetLayerWeight(1, isDown ? 0f : 1f);
            animator.SetBool(IsDownId, isDown);

            // 발소리 (-477). 모든 아바타에서 3D로 — 남의 발소리가 위치 정보를 준다(로컬 여부를 보지 않는다).
            // Render에서 부른다: FixedUpdateNetwork는 리심 틱에 같은 구간이 다시 돌아 중복 재생된다.
            PlayFootstepIfDue();

            // 공격 승인 순번 비교(-414). Interaction 컴포넌트의 값이라 ChangeDetector 범위 밖 — 직접 비교.
            // 한 프레임에 여러 번 올라도 한 번만 재생한다.
            if (interaction == null) return;
            byte now = interaction.AttackSequence;
            if (now != lastAttackSequence)
            {
                lastAttackSequence = now;
                PlayAttack(interaction.AttackWeapon, interaction.AttackRecoverySeconds);
            }

        }
        private void OnGUI()
        {

            if (Object == null || !Object.HasInputAuthority) return;

            float x = Screen.width - 320f;   // 오른쪽 정렬 — 로비 UI(왼쪽)와 겹치지 않게
            GUI.Label(new Rect(x, 10, 300, 20), $"체력: {(health != null ? health.CurrentHealth : 0f):F0}");
            GUI.Label(new Rect(x, 30, 300, 20), $"상태: {(health != null ? health.CurrentIncapacitation : IncapacitationKind.None)}");
            GUI.Label(new Rect(x, 50, 300, 20), $"스태미나: {Stamina:F1}");
            GUI.Label(new Rect(x, 70, 300, 20), $"UI focus: {InputFocus.IsUiFocused(gameObject.scene.handle)}");

        }
        /// 피격 연출 — HealthController가 값 변경을 감지했을 때 호출
        public void PlayHitReaction()
        {
            // TODO: animator null 가드 후 SetTrigger
            if (animator == null) return;
            animator.SetTrigger(HitId);
        }
        // 밟고 있는 바닥의 태그를 갱신한다 (-483). CharacterController.Move가 부딪힌 것마다 부른다.
        //
        // 한 번의 Move에 여러 번 불린다 — 벽에 붙어 걸으면 벽과 바닥이 같이 온다.
        // normal.y로 가른다: 바닥은 위를 보고(1에 가깝다) 벽은 옆을 본다(0 근처).
        // 경사로도 밟는 바닥이므로 slopeLimit과 같은 기준을 쓴다 — 45도면 cos 0.707.
        // 임계를 상수로 박지 않는 이유: 인스펙터에서 CC의 Slope Limit을 바꾸면 그 순간 어긋난다.
        //
        // 이 콜백은 Move를 도는 피어에서만 온다(입력 권한자·Host). 남의 아바타는 이 값이 비어
        // 있어 기본값으로 재생된다 — 그게 의도다. 남의 발소리는 위치를 알리는 것이 목적이지
        // 재질까지 가릴 이유가 없고, 재질을 복제하려면 enum으로 바꿔 [Networked]에 실어야
        // 하는데 매 틱 도는 상태 예산을 쓸 만한 값이 아니다(설계 판단 2026-09-21).
        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            float walkableY = Mathf.Cos(controller.slopeLimit * Mathf.Deg2Rad);
            if (hit.normal.y < walkableY) return;   // 벽·천장·못 오를 비탈

            // 태그를 거르지 않고 그대로 담는다. Untagged나 Floor_가 아닌 태그가 와도 footsteps에
            // 짝이 없어 기본값(빈 tag)으로 떨어지므로, 접두어 검사를 따로 둘 이유가 없다.
            // 한 Move에 바닥이 둘이면 마지막 것이 이긴다 — 경계에 걸쳐 있는 동안뿐이라 무해하다.
            currentFloorTag = hit.collider.tag;
        }

        private void PlayFootstepIfDue()
        {
            if (!AnimIsGrounded) return;                               // 공중
            if (interaction != null && interaction.IsSeated) return;   // 탑승 중
            if (AnimMoveDir.sqrMagnitude < 0.01f) return;              // 정지

            Vector3 now = transform.position;
            Vector3 delta = now - lastFootstepPosition;
            delta.y = 0f;                                              // 수직 이동은 발소리와 무관
            stepAccumulated += delta.magnitude;
            lastFootstepPosition = now;

            float threshold = AnimIsRunning ? runStepDistance : walkStepDistance;
            if (stepAccumulated < threshold) return;
            stepAccumulated = 0f;

            AudioClip[] clips = ClipsFor(currentFloorTag);
            if (clips == null || clips.Length == 0) return;

            if (!LocalSfx.TryGet(gameObject.scene.handle, out var sfx)) return;
            // using System의 Random과 겹치므로 정식 이름으로 부른다
            sfx.Play3D(clips[UnityEngine.Random.Range(0, clips.Length)], now);
        }

        // 밟고 있는 재질의 클립을 고른다 (-483). 짝이 없으면 빈 tag 항목(기본값)으로 떨어지고,
        // 그것마저 없으면 null — 호출부가 조용히 돌아간다(기존과 같다).
        private AudioClip[] ClipsFor(string floorTag)
        {
            if (footsteps == null) return null;

            AudioClip[] fallback = null;
            for (int i = 0; i < footsteps.Length; i++)
            {
                if (string.IsNullOrEmpty(footsteps[i].tag))
                {
                    if (fallback == null) fallback = ClipsOf(footsteps[i]);   // 기본값도 먼저 배선된 것이 이긴다
                    continue;
                }
                if (footsteps[i].tag == floorTag) return ClipsOf(footsteps[i]);   // 같은 tag가 둘이면 먼저 것이 이긴다
            }
            return fallback;
        }

        // 달리기 클립이 비어 있으면 걷기 것을 쓴다 — 배선이 하나만 돼 있어도 소리가 죽지 않게
        private AudioClip[] ClipsOf(FloorFootstep entry)
        {
            return (AnimIsRunning && entry.runClips != null && entry.runClips.Length > 0)
                ? entry.runClips
                : entry.walkClips;
        }

        // 배선 검사 (-483). 태그를 인스펙터에서 문자열로 배선하므로 컴파일러가 오타를 못 잡는다 —
        // FloorTags 상수를 만든 목적이 여기서 실현된다. 틀려도 예외가 나지 않고 그 재질만 조용히
        // 기본값으로 떨어질 뿐이라 실기에서 알아채기 어렵다. 그래서 스폰 때 한 번 시끄럽게 찍는다.
        private void VerifyFootsteps()
        {
            if (footsteps == null || footsteps.Length == 0)
            {
                Debug.LogError("[Footstep] footsteps 미배선 — 발소리가 전혀 나지 않는다", this);
                return;
            }

            bool hasDefault = false;
            for (int i = 0; i < footsteps.Length; i++)
            {
                string wiredTag = footsteps[i].tag;
                if (string.IsNullOrEmpty(wiredTag))
                {
                    hasDefault = true;
                    continue;
                }

                if (wiredTag != FloorTags.Wood && wiredTag != FloorTags.Grass
                    && wiredTag != FloorTags.Gravel && wiredTag != FloorTags.Concrete)
                    Debug.LogError($"[Footstep] footsteps[{i}] 태그 \"{wiredTag}\" — FloorTags에 없는 값이다. 이 항목은 영영 안 걸린다", this);
            }

            // 빈 tag 항목이 기본값이다. 실내 바닥은 씬에 구워져 있어 태그가 없으므로,
            // 이것이 없으면 실내에서 발소리가 통째로 사라진다.
            if (!hasDefault)
                Debug.LogError("[Footstep] 빈 tag 항목 없음 — 태그 없는 바닥(실내)에서 발소리가 안 난다", this);
        }

        // 배선 검사 (-496). VerifyFootsteps와 같은 이유로 둔다 — 미배선은 예외가 나지 않고
        // 그 소리만 조용히 사라진다. 재생부가 null이면 그냥 돌아가도록 되어 있어서, 실기에서는
        // "원래 이 소리가 없나?"와 구분이 안 된다. 그래서 스폰 때 한 번 시끄럽게 찍는다.
        private void VerifyCombatClips()
        {
            if (panSwingClip == null)
                Debug.LogError("[Attack] panSwingClip 미배선 — 프라이팬 스윙음이 나지 않는다", this);

            if (batSwingClip == null)
                Debug.LogError("[Attack] batSwingClip 미배선 — 야구방망이 스윙음이 나지 않는다", this);

            if (knockedOutClip == null)
                Debug.LogError("[Incapacitation] knockedOutClip 미배선 — 기절음이 나지 않는다", this);
        }

        private void PlayAttack(HeldItemKind weapon, float recoverySeconds)
        {
            // 근접만 재생. 원거리(마취총·테이저건)는 발사 클립이 없어 이번 범위 밖 (-414)
            if (weapon != HeldItemKind.FryingPan && weapon != HeldItemKind.BaseballBat) return;

            // 스윙음 (-496). 위 걸름을 통과했으니 둘 중 하나다.
            // 발소리(PlayFootstepIfDue)와 같은 문법 — TryGet 실패는 조용히 버리고 씬 핸들은 캐싱하지 않는다.
            // PlayAttack 은 Render 에서 불리므로(호출부는 공격 승인 순번 비교) 재생 관례에 맞는다.
            AudioClip swingClip = weapon == HeldItemKind.FryingPan ? panSwingClip : batSwingClip;
            if (swingClip != null && LocalSfx.TryGet(gameObject.scene.handle, out var sfx))
                sfx.Play3D(swingClip, transform.position);

            // 클립이 쿨다운보다 길면 배속으로 맞춘다. 짧으면 1×로 두고 남는 시간은 idle (J3 합의, 하한 1×)
            // 팬 0.35s → 2.19×, 방망이 1.2s → 1× (Punch 0.767s 기준)
            float speed = attackSwingClip != null && recoverySeconds > 0f
                ? Mathf.Max(1f, attackSwingClip.length / recoverySeconds)
                : 1f;

            // 전이 프레임에 배속이 이미 들어가 있어야 하므로 Trigger를 마지막에
            animator.SetFloat(AttackSpeedId, speed);
            animator.SetTrigger(AttackId);
        }
    }
}
