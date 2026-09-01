using UnityEngine;

namespace GetOut.Network
{
    /// <summary>
    /// 이 자리를 누가 쓰는가. <see cref="PlayerSpawnPoint"/> 가 인스펙터에 노출한다.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b><see cref="FinalRole"/> 을 그대로 쓰지 않는 이유가 있다.</b>
    /// 그쪽의 <c>Unassigned</c> 는 "아직 안 정해졌다" 는 뜻인데,
    /// 자리에 필요한 것은 "누가 와도 된다" 다. 뜻이 다르다.
    /// </para>
    ///
    /// <para>
    /// <b><see cref="Any"/> 가 0 인 것도 일부러다.</b> 씬에 이미 놓인 지점이나
    /// 새로 붙인 지점은 값을 안 건드리면 0 이 된다. 그때 지금까지의 동작
    /// (역할과 무관하게 순서대로) 이 그대로 유지된다.
    /// </para>
    /// </remarks>
    public enum SpawnRole
    {
        /// <summary>누가 와도 된다. 역할 지점이 모자랄 때 메우는 자리이기도 하다.</summary>
        Any = 0,

        /// <summary>집주인 자리. 집 안이다.</summary>
        Homeowner,

        /// <summary>도둑 자리. 집 밖이다.</summary>
        Thief
    }

    /// <summary>
    /// "여기에 플레이어를 놓아라" 는 표식. 빈 GameObject 에 붙이기만 하면 된다.
    ///
    /// <para>
    /// <b>인스펙터 참조 대신 표식을 쓰는 이유가 있다.</b>
    /// <see cref="NetworkServices"/> 는 <c>DontDestroyOnLoad</c> 라 씬 밖에 산다.
    /// 씬 안의 <c>Transform</c> 을 필드로 들면 저장되지 않는다.
    /// 그래서 스폰할 때 씬에서 찾는 쪽으로 뒤집었다.
    /// </para>
    ///
    /// 덕분에 <b>씬 주인은 이 컴포넌트를 붙인 빈 오브젝트를 놓기만 하면 되고
    /// Network 쪽 코드는 건드릴 것이 없다.</b>
    /// 하나도 없으면 스포너가 원점 둘레에 임시로 흩어 놓고 경고를 한 번 남긴다.
    ///
    /// 필요한 개수는 5개다 — <b>집주인 자리 1 + 도둑 자리 4</b>.
    /// <see cref="Role"/> 로 나누고, 집주인은 집 안에 도둑은 집 밖에 둔다
    /// (GAME_RULES 37·38행. 준비 시간 60초가 그 배치를 전제한다).
    ///
    /// <para>
    /// <b>덜 놓아도 게임은 돈다.</b> 세 단으로 물러선다 —
    /// 역할 자리가 없으면 <see cref="SpawnRole.Any"/> 자리를, 그것도 없으면 아무 자리나 쓴다.
    /// 자리가 하나도 없으면 스포너가 원점 둘레에 흩어 놓고 경고를 한 번 남긴다.
    /// 모자라면 앞에서부터 다시 쓰므로 사람이 겹치지만, 겹친 것은 눈에 보인다.
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("GetOut/Network/Player Spawn Point")]
    public sealed class PlayerSpawnPoint : MonoBehaviour
    {
        [SerializeField]
        [Tooltip("이 자리를 누가 쓰는가. Any 는 남는 자리를 메운다.")]
        private SpawnRole role = SpawnRole.Any;

        [SerializeField]
        [Tooltip("작은 값이 먼저 쓰인다. 같은 값이면 오브젝트 이름 순서로 밀린다. 역할 안에서만 비교한다.")]
        private int order;

        /// <summary>이 자리를 쓸 역할. <see cref="SpawnRole.Any"/> 면 아무나.</summary>
        public SpawnRole Role => role;

        /// <summary>
        /// 배치 순서. <b>역할 안에서만 비교한다</b> — 도둑 자리끼리, 집주인 자리끼리다.
        /// 도둑 1번과 집주인 1번이 같은 값을 가져도 서로 밀지 않는다.
        /// </summary>
        public int Order => order;

        /// <summary>
        /// 씬에서 눈에 보이게 한다. 빈 GameObject 는 기즈모가 없으면 찾기 어렵다.
        /// 바라보는 방향까지 그려야 "뒤돌아 서 있는" 배치를 미리 알아볼 수 있다.
        /// </summary>
        private void OnDrawGizmos()
        {
            var origin = transform.position;

            // 역할별로 색을 나눈다. 씬 창에서 "집주인 자리가 집 밖에 있다" 를
            // 눈으로 잡을 수 있어야 배치가 쉬워진다.
            Gizmos.color = RoleColor();
            Gizmos.DrawWireSphere(origin + Vector3.up * 0.9f, 0.35f);
            Gizmos.DrawLine(origin, origin + Vector3.up * 1.8f);
            Gizmos.DrawRay(origin + Vector3.up * 0.9f, transform.forward * 1.2f);
        }

        /// <summary>
        /// 역할별 기즈모 색. J2 의 <c>PlayerSpawnPoints</c> 가 쓰던 색을 그대로 따랐다 —
        /// 집주인 파랑, 도둑 빨강. 씬을 보는 사람이 두 번 배우지 않게 한다.
        /// </summary>
        private Color RoleColor()
        {
            switch (role)
            {
                case SpawnRole.Homeowner:
                    return new Color(0.3f, 0.5f, 1f, 0.9f);

                case SpawnRole.Thief:
                    return new Color(1f, 0.35f, 0.3f, 0.9f);

                default:
                    return new Color(0.7f, 0.7f, 0.7f, 0.7f);
            }
        }
    }
}
