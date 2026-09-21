using Fusion;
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
        // 그 밖에 하나 더 두면 Multi-Peer에서 리스너가 둘이 된다.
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
        private PlayerHealthController health;
        private bool devFocusHeld;   // F1 개발 토글이 잡은 포커스 — UI 요청자와 독립
        private int mySceneHandle;   // Spawned에서 저장 — 파괴 후엔 gameObject 접근이 NRE (-306)

        public override void Spawned()
        {

            health = GetComponent<PlayerHealthController>();// 가드 밖 — 모든 아바타에서
            // 내 아바타인지 판정
            isMyAvatar = Object.HasInputAuthority;
            mySceneHandle = gameObject.scene.handle;   // -306: 파괴 후에도 쓸 수 있게 미리 저장
            // 카메라를 내 것일 때만 켠다
            cameraTransform.gameObject.SetActive(isMyAvatar);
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

            // 개발용: F1로 UI 포커스 토글 (Esc는 에디터가 가로채 재잠금이 안 됨). 실제 UI가 붙으면 UI가 Acquire/Release
            if (Keyboard.current.f1Key.wasPressedThisFrame)
            {
                int scene = gameObject.scene.handle;
                if (devFocusHeld) InputFocus.Release(scene, this);
                else InputFocus.Acquire(scene, this);
                devFocusHeld = !devFocusHeld;
            }
        }
        public override void FixedUpdateNetwork()
        {
            if (GetInput(out PlayerInputData data)) 
            {
                //수면 중 시점도 고정 (GAME_RULES: 테이저는 회전 허용) — 조회 계약 자가 소비
                bool lookBlocked = health != null && health.TryGetIncapacitation(out IncapacitationKind kind) && HealthRules.BlocksLook(kind);

                LookIntent intent = PlayerInputMapper.ToLookIntent(data);
                LookState state = new LookState(Pitch, Yaw);
                // 감도는 PlayerInputAdapter.CollectInput에서 이미 곱해져 들어온다 — 여기서는 1f (이중 적용 방지)
                LookState next = PlayerLookCalculator.Apply(state, intent, 1f, settings.MinPitch, settings.MaxPitch,lookBlocked);
                
                Pitch = next.Pitch;
                Yaw = next.Yaw;

            }
            // if 블록 밖에서 트랜스폼 적용
            transform.localRotation = Quaternion.Euler(0f, Yaw, 0f);
            cameraTransform.localRotation = Quaternion.Euler(Pitch, 0f, 0f);
            if (thirdPersonCameraTransform != null)
                thirdPersonCameraTransform.localRotation = Quaternion.Euler(Pitch, 0f, 0f);
        }

        // 시점 전환 (-480). 행동불능(KnockedOut)이면 3인칭, 아니면 1인칭.
        // Render에서 보는 이유: 시점은 보이는 것이라 렌더 주기로 따라가면 되고,
        // FixedUpdateNetwork는 리심 틱에 같은 구간이 다시 돌아 전이가 여러 번 잡힌다.
        public override void Render()
        {
            if (!isMyAvatar) return;
            if (thirdPersonCameraTransform == null) return;

            // 속박도 KnockedOut(무기한)으로 온다 — 둘 다 이 조건에 걸린다(J3 확인).
            // Disabled(테이저·함정)는 짧아 시점이 튀었다 돌아오면 어지럽고,
            // Asleep은 BlocksLook으로 시야가 막혀 3인칭이 의미 없다.
            bool wantThirdPerson = health != null
                && health.TryGetIncapacitation(out IncapacitationKind kind)
                && kind == IncapacitationKind.KnockedOut;

            if (wantThirdPerson == thirdPersonActive) return;   // 전이에만
            thirdPersonActive = wantThirdPerson;

            cameraTransform.gameObject.SetActive(!wantThirdPerson);
            thirdPersonCameraTransform.gameObject.SetActive(wantThirdPerson);

            // 1인칭에서는 자기 몸을 그리지 않는다(그림자만). 3인칭에서는 보여야 한다.
            var mode = wantThirdPerson
                ? UnityEngine.Rendering.ShadowCastingMode.On
                : UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            foreach (var r in ownBodyRenderers)
                r.shadowCastingMode = mode;
        }

    }

}
