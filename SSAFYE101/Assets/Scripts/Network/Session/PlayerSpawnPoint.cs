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
    /// 필요한 개수는 <b>집주인 자리 1개 이상 + 도둑 자리 4</b>다.
    /// <see cref="Role"/> 로 나누고, 집주인은 집 안에 도둑은 집 밖에 둔다
    /// (GAME_RULES 37·38행. 준비 시간 60초가 그 배치를 전제한다).
    ///
    /// <para>
    /// <b>집주인 자리는 여러 개 두어도 된다.</b> 경기마다 집주인 칸끼리 자리가 섞여
    /// 그중 하나가 뽑히므로, <b>집 안에 후보 지점을 늘리는 것이 그대로 무작위 스폰이
    /// 된다</b> — Network 쪽 코드는 건드릴 것이 없다 (S15P21E101-308).
    /// 남는 후보는 쓰이지 않고 그냥 서 있다.
    /// </para>
    ///
    /// <para>
    /// <b>대신 집주인 자리끼리는 <see cref="Order"/> 가 어느 지점이 쓰일지 정하지
    /// 않는다.</b> 섞이기 때문이다. 도둑 자리와 공용 자리는 그대로 순서를 따른다.
    /// </para>
    ///
    /// <para>
    /// <b>높이는 바닥에서 <see cref="PivotHeight"/>(1m) 위다.</b> 아바타의 피벗이
    /// 발바닥이 아니라 <b>캡슐 가운데</b>라서 그렇다 — 플레이어 프리팹의
    /// <c>CharacterController</c> 가 높이 2·중심 0 이고, 모델 자식이 -1 만큼
    /// 내려 달려 있다. 스포너는 이 오브젝트의 좌표를 <b>보정 없이 그대로</b>
    /// 쓰므로(<see cref="PlayerSpawner"/> 의 자리 해석), 지점을 바닥에 붙여 놓으면
    /// 아바타가 반쯤 잠긴다.
    /// </para>
    ///
    /// <para>
    /// <b>잠긴 것은 조용히 실패한다.</b> 경고도 예외도 나지 않고
    /// <c>CharacterController</c> 의 밀어내기에 맡겨져 어디로 튀어나올지가
    /// 정해지지 않는다. 반대로 조금 뜬 것은 첫 프레임에 내려앉으므로
    /// <b>모자라게 두는 것보다 넉넉한 쪽이 안전하다</b> (S15P21E101-294).
    /// </para>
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
        /// <summary>
        /// 발바닥에서 피벗까지의 거리. <b>바닥이 y=0 이면 이 오브젝트의 y 는 1 이다.</b>
        ///
        /// <para>
        /// 플레이어 캡슐의 높이 2 · 중심 0 에서 나온 값이다. <b>여기가 이 값의
        /// 유일한 자리다</b> — <see cref="PlayerSpawner"/> 의 예비 배치도 이것을 쓴다.
        /// 두 벌로 두면 한쪽만 고쳐지고 기즈모가 거짓을 그린다.
        /// </para>
        ///
        /// <para>
        /// <b><c>public</c> 인 이유는 테스트다.</b> 이 값이 실제 캡슐과 맞는지를
        /// EditMode 가 대조하는데, 테스트는 다른 어셈블리라
        /// <c>internal</c> 로는 보이지 않는다. 놓는 사람은 코드가 아니라
        /// 인스펙터의 머리글과 기즈모로 이 규약을 만난다.
        /// </para>
        ///
        /// <para>
        /// <b>플레이어 프리팹이 캡슐 크기를 바꾸면 이 값도 틀려진다.</b> 그때
        /// 기즈모가 조용히 어긋나는 것을 막으려고 <b>EditMode 가 프리팹을 직접
        /// 읽어 대조한다</b> — 「캡슐을 손대는 쪽에서 알려준다」는 약속에 기대지
        /// 않는다. 그 약속을 한 사람이 없다 (S15P21E101-294).
        /// </para>
        /// </summary>
        public const float PivotHeight = 1f;

        /// <summary>
        /// 캡슐 반지름. 기즈모가 몸통 굵기와 발바닥 크기를 그리는 데만 쓴다.
        ///
        /// <para>
        /// <b><see cref="PivotHeight"/> 와 같은 이유로 <c>public</c> 이고 같은 이유로
        /// 테스트가 잠근다.</b> 이 값이 프리팹과 어긋나면 발바닥 십자와 몸통 굵기가
        /// 실제보다 넓거나 좁게 그려지고, 씬 주인이 <b>그 폭으로 겹침·통과를
        /// 판단한다</b> — 높이가 어긋나는 것과 같은 성질의 조용한 실패다
        /// (S15P21E101-294).
        /// </para>
        /// </summary>
        public const float CapsuleRadius = 0.5f;

        [Header("바닥에서 1m 위에 둔다 — 아바타 피벗이 캡슐 가운데다")]
        [SerializeField]
        [Tooltip("이 자리를 누가 쓰는가. Any 는 남는 자리를 메운다.")]
        private SpawnRole role = SpawnRole.Any;

        [Header("집주인 자리끼리는 경기마다 섞인다 — 아래 순서가 어느 지점을 쓸지 정하지 않는다")]
        [SerializeField]
        [Tooltip("작은 값이 먼저 쓰인다. 같은 값이면 오브젝트 이름 순서로 밀린다. 역할 안에서만 비교한다. "
                 + "집주인 자리끼리는 경기마다 섞이므로 이 값이 어느 지점을 쓸지 정하지 않는다.")]
        private int order;

        /// <summary>이 자리를 쓸 역할. <see cref="SpawnRole.Any"/> 면 아무나.</summary>
        public SpawnRole Role => role;

        /// <summary>
        /// 배치 순서. <b>역할 안에서만 비교한다</b> — 도둑 자리끼리, 집주인 자리끼리다.
        /// 도둑 1번과 집주인 1번이 같은 값을 가져도 서로 밀지 않는다.
        ///
        /// <para>
        /// <b>집주인 자리에서는 이 값이 어느 지점을 쓸지 정하지 않는다.</b> 정렬 뒤에
        /// 집주인 칸끼리 자리가 섞이기 때문이다 (S15P21E101-308).
        /// 그래도 값을 쓰는 이유는 <b>섞기 전의 순서를 유일하게 만들어야</b> 하기 때문이다 —
        /// 같은 씨앗에 같은 결과가 나오려면 섞기의 입력이 먼저 정해져 있어야 한다.
        /// </para>
        /// </summary>
        public int Order => order;

        /// <summary>
        /// 씬에서 눈에 보이게 한다. 빈 GameObject 는 기즈모가 없으면 찾기 어렵다.
        /// 바라보는 방향까지 그려야 "뒤돌아 서 있는" 배치를 미리 알아볼 수 있다.
        ///
        /// <para>
        /// <b>발바닥을 그리는 것이 이 기즈모의 목적이다.</b> 전에는 피벗에서 위로만
        /// 그려서 <b>피벗을 발바닥처럼 보이게 했다</b> — 그래서 바닥에 붙여 놓은 지점이
        /// "살짝 떠 있다"로 보이고, 맞게 놓은 지점이 오히려 틀려 보였다.
        /// <b>기즈모가 틀린 배치에 상을 주고 있었다</b> (S15P21E101-294).
        /// </para>
        ///
        /// <para>
        /// 이제 피벗 위아래로 그리므로 <b>바닥면과 발바닥 표시가 어긋나면 그대로
        /// 보인다.</b> 잠긴 배치는 경고도 예외도 나지 않으니 눈으로 잡는 것이
        /// 유일한 방어선이다.
        /// </para>
        /// </summary>
        private void OnDrawGizmos()
        {
            var pivot = transform.position;
            var feet = pivot + Vector3.down * PivotHeight;
            var head = pivot + Vector3.up * PivotHeight;

            // 역할별로 색을 나눈다. 씬 창에서 "집주인 자리가 집 밖에 있다" 를
            // 눈으로 잡을 수 있어야 배치가 쉬워진다.
            Gizmos.color = RoleColor();

            // 캡슐 두 반구의 중심 — 몸통 윤곽이 있어야 피벗이 가운데임이 눈에 들어온다.
            //
            // 0 으로 막는다. 아바타가 폭보다 낮아지면(반지름 > PivotHeight) 이 값이
            // 음수가 되어 위아래 구체가 뒤집히는데, 오류를 눈에 보이게 하려고 만든
            // 기즈모가 그때 형상을 거짓으로 그린다. 겹쳐서 공 하나로 보이는 쪽이
            // 낫다 — 발바닥 십자는 제 높이에 남으므로 배치 판정은 살아 있다.
            // 그 조건 자체는 EditMode 가 따로 잡는다 (S15P21E101-294).
            var capOffset = Mathf.Max(0f, PivotHeight - CapsuleRadius);
            Gizmos.DrawWireSphere(pivot + Vector3.down * capOffset, CapsuleRadius);
            Gizmos.DrawWireSphere(pivot + Vector3.up * capOffset, CapsuleRadius);
            Gizmos.DrawLine(feet, head);

            // 발바닥. 바닥면과 대조하는 자리다 — 가로세로 십자로 찍는다.
            // 세계 축으로 그린다. 바닥은 회전하지 않으므로 지점이 돌아 있어도 비교가 된다.
            Gizmos.DrawLine(feet + Vector3.left * CapsuleRadius, feet + Vector3.right * CapsuleRadius);
            Gizmos.DrawLine(feet + Vector3.back * CapsuleRadius, feet + Vector3.forward * CapsuleRadius);

            Gizmos.DrawRay(pivot, transform.forward * 1.2f);
        }

        /// <summary>
        /// 역할별 기즈모 색 — <b>집주인 파랑, 도둑 빨강.</b>
        /// Player 쪽에 있던 이전 스폰 지점 컴포넌트가 쓰던 색을 그대로 따랐다.
        /// 씬을 보는 사람이 두 번 배우지 않게 한 것이다.
        /// <b>그 컴포넌트는 이제 없다</b> (S15P21E101-130 에서 삭제됐다).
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
