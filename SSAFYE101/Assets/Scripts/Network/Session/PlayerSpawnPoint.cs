using UnityEngine;

namespace GetOut.Network
{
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
    /// 필요한 개수는 5개다 (집주인 1 + 도둑 4).
    /// 모자라면 앞에서부터 다시 쓰므로 사람이 겹친다.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("GetOut/Network/Player Spawn Point")]
    public sealed class PlayerSpawnPoint : MonoBehaviour
    {
        [SerializeField]
        [Tooltip("작은 값이 먼저 쓰인다. 같은 값이면 오브젝트 이름 순서로 밀린다.")]
        private int order;

        /// <summary>배치 순서. 역할과는 아직 무관하다.</summary>
        public int Order => order;

        /// <summary>
        /// 씬에서 눈에 보이게 한다. 빈 GameObject 는 기즈모가 없으면 찾기 어렵다.
        /// 바라보는 방향까지 그려야 "뒤돌아 서 있는" 배치를 미리 알아볼 수 있다.
        /// </summary>
        private void OnDrawGizmos()
        {
            var origin = transform.position;

            Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.9f);
            Gizmos.DrawWireSphere(origin + Vector3.up * 0.9f, 0.35f);
            Gizmos.DrawLine(origin, origin + Vector3.up * 1.8f);
            Gizmos.DrawRay(origin + Vector3.up * 0.9f, transform.forward * 1.2f);
        }
    }
}
