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
            bool isMyAvatar = Object.HasInputAuthority;
            mySceneHandle = gameObject.scene.handle;   // -306: 파괴 후에도 쓸 수 있게 미리 저장
            // 카메라를 내 것일 때만 켠다
            cameraTransform.gameObject.SetActive(isMyAvatar);
            // 내 것일 때만 커서 잠금
            if (isMyAvatar)
            {
                // 1인칭: 내 몸은 그리지 않는다 (그림자만). 다른 피어에겐 정상 표시.
                foreach (var r in GetComponentsInChildren<Renderer>())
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
            transform.localRotation = Quaternion.Euler(0f,Yaw, 0f);
            cameraTransform.localRotation = Quaternion.Euler(Pitch, 0f, 0f);
        }


    }

}
