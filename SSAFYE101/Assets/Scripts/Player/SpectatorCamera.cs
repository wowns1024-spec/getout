using Fusion;
using GetOut.Network;
using UnityEngine;

namespace GetOut.Player
{
    /// <summary>
    /// 관전 카메라 (-444). <see cref="LocalSpectatorTarget"/> 이 가리키는 사람의 뒤 위에 서서
    /// 그를 따라간다.
    ///
    /// <para>
    /// <b>왜 필요한가.</b> 탈출한 도둑은 아바타가 디스폰되면서 <b>렌더링할 카메라가 같이
    /// 사라진다</b> — HUD 는 정상으로 뜨는데 그 뒤가 빈 화면이다(J1 실측 2026-09-18:
    /// 공급·HUD 는 0.16 초 안에 다 선다). 관전자에게는 아바타가 없으므로 아바타에 붙일 수 없고,
    /// 씬 오브젝트여야 한다.
    /// </para>
    ///
    /// <para>
    /// <b>MonoBehaviour 다</b>(NetworkBehaviour 아님). 복제하는 상태가 하나도 없는 로컬 연출이고,
    /// 누구를 보고 있는지는 그 피어의 화면 문제다(<see cref="LocalSpectatorTarget"/> 의 문구와 같다).
    /// </para>
    ///
    /// <para>
    /// <b>InteractionSystems.prefab 루트에 붙는다</b>(J3 합의 2026-09-21). 그 프리팹은 Game Main
    /// 에만 있고 로비엔 없다 — 관전은 경기 중 사건이라 그게 맞다. 배선(카메라 자식·AudioListener)은
    /// 프리팹 쪽에서 한다.
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SpectatorCamera : MonoBehaviour
    {
        // 카메라를 코드로 만들지 않는다 — 관전 시점은 눈으로 맞추는 값이라 프리팹이 정본이다.
        // 이 프리팹의 자식으로 배선한다.
        [SerializeField] private Camera spectatorCamera;

        // 대상 기준(대상의 앞을 +Z 로 보는 국소 좌표) 뒤 위. 인스펙터에서 조절한다.
        [SerializeField] private Vector3 offset = new(0f, 2f, -4f);

        // 대상의 이 높이를 본다. 발밑을 보면 화면이 땅으로 처진다.
        [SerializeField] private float lookHeight = 1.2f;

        // 지금 따라가는 아바타. 캐싱하되 <b>매 프레임 null 검사를 한다</b> — 관전 중에 이 아바타가
        // 디스폰될 수 있다(그 사람도 탈출하거나 잡힌다). 그러면 카메라를 끄고 다음 Changed 를 기다린다.
        private NetworkObject target;

        // 카메라 오브젝트에 같이 붙은 리스너. 카메라와 함께 켜고 끈다.
        //
        // <b>왜 여기에 리스너가 필요한가.</b> 내 아바타가 디스폰되면 1 인칭 카메라에 붙어 있던
        // 리스너도 같이 사라져 <b>관전 내내 무음</b>이 된다. 관전 화면만 살리고 소리를 두면
        // 반쪽이다.
        //
        // <b>중복 위험과 그것이 실제로는 나지 않는 이유.</b> 이 리스너는 아바타 쪽과 달리 Fusion 의
        // EnableOnSingleRunner 관리 밖이라, 원칙적으로 Multi-Peer 에서 리스너가 둘이 될 수 있다.
        // 그러나 관전은 <b>내 아바타가 사라진 뒤에만</b> 시작되므로 두 리스너가 실제로 겹치는
        // 구간이 없다. (-480 에서 같은 문제의 반대 방향을 고쳤다, 2026-09-21: 1 인칭 카메라를
        // 오브젝트째 끄는 바람에 리스너가 같이 죽어 기절 중 소리가 끊겼다. 거기선 오브젝트를 켜 둔 채
        // Camera 만 여닫아 리스너를 살렸고, 여기선 리스너가 <b>없는</b> 구간을 메운다.)
        private AudioListener spectatorListener;

        private bool ready;   // 배선 검증 통과 — 거짓이면 이 컴포넌트는 조용히 논다

        private void Awake()
        {
            if (spectatorCamera == null)
            {
                Debug.LogError("[SpectatorCamera] spectatorCamera 미배선 — 관전 화면이 서지 않는다", this);
                return;
            }

            spectatorListener = spectatorCamera.GetComponent<AudioListener>();
            if (spectatorListener == null)
            {
                // 화면은 뜨지만 소리가 없다 — 끊지 않고 알리기만 한다.
                Debug.LogWarning(
                    "[SpectatorCamera] 카메라 오브젝트에 AudioListener 가 없다 — 관전 중 무음이 된다", this);
            }

            ready = true;
            SetActive(false);   // 대상이 게시되기 전에는 꺼 둔다
        }

        private void Start()
        {
            if (!ready) { return; }

            if (NetworkServices.Instance == null)
            {
                // 세션 없이 씬을 직접 연 단독 검증 — 관전할 러너도 대상도 없다
                // (SpectatorTargetInstaller 와 같은 빠짐).
                return;
            }

            LocalSpectatorTarget.Changed += OnTargetChanged;

            // 게시가 이미 끝난 뒤에 이 컴포넌트가 서는 경우가 있다 — Changed 는 값이 바뀔 때만
            // 오므로 지금 한 번 읽지 않으면 다음 대상 전환까지 화면이 빈 채로 있는다.
            Apply(LocalSpectatorTarget.Get(gameObject.scene.handle));
        }

        private void OnDestroy()
        {
            // 반드시 푼다 — LocalSpectatorTarget 은 정적이라 안 풀면 파괴된 오브젝트를 읽는
            // 구독자가 남는다(SpectatorTargetInstaller 의 OnDestroy 와 같은 이유).
            // 구독하지 않았어도 -= 는 무해하므로 가드 없이 한 줄로 둔다.
            LocalSpectatorTarget.Changed -= OnTargetChanged;
        }

        // Multi-Peer 라 여러 피어의 게시가 같은 static 이벤트로 온다 — 자기 씬 것만 받는다.
        // 핸들을 캐시하지 않는 이유: Fusion 이 세션 시작에 씬 오브젝트를 러너 씬으로 옮기므로
        // Awake 시점 핸들은 금방 낡는다(BgmPlayer 와 같은 근거, -390 실기: -6684 → -29130).
        // 게시는 그 이동 뒤에만 오므로 매번 지금 핸들을 읽으면 맞는다.
        private void OnTargetChanged(int sceneHandle, PlayerId id)
        {
            if (!ready) { return; }
            if (sceneHandle != gameObject.scene.handle) { return; }
            Apply(id);
        }

        private void Apply(PlayerId id)
        {
            target = ResolveAvatar(id);
            SetActive(target != null);
            if (target != null)
            {
                Follow();   // 첫 프레임을 옛 자리에서 시작하지 않는다
            }
        }

        // PlayerId → 아바타. 계약은 ActorIds.cs 가 못 박는다: ActorId = PlayerId.Value = RawEncoded.
        // ⚠️ PlayerRef.PlayerId 프로퍼티는 이름과 달리 0-기반 인덱스라 여기에 쓰면 안 된다 —
        //    첫 플레이어가 1 만큼 어긋나 조회가 조용히 실패한다.
        private NetworkObject ResolveAvatar(PlayerId id)
        {
            if (!id.IsValid) { return null; }   // 관전 종료(Clear) — 카메라를 끈다

            // 이 컴포넌트는 네트워크 물이 아니라 제 러너가 없다. 씬으로 찾는다.
            NetworkRunner runner = NetworkRunner.GetRunnerForGameObject(gameObject);
            if (runner == null || !runner.IsRunning) { return null; }

            return runner.TryGetPlayerObject(PlayerRef.FromRaw(id.Value), out NetworkObject avatar)
                   && avatar != null
                ? avatar
                : null;   // 몸이 없으면 보여 줄 화면도 없다 — 다음 Changed 를 기다린다
        }

        // <b>Update 가 아니라 LateUpdate 인 이유.</b> 대상 아바타가 그 프레임에 이미 움직인 뒤여야
        // 한 프레임 밀리지 않는다. Update 에서 읽으면 대상의 지난 프레임 자리를 따라가게 되어
        // 대상이 달릴 때 카메라가 뒤로 출렁인다.
        private void LateUpdate()
        {
            if (!ready || target == null) { return; }

            if (!target.IsValid)
            {
                // 관전 중에 그 아바타가 디스폰됐다(그 사람도 탈출하거나 잡힌다).
                target = null;
                SetActive(false);
                return;
            }

            Follow();
        }

        private void Follow()
        {
            Transform body = target.transform;
            // offset 은 대상 기준이다 — 대상이 도는 대로 카메라도 그 뒤를 지킨다.
            spectatorCamera.transform.position = body.TransformPoint(offset);
            spectatorCamera.transform.LookAt(body.position + Vector3.up * lookHeight);
        }

        // 카메라와 리스너를 함께 여닫는다(위 spectatorListener 주석이 이유다).
        private void SetActive(bool active)
        {
            spectatorCamera.enabled = active;
            if (spectatorListener != null) { spectatorListener.enabled = active; }
        }
    }
}
