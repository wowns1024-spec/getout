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
    /// <b>이 오브젝트의 좌표가 아바타의 피벗이 된다.</b> 스포너가 여기 좌표를
    /// <b>보정 없이 그대로</b> 쓰기 때문이다(<see cref="PlayerSpawner"/> 의 자리 해석).
    /// <b>그래서 「바닥에서 얼마나 띄우나」는 캡슐의 피벗이 어디냐에 달려 있다</b> —
    /// 피벗이 발바닥이면 바닥에 붙여 놓고, 캡슐 가운데면 그만큼 띄워야 한다.
    /// 그 거리는 <see cref="PivotHeightFrom"/> 이 프리팹 형상에서 유도하고
    /// 기즈모가 발바닥을 그려서 보여 준다.
    /// </para>
    ///
    /// <para>
    /// <b>숫자를 여기 적지 않는다.</b> 적으면 프리팹이 바뀔 때 조용히 거짓이 된다 —
    /// 실제로 통합본과 이 모듈의 프리팹이 서로 다른 값을 가진 적이 있고, 그때
    /// 한 숫자로는 양쪽을 맞출 수 없었다 (S15P21E101-457).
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
        /// 발바닥에서 피벗까지의 거리를 캡슐 형상에서 유도한다.
        /// <b>이 값을 상수로 적어 두지 않는다</b> — 프리팹이 원본이고 여기는 따라가는 쪽이다.
        ///
        /// <para>
        /// <b>왜 사본을 두면 안 되나.</b> 전에는 <c>1f</c> 로 적혀 있었다. 그 숫자는
        /// 「캡슐 높이 2 · 중심 0」에서 나온 사본인데, <b>원본이 브랜치마다 다르면
        /// 맞는 사본도 브랜치마다 다르다</b> — 한 숫자가 둘을 만족할 수 없어서
        /// 고칠 때마다 빨간 자리가 옮겨갈 뿐이었다 (S15P21E101-457).
        /// </para>
        ///
        /// <para>
        /// <b>순수 함수다.</b> 프리팹도 에셋도 보지 않고 형상 두 값만 받는다 —
        /// 그래서 손으로 그린 표가 그대로 회귀 검사가 된다.
        /// </para>
        ///
        /// <code>
        /// 높이 2 · 중심 0     → 1     피벗이 캡슐 가운데 (옛 프리팹)
        /// 높이 2 · 중심 1     → 0     피벗이 발바닥      (지금 통합본)
        /// 높이 1.8 · 중심 0.9 → 0     키가 줄어도 발바닥이면 0 이다
        /// </code>
        /// </summary>
        /// <param name="capsuleHeight"><c>CharacterController.height</c>.</param>
        /// <param name="capsuleCenterY"><c>CharacterController.center.y</c>.</param>
        public static float PivotHeightFrom(float capsuleHeight, float capsuleCenterY)
            => capsuleHeight * 0.5f - capsuleCenterY;

        /// <summary>
        /// 기즈모가 그릴 세 값을 유도한다. <b>전부 피벗을 0 으로 한 상대 높이다.</b>
        ///
        /// <para>
        /// <b>그리는 식을 밖으로 뺀 이유는 잴 수 있게 하려는 것이다.</b> 이 식이 틀리면
        /// 씬 창의 그림만 조용히 어긋나고, 그것을 보고 지점을 놓는 사람이 틀린 자리에
        /// 놓는다 — 눈으로 보는 것 말고 잡을 방법이 없던 자리다 (S15P21E101-457).
        /// </para>
        ///
        /// <para>
        /// <b><paramref name="capOffset"/> 는 캡슐 두 반구의 중심이 발바닥·머리에서
        /// 안으로 들어오는 거리</b>다. 캡슐이 폭보다 낮으면(높이 &lt; 지름) 두 중심이
        /// 서로를 지나쳐 위아래가 뒤집히므로 가운데로 모은다 — 공 하나로 보이는 쪽이
        /// 형상을 거짓으로 그리는 것보다 낫다 (S15P21E101-294).
        /// </para>
        /// </summary>
        public static void GizmoSpanFrom(
            float capsuleHeight,
            float capsuleCenterY,
            float radius,
            out float feetOffset,
            out float headOffset,
            out float capOffset)
        {
            feetOffset = -PivotHeightFrom(capsuleHeight, capsuleCenterY);
            headOffset = feetOffset + capsuleHeight;
            capOffset = Mathf.Min(radius, capsuleHeight * 0.5f);
        }

        /// <summary>
        /// 아바타 캡슐 프리팹의 경로. <b>기즈모와 EditMode 가 같은 자리를 읽는다</b> —
        /// 두 벌로 두면 한쪽만 고쳐지고, 그러면 테스트가 통과하는 채로 기즈모가
        /// 엉뚱한 형상을 그린다.
        ///
        /// <para>
        /// <b>Player 소유 에셋이라 옮겨질 수 있다.</b> 못 찾으면 기즈모는 자리만 찍고
        /// EditMode 가 그 사실을 이름으로 알린다 — 조용히 넘어가지 않는다.
        /// </para>
        /// </summary>
        public const string AvatarPrefabPath = "Assets/Scripts/Player/Capsule.prefab";

        [Header("아바타 피벗이 이 지점에 온다 — 발바닥은 기즈모가 그린다(캡슐 프리팹에서 유도)")]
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

            // 역할별로 색을 나눈다. 씬 창에서 "집주인 자리가 집 밖에 있다" 를
            // 눈으로 잡을 수 있어야 배치가 쉬워진다.
            Gizmos.color = RoleColor();

            if (TryReadAvatarShape(out var capsuleHeight, out var capsuleCenterY, out var radius) == false)
            {
                // 형상을 못 읽었다. <b>모양을 지어내지 않는다</b> — 그리면 그 그림에
                // 맞춰 지점을 놓게 되고, 그것이 이 기즈모가 막으려는 바로 그 실패다.
                // 자리만 찍고 왜 못 그렸는지는 EditMode 가 말한다.
                Gizmos.DrawWireSphere(pivot, 0.25f);
                Gizmos.DrawRay(pivot, transform.forward * 1.2f);

                return;
            }

            // 피벗이 캡슐의 어디냐에 따라 발바닥이 달라진다. 유도는 표로 잠겨 있다.
            GizmoSpanFrom(capsuleHeight, capsuleCenterY, radius, out var feetOffset, out var headOffset, out var capOffset);

            var feet = pivot + Vector3.up * feetOffset;
            var head = pivot + Vector3.up * headOffset;

            Gizmos.DrawWireSphere(feet + Vector3.up * capOffset, radius);
            Gizmos.DrawWireSphere(head + Vector3.down * capOffset, radius);
            Gizmos.DrawLine(feet, head);

            // 발바닥. 바닥면과 대조하는 자리다 — 가로세로 십자로 찍는다.
            // 세계 축으로 그린다. 바닥은 회전하지 않으므로 지점이 돌아 있어도 비교가 된다.
            Gizmos.DrawLine(feet + Vector3.left * radius, feet + Vector3.right * radius);
            Gizmos.DrawLine(feet + Vector3.back * radius, feet + Vector3.forward * radius);

            Gizmos.DrawRay(pivot, transform.forward * 1.2f);
        }

        /// <summary>
        /// 아바타 캡슐의 형상을 <b>원본에서</b> 읽는다. 못 읽으면 거짓을 돌려준다.
        ///
        /// <para>
        /// <b>에디터에서만 돈다.</b> 기즈모와 EditMode 만 쓰는 값이고, 런타임에는
        /// 스포너가 자기가 들고 있는 프리팹에서 직접 읽는다 — 그쪽은 에셋 경로가 필요 없다.
        /// </para>
        ///
        /// <para>
        /// <b>캐시하지 않는다.</b> 캐시하면 프리팹을 고친 뒤에도 옛 형상을 계속 그리는데,
        /// <b>그것이 이 기즈모가 막으려는 실패와 같은 모양</b>이다. 지점은 씬에 몇 개뿐이고
        /// 로드는 이미 올라온 에셋을 돌려주는 조회다.
        /// </para>
        /// </summary>
        public static bool TryReadAvatarShape(out float capsuleHeight, out float capsuleCenterY, out float radius)
        {
            capsuleHeight = 0f;
            capsuleCenterY = 0f;
            radius = 0f;

#if UNITY_EDITOR
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(AvatarPrefabPath);

            if (prefab == null) { return false; }

            // ★ 자식까지 훑는다. <see cref="PlayerSpawner"/> 가 같은 프리팹을 그렇게 읽기
            // 때문이다 — 한쪽만 루트로 보면, 컨트롤러가 자식으로 내려가는 날 스포너는
            // 찾고 기즈모는 못 찾는다. 그러면 런타임은 멀쩡한데 씬 창만 형상을 못 그려서
            // 원인을 엉뚱한 데서 찾게 된다.
            var controller = prefab.GetComponentInChildren<CharacterController>();

            if (controller != null)
            {
                capsuleHeight = controller.height;
                capsuleCenterY = controller.center.y;
                radius = controller.radius;
                return true;
            }

            // KCC 아바타(feat/kcc-trial) — 캡슐 치수는 KCC 컴포넌트의 설정(_settings.Height/Radius)에 있고, 캡슐은
            // 발(피벗)에서 위로 선다(중심 = 높이의 절반). 어셈블리 참조 없이 직렬화 필드로 읽는다 — 이 함수는
            // 에디터 전용이다.
            foreach (var component in prefab.GetComponentsInChildren<Component>(true))
            {
                if (component == null || component.GetType().Name != "KCC") { continue; }
                var serialized = new UnityEditor.SerializedObject(component);
                var height = serialized.FindProperty("_settings.Height");
                var kccRadius = serialized.FindProperty("_settings.Radius");
                if (height == null || kccRadius == null) { continue; }
                capsuleHeight = height.floatValue;
                capsuleCenterY = height.floatValue * 0.5f;
                radius = kccRadius.floatValue;
                return true;
            }

            return false;
#else
            return false;
#endif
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
