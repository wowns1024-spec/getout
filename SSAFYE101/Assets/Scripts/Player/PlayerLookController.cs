using Fusion;
using Fusion.Addons.KCC;
using GetOut.Core;
using GetOut.Network;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GetOut.Player
{
    // MonoBehaviour → NetworkBehaviour
    // NetworkBehaviour는 MonoBehaviour를 상속하므로
    // 기존 SerializeField와 Awake 등은 그대로 쓸 수 있다.
    public class PlayerLookController : NetworkBehaviour
    {
        [SerializeField] private Transform cameraTransform;
        // 3인칭 카메라 (-480). 행동불능(KnockedOut) 중에만 켠다 — 쓰러진 채 1인칭이면 바닥만 보인다.
        // ⚠️ AudioListener를 붙이지 않는다: 1인칭 쪽 리스너를 Fusion의 EnableOnSingleRunner가 관리하는데
        // 그 밖에 하나 더 두면 Multi-Peer에서 리스너가 둘이 된다. <b>이 결정은 그대로다</b> —
        // 그리고 그 덕에 이 카메라는 예전처럼 <b>오브젝트째</b> 켜고 끌 수 있다(아래 firstPersonCamera 주석).
        // ⚠️ 프리팹에서 카메라 자식 순서를 바꾸지 말 것: Interaction의 FirstPersonArmsView가
        // GetComponentInChildren<Camera>(true)로 첫 카메라를 잡아 복제 팔을 붙인다(J1 리뷰).
        // Main Camera가 앞이어야 한다.
        [SerializeField] private Transform thirdPersonCameraTransform;
        // 자기 몸 렌더러 (-480 J1 리뷰). Spawned 시점에 프리팹에 있던 것만 담는다.
        // ⚠️ 전환할 때마다 담으면 안 된다 — FirstPersonArmsView.Create가 팔 렌더러
        // 홀더를 원본 몸 렌더러의 부모(= Base_Model) 밑에 만들기 때문에 계층으로는
        // 걸러지지 않는다. 그 렌더러는 shadowCastingMode를 Off로 세워둔 것이고
        // 되돌리는 곳이 없어, 한 번 덮이면 1인칭 팔이 영영 안 보인다.
        // Spawned()가 안전한 이유: FirstPersonArmsView도 HeldItemHandView도
        // LateUpdate에서 리그를 세우므로 이 시점엔 아직 없다. Unity 생명주기상
        // LateUpdate가 Spawned()보다 뒤라 순서가 뒤집히지 않는다.
        // _pairs.Count==0으로 팔이 다시 서는 경로에도 이 목록은 영향받지 않는다.
        private Renderer[] ownBodyRenderers;
        private bool isMyAvatar;          // Spawned에서 한 번 계산 — 기존 지역변수를 필드로 승격
        private bool thirdPersonActive;   // 지금 3인칭인가. 전이에만 렌더러·카메라를 건드리기 위해
        [SerializeField] private PlayerLookSettings settings;
        // lookAction 필드 삭제 — 입력은 PlayerInputAdapter로 이동
        [Networked] private float Pitch { get; set; }
        [Networked] private float Yaw { get; set; }
        // 기존 private LookState lookState; 는 삭제
        // Start() 도 삭제 — 커서 잠금은 Spawned()로 이동
        // ── 예측 정정 완충 (-486) ───────────────────────────────────────────────
        //
        // <b>왜 필요한가.</b> 넉백은 Host 만 만든다 — 밟음 판정도 피해도 넉백도 전부
        // HasStateAuthority 뒤에 있다. 그래서 클라이언트의 예측은 그 구간 내내 "나는 그냥 걷고
        // 있다"로 굴러가고, 정본이 도착하면 Fusion 이 그 틱까지 되감고 현재 틱까지 <b>한 프레임에</b>
        // 다시 굴린다. 바나나는 초기 속도가 41.5m/s 라 60Hz 에서 틱당 0.69m — 예측 깊이가 몇 틱만
        // 돼도 몇 미터가 한 프레임에 지나간다. 그것이 "클라에서 바나나 밟으면 순간이동"이다.
        //
        // <b>무엇을 고치는가.</b> 물리 좌표는 정본 그대로 둔다 — 판정은 한 톨도 바뀌지 않는다.
        // <b>보이는 자리만</b> 몇 프레임에 걸쳐 따라가게 한다. 회전은 건드리지 않아 조준도 그대로다.
        //
        // <b>무엇으로 가르는가 — 한 프레임의 거리.</b> 정상 시뮬로는 한 프레임에 아무리 빨라도
        // 넉백 최고속의 한 프레임치(60fps 0.69m·30fps 1.4m)를 넘지 못한다. 리심 정정은 몇 미터가
        // 한 번에 온다. 속도가 아니라 <b>한 프레임 변위</b>로 가르는 것이 요점이다.
        //
        // <b>걷어낸 대안 둘.</b> 「급히 반대로 가면 정정으로 보고 상쇄」는 카메라 뒤집힘을 8 → 12.5 로
        // 늘렸고, SmoothDamp 추격은 움직임의 울퉁불퉁함을 1.29배로 만들었다(짧게 잡아도 1.20배) —
        // 위치는 부드러워져도 속도가 울퉁불퉁해진다. 둘 다 실측 후 버렸다.
        private const float MaxStepMeters = 1.5f;

        // 이보다 먼 도약은 정정이 아니라 텔레포트다(낙하 복귀) — 따라가지 않고 끊는다.
        private const float SnapMeters = 10f;

        // 빚(정정 오프셋)의 상한과 갚는 속도. 반감기가 짧을수록 빨리 따라잡고 길수록 부드럽다.
        private const float MaxOffsetMeters = 6f;
        private const float CorrectionHalfLifeSeconds = 0.08f;

        private Vector3 cameraRestLocalPosition;   // 프리팹이 정한 카메라 자리 — 오프셋은 여기에 더한다
        private Vector3 correctionOffset;          // 아직 안 갚은 정정(월드)
        private Vector3 lastRestPosition;          // 지난 프레임의 정본 자리(월드)
        private bool hasLastRest;

        private PlayerHealthController health;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private bool devFocusHeld;   // F1 개발 토글이 잡은 포커스 — UI 요청자와 독립
#endif
        private int mySceneHandle;   // Spawned에서 저장 — 파괴 후엔 gameObject 접근이 NRE (-306)

        // <b>두 카메라를 다르게 다룬다</b> (-480 긴급 ②, 2026-09-21). 1인칭은 오브젝트를 켜 둔 채
        // 이 Camera 컴포넌트만 여닫고, 3인칭은 예전처럼 오브젝트째 켜고 끈다. 가르는 것은
        // <b>AudioListener가 어디 붙어 있는가</b> 하나다.
        //
        // <b>1인칭이 컴포넌트인 이유.</b> 1인칭 카메라 오브젝트(Main Camera)에 AudioListener가
        // 같이 붙어 있다. 오브젝트째 끄면 리스너도 같이 죽어 <b>기절·속박 내내 소리가 통째로
        // 끊긴다</b> — 그 구간이 제일 길고(속박은 무기한) 소리로 상황을 읽어야 하는 때다.
        // 리스너를 다른 오브젝트로 옮기는 길은 막혀 있다: 같은 오브젝트의
        // Fusion.EnableOnSingleRunner가 Multi-Peer에서 리스너 중복을 막고 있어, 옮기면 그
        // 관리에서 빠져 피어 수만큼 리스너가 생긴다.
        //
        // <b>3인칭이 오브젝트인 이유.</b> 거기엔 리스너가 없어 켜 둘 이유가 없고, 괜히 켜 두면
        // <b>두 카메라가 같은 depth로 겹쳐 렌더 순서가 정해지지 않는다</b> — ①차 수정에서 3인칭까지
        // 같은 방식으로 다뤘다가 로비에서 그 사고가 났다(2026-09-21 실기: 무기를 버려 팔 리그가
        // 다시 서자 3인칭이 이겼고, 몸은 ShadowsOnly라 안 보이고 팔만 떴다).
        // 그래서 3인칭 Camera는 캐싱하지도 건드리지도 않는다.
        private Camera firstPersonCamera;
        private KCC kcc;   // 있으면 yaw 는 KCC 가 몸에 싣는다(feat/kcc-trial) — 없으면 예전대로 transform 에 직접

        public override void Spawned()
        {
            kcc = GetComponent<KCC>();

            health = GetComponent<PlayerHealthController>();// 가드 밖 — 모든 아바타에서
            // 완충이 더할 기준 자리(-486). <b>흔들리기 전에</b> 잡아 둔다 — 한 번이라도 오프셋을
            // 얹은 뒤에 읽으면 그 값이 기준으로 굳어 카메라가 제자리로 못 돌아온다.
            if (cameraTransform != null)
            {
                cameraRestLocalPosition = cameraTransform.localPosition;
            }
            // 내 아바타인지 판정
            isMyAvatar = Object.HasInputAuthority;
            if (isMyAvatar)
            {
                PlayerInputAdapter.SeedLook(Yaw, Pitch);   // 절대 시선의 출발점을 스폰 각도에 맞춘다
            }
            mySceneHandle = gameObject.scene.handle;   // -306: 파괴 후에도 쓸 수 있게 미리 저장

            // GetComponent는 비활성 오브젝트에서도 답한다 — 프리팹 상태와 무관하게 잡힌다
            firstPersonCamera = cameraTransform != null ? cameraTransform.GetComponent<Camera>() : null;
            if (isMyAvatar && firstPersonCamera == null)
                Debug.LogError("[Look] 1인칭 Transform에 Camera 컴포넌트가 없다 — 시점 전환 불가", this);

            // 1인칭: 오브젝트는 켜 둔 채 Camera만 여닫는다 — 위 firstPersonCamera 주석이 이유다.
            // ⚠️ 이 줄이 true가 아니라 isMyAvatar인 것은 <b>남의 아바타 때문</b>이다. 거기서는
            // AudioListener가 켜지면 한 피어에 리스너가 여럿이 되므로 오브젝트째 꺼야 한다.
            cameraTransform.gameObject.SetActive(isMyAvatar);
            SetCameraEnabled(firstPersonCamera, isMyAvatar);

            // 3인칭: 리스너가 없으니 오브젝트째 끈다. 켜 두면 두 카메라가 같은 depth로 겹친다(위 주석).
            if (thirdPersonCameraTransform != null)
                thirdPersonCameraTransform.gameObject.SetActive(false);
            // 내 것일 때만 커서 잠금
            if (isMyAvatar)
            {
                // 1인칭: 내 몸은 그리지 않는다 (그림자만). 다른 피어에겐 정상 표시.
                // isMyAvatar일 때만 담는다 — Render()가 !isMyAvatar로 먼저 반환하므로
                // 그쪽에서는 이 배열을 쓰지 않는다. 그래서 Render()에 null 가드가 없다.
                ownBodyRenderers = GetComponentsInChildren<Renderer>();
                foreach (var r in ownBodyRenderers)
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;

                int scene = mySceneHandle;
                LocalAvatarCamera.SetReady(scene, true);              // UI에 "아바타 카메라 켰다" 게시
                InputFocus.Changed += OnFocusChanged;                 // 모달 열림/닫힘 → 커서 갱신
                ApplyCursor(InputFocus.IsUiFocused(scene));           // 초기 상태 — 이미 모달이 떠 있을 수 있음
            }
        }
        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            
            if (HasInputAuthority)
            {
                int scene = mySceneHandle;   // 캐시로 통일 — 같은 값을 읽는 방식이 한 클래스에 둘이 되지 않게
                InputFocus.Release(scene, this);            // F1로 잡은 포커스가 남아 다음 아바타를 얼리는 것 방지
                InputFocus.Changed -= OnFocusChanged;
                LocalAvatarCamera.SetReady(scene, false);
                // 아바타 없으면 1인칭 잠금도 없다 — 로비 복귀 화면 클릭 가능 (J1 !233 지적, -259 대비).
                // 반드시 마지막: 위 Release가 마지막 보유자를 지우면 Changed→OnFocusChanged→ApplyCursor(false)로 잠금이 한 번 도는데, 이 줄이 그걸 되돌린다
                ApplyCursor(true); 
            }
        }
        private void OnDestroy()
        {
            // 씬 전환 파괴 등 Despawned가 오지 않거나 HasInputAuthority가 false를 돌려주는 경로 대비.
            // 정적 이벤트에 죽은 인스턴스가 남으면 다음 Acquire/Release에서 NRE (-306, J3 실측)
            // 빼기는 멱등이라 구독한 적 없어도 안전
            InputFocus.Changed -= OnFocusChanged;
        }
        // OnFocusChanged — this. 없이도 안전해짐
        private void OnFocusChanged(int sceneHandle, bool focused)
        {
           
            if (sceneHandle !=mySceneHandle) return;  // 다른 피어의 모달 — 무관
   
            ApplyCursor(focused);
        }

        private void ApplyCursor(bool unlocked)    // true = 커서 해제. 사유는 호출자가 안다(UI 포커스 / 아바타 없음)
        {
            Cursor.lockState = unlocked ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = unlocked; ;
        }
        private void Update()
        {
            if (Object == null || !Object.HasInputAuthority) return;
            if (Keyboard.current == null) return;    // 헤드리스(-batchmode -nographics)엔 입력 장치가 없다 — 커서 토글만 하는 곳이라 건너뛰어도 잃는 것 없음 (J1 2피어 실측)

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // 개발용: F1로 UI 포커스 토글 (Esc는 에디터가 가로채 재잠금이 안 됨). 실제 UI가 붙으면 UI가 Acquire/Release
            // 출시 빌드에는 넣지 않는다 — 플레이어가 누르면 커서가 풀린 채 조작이 멈춘다.
            if (Keyboard.current.f1Key.wasPressedThisFrame)
            {
                int scene = gameObject.scene.handle;
                if (devFocusHeld) InputFocus.Release(scene, this);
                else InputFocus.Acquire(scene, this);
                devFocusHeld = !devFocusHeld;
            }
#endif
        }
        public override void FixedUpdateNetwork()
        {
            if (GetInput(out PlayerInputData data)) 
            {
                //수면 중 시점도 고정 (GAME_RULES: 테이저는 회전 허용) — 조회 계약 자가 소비
                bool lookBlocked = health != null && health.TryGetIncapacitation(out IncapacitationKind kind) && HealthRules.BlocksLook(kind);

                if (data.AbsoluteLook)
                {
                    // 절대 각도(PlayerInputData.LookYaw 주석). 차단 중이면 안 받고, 대신 어댑터를 지금 각도로 되돌려 둬
                    // 풀리는 순간 시선이 누적된 값으로 튀지 않게 한다.
                    if (!lookBlocked)
                    {
                        Pitch = Mathf.Clamp(data.LookPitch, settings.MinPitch, settings.MaxPitch);
                        Yaw = data.LookYaw;
                    }
                    else if (isMyAvatar && Runner.IsForward)
                    {
                        PlayerInputAdapter.SeedLook(Yaw, Pitch);
                    }
                }
                else
                {
                    LookIntent intent = PlayerInputMapper.ToLookIntent(data);
                    LookState state = new LookState(Pitch, Yaw);
                    // 감도는 PlayerInputAdapter.CollectInput에서 이미 곱해져 들어온다 — 여기서는 1f (이중 적용 방지)
                    LookState next = PlayerLookCalculator.Apply(state, intent, 1f, settings.MinPitch, settings.MaxPitch,lookBlocked);
                    Pitch = next.Pitch;
                    Yaw = next.Yaw;
                }

            }
            // if 블록 밖에서 트랜스폼 적용
            if (kcc != null)
            {
                // KCC 가 이번 틱 이동에 이 yaw 를 쓰고(PlayerMovementController 가 뒤에서 ManualFixedUpdate), 렌더에서는
                // 틱 사이를 보간해 몸에 싣는다. 여기서 transform 을 직접 돌리면 KCC 가 되돌린다.
                kcc.SetLookRotation(Pitch, Yaw);
            }
            else
            {
                transform.localRotation = Quaternion.Euler(0f, Yaw, 0f);
            }
            cameraTransform.localRotation = Quaternion.Euler(Pitch, 0f, 0f);
            if (thirdPersonCameraTransform != null)
                thirdPersonCameraTransform.localRotation = Quaternion.Euler(Pitch, 0f, 0f);
        }

        // 시점 전환 (-480). 행동불능(KnockedOut)이면 3인칭, 아니면 1인칭.
        // Render에서 보는 이유: 시점은 보이는 것이라 렌더 주기로 따라가면 되고,
        // FixedUpdateNetwork는 리심 틱에 같은 구간이 다시 돌아 전이가 여러 번 잡힌다.
        // <b>시선은 KCC 렌더 갱신 뒤에 직접 놓는다</b>(2026-09-28 "마우스가 떨린다"). KCC 는 렌더에서 시선을 틱 사이 보간으로
        // 내보낸다 — 입력 권한자는 ForcePredictedLookRotation 으로 끌 수 있지만 <b>호스트 본인 아바타(상태 권한자)는 항상 보간</b>
        // 이라 마우스가 한 틱 늦고 프레임이 고르지 않으면 끊겼다. 예전 CharacterController 판은 회전을 바로 적용했다.
        // 그래서 PlayerMovementController.Render 가 kcc.ManualRenderUpdate() 를 끝낸 <b>직후</b> 이 메서드를 불러 몸 회전과
        // 카메라 피치를 입력 각도로 덮는다. 각도의 출처: 이 러너를 먹이는 어댑터가 있으면 프레임마다 누적한 절대 각도, 아니면
        // (하네스·멀티피어의 다른 러너) 이 틱의 입력. 시선 차단 중(수면)에는 틱 값이 진실이라 건드리지 않는다.
        public void ApplyRenderLook()
        {
            if (!isMyAvatar || Object == null || Runner == null) return;
            if (health != null && health.TryGetIncapacitation(out IncapacitationKind blockKind) && HealthRules.BlocksLook(blockKind)) return;
            float renderYaw, renderPitch;
            bool have = false;
            if (LastInputCache.FeedingRunner == Runner && PlayerInputAdapter.TryGetLook(out renderYaw, out renderPitch))
            {
                have = true;
            }
            else if (Runner.TryGetInputForPlayer(Object.InputAuthority, out PlayerInputData data) && data.AbsoluteLook)
            {
                renderYaw = data.LookYaw; renderPitch = data.LookPitch; have = true;
            }
            else
            {
                renderYaw = Yaw; renderPitch = Pitch;
            }
            if (!have) return;
            renderPitch = Mathf.Clamp(renderPitch, settings.MinPitch, settings.MaxPitch);
            transform.rotation = Quaternion.Euler(0f, renderYaw, 0f);
            if (cameraTransform != null) cameraTransform.localRotation = Quaternion.Euler(renderPitch, 0f, 0f);
            if (thirdPersonCameraTransform != null) thirdPersonCameraTransform.localRotation = Quaternion.Euler(renderPitch, 0f, 0f);
        }

        public override void Render()
        {
            if (!isMyAvatar) return;
            // 완충은 <b>매 프레임</b> 돌아야 한다(-486). 아래 전이 갈래는 바뀔 때만 통과하므로
            // 그 뒤에 두면 거의 안 돈다 — 그래서 3인칭 카메라 가드보다도 앞이다.
            TickCorrectionBuffer();
            if (thirdPersonCameraTransform == null) return;

            // 속박도 KnockedOut(무기한)으로 온다 — 둘 다 이 조건에 걸린다(J3 확인.
            // IInteractionStateQuery.IsRestrained 주석이 같은 사실을 적어 둔 곳이다).
            // 묶인 쪽은 -494로 기어서 움직이기까지 하니, 제 몸이 보이는 3인칭이 더 맞다.
            // Disabled(테이저·함정)는 짧아 시점이 튀었다 돌아오면 어지럽고,
            // Asleep은 BlocksLook으로 시야가 막혀 3인칭이 의미 없다.
            bool wantThirdPerson = health != null
                && health.TryGetIncapacitation(out IncapacitationKind kind)
                && kind == IncapacitationKind.KnockedOut;

            if (wantThirdPerson == thirdPersonActive) return;   // 전이에만
            thirdPersonActive = wantThirdPerson;

            // 1인칭은 Camera만, 3인칭은 오브젝트째 — 둘을 다르게 다루는 이유는 firstPersonCamera
            // 선언부 주석에. 한쪽만 고치면 로비에서 겪은 겹침이 되돌아온다.
            //
            // ⚠️ <b>실기 확인 필요(2026-09-21).</b> 1인칭 카메라 오브젝트가 계속 활성이라
            // 그 밑의 FirstPersonArmsView 팔 리그(_rigRoot는 카메라의 자식이다)도 계속 활성이다.
            // 예전에는 오브젝트가 꺼지며 리그까지 같이 멎었다. 팔 <b>렌더러</b>는 카메라 밑이 아니라
            // 몸 렌더러의 부모 밑에 살고, 그쪽이 「몸이 그려지는 중(= 3인칭)」이면 스스로 끄고 있어
            // 3인칭 화면에 팔이 비칠 일은 없어야 한다. 다만 그 판단은 아래 shadowCastingMode를 보고
            // LateUpdate에서 내려지므로 전이 프레임 한 장은 늦을 수 있다. 눈으로 확인한다.
            SetCameraEnabled(firstPersonCamera, !wantThirdPerson);
            thirdPersonCameraTransform.gameObject.SetActive(wantThirdPerson);

            // 1인칭에서는 자기 몸을 그리지 않는다(그림자만). 3인칭에서는 보여야 한다.
            var mode = wantThirdPerson
                ? UnityEngine.Rendering.ShadowCastingMode.On
                : UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            foreach (var r in ownBodyRenderers)
                r.shadowCastingMode = mode;
        }

        // <b>Camera.enabled 만 바꾸면 혼자서는 못 이긴다.</b> 이 프로젝트는 Fusion PeerMode 가 Multiple 이라
        // 네트워크 오브젝트의 Renderer·AudioListener·Camera·Canvas·Light 마다 RunnerVisibilityLink 가 붙고,
        // 가시성이 다시 평가될 때마다(다른 오브젝트 스폰·디스폰 등) 링크가 자기 DefaultState 를 컴포넌트에
        // 도로 써 넣는다. -480 으로 1인칭을 오브젝트 대신 Camera 컴포넌트로 끄게 되자 그 길이 열렸다 —
        // 기절해 3인칭인 채로 함정 하나만 깔려도 1인칭 Camera 가 되살아나 두 카메라가 같은 depth 로 겹쳤다
        // (테스터 보고 2026-09-22 "기절 시 3인칭인데 갑자기 1인칭이 된다"). 바닥 타일 렌더러가 되살아나던
        // 것과 같은 병이고 처방도 같다(Interaction 의 FloorTileVisual.SetVisible): 링크가 있으면 링크에게
        // 말하고 DefaultState 까지 바꿔 재평가를 견딘다.
        //
        // 링크는 <b>이 카메라의 것</b>이어야 한다 — Main Camera 오브젝트에는 AudioListener 의 링크도 같이
        // 붙어 있어, 첫 링크를 잡으면 카메라 대신 리스너를 꺼 기절 내내 소리가 죽는다(-480 의 그 병).
        private static void SetCameraEnabled(Camera camera, bool value)
        {
            if (camera == null) return;   // 미배선은 Spawned에서 이미 에러로 알렸다 — 여기서 또 찍지 않는다
            foreach (RunnerVisibilityLink link in camera.GetComponents<RunnerVisibilityLink>())
            {
                if (link.Component == camera)
                {
                    link.DefaultState = value;
                    link.SetEnabled(value);
                    return;
                }
            }
            camera.enabled = value;
        }

        // 예측 정정을 눈에서만 눕힌다(-486) — 위 필드 묶음의 주석이 이유다.
        //
        // Render 에 두는 것은 이것이 <b>표시</b>이기 때문이다. FixedUpdateNetwork 에 두면 틱당 한 번만
        // 갚아 프레임률이 높을수록 계단이 보이고, 시뮬레이션 값이 아닌 것을 시뮬레이션 안에서 만지게 된다.
        //
        // <b>3인칭 동안에는 쉰다.</b> 그때 1인칭 카메라는 꺼져 있어 갚아 봐야 보이지 않고, 빚을 안고
        // 있다가 돌아오면 그 순간 화면이 밀린다. 자리만 따라가며 빚을 비운다.
        private void TickCorrectionBuffer()
        {
            if (cameraTransform == null) return;

            Vector3 rest = transform.position;
            if (thirdPersonActive)
            {
                correctionOffset = Vector3.zero;
                lastRestPosition = rest;
                hasLastRest = true;
                return;
            }

            if (hasLastRest)
            {
                Vector3 step = rest - lastRestPosition;
                float distance = step.magnitude;
                if (distance > SnapMeters)
                {
                    correctionOffset = Vector3.zero;   // 텔레포트 — 빚을 지지 않는다
                }
                else if (distance > MaxStepMeters)
                {
                    // 한 프레임에 갈 수 없는 몫만 빚으로 넘긴다. 정상 이동분은 그대로 보여 준다.
                    correctionOffset -= step.normalized * (distance - MaxStepMeters);
                    correctionOffset = Vector3.ClampMagnitude(correctionOffset, MaxOffsetMeters);
                }
            }
            lastRestPosition = rest;
            hasLastRest = true;

            correctionOffset *= Mathf.Pow(0.5f, Time.deltaTime / CorrectionHalfLifeSeconds);
            if (correctionOffset.sqrMagnitude < 0.0001f)
            {
                correctionOffset = Vector3.zero;   // 1cm 아래는 갚은 것으로 본다 — 안 끝나는 꼬리 방지
            }
            // 빚은 월드 좌표고 적용은 로컬이다 — 변환을 빼면 몸이 돌 때마다 엉뚱한 쪽으로 밀린다.
            cameraTransform.localPosition = cameraRestLocalPosition
                + transform.InverseTransformVector(correctionOffset);
        }
    }

}
