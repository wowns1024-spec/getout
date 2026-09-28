using System.Collections.Generic;
using Fusion;
using GetOut.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace GetOut.Interaction.Network
{
    // 1인칭에서 <b>내 팔</b>을 보여준다 — 구워 둔 팔 전용 메시를 카메라 밑의 복제 골격에 물려 한 벌 더 그린다.
    //
    // <b>왜 필요한가.</b> PlayerLookController 가 내 아바타의 렌더러를 전부 ShadowsOnly 로 돌린다.
    // 1인칭에서 제 몸통·머리가 보이면 안 되니 맞는 처리인데, `GetComponentsInChildren<Renderer>()` 가
    // 아바타 밑을 통째로 쓸어 담아 <b>팔·손과 손에 든 도구까지</b> 같이 꺼진다.
    //
    // <b>왜 렌더러를 골라 켜지 않는가.</b> 아바타가 파츠마다 렌더러를 갖고 있으면서도 팔이 Body 안에
    // 몸통·다리와 같이 들어 있다. 껐다 켜는 것으로는 팔만 남길 수 없어서, 팔 정점만 남긴 메시를 미리
    // 구워 둔다(에디터 도구: GetOut/Interaction/1인칭 팔 메시 굽기).
    //
    // <b>3인칭 애니메이션을 따라가지 않는다 — 이것이 이 뷰의 핵심 결정이다.</b>
    //
    // 처음에는 진짜 뼈의 회전을 매 프레임 베껴 왔다. 그러면 휘두름이 공짜로 실리지만 걷기·점프도
    // 같이 실린다 — 걸으면 소총이 내려가고 점프하면 총 든 채 만세를 했다. 자세를 「서 있을 때」
    // 한 장 찍어 얼려 보려 했지만 그 순간을 잡을 수가 없었다(달리다 바꾸면 달리는 자세가 굳고,
    // 착지 클립이 끝나기 전에 찍으면 만세가 굳는다). 2026-09-17 에 그 방향을 버렸다.
    //
    // 1인칭 팔은 <b>흉내 내는 팔</b>이다. 든 것에 맞는 자세 하나를 화면 기준으로 잡아 두고, 카메라가
    // 어디를 보든 그 자리에 그대로 있으면 된다 — 1인칭 슈터의 뷰모델이 원래 그렇다. 그래서 복제
    // 골격은 <b>바인드 자세</b>에서 출발해 팔만 IK 로 화면 속 정해진 자리에 놓는다. 걷기·점프는
    // 아무것도 안 건드린다. 총을 쏘면 뒤로 밀리는 반동만 우리가 얹는다.
    //
    // <b>휘두름도 우리가 그린다 — 3인칭 클립을 빌리지 않는다.</b> 한때 공격 동안만 진짜 뼈를 베껴 섞어
    // 봤는데, 그러면 그 순간의 걷기·점프까지 같이 실리고 팔꿈치 단면이 화면에 든다. 대신 3인칭 공격 클립을
    // 참고해 같은 궤적을 손 자리·각도의 키프레임으로 옮겼다(사용자 요청 2026-09-17): 도구를 45도 뒤로
    // 들었다가 앞·아래로 그대로 내리친다. 길이는 그 공격의 회복 시간에 맞춘다(클립 배속과 같은 규칙).
    //
    // 손가락만은 진짜 손을 따른다 — 바인드 자세의 손은 쫙 편 손이라 도구를 쥔 것처럼 안 보이는데,
    // 애니메이션이 놓아 둔 손가락 굽힘은 걷든 뛰든 거의 안 변해서 그대로 빌려도 팔이 흔들리지 않는다.
    //
    // 그림자는 원본이 계속 진다(ShadowsOnly 로 남아 있다). 그래서 이 렌더러는 그림자를 끈다 — 안 끄면
    // 같은 팔이 그림자를 두 번 던진다.
    //
    // <b>입력 권한자에서만 돈다.</b> 남의 아바타는 원래 몸이 다 보이므로 팔을 한 벌 더 그릴 이유가 없다.
    //
    // <b>HeldItemHandView 보다 먼저 돈다.</b> 저쪽이 총의 소켓을 월드 회전으로 박는데 소켓은 이 팔의
    // 손에 달려 있다. 손을 먼저 놓아야 그 위에 박은 각도가 같은 프레임에 맞는다.
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-50)]
    public sealed class FirstPersonArmsView : MonoBehaviour
    {
        // 구운 메시가 있는 곳 — 에디터 도구의 저장 폴더와 같은 이름이어야 한다.
        private const string ResourceFolder = "FirstPersonArms/";

        // <b>팔 뿌리를 카메라 밑에 단다 — 어깨가 아니라.</b>
        //
        // 이 캐릭터는 머리가 커서 카메라가 어깨보다 <b>0.66m 위, 0.26m 앞</b>에 있고 위팔~손 길이는
        // 0.25m 뿐이다(실측 2026-09-16). 진짜 어깨에 매달면 손이 닿는 최고점이 카메라 아래 0.41m 라
        // 50도 넘게 내려다봐야 보인다. 그래서 골격 사본을 <b>카메라 자식</b>으로 옮겨 단다 — 화면에 대해
        // 늘 같은 자리에 있고, 고개를 돌리면 같이 따라온다.
        //
        // 복제한 <b>몸 전체</b>가 여기에 매달리지만 그려지는 것은 팔뿐이라, 이 값은 사실상 「팔이
        // 화면 어디서 나오는가」를 정한다. 플레이 중에 맞추는 창이 있다(GetOut/Interaction/1인칭 팔 자리 맞추기).
        // <b>-0.75 는 어깨를 화면 밖으로 내리는 값이다.</b> 구운 메시가 위팔부터라(어깨에서 잘림) 어깨가 화면에
        // 들면 잘린 속이 보인다. 팔꿈치 아래만 굽던 때는 -0.64 였고 그때는 팔꿈치 단면이 화면에 들어 속이 보였다
        // (사용자 지적 2026-09-17) — 단면은 어디에 있든 화면 밖에 있어야 하고, 어깨가 그러기 가장 쉽다.
        private static readonly Vector3 RigLocalPosition = new Vector3(0f, -0.75f, 0.22f);

        // <b>빈손이면 3인칭 애니메이션을 그대로 따라간다</b>(-455, 사용자 확인 2026-09-17 밤).
        //
        // 09-17 밤에는 기본값이 꺼짐이었다 — 어깨를 진짜 자리에 두면 손이 카메라 뒤·아래라 걸어도 화면에 한
        // 픽셀도 안 들고(손 뷰포트 z −0.30), 보이게 올리면 팔이 렌즈를 덮었다. 팔 0.25m 에 카메라가 어깨보다
        // 0.66m 위·0.26m 앞인 비율 탓이다. 그 사이의 값을 실기로 찾아 켰다(FollowRigLocal) — <b>서 있으면 팔이
        // 화면 밖이고, 걸을 때 앞뒤로 흔드는 그 순간에만 잠깐 든다.</b> 사용자가 원한 그림이 이것이다.
        public static bool FollowBodyWhenEmpty = true;

        // <b>빈손 갈래의 어깨 자리</b>(눈 기준, 몸 방향). 도구를 들 때(RigLocalPosition, -0.75)보다 높이 단다 —
        // 애니메이션 자세는 팔이 <b>아래로</b> 내려가 있어서 같은 높이로 달면 손이 화면 한참 아래에 있다
        // (실측 2026-09-17 밤: -0.75 에서 손 뷰포트 y -0.54 ~ -1.84, 전부 화면 밖).
        //
        // y −0.55 · z −0.05 는 실기로 잡은 값이다(사용자 요청 "빈손 이거 더 뒤로 땡겨라"). 더 올리면 팔이
        // 늘 화면에 있고, 더 내리면 걸어도 안 보인다. z 를 뒤로 뺀 것은 어깨가 렌즈 앞에 서는 것을 막는다.
        public static Vector3 FollowRigLocal = new Vector3(0f, -0.55f, -0.05f);

        // <b>걸음의 세기</b> — 걷기 표를 적을 때 「지금 걷고 있는가」를 가르는 데만 쓴다. 0 이면 서 있고
        // 1 이면 제 속도로 걷는 중이다. 도구를 든 팔을 흔드는 데는 쓰지 않는다(PlaceRig 주석).
        public static float FullSwingSpeed = 3.2f;
        public static float SwingSettleSeconds = 0.12f;

        // <b>아래를 보면 팔을 뒤로 물린다</b>(사용자 지적 2026-09-18: "걷기 시 아예 밑으로 볼 때 팔 속이 보인다").
        //
        // 구운 팔 메시는 위팔에서 잘려 있다 — 뚜껑이 없으니 단면을 들여다보면 속이 보인다. 앞을 볼 때는 그
        // 단면이 화면 위쪽 밖이라 안 보이지만, 고개를 숙이면 어깨가 시야 안으로 들어온다. 리그를 몸 뒤로
        // 밀면 단면이 카메라 뒤로 빠진다 — 감췄다 켜는 것과 달리 툭 끊기지 않는다.
        public static float LookDownStartDegrees = 32f;
        public static float LookDownFullDegrees = 62f;
        public static Vector3 LookDownRigOffset = new Vector3(0f, -0.12f, -0.45f);

        // <b>달릴 때 좁아지는 팔 간격만 되돌린다</b>(사용자 지적 2026-09-18: "뛸 때도 걸을 때 팔 모션이
        // 빨라지기만 했으면 좋겠음, 갑자기 팔 사이 간격이 좁아지더라").
        //
        // 이것은 <b>걷기 되감기(WalkReplay)가 아직 못 설 때의 대비책</b>이다 — 걷기 한 바퀴를 다 받아 적기
        // 전에는 되감을 것이 없으므로, 그동안만 벌림으로 때운다. 표가 차면 되감기가 대신하고 여기는 쉰다.
        //
        // 3인칭 이동은 걷기와 달리기 두 클립을 State(0→1)로 섞는다. 달리기 클립은 팔을 몸 앞으로 모으는데,
        // 1인칭에서는 그것이 「화면 양옆에서 들어오던 팔이 갑자기 가운데로 붙는」 그림이 된다. 클립을 바꿀
        // 수는 없다 — 3인칭이 같이 바뀐다. 그래서 섞인 만큼 위팔을 <b>바깥으로 되돌린다</b>. 흔드는 속도는
        // 달리기 클립 그대로라 남는 차이는 "빨라진 것"뿐이다.
        //
        // 축은 몸의 앞 방향이다 — 아래로 늘어뜨린 팔을 그 축으로 돌리면 좌우로 벌어진다.
        public static float RunArmSpreadDegrees = 18f;

        // <b>빈손으로 공중에 뜨면 팔을 통째로 감춘다</b>(사용자 요청 2026-09-18: "빈손팔 상태로 점프할 때
        // 아무것도 안 보였으면"). 점프 클립은 팔을 만세로 올려서 따라가면 화면을 가린다.
        //
        // 접지 판정이 한두 프레임 깜빡여도 팔이 사라지지 않게 유예를 둔다. 내려서면 바로 다시 보인다.
        public static bool HideEmptyWhenAirborne = true;
        public static float AirborneGraceSeconds = 0.08f;

        // 이보다 빠르게 <b>올라가면</b> 스스로 뛴 것으로 본다(m/s). 일반 점프의 초기 상승이 4.5 라
        // 넉넉히 아래에 둔다 — 계단을 오르며 생기는 잔 상승에는 물지 않을 만큼은 높게.
        public static float JumpRiseSpeed = 1.5f;

        // <b>빈손에도 도구를 든 것과 같은 IK 자세를 놓는 갈래</b>(09-17 밤). 통째 따라가기를 못 쓰던 때의
        // 대안이라 지금은 꺼 둔다 — 켜면 손이 늘 화면 아래 모서리에 머문다(FollowBodyWhenEmpty 가 우선한다).
        public static bool ShowEmptyHands = false;

        // 빈손일 때 <b>오른손</b>이 갈 자리(카메라 기준 m). 왼손은 x 를 뒤집어 쓴다. 도구를 쥘 때(RightHandLocal,
        // y −0.14)보다 낮게 둔다 — 손에 아무것도 없으면 팔을 들고 있을 이유가 없다.
        public static Vector3 EmptyHandLocal = new Vector3(0.17f, -0.14f, 0.30f);

        // <b>총을 들었을 때만</b> 골격을 8cm 앞으로 민다. 이 캐릭터는 팔이 0.26m 라 어깨가 카메라 앞 0.21 이면 손이
        // 0.47 까지밖에 못 가는데 총은 앞으로 뻗어 쥔다(사용자 요청: 손을 0.5 까지). 리그 자체를 앞으로 옮겼더니
        // 한 손 도구의 팔꿈치까지 같이 움직여 팔 모양이 바뀌었다(사용자 지적 2026-09-17) — 한 손 도구는 그대로 둔다.
        private const float GunRigForward = 0.08f;
        private static readonly Vector3 RigLocalEuler = new Vector3(0f, 0f, 0f);

        // <b>한 손 도구를 쥔 오른손이 갈 자리(카메라 기준 미터)와 손목에서 더 꺾는 양(손 로컬 오일러).</b>
        //
        // 어깨 각도를 정하지 않는 이유는 어깨를 돌려서는 손이 어디에 오는지 알 수 없어서다 — 손이 갈 곳을
        // 정하면 팔은 IK 가 거기까지 이어 준다.
        //
        // 손의 기본 각도는 <b>아래팔에서 이어지는 방향</b>으로 잡는다(+Y 가 손목→손가락, 이 리그의 뼈 축).
        // 카메라 기준 절대 각도로 박았더니 손가락이 카메라 쪽으로 접혀 손목이 120도 꺾였고, 접힌 손이
        // 아래팔에 겹쳐 팔이 여러 겹으로 보였다(사용자 지적 2026-09-17). 도구의 긴 축(+Z)은 화면 위쪽을
        // 향하게 두어 도구가 선다(사용자 확정). 이 오일러는 그 위에 손목에서 더 꺾는 양이다.
        //
        // 상수가 아닌 이유는 튜너 창이 플레이 중에 바꿔 보기 위해서다. 값이 정해지면 여기 박는다.
        public static Vector3 RightHandLocal = new Vector3(0.20f, -0.14f, 0.38f);
        public static Vector3 RightHandEuler = new Vector3(0f, 0f, 0f);

        // <b>도구가 서는 쪽(카메라 기준).</b> 손의 +Z 를 정확히 이 방향에 둔다 — 위, 살짝 앞(카메라에서 멀어지는 쪽), 살짝 오른쪽.
        //
        // 처음엔 「화면 위를 아래팔에 수직인 평면에 투영」한 방향을 썼다. 아래팔이 위·앞을 향하면 그 투영이
        // <b>카메라 쪽</b>으로 기울어, 도구가 카메라를 향해 50도 누운 채 화면에서는 수직으로 보였다(실측 2026-09-17:
        // 손 +Z 가 카메라 기준 (0.31, 0.55, -0.77)). 방망이가 코앞까지 다가와 크게 보이고 프라이팬 원반이
        // 손등에 붙은 것처럼 보인 원인이 그것이다. 도구 방향을 카메라 기준으로 직접 박으면 그 문제가 사라지고,
        // 손목은 아래팔에 가장 가깝게 남는 각도로 따라온다.
        public static Vector3 ToolStand = new Vector3(0.10f, 0.95f, 0.30f);

        // <b>총은 화면 가운데에서 오른쪽 아래로 비켜 든다</b>(카메라 기준 미터).
        //
        // 3인칭 계산 그대로면 총이 시선 축 바로 위에 놓여 <b>총구 쪽에서 본 단면</b>만 보인다 — 실측에서
        // 소총이 손끝의 고리 하나로 보였다(2026-09-17). 시선과 나란한 물건은 축에서 비켜야 옆면이 원근으로
        // 드러난다. 겨누는 방향은 그대로 앞이다(소켓 회전은 HeldItemHandView 가 정한다) — 자리만 옮긴다.
        // <b>총 쥔 오른손이 갈 자리(카메라 기준 m).</b> 3인칭의 어깨 기준 계산을 버리고 1인칭 슈터의 흔한 조준 자세로
        // 직접 정한다(사용자 결정 2026-09-17: "자연스러운 총 조준 자세로"). 소총은 개머리판이 오른쪽 어깨에 붙도록
        // 오른손이 오른쪽 아래에 머물고 왼손이 총열 밑으로 멀리 나간다. 권총은 두 손을 모아 가운데 아래에서 앞으로.
        // 겨누는 방향은 언제나 카메라 정면이라 총열은 화면 가운데로 수렴한다. 왼손 자리는 3인칭의 SupportLocal
        // (총 기준 받침 자리)을 그대로 쓴다 — 총열 위의 어디를 받치는지는 총마다 정해져 있다.
        // 소총은 오른팔을 접고 왼팔을 뻗어야 왼손이 총열 밑 앞쪽을 받친다 — 팔 길이가 같으니 오른손이 어깨 가까이
        // 있어야 왼손이 그만큼 앞으로 나간다. 3인칭의 받침 자리(오른손 앞 37cm)에 대한 배수가 RifleSupportStretch 다.
        // 권총은 두 손을 모아 앞으로 곧게 뻗는다(사용자 요청: 손을 0.5 까지, 양쪽 대칭으로 손잡이를 감쌈).
        // y -0.25: 오른손만 3cm 더 아래(사용자 요청 2026-09-17). 총과 왼손은 GunLiftInHand 3cm 로 되올려 제자리.
        public static Vector3 RifleHandLocal = new Vector3(0.12f, -0.25f, 0.40f);
        public static Vector3 PistolHandLocal = new Vector3(0.03f, -0.25f, 0.50f);
        // 0.90 → 1.50(사용자 요청 2026-09-19). 한때 「이 팔로는 못 닿으니 절반쯤만」이라고 적어 두었는데,
        // 팔이 다 펴지면 IK 가 목표 방향으로 곧게 뻗을 뿐이라 못 닿는 것이 틀어지지는 않는다 — 화면에서
        // 왼팔이 총열을 따라 더 멀리 나가 보이는 쪽을 골랐다.
        public static float RifleSupportStretch = 1.50f;
        // 왼손을 총열보다 더 아래로(m) — 받침 자리 그대로면 왼 주먹이 총몸과 겹친다(사용자 지적 2026-09-17).
        // 0.03 → 0.07(사용자 요청 2026-09-19): 왼손을 더 뻗은 만큼 총몸에 다시 붙어서 더 내린다.
        public static float RifleSupportDrop = 0.07f;
        // 총을 주먹 위로 띄우는 양(손 +Z = 총의 위, m) — 주먹이 총을 감싸는 게 아니라 총이 주먹 위에 얹히게.
        // 1인칭 소켓에만 건다(3인칭 손은 축이 달라 같은 값이 다른 곳으로 간다).
        public static float GunLiftInHand = 0.03f;
        // 왼손을 총에서 옆으로 벌리는 양(m) — 두 팔이 붙어 총과 겹쳐 보였다(사용자: "팔 사이 벌리면", "딱 총 면이랑 맞닿게").
        public static float GunHandSpread = 0.05f;
        // 총을 오른손에서 <b>총의 왼쪽</b>으로 미는 양(m) — 오른 주먹과 총 사이를 벌린다(사용자: "오른손과 총 사이를 벌리면
        // 완벽"). 총은 오른손 소켓의 자식이라 소켓을 손 안에서 옆으로 옮겨야 한다. 왼손은 총을 따라 같이 간다.
        public static float GunSideGap = 0.06f;
        // 손가락이 앞에서 안쪽으로 꺾이는 각도. 0 이면 손가락이 정면, 90 이면 정확히 안쪽(손목이 너무 꺾여 보인다).
        public static float GunGripInwardDegrees = 40f;

        // <b>돈보따리 자리(카메라 기준 m)와 두 손을 그 좌우로 벌리는 양.</b> 자루의 <b>가운데</b>가 이 자리에
        // 온다 — 안고 드는 물건은 손이 가운데를 받친다(HeldItemHandView.AnchorOf).
        //
        // 값이 한 번 바뀌었다(2026-09-20). 예전에는 자루의 <b>바닥</b>이 이 자리였고 몸집이 그 위로 섰는데,
        // 3인칭에서 자루가 가슴부터 턱까지 덮어(사용자 지적) 기준점을 가운데로 옮기고 크기도 0.40 → 0.30 으로
        // 줄였다. 그대로 두니 1인칭에서는 자루가 화면 아래로 빠져 매듭만 보였다 — 반 높이만큼 올린다.
        //
        // 벌림도 같이 줄인다. 0.30 은 폭 0.40 짜리 자루를 감싸는 값이었다 — 자루가 좁아진 지금은
        // 두 손이 자루에서 떨어져 허공을 잡는다. 반지름(0.15)보다 조금 넓게 둔다.
        // y: -0.34 → -0.19 → <b>-0.26</b>. 여기는 <b>두 손</b>이 서는 자리다 — 자루만 올리는 값은
        // MoneyBagLift 다(사용자 정정 2026-09-20: "돈보따리를 올리라는 거지 손을 올리라는 게 아니야").
        // 마지막 값은 통째로 내린 것이다(같은 날: "손바닥 절반만 보일 정도로") — 화면 아래 모서리가
        // 이 깊이(z 0.44)에서 눈 기준 -0.254 라, 손 가운데를 거기 두면 주먹이 반쯤 잘린다.
        public static Vector3 MoneyBagLocal = new Vector3(0f, -0.26f, 0.44f);
        // 자루를 손보다 얼마나 <b>위로</b> 올려 둘지(m). 손은 그대로 두고 자루만 올라간다 —
        // 두 손이 자루의 아래쪽을 받쳐 든 그림이 된다.
        public static float MoneyBagLift = 0.10f;
        public static float MoneyBagHandSpread = 0.20f;
        // 손을 자루보다 조금 뒤(몸 쪽)로 — 손이 자루 앞면을 가리면 「앞면을 보인다」가 무너진다.
        public static float MoneyBagHandBack = 0.05f;

        // 왼팔은 한 손 도구를 들었을 때 화면 밖으로 내린다 — 팔 길이 배수로 어깨 아래·살짝 뒤.
        private const float LeftArmDropLength = 0.95f;
        private const float LeftArmDropBack = 0.10f;

        // 팔꿈치가 향할 쪽(한 손 도구, 카메라 기준, 팔 길이 배수) — <b>오른쪽</b>, 살짝 아래·뒤. 총은 HeldItemHandView 가 정한다.
        //
        // 아래로 보내면 아래팔이 가파르게 서서(실측 52도) 손목을 크게 꺾어야 도구가 선다. 오른쪽으로 보내면
        // 아래팔이 낮게 앞을 향해 들어와(약 30도) 주먹을 앞에 든 자세가 된다. 팔꿈치는 화면 오른쪽 아래 모서리
        // 바로 밖이다(실측 viewport (0.81, -0.10)).
        private static readonly Vector3 RightElbowHint = new Vector3(0.90f, -0.30f, -0.30f);

        // <b>휘두름 키프레임</b> — 3인칭 공격 클립(Punch)의 궤적을 손 자리 오프셋(카메라 기준 m)과
        // 카메라 축 회전(도)으로 옮긴 것. 0 = 시작, 1 = 끝.
        //   들기: 도구 윗끝을 <b>오른쪽으로</b> 눕혀 45도 높이로 들고 손을 오른쪽 위로 조금 올린다
        //   치기: 왼쪽 아래로 쓸어 넘기며 앞으로 기울이고 손을 앞·왼쪽·아래로 뻗는다 — 가장 빠른 구간
        //   마무리: 넘긴 자리에서 잠깐 멈췄다가 제자리로
        // 세 각도: 기울기(카메라 오른쪽 축, + 가 앞으로 넘어감) · 돌림(카메라 위 축, - 가 왼쪽) ·
        // 눕힘(카메라 앞 축, <b>+ 가 윗끝을 오른쪽으로</b> — 필름으로 확인, 처음엔 반대로 넣어 왼쪽으로 들었다).
        //
        // <b>뒤로 젖히면 안 된다.</b> 처음엔 45도를 카메라 쪽으로 젖혔는데 원근 때문에 화면에서는 거의
        // 수직(80도)으로 보였다(사용자 지적 2026-09-17). 화면에서 45도로 읽히려면 옆으로 눕혀야 한다 —
        // 타자가 방망이를 어깨 뒤로 넘기듯.
        private readonly struct SwingKey
        {
            public readonly float Time;
            public readonly float Pitch;
            public readonly float Yaw;
            public readonly float Roll;
            public readonly Vector3 Offset;

            public SwingKey(float time, float pitch, float yaw, float roll, Vector3 offset)
            {
                Time = time;
                Pitch = pitch;
                Yaw = yaw;
                Roll = roll;
                Offset = offset;
            }
        }

        // <b>손이 크게, 그리고 닿는 자리로 움직여야 한다.</b>
        //
        // 화면 위치로 말하면: 주먹이 화면 오른쪽 위(세로 0.4)까지 올라가며 무기 전체가 들리고, 그다음 주먹이
        // 화면 왼쪽 아래 끝까지 내려오며 무기가 앞으로 넘어간다. 들기는 느리게(0~0.35), 치기는 빠르게(0.35~0.5),
        // 내려친 자리에서 잠깐 머물다(~0.75) 제자리로. 앞 판은 각도만 주고 손을 몇 cm 만 옮겨 「손잡이만 까딱」으로
        // 읽혔고, 그다음 판은 손 목표가 팔 길이 밖이라 IK 가 팔을 펴는 데서 멈췄다.
        // 어깨(카메라 기준 (0.09, -0.215, 0.21))에서 팔 길이 0.257 안에 드는 자리로 잡았다(실측 2026-09-17).
        private static readonly SwingKey[] SwingKeys =
        {
            new SwingKey(0.00f, 0f, 0f, 0f, Vector3.zero),
            new SwingKey(0.35f, -30f, 10f, 40f, new Vector3(0.08f, 0.12f, -0.08f)),
            new SwingKey(0.50f, 60f, -25f, -30f, new Vector3(-0.18f, -0.09f, 0.04f)),
            new SwingKey(0.75f, 55f, -25f, -30f, new Vector3(-0.18f, -0.10f, 0.04f)),
            new SwingKey(1.00f, 0f, 0f, 0f, Vector3.zero),
        };

        // 회복 시간이 클립보다 길면(방망이 1.2초, 클립 0.77초) 남는 시간은 3인칭도 idle 이다 — 같은 규칙.
        private const float SwingMaxSeconds = 0.8f;
        private const float SwingMinSeconds = 0.25f;

        // <b>쏘면 뒤로 밀린다</b>(1인칭에만). 총구를 크게 젖히지는 않는다 — 총이 들리면 조준선이 어긋나 보인다.
        //
        // 5→10→<b>15cm</b> 뒤로, 1.5→3→<b>5cm</b> 위로 키워 왔다(사용자 실기 값 2026-09-19).
        // 돌아오는 시간도 늘려 밀린 것이 눈에 남게 했다 — 너무 빨리 제자리면 쏜 티가 안 난다.
        // 손 목표에 얹는 값이라 두 손이 같이 밀리고 총도 같이 밀린다.
        public static float RecoilBackMeters = 0.15f;
        public static float RecoilUpMeters = 0.05f;
        public static float RecoilRecoverSeconds = 0.22f;

        // 젖히는 각도 — 총구가 들리는 만큼이다(사용자 요청 2026-09-18 "총구도 팔에 맞게 젖히게").
        // 총과 두 손이 <b>같은 각도로</b> 돌아 팔이 총을 따라간다. 너무 키우면 총이 하늘을 보고 조준선이 없어진다.
        //
        // 9 → 15 → 25 로 올렸다가 <b>3 으로 내렸다</b>(사용자 실기 값 2026-09-19). 25도는 화면에서 총이
        // 하늘을 봤다. 대신 밀림(뒤 15cm·위 5cm)이 반동을 맡고 각도는 거드는 정도만 한다.
        // 실기에서 잰 값은 설정 각도보다 한 도쯤 작다 — 손을 IK 로 다시 풀면서 조금 깎인다.
        public static float RecoilPitchDegrees = 3f;

        // 원본 렌더러와 그 짝으로 세운 팔 렌더러. 원본이 꺼지면 팔도 꺼져야 해서 짝을 들고 있는다.
        private readonly struct Pair
        {
            public readonly SkinnedMeshRenderer Source;
            public readonly SkinnedMeshRenderer Arms;

            public Pair(SkinnedMeshRenderer source, SkinnedMeshRenderer arms)
            {
                Source = source;
                Arms = arms;
            }
        }

        // 진짜 뼈 ↔ 1인칭용 복제 뼈, 그리고 복제가 매 프레임 되돌아갈 <b>기준 자세</b>(로컬 위치·회전).
        //
        // 위치까지 들고 있는 이유: 빈손 갈래가 진짜 골격을 통째로 베끼면서 로컬 위치도 건드리므로,
        // 든 손으로 돌아올 때 되돌릴 값이 있어야 한다(-455).
        private readonly struct BoneLink
        {
            public readonly Transform Real;
            public readonly Transform Copy;
            public readonly Vector3 RestPosition;
            public readonly Quaternion RestRotation;

            public BoneLink(Transform real, Transform copy, Vector3 restPosition, Quaternion restRotation)
            {
                Real = real;
                Copy = copy;
                RestPosition = restPosition;
                RestRotation = restRotation;
            }
        }

        private readonly List<Pair> _pairs = new List<Pair>();
        private readonly List<BoneLink> _bones = new List<BoneLink>();
        // 팔 여섯 뼈(양쪽 위팔·아래팔·손) — 매 프레임 기준 자세로 되돌린 뒤 IK 로 놓는다.
        private readonly List<BoneLink> _armBones = new List<BoneLink>();
        // 손가락 — 진짜 손의 굽힘을 매 프레임 빌린다.
        private readonly List<BoneLink> _fingerBones = new List<BoneLink>();
        private readonly Dictionary<Transform, Transform> _boneMap = new Dictionary<Transform, Transform>();

        private Transform _rigRoot;
        private Camera _eye;
        private Transform _fpRightUpperArm;
        private Transform _fpRightLowerArm;
        private Transform _fpRightHand;
        private Transform _fpLeftUpperArm;
        private Transform _fpLeftLowerArm;
        private Transform _fpLeftHand;

        // <b>이동의 상태.</b> 이 프레임에 몇 미터 갔는지(걷기 표를 거리로 읽는 데 쓴다)와, 지금 걷고 있는가
        // (표에 적을 때만 본다). 둘 다 프레임 수가 아니라 거리를 기준으로 삼는다 — 프레임률이 바뀌어도
        // 걸음이 같아야 해서다.
        private float _swingAmount;
        private float _frameDistance;
        private Vector3 _lastPosition;
        private bool _hasLastPosition;

        // <b>걷기 한 바퀴를 받아 적었다가 달릴 때 그것을 빠르게 되감는다</b>(사용자 요청 2026-09-18:
        // "달리기 클립 쓰지 말고 걷기 클립을 빠르게 감으면 안 되나").
        //
        // 애니메이터는 3인칭과 <b>같은 것 하나</b>다. 거기서 달리기를 빼면 남의 화면에서도 안 달린다. 그래서
        // 클립을 바꾸는 대신, 걸을 때 지나가는 자세를 한 바퀴만큼 표에 적어 둔다. 달릴 때는 그 표를
        // <b>지나온 거리</b>로 읽는다 — 빨리 달리면 표를 빨리 넘기므로 걷기 동작이 그대로 빨라진다.
        //
        // 표의 칸은 걷기 클립의 제 위상으로 나눈다(애니메이터의 normalizedTime). 우리 마음대로 나누면
        // 같은 칸에 걸음의 다른 지점이 섞여 들어가 표가 뭉개진다. 한 바퀴가 몇 미터인지도 같이 재 둔다 —
        // 그 값이 있어야 거리로 위상을 돌릴 수 있다.
        private const int WalkSamples = 32;
        private Quaternion[] _walkCycle;
        private bool[] _walkFilled;
        private int _walkFilledCount;
        private float _walkMetersPerCycle = 1.8f;
        private float _lastWalkPhase = -1f;
        private float _replayPhase;

        // 3인칭 애니메이터와, 그것이 물고 있는 「달리기 섞임」 값의 이름. 이동 컨트롤러가 걷기 0 · 달리기 1 로
        // 써 넣고 블렌드 트리가 그 값으로 두 클립을 섞는다 — 우리는 읽기만 한다.
        private static readonly int RunBlendId = Animator.StringToHash("State");
        private static readonly int ForwardId = Animator.StringToHash("Vert");
        private static readonly int SideId = Animator.StringToHash("Hor");
        private Animator _realAnimator;

        // 이 값보다 달리기가 덜 섞였을 때만 표에 적는다 — 달리기가 섞인 자세를 적으면 되감아도 소용이 없다.
        public static float WalkRecordMaxBlend = 0.25f;

        // 접지 — 빈손 팔을 공중에서 감추는 판정. CharacterController 는 플레이어 루트에 있다.
        private CharacterController _controller;
        private bool _controllerResolved;
        private float _airborneFor;
        private bool _jumpLatched;   // 스스로 뛰어올랐다 — 착지까지 유지(위 JumpRiseSpeed 주석)

        private IInteractionStateQuery _state;
        private NetworkObject _networkObject;
        private bool _resolved;
        private bool _built;

        private byte _lastAttackSequence;
        private bool _hasAttackSequence;
        private float _recoil;
        private float _swingStartedAt = -100f;
        private float _swingSeconds = 1f;

        public static FirstPersonArmsView GetOrAttach(GameObject avatar)
        {
            FirstPersonArmsView view = avatar.GetComponent<FirstPersonArmsView>();
            return view != null ? view : avatar.AddComponent<FirstPersonArmsView>();
        }

        // 이 아바타에서 1인칭 팔이 서 있는가. 손에 든 것 표시(HeldItemHandView)가 「도구를 숨길지」를
        // 이 값으로 가른다 — 팔이 보이는데 도구만 숨으면 빈손으로 휘두르는 그림이 된다.
        public static bool IsShowingOn(GameObject avatar)
        {
            FirstPersonArmsView view = avatar != null ? avatar.GetComponent<FirstPersonArmsView>() : null;
            return view != null && view._built;
        }

        // 1인칭 오른손 뼈 — 도구를 여기에 달아야 <b>화면에 놓인 팔</b>과 같이 움직인다.
        //
        // 진짜 손에 달아 두면 내 화면에서만 도구가 골반에 남는다. 남의 화면은 그대로 진짜 손이다
        // (1인칭 팔은 내 피어에만 있으므로 각자 제 것을 본다).
        public static bool TryGetSocketParent(GameObject avatar, out Transform hand)
        {
            FirstPersonArmsView view = avatar != null ? avatar.GetComponent<FirstPersonArmsView>() : null;
            hand = view != null && view._built ? view._fpRightHand : null;
            return hand != null;
        }

        // 1인칭 팔이 매달린 <b>눈</b>(없으면 null). 손에 든 것의 「위·앞」 기준이 세계가 아니라 이 눈이라서
        // HeldItemHandView 가 읽는다 — 리그가 카메라 자식이므로 그 손의 틀은 눈의 틀이다.
        public static Transform TryGetEye(GameObject avatar)
        {
            FirstPersonArmsView view = avatar != null ? avatar.GetComponent<FirstPersonArmsView>() : null;
            return view != null && view._built && view._eye != null ? view._eye.transform : null;
        }

        // LateUpdate 인 이유는 HeldItemHandView 와 같다 — 아바타 모델이 늦게 붙을 수 있어서, 설 때까지
        // 매 프레임 다시 본다. 한 번 서고 나면 자세를 놓고 원본의 켜짐 상태를 따라가는 것뿐이다.
        private void LateUpdate()
        {
            if (!_resolved)
            {
                _networkObject = GetComponent<NetworkObject>();
                _resolved = true;
            }
            if (_state == null)
            {
                _state = GetComponent<IInteractionStateQuery>();
            }
            if (_networkObject == null || !_networkObject.HasInputAuthority)
            {
                // 남의 아바타 — 할 일이 없다. 다시 물어볼 일도 없다.
                enabled = false;
                return;
            }
            if (!_built)
            {
                TryBuild();
                if (!_built)
                {
                    return;   // 아직 못 섰다 — 다음 프레임에 다시 본다
                }
                // <b>선 그 프레임에 바로 자세를 놓는다.</b> 예전에는 여기서 돌아갔는데, 그러면 갓 만든
                // 팔이 <b>바인드 자세</b>(양팔을 옆으로 벌린 T 자세) 그대로 한 프레임 그려진다 —
                // 화면 앞을 팔이 가로지르고 사라지므로 "스폰할 때 잔상"으로 보였다
                // (사용자 지적 2026-09-19). 렌더러도 꺼진 채로 태어나 MirrorSourceState 가 이 프레임
                // 끝에서 켠다 — 자세가 놓인 뒤에만 보이게 하는 두 겹의 잠금이다.
            }
            WatchTeleport();
            TrackAttack();
            TrackMotion();
            Pose();
            MirrorSourceState();
        }

        // <b>순간이동하면 그 뒤 0.3초는 안 그린다.</b>
        //
        // 실기에서 이름을 받아 적어 확정했다(2026-09-20): 경기 입장 두 번째 프레임에 화면 세 지점
        // (오른쪽·왼쪽아래·한가운데) 모두를 <b>FirstPersonArms_Outwear·Costumes·Body</b> 가 덮고 있었고,
        // 카메라가 그 경계 <b>안에</b> 있었다(거리 -0.29m). 크기는 0.54~0.58m 로 <b>정상</b>이었다 —
        // 늘어난 것이 아니라 <b>자세가 아직 안 잡힌 팔이 눈 자리에 서 있었던 것</b>이다.
        //
        // 빈손 팔은 진짜 몸의 뼈 각도를 그대로 베낀다(PoseFollowingBody). 아바타가 대기방에서 경기 맵으로
        // 옮겨 앉는 그 프레임에는 몸이 아직 바인드 자세(팔을 옆으로 벌린 T 자세)라, 어깨가 눈에 있는 사본이
        // 그 각도를 베끼면 소매가 화면을 가로지른다. 대기방에서는 이 옮김이 없어서 안 났다
        // (사용자 관찰: "축구장 입장할 땐 안 뜨는데").
        //
        // 한 프레임에 이만큼 움직이는 것은 걷기가 아니다 — 스폰·순간이동·좌석 이동이다.
        // <b>한 프레임에 이보다 멀리 뛰면 텔레포트로 본다</b>(그러면 골격이 자리잡을 때까지 안 그린다).
        //
        // 1.5m 였는데 <b>바나나를 밟으면 팔과 손에 든 것이 0.3초 사라졌다</b>(사용자 지적 2026-09-20).
        // 클라이언트에서 넉백은 예측이 안 되는 값이라(Host 전용) 정정이 한 프레임에 몇 미터씩 들어오고,
        // 그 도약이 매번 이 문턱을 넘었다. 호스트는 프레임당 0.69m(41.5m/s ÷ 60)라 안 걸려서 한쪽에서만
        // 났다.
        //
        // 넉백 전체 이동이 6.35m 이므로 그보다 위에 둔다. 진짜 텔레포트(낙하 복귀)는 킬 바닥 아래에서
        // 마지막 안전 지점까지라 이보다 훨씬 멀다. 카메라 완충이 텔레포트를 가르는 값
        // (PlayerLookController.SnapMeters)과 같은 숫자로 맞춰 둔다 — 같은 것을 재는 두 자리다.
        private const float TeleportMeters = 10f;

        private Vector3 _lastRootPosition;
        private bool _hasLastRootPosition;

        private void WatchTeleport()
        {
            Vector3 now = transform.position;
            if (_hasLastRootPosition
                && (now - _lastRootPosition).sqrMagnitude > TeleportMeters * TeleportMeters)
            {
                Settle();
            }
            _lastRootPosition = now;
            _hasLastRootPosition = true;
        }

        private void TryBuild()
        {
            SkinnedMeshRenderer[] sources = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (sources.Length == 0)
            {
                // 아바타 모델이 아직 안 붙었다 — 다음 프레임에 다시 본다.
                return;
            }
            if (!TryBuildRig(sources))
            {
                // 휴머노이드 뼈가 아직 안 잡혔다 — 다음 프레임에 다시 본다.
                return;
            }
            for (int i = 0; i < sources.Length; i++)
            {
                SkinnedMeshRenderer source = sources[i];
                if (source == null || source.sharedMesh == null || IsOurs(source))
                {
                    continue;
                }
                Mesh arms = Resources.Load<Mesh>(ResourceFolder + source.sharedMesh.name);
                if (arms == null)
                {
                    // 팔이 안 걸리는 파츠(모자·신발…)는 구운 메시가 없다. 정상이다.
                    continue;
                }
                SkinnedMeshRenderer copy = Create(source, arms);
                if (copy == null)
                {
                    continue;   // 뼈가 안 맞는 파츠 — Create 가 경고를 남기고 접었다
                }
                _pairs.Add(new Pair(source, copy));
            }
            // 짝이 하나도 없으면 아직 세운 게 아니다 — 다음 프레임에 다시 본다. 구운 메시가 통째로
            // 없는 프로젝트에서는 매 프레임 Resources 를 두드리게 되므로 한 번만 경고하고 접는다.
            if (_pairs.Count > 0)
            {
                _built = true;
                // 갓 세운 골격은 아직 자리를 잡는 중이다 — 그동안은 안 그린다(SettleSeconds).
                Settle();
                return;
            }
            Debug.LogWarning("[FirstPersonArmsView] 구운 1인칭 팔 메시를 못 찾았다 — "
                             + "GetOut/Interaction/1인칭 팔 메시 굽기 로 Resources/FirstPersonArms 에 구워야 한다");
            enabled = false;
        }

        private SkinnedMeshRenderer Create(SkinnedMeshRenderer source, Mesh arms)
        {
            GameObject holder = new GameObject("FirstPersonArms_" + source.name);
            Transform holderTransform = holder.transform;
            // 원본 렌더러와 같은 자리에 둔다. 뼈가 모양을 정하므로 이 변환이 결과를 바꾸지는 않지만,
            // 경계 계산과 하이어라키를 원본과 같은 자리에 두는 편이 나중에 읽기 쉽다.
            holderTransform.SetParent(source.transform.parent, false);
            holderTransform.localPosition = source.transform.localPosition;
            holderTransform.localRotation = source.transform.localRotation;
            holderTransform.localScale = source.transform.localScale;

            SkinnedMeshRenderer renderer = holder.AddComponent<SkinnedMeshRenderer>();
            renderer.sharedMesh = arms;
            // <b>뼈를 순서 그대로 꽂되, 복제본으로 바꿔 끼운다.</b> 구운 메시가 원본의 bones 순서·
            // bindposes 를 지키고 있어서 배열 자리는 그대로 두면 된다.
            Transform[] bones = source.bones;
            Transform[] remapped = new Transform[bones.Length];
            int unmapped = 0;
            for (int i = 0; i < bones.Length; i++)
            {
                if (bones[i] != null && _boneMap.TryGetValue(bones[i], out Transform mapped))
                {
                    remapped[i] = mapped;
                    continue;
                }
                // ★ <b>사본에 없는 뼈가 하나라도 있으면 그 파츠는 안 그린다.</b>
                //
                // 진짜 뼈를 그대로 꽂으면 그 정점만 <b>진짜 몸</b>에 남고 나머지는 카메라 밑 사본을 따라가,
                // 메시가 둘 사이로 늘어난다. 소매 한 벌이 안 보이는 것이 시야가 막히는 것보다 낫다.
                //
                // <b>실제로 걸린 적은 없다</b>(2026-09-20 확인) — 스폰에서 화면을 덮던 것은 이 경우가 아니라
                // 자세가 잡히기 전의 정상 팔이었다. 기전이 실재하므로 문만 남겨 둔다.
                unmapped++;
                remapped[i] = bones[i];
            }
            if (unmapped > 0)
            {
                Debug.LogWarning("[FirstPersonArmsView] '" + source.name + "' 의 뼈 " + unmapped
                    + "개가 골격 사본에 없다 — 이 파츠의 1인칭 메시는 그리지 않는다(늘어난 메시가 화면을 덮는 것을 막는다)");
                Destroy(holder);
                return null;
            }
            renderer.bones = remapped;
            renderer.rootBone = source.rootBone != null && _boneMap.TryGetValue(source.rootBone, out Transform rootCopy)
                ? rootCopy
                : source.rootBone;
            renderer.sharedMaterials = source.sharedMaterials;
            renderer.quality = source.quality;
            // 경계를 손으로 안 잡는다 — 팔만 남은 메시의 경계는 원본과 달라서, 시야 밖 판정이 틀리면
            // 고개를 돌릴 때 팔이 통째로 사라진다. 매 프레임 다시 재게 둔다.
            renderer.updateWhenOffscreen = true;
            // 그림자는 원본(ShadowsOnly)이 이미 진다. 여기서 또 지면 같은 팔이 두 겹으로 그림자를 만든다.
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = source.receiveShadows;
            // <b>꺼진 채로 태어난다.</b> 자세를 아직 안 놓았으므로 지금 그리면 바인드 자세(T 자세)가
            // 화면에 든다. 이 프레임 끝의 MirrorSourceState 가 자세를 놓은 뒤에 켠다.
            renderer.enabled = false;
            return renderer;
        }

        // <b>골격을 통째로 복제한다 — 팔만이 아니라.</b>
        //
        // 팔 사슬만 복제했더니 재킷 소매가 갈라졌다. 소매 정점은 어깨·가슴 뼈에도 크게 물려 있는데,
        // 그 뼈들이 저 멀리 진짜 몸에 남아 있으면 메시가 두 곳으로 찢긴다. 가중치를 팔로 몰아 정규화해
        // 봤지만 이번엔 소매가 지지대를 잃고 무너졌다(실측 2026-09-16). 몸 전체를 복제하면 모든 뼈의
        // 상대 관계가 원본과 같아 변형이 온전하다. 그려지는 것은 구운 팔 메시뿐이라 몸이 보이지도 않는다.
        //
        // <b>자세는 바인드 자세에서 시작한다.</b> 세우는 순간 진짜 뼈가 어떤 자세인지는 운이다(점프 중일
        // 수도 있다). 바인드 자세는 메시가 구워진 그 자세라 언제 세워도 같고, 소매도 가장 얌전하다.
        // 뼈의 바인드 로컬 변환은 bindposes 에서 되짚는다: 뼈 i 의 부모 기준 변환 = bindposes[부모] × bindposes[i]⁻¹.
        // <b>크기로 거르던 문은 걷어냈다</b>(2026-09-20). "화면을 덮는 것 = 늘어난 메시"라는 짐작으로
        // 두었는데, 실기에서 이름을 받아 보니 범인은 <b>정상 크기(0.54m) 팔이 자세를 잡기 전에 눈 자리에
        // 서 있던 것</b>이었다. 그 문은 진짜 깨짐으로 걸린 적이 한 번도 없고, 정상 자세(0.86m)를 한 번
        // 잘라먹기만 했다. 그 구간은 <b>세운 직후 안 그리는 창</b>(SettleSeconds·SettleFrames)이 막는다.

        // 세운 것을 전부 걷고 다음 프레임에 다시 세운다. 옷이 갈렸을 때 쓴다(MirrorSourceState 주석).
        //
        // 사본 렌더러와 골격 사본을 지우고 표까지 비운다 — 반만 지우면 다음 빌드가 옛 뼈를 물려받는다.
        private void RebuildRig()
        {
            for (int i = 0; i < _pairs.Count; i++)
            {
                if (_pairs[i].Arms != null)
                {
                    Destroy(_pairs[i].Arms.gameObject);
                }
            }
            _pairs.Clear();
            if (_rigRoot != null)
            {
                Destroy(_rigRoot.gameObject);
                _rigRoot = null;
            }
            _bones.Clear();
            _armBones.Clear();
            _fingerBones.Clear();
            _boneMap.Clear();
            _fpRightUpperArm = null;
            _fpRightLowerArm = null;
            _fpRightHand = null;
            _fpLeftUpperArm = null;
            _fpLeftLowerArm = null;
            _fpLeftHand = null;
            _walkCycle = null;
            _walkFilled = null;
            _walkFilledCount = 0;
            _built = false;
            // 다시 세우는 동안에도 창을 연다 — 새 골격이 자리잡기 전에 그리면 같은 그림이 난다.
            Settle();
        }

        private bool TryBuildRig(SkinnedMeshRenderer[] sources)
        {
            Animator animator = GetComponentInChildren<Animator>(true);
            Camera eye = GetComponentInChildren<Camera>(true);
            if (animator == null || !animator.isHuman || eye == null)
            {
                return false;
            }
            _realAnimator = animator;
            Transform hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            if (hips == null)
            {
                return false;
            }
            Transform skeleton = hips;
            while (skeleton.parent != null && skeleton.parent != animator.transform)
            {
                skeleton = skeleton.parent;
            }

            Dictionary<Transform, Matrix4x4> bind = CollectBindposes(sources);

            _rigRoot = new GameObject("FirstPersonArmRig").transform;
            _rigRoot.SetParent(eye.transform, false);
            _rigRoot.localPosition = RigLocalPosition;
            _rigRoot.localRotation = Quaternion.Euler(RigLocalEuler);
            CopyChain(skeleton, _rigRoot, true, bind);

            _eye = eye;
            _fpRightUpperArm = CopyOf(animator, HumanBodyBones.RightUpperArm);
            _fpRightLowerArm = CopyOf(animator, HumanBodyBones.RightLowerArm);
            _fpRightHand = CopyOf(animator, HumanBodyBones.RightHand);
            _fpLeftUpperArm = CopyOf(animator, HumanBodyBones.LeftUpperArm);
            _fpLeftLowerArm = CopyOf(animator, HumanBodyBones.LeftLowerArm);
            _fpLeftHand = CopyOf(animator, HumanBodyBones.LeftHand);
            if (_fpRightUpperArm == null || _fpRightLowerArm == null || _fpRightHand == null
                || _fpLeftUpperArm == null || _fpLeftLowerArm == null || _fpLeftHand == null)
            {
                Destroy(_rigRoot.gameObject);
                _rigRoot = null;
                _bones.Clear();
                _boneMap.Clear();
                return false;
            }
            SortBones(animator);
            // 걷기 표는 뼈 차례가 정해진 뒤에 자리를 잡는다 — 자리 번호가 곧 뼈 번호다.
            _walkCycle = new Quaternion[WalkSamples * _bones.Count];
            _walkFilled = new bool[WalkSamples];
            _walkFilledCount = 0;
            _lastWalkPhase = -1f;
            return true;
        }

        private Transform CopyOf(Animator animator, HumanBodyBones bone)
        {
            Transform real = animator.GetBoneTransform(bone);
            return real != null && _boneMap.TryGetValue(real, out Transform copy) ? copy : null;
        }

        // 뼈마다 바인드 행렬을 모은다. 파츠들이 같은 골격을 쓰므로 어느 렌더러에서 왔든 같은 값이고,
        // 뼈가 가장 많은 렌더러(Body)가 대부분을 준다 — 나머지는 빠진 뼈를 채울 뿐이다.
        private static Dictionary<Transform, Matrix4x4> CollectBindposes(SkinnedMeshRenderer[] sources)
        {
            Dictionary<Transform, Matrix4x4> bind = new Dictionary<Transform, Matrix4x4>();
            for (int s = 0; s < sources.Length; s++)
            {
                SkinnedMeshRenderer source = sources[s];
                if (source == null || source.sharedMesh == null)
                {
                    continue;
                }
                Transform[] bones = source.bones;
                Matrix4x4[] poses = source.sharedMesh.bindposes;
                int count = Mathf.Min(bones.Length, poses.Length);
                for (int i = 0; i < count; i++)
                {
                    if (bones[i] != null && !bind.ContainsKey(bones[i]))
                    {
                        bind[bones[i]] = poses[i];
                    }
                }
            }
            return bind;
        }

        private void CopyChain(Transform real, Transform parent, bool isChainRoot, Dictionary<Transform, Matrix4x4> bind)
        {
            Transform copy = new GameObject("FP_" + real.name).transform;
            copy.SetParent(parent, false);
            Vector3 position = real.localPosition;
            Quaternion rotation = real.localRotation;
            Vector3 scale = real.localScale;
            if (real.parent != null && bind.TryGetValue(real, out Matrix4x4 own) && bind.TryGetValue(real.parent, out Matrix4x4 parentBind))
            {
                Matrix4x4 local = parentBind * own.inverse;
                position = local.GetColumn(3);
                rotation = local.rotation;
                scale = local.lossyScale;
            }
            // 사슬의 뿌리는 리그가 자리를 정한다 — 진짜 골격의 위치를 따라가면 다시 몸에 붙는다.
            copy.localPosition = isChainRoot ? Vector3.zero : position;
            copy.localRotation = rotation;
            copy.localScale = scale;
            _boneMap[real] = copy;
            _bones.Add(new BoneLink(real, copy, copy.localPosition, rotation));
            for (int i = 0; i < real.childCount; i++)
            {
                CopyChain(real.GetChild(i), copy, false, bind);
            }
        }

        // 팔 뼈와 손가락 뼈를 가른다. 손가락은 손 뼈의 후손 전부다(이 리그는 손가락 뼈가 있다).
        private void SortBones(Animator animator)
        {
            Transform rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            Transform leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            HashSet<Transform> arms = new HashSet<Transform>
            {
                animator.GetBoneTransform(HumanBodyBones.RightUpperArm),
                animator.GetBoneTransform(HumanBodyBones.RightLowerArm),
                rightHand,
                animator.GetBoneTransform(HumanBodyBones.LeftUpperArm),
                animator.GetBoneTransform(HumanBodyBones.LeftLowerArm),
                leftHand,
            };
            _armBones.Clear();
            _fingerBones.Clear();
            for (int i = 0; i < _bones.Count; i++)
            {
                BoneLink link = _bones[i];
                if (arms.Contains(link.Real))
                {
                    _armBones.Add(link);
                }
                else if (link.Real.IsChildOf(rightHand) || link.Real.IsChildOf(leftHand))
                {
                    _fingerBones.Add(link);
                }
            }
        }

        // <b>자세를 놓는다 — 매 프레임 같은 값에서 다시.</b>
        //
        // IK 는 「지금 각도에서 목표까지」를 푸는 증분 계산이라 시작 자세가 매번 같아야 결과도 같다.
        // 그래서 팔 여섯 뼈를 기준 자세로 되돌린 뒤 놓는다. 카메라가 어디를 보든 목표가 카메라 기준이라
        // 화면에서는 늘 같은 자리다.
        private void Pose()
        {
            // 그리는 종류는 장부의 종류와 다를 수 있다 — 탑승 중의 돈보따리는 손에서 내린다
            // (HeldItemHandView.DisplayKindOf). 두 뷰가 같은 답을 봐야 손과 팔이 어긋나지 않는다.
            HeldItemKind kind = HeldItemHandView.DisplayKindOf(_state);
            if (kind == HeldItemKind.None && FollowBodyWhenEmpty)
            {
                PoseFollowingBody();
                return;
            }
            // <b>든 손 — 기준 자세로 통째로 되돌린 뒤 IK 로 놓는다.</b> 팔 여섯 뼈만 되돌리면 안 된다:
            // 빈손 갈래가 척추·목까지 진짜 자세로 돌려놓고 지나가므로, 손에 무언가를 드는 순간
            // 그 자세가 굳은 채 팔만 IK 로 놓여 어깨가 엉뚱한 곳에서 나온다.
            for (int i = 0; i < _bones.Count; i++)
            {
                BoneLink link = _bones[i];
                if (link.Copy == null)
                {
                    continue;
                }
                link.Copy.localPosition = link.RestPosition;
                link.Copy.localRotation = link.RestRotation;
            }
            for (int i = 0; i < _fingerBones.Count; i++)
            {
                BoneLink link = _fingerBones[i];
                if (link.Real != null)
                {
                    link.Copy.localRotation = link.Real.localRotation;
                }
            }
            PlaceRig();
            if (kind == HeldItemKind.None)
            {
                if (ShowEmptyHands)
                {
                    PoseEmptyHands();
                }
                return;
            }
            bool twoHanded = HeldItemHandView.IsTwoHanded(kind);
            if (_bones.Count > 0 && _bones[0].Copy != null)
            {
                // 골격 뿌리(사슬 뿌리)는 리그 밑 원점이 기본 — 두 손 물건(총·돈보따리)일 때만 앞으로.
                _bones[0].Copy.localPosition = twoHanded ? new Vector3(0f, 0f, GunRigForward) : Vector3.zero;
            }
            if (kind == HeldItemKind.MoneyBag)
            {
                PoseMoneyBag();
            }
            else if (twoHanded)
            {
                PoseTwoHanded(kind);
            }
            else
            {
                PoseOneHanded();
            }
        }

        // <b>빈손일 때는 3인칭 애니메이션을 통째로 따라간다</b>(사용자 결정 2026-09-17 밤).
        //
        // 09-17 낮에 버린 것은 <b>도구를 든 채</b> 따라가는 것이었다 — 걷기가 총을 내리고 점프가 만세를 시켰다.
        // 빈손에는 자리를 지켜야 할 도구가 없으므로 그 이유가 통째로 사라진다. 남는 것은 "내려다보면 내 팔이
        // 있다"는 그림이고, 그건 IK 로 고정된 자세로는 못 만든다.
        //
        // <b>자세만 빌리고 자리는 뷰모델 그대로다.</b> 처음에는 복제를 진짜 골격 위에 그대로 겹쳤는데,
        // 이 캐릭터는 머리가 커서 <b>팔이 카메라 뒤·아래</b>에 있다 — 실측(2026-09-17 밤) 손이 눈보다 0.9m
        // 아래, 뷰포트 z −0.30(카메라 뒤)이라 걸어도 화면에 한 픽셀도 안 들어왔다. 정직한 몸은 이 리그에서
        // 보이지 않는다. 그래서 어깨는 도구를 들 때와 같은 자리(RigLocalPosition)에 두고 <b>회전만</b> 진짜
        // 애니메이션에서 베낀다.
        //
        // <b>몸 기준으로 세운다 — 카메라 기준이 아니라.</b> 리그가 카메라 자식이라 그대로 두면 고개를 숙일 때
        // 몸 전체가 같이 기울어 팔이 화면에 붙어 다닌다. 위치·회전을 아바타의 방향(요만 있고 피치는 없다)으로
        // 매 프레임 다시 박으면, 고개를 숙이면 팔이 화면 위로 올라오고 들면 내려간다 — 몸에 달린 팔처럼.
        private void PoseFollowingBody()
        {
            if (_bones.Count == 0 || _eye == null || _rigRoot == null)
            {
                return;
            }
            Quaternion body = transform.rotation;
            _rigRoot.position = _eye.transform.position + body * (FollowRigLocal + LookDownOffset());
            _rigRoot.rotation = body;
            RecordWalkCycle();
            float run = RunWeight();
            bool replay = _walkFilledCount >= WalkSamples && run > 0.01f;
            if (replay)
            {
                AdvanceReplayPhase(run);
            }
            for (int i = 0; i < _bones.Count; i++)
            {
                BoneLink link = _bones[i];
                if (link.Real == null || link.Copy == null)
                {
                    continue;
                }
                // 사슬 뿌리는 리그가 자리를 정한다(세운 때와 같은 규칙) — 진짜 위치를 따라가면 몸으로 돌아간다.
                link.Copy.localPosition = i == 0 ? link.RestPosition : link.Real.localPosition;
                link.Copy.localRotation = replay
                    ? Quaternion.Slerp(link.Real.localRotation, SampleWalkCycle(i), run)
                    : link.Real.localRotation;
            }
            if (!replay)
            {
                SpreadArmsWhileRunning(body);
            }
        }

        // 고개를 숙인 만큼 리그를 몸 뒤로 물린다(LookDownRigOffset 주석).
        private Vector3 LookDownOffset()
        {
            if (_eye == null || LookDownFullDegrees <= LookDownStartDegrees)
            {
                return Vector3.zero;
            }
            float pitch = Mathf.DeltaAngle(0f, _eye.transform.eulerAngles.x);   // 아래를 보면 +
            float amount = Mathf.Clamp01((pitch - LookDownStartDegrees) / (LookDownFullDegrees - LookDownStartDegrees));
            return LookDownRigOffset * amount;
        }

        // <b>걷는 동안 한 바퀴를 받아 적는다.</b> 앞으로 곧게 걸을 때만 적는다 — 옆걸음·뒷걸음은 자세가 달라서
        // 같은 표에 섞으면 둘 다 아닌 것이 된다. 한 칸이라도 비어 있으면 되감기는 서지 않는다.
        private void RecordWalkCycle()
        {
            if (_realAnimator == null || _walkCycle == null || _walkFilledCount >= WalkSamples)
            {
                return;
            }
            if (!IsGrounded() || RunWeight() > WalkRecordMaxBlend || _swingAmount < 0.2f)
            {
                return;
            }
            if (_realAnimator.GetFloat(ForwardId) < 0.6f || Mathf.Abs(_realAnimator.GetFloat(SideId)) > 0.35f)
            {
                return;
            }
            float phase = Mathf.Repeat(_realAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime, 1f);
            // 한 바퀴가 몇 미터인지 — 위상이 얼마나 돌았는지와 그동안 간 거리로 잰다. 튀는 프레임은 버린다.
            if (_lastWalkPhase >= 0f)
            {
                float turned = Mathf.Repeat(phase - _lastWalkPhase, 1f);
                if (turned > 1e-4f && turned < 0.25f && _frameDistance > 1e-4f)
                {
                    float meters = Mathf.Clamp(_frameDistance / turned, 0.4f, 6f);
                    _walkMetersPerCycle = Mathf.Lerp(_walkMetersPerCycle, meters, 0.08f);
                }
            }
            _lastWalkPhase = phase;

            int slot = Mathf.Clamp((int)(phase * WalkSamples), 0, WalkSamples - 1);
            int at = slot * _bones.Count;
            for (int i = 0; i < _bones.Count; i++)
            {
                _walkCycle[at + i] = _bones[i].Real != null ? _bones[i].Real.localRotation : Quaternion.identity;
            }
            if (!_walkFilled[slot])
            {
                _walkFilled[slot] = true;
                _walkFilledCount++;
            }
        }

        // 되감기 위상 — 걸을 때는 진짜 클립에 붙여 두고(그래야 달리기로 넘어갈 때 안 튄다), 달리면 거리로 돈다.
        private void AdvanceReplayPhase(float run)
        {
            if (run < 0.5f && _realAnimator != null)
            {
                _replayPhase = Mathf.Repeat(_realAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime, 1f);
                return;
            }
            _replayPhase = Mathf.Repeat(_replayPhase + _frameDistance / Mathf.Max(0.4f, _walkMetersPerCycle), 1f);
        }

        // 표에서 이 뼈의 자세를 꺼낸다 — 칸과 칸 사이는 이어서 읽는다(칸이 32 개뿐이라 안 이으면 덜컥거린다).
        private Quaternion SampleWalkCycle(int bone)
        {
            float at = _replayPhase * WalkSamples;
            int a = (int)at % WalkSamples;
            int b = (a + 1) % WalkSamples;
            float t = at - Mathf.Floor(at);
            return Quaternion.Slerp(_walkCycle[a * _bones.Count + bone], _walkCycle[b * _bones.Count + bone], t);
        }

        // 달리기 클립이 모아 놓은 팔을 그만큼 다시 벌린다(RunArmSpreadDegrees 주석).
        //
        // 위팔만 돌린다 — 아래팔과 손은 그 밑에 달려 같이 따라오므로 팔의 <b>모양</b>은 그대로고
        // 어깨에서 벌어지는 각도만 바뀐다.
        private void SpreadArmsWhileRunning(Quaternion body)
        {
            float run = RunWeight();
            if (run <= 0.01f || RunArmSpreadDegrees <= 0.01f)
            {
                return;
            }
            Vector3 axis = body * Vector3.forward;
            float degrees = RunArmSpreadDegrees * run;
            if (_fpRightUpperArm != null)
            {
                _fpRightUpperArm.rotation = Quaternion.AngleAxis(degrees, axis) * _fpRightUpperArm.rotation;
            }
            if (_fpLeftUpperArm != null)
            {
                _fpLeftUpperArm.rotation = Quaternion.AngleAxis(-degrees, axis) * _fpLeftUpperArm.rotation;
            }
        }

        // 지금 달리기 클립이 얼마나 섞여 있는가(0 걷기 ~ 1 달리기). 이동 컨트롤러가 3인칭 애니메이터에
        // 써 넣는 값을 그대로 읽는다 — 우리가 속도로 다시 판정하면 그쪽의 감속·보간과 어긋난다.
        private float RunWeight()
        {
            if (_realAnimator == null)
            {
                return 0f;
            }
            return Mathf.Clamp01(_realAnimator.GetFloat(RunBlendId));
        }

        // <b>빈손 자세 — 양손을 화면 아래 좌우에 늘어뜨린다.</b> 도구를 들 때와 같은 IK 라 팔 크기·거리가 같고,
        // 손 각도는 따로 정하지 않는다 — 아래팔에서 이어지는 대로 두는 것이 빈손에 맞다(도구를 쥘 때만 손을 돌린다).
        // 걷기·점프의 움직임은 절차적 흔들림(PlaceRig)이 리그를 흔들어서 만든다.
        private void PoseEmptyHands()
        {
            Transform eye = _eye.transform;
            float armLength = Vector3.Distance(_fpRightUpperArm.position, _fpRightLowerArm.position)
                              + Vector3.Distance(_fpRightLowerArm.position, _fpRightHand.position);
            Vector3 mirrored = new Vector3(-EmptyHandLocal.x, EmptyHandLocal.y, EmptyHandLocal.z);
            Vector3 rightTarget = eye.TransformPoint(EmptyHandLocal);
            Vector3 leftTarget = eye.TransformPoint(mirrored);
            // 팔꿈치는 바깥·아래·뒤 — 팔이 화면 아래 양쪽 모서리에서 들어온다(두 손 물건과 같은 규칙).
            Vector3 rightHint = rightTarget + (eye.right * 0.9f - eye.up * 1.0f - eye.forward * 0.6f) * armLength;
            Vector3 leftHint = leftTarget + (-eye.right * 0.9f - eye.up * 1.0f - eye.forward * 0.6f) * armLength;
            PlaceArm(_fpRightUpperArm, _fpRightLowerArm, _fpRightHand, rightTarget, rightHint);
            PlaceArm(_fpLeftUpperArm, _fpLeftLowerArm, _fpLeftHand, leftTarget, leftHint);
        }

        // <b>도구를 들면 리그는 가만히 있는다</b>(사용자 결정 2026-09-18: "도구 들었을 시 애니메이션
        // 적용시키려던 거 다 취소").
        //
        // 09-17~18 에 두 가지를 넣었다가 둘 다 뺐다. 처음에는 3인칭 위팔 각도를 리그에 얹는 덧입히기였고
        // (점프에서 떨었다), 다음에는 걸음과 시선으로 직접 만든 바브·지연이었다. 흔들리는 것 자체가
        // 원하는 그림이 아니었다 — <b>든 도구는 화면에 못 박혀 있어야 한다.</b>
        //
        // 그래서 여기는 리그를 카메라 기준 제자리로 되돌리는 일만 한다. 빈손 갈래가 리그를 세계 좌표로
        // 박아 두고 지나가므로 그 되돌림은 여전히 필요하다.
        private void PlaceRig()
        {
            if (_rigRoot == null)
            {
                return;
            }
            // 통째 따라가기 갈래가 리그를 세계 좌표로 박아 두고 지나가므로, 여기서는 카메라 기준 자리로 되돌린다.
            _rigRoot.localPosition = RigLocalPosition;
            _rigRoot.localRotation = Quaternion.Euler(RigLocalEuler);
        }

        // <b>이동을 읽는다 — 이 프레임에 몇 미터 갔는가, 땅에 있는가.</b> 자세를 놓기 전에 돈다.
        //
        // 거리를 기준으로 삼는 이유는 걷기 표를 <b>발에 맞춰</b> 읽기 위해서다. 시간으로 읽으면 느리게
        // 걸을 때도 표가 제 속도로 넘어간다. 공중에서는 걸음의 세기를 0 으로 둔다 — 표에 적지 않는다.
        private void TrackMotion()
        {
            float dt = Mathf.Max(1e-5f, Time.deltaTime);
            Vector3 now = transform.position;
            if (!_hasLastPosition)
            {
                _lastPosition = now;
                _hasLastPosition = true;
            }
            Vector3 delta = now - _lastPosition;
            _lastPosition = now;
            float riseSpeed = dt > 0f ? delta.y / dt : 0f;
            delta.y = 0f;
            float distance = delta.magnitude;
            _frameDistance = distance;
            bool grounded = IsGrounded();
            _airborneFor = grounded ? 0f : _airborneFor + dt;
            // <b>스스로 뛰어오른 것만 점프로 센다.</b> 땅에서 떴다는 것만으로는 점프인지 밀려난
            // 것인지 못 가른다 — 바나나 넉백은 41.5m/s 로 미는 힘이라 캐릭터가 땅에서 뜨고, 그때
            // 빈손이면 팔이 사라졌다(사용자 지적 2026-09-20 "바나나 밟을 때 팔이 잠시 사라진다").
            // 애니의 IsJump 도 !AnimIsGrounded 라 같은 값이어서 대신 쓸 수 없다.
            //
            // 갈라내는 축은 <b>올라가는가</b>다. 넉백은 수평이고(KnockbackVelocity.y = 0) 턱에서
            // 걸어 내려오는 것도 내려가는 쪽이라, 올라가는 것은 점프와 발사뿐이다. 한 번 물면
            // 착지까지 문다 — 정점을 지나 내려오는 동안에도 점프 클립은 계속 팔을 올리고 있다.
            if (grounded)
            {
                _jumpLatched = false;
            }
            else if (riseSpeed > JumpRiseSpeed)
            {
                _jumpLatched = true;
            }

            float want = grounded ? Mathf.Clamp01(distance / dt / Mathf.Max(0.01f, FullSwingSpeed)) : 0f;
            float settle = 1f - Mathf.Exp(-dt / Mathf.Max(0.01f, SwingSettleSeconds));
            _swingAmount = Mathf.Lerp(_swingAmount, want, settle);
        }

        // 땅에 서 있는가. 컨트롤러가 없으면(다른 이동 구현) 서 있는 것으로 본다 — 없는 판정 때문에 팔이
        // 사라지는 편보다 낫다.
        private bool IsGrounded()
        {
            if (!_controllerResolved)
            {
                _controller = GetComponent<CharacterController>();
                if (_controller == null)
                {
                    _controller = GetComponentInParent<CharacterController>();
                }
                _kcc = GetComponentInParent<Fusion.Addons.KCC.KCC>();
                _controllerResolved = true;
            }
            if (_kcc != null)
            {
                return _kcc.RenderData.IsGrounded;   // KCC 아바타(feat/kcc-trial)
            }
            return _controller == null || _controller.isGrounded;
        }
        private Fusion.Addons.KCC.KCC _kcc;

        // 지금 휘두름의 어느 지점인가 — 키프레임 사이를 부드럽게 잇는다. 휘두르는 중이 아니면 0 자세.
        private void EvaluateSwing(out float pitch, out float yaw, out float roll, out Vector3 offset)
        {
            pitch = 0f;
            yaw = 0f;
            roll = 0f;
            offset = Vector3.zero;
            float t = (Time.time - _swingStartedAt) / _swingSeconds;
            if (t <= 0f || t >= 1f)
            {
                return;
            }
            for (int i = 1; i < SwingKeys.Length; i++)
            {
                SwingKey a = SwingKeys[i - 1];
                SwingKey b = SwingKeys[i];
                if (t > b.Time)
                {
                    continue;
                }
                float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a.Time, b.Time, t));
                pitch = Mathf.Lerp(a.Pitch, b.Pitch, u);
                yaw = Mathf.Lerp(a.Yaw, b.Yaw, u);
                roll = Mathf.Lerp(a.Roll, b.Roll, u);
                offset = Vector3.Lerp(a.Offset, b.Offset, u);
                return;
            }
        }

        // 총 — 3인칭과 같은 계산을 <b>카메라 축</b>으로 돈다. 3인칭은 몸 축(위 = 몸의 위)으로 풀어 위아래를
        // 보면 팔이 따라 오르내리는데, 여기서는 카메라 축으로 풀어 화면에서 안 움직인다.
        // 총의 각도는 HeldItemHandView 가 소켓에 월드 회전으로 박는다(이 뷰가 먼저 돌아 손이 놓인 뒤).
        private void PoseTwoHanded(HeldItemKind kind)
        {
            Transform eye = _eye.transform;
            if (!HeldItemHandView.TryComputeGunTargets(kind, _fpRightUpperArm, _fpRightLowerArm, _fpRightHand, _fpLeftUpperArm,
                    eye.forward, eye.up, eye.right, eye.forward,
                    out Vector3 aimPos, out Quaternion aimRot, out Vector3 supportPos, out Vector3 rightHint, out Vector3 leftHint))
            {
                return;
            }
            // 3인칭 계산에서 가져오는 것은 총의 각도(aimRot)와 「오른손에서 왼손까지」의 상대 자리뿐이다.
            //
            // <b>반동은 각도에도 얹는다</b>(사용자 요청 2026-09-18: "총구도 팔에 맞게 젖히게 해"). 밀리기만
            // 하면 총이 제 각도 그대로 뒤로 미끄러진다 — 쏘는 그림이 아니라 끌려가는 그림이다. 카메라의
            // 오른쪽 축으로 젖히면 총구가 들리고, 같은 회전을 두 손에 함께 먹여 팔이 총을 따라간다.
            Quaternion recoilTilt = Quaternion.AngleAxis(-RecoilPitchDegrees * _recoil, eye.right);
            aimRot = recoilTilt * aimRot;
            bool rifle = kind == HeldItemKind.TranquilizerGun;
            Vector3 rightHand = eye.TransformPoint(rifle ? RifleHandLocal : PistolHandLocal);
            // 총은 오른손 소켓의 자식이라 오른손을 옮기면 총도 같이 간다. 총을 오른손에서 떼는 것은 소켓을 손 안에서
            // 옮기는 것뿐이다 — 옆으로(GunSideGap) 그리고 위로(GunLiftInHand). 왼손은 <b>총</b>을 따라간다, 오른손이 아니라.
            Vector3 aimUpAxis = -(aimRot * Vector3.right);
            Vector3 gunOffset = -(aimRot * Vector3.up) * GunSideGap + aimUpAxis * GunLiftInHand;
            Vector3 leftHand = rightHand + gunOffset
                               + (supportPos - aimPos) * (rifle ? RifleSupportStretch : 1f)
                               - eye.up * (rifle ? RifleSupportDrop : 0f)
                               - eye.right * GunHandSpread;
            // 반동은 손 목표에 얹는다 — 손이 카메라 기준 자리에 박혀 있어 리그를 밀어도 총이 안 움직였다(사용자 지적).
            // 두 손이 같이 밀리니 총도 같이 밀린다. 뒤로 5cm, 위로 살짝.
            Vector3 kick = eye.forward * (-RecoilBackMeters * _recoil) + eye.up * (RecoilUpMeters * _recoil);
            // 받치는 손은 <b>총열을 따라 같이 젖는다</b> — 오른손을 축으로 두고 둘 사이의 자리를 같은 각도로
            // 돌린다. 안 돌리면 총만 들리고 왼손은 제자리라 팔이 총을 뚫는다.
            Vector3 toSupport = leftHand - rightHand;
            rightHand += kick;
            leftHand = rightHand + recoilTilt * toSupport;
            float armLength = Vector3.Distance(_fpRightUpperArm.position, _fpRightLowerArm.position)
                              + Vector3.Distance(_fpRightLowerArm.position, _fpRightHand.position);
            // 팔꿈치는 양쪽 다 바깥·아래·뒤 — 팔이 화면 아래 양쪽 모서리에서 들어온다.
            Vector3 rightElbow = rightHand + (eye.right * 0.9f - eye.up * 1.0f - eye.forward * 0.6f) * armLength;
            Vector3 leftElbow = leftHand + (-eye.right * 0.9f - eye.up * 1.0f - eye.forward * 0.6f) * armLength;
            PlaceArm(_fpRightUpperArm, _fpRightLowerArm, _fpRightHand, rightHand, rightElbow);
            PlaceArm(_fpLeftUpperArm, _fpLeftLowerArm, _fpLeftHand, leftHand, leftElbow);

            // <b>손은 총을 감싸 쥔 모양으로.</b> 손 뼈 축은 +Y 가 손목→손가락, +Z 가 도구가 서는 쪽(주먹으로 방망이를 쥐면
            // 방망이 축)이다. 총 손잡이는 위아래로 서 있으니 +Z 를 총의 위쪽에 두고, 손가락은 손잡이를 <b>안쪽으로</b>
            // 감아야 한다 — 오른손은 왼쪽으로, 왼손은 오른쪽으로. 한때 3인칭 IK 회전 목표(aimRot: +Z 총열, +Y 오른쪽)를
            // 그대로 썼는데 손가락이 바깥을 가리켜 손목이 반대로 꺾여 보였다(사용자 지적 2026-09-17). 3인칭은 그 목표가
            // 실기에서 안 먹어(HeldItemHandView 주석) 애니메이션 손이 남았던 것이라 같은 값이 아니었다.
            Vector3 aimRight = aimRot * Vector3.up;
            Vector3 aimUp = -(aimRot * Vector3.right);
            Vector3 aimForward = aimRot * Vector3.forward;
            // 손가락(손 +Y)은 앞에서 안쪽으로 GunGripInwardDegrees 만큼 — 90도(정확히 안쪽)는 손목이 너무 꺾여 보였다(사용자 지적).
            Vector3 rightFingers = Quaternion.AngleAxis(-GunGripInwardDegrees, aimUp) * aimForward;
            Vector3 leftFingers = Quaternion.AngleAxis(GunGripInwardDegrees, aimUp) * aimForward;
            _fpRightHand.rotation = Quaternion.LookRotation(aimUp, rightFingers);
            _fpLeftHand.rotation = Quaternion.LookRotation(aimUp, leftFingers);

            // 소켓(HeldItemHandView 가 오른손 밑에 둔 것)을 손 +Z 로 띄운다. 두 손 물건은 저쪽이 소켓 자리를 안 만지므로
            // 여기서 정해도 충돌하지 않고, 한 손 물건으로 바꾸면 저쪽이 다시 잡는다.
            Transform socket = _fpRightHand.Find("HeldItemSocket");
            if (socket != null)
            {
                socket.localPosition = _fpRightHand.InverseTransformVector(gunOffset);
            }
        }

        // <b>돈보따리는 양옆에서 안는다</b>(사용자 지적 2026-09-19: "양팔이 왼쪽으로 향하는 느낌,
        // 양쪽에서 팔이 뻗어나와 돈보따리 쪽으로 향하게").
        //
        // 예전에는 총의 통로를 그대로 탔다(PoseTwoHanded). 그 길은 오른손을 <b>권총 자리</b>(PistolHandLocal,
        // 화면 가운데에서 3cm 오른쪽)에 놓고 왼손을 「총열 받침 자리 + 벌림」으로 그 옆에 붙인다 — 자루에는
        // 총열이 없으니 두 손이 가운데에서 5~10cm 사이로 붙고, 둘 다 중심선 왼쪽에 서서 양팔이 한쪽으로
        // 쏠려 보였다.
        //
        // 자루는 겨누는 물건이 아니라 <b>안는 물건</b>이라 기준이 손이 아니라 자루다: 자루 자리를 먼저 정하고
        // 두 손을 그 좌우 같은 거리에 둔다. 그러면 양팔이 화면 양쪽 아래에서 들어와 가운데로 모인다.
        private void PoseMoneyBag()
        {
            Transform eye = _eye.transform;
            Vector3 center = eye.TransformPoint(MoneyBagLocal);
            Vector3 back = eye.forward * MoneyBagHandBack;
            Vector3 rightHand = center + eye.right * MoneyBagHandSpread - back;
            Vector3 leftHand = center - eye.right * MoneyBagHandSpread - back;
            float armLength = Vector3.Distance(_fpRightUpperArm.position, _fpRightLowerArm.position)
                              + Vector3.Distance(_fpRightLowerArm.position, _fpRightHand.position);
            // 팔꿈치는 양쪽 다 바깥·아래·뒤 — 팔이 화면 아래 양쪽 모서리에서 들어온다(총과 같은 규약).
            Vector3 rightElbow = rightHand + (eye.right * 1.0f - eye.up * 0.9f - eye.forward * 0.5f) * armLength;
            Vector3 leftElbow = leftHand + (-eye.right * 1.0f - eye.up * 0.9f - eye.forward * 0.5f) * armLength;
            PlaceArm(_fpRightUpperArm, _fpRightLowerArm, _fpRightHand, rightHand, rightElbow);
            PlaceArm(_fpLeftUpperArm, _fpLeftLowerArm, _fpLeftHand, leftHand, leftElbow);

            // 손은 자루를 <b>양옆에서</b> 받친다 — 손가락(+Y)이 안쪽(자루 쪽)을 향하고 주먹을 가로지르는
            // 축(+Z)은 위를 본다. 두 손이 서로를 마주보므로 왼손은 안쪽 방향이 반대다.
            _fpRightHand.rotation = Quaternion.LookRotation(eye.up, -eye.right);
            _fpLeftHand.rotation = Quaternion.LookRotation(eye.up, eye.right);

            // 자루는 오른손 소켓의 자식이다 — 두 손 가운데로 보내려면 소켓을 손 안에서 옮긴다.
            // (자루의 각도는 HeldItemHandView.MoneyBagRotation 이 정한다. 여기는 자리만.)
            //
            // 손 자리에서 <b>위로</b> 한 번 더 올린다(MoneyBagLift) — 손은 그대로 두고 자루만 올리는 값이다.
            Transform socket = _fpRightHand.Find("HeldItemSocket");
            if (socket != null)
            {
                Vector3 bag = center + eye.up * MoneyBagLift;
                socket.localPosition = _fpRightHand.InverseTransformVector(bag - _fpRightHand.position);
            }
        }

        // 한 손 도구 — 오른손을 정해진 자리·각도에 놓고 왼팔은 화면 밖으로 내린다.
        private void PoseOneHanded()
        {
            Transform eye = _eye.transform;
            float armLength = Vector3.Distance(_fpRightUpperArm.position, _fpRightLowerArm.position)
                              + Vector3.Distance(_fpRightLowerArm.position, _fpRightHand.position);
            EvaluateSwing(out float swingPitch, out float swingYaw, out float swingRoll, out Vector3 swingOffset);
            Vector3 target = eye.TransformPoint(RightHandLocal + swingOffset);
            Vector3 hint = _fpRightUpperArm.position + eye.TransformDirection(RightElbowHint) * armLength;
            PlaceArm(_fpRightUpperArm, _fpRightLowerArm, _fpRightHand, target, hint);
            Vector3 forearm = _fpRightHand.position - _fpRightLowerArm.position;
            Vector3 stand = eye.TransformDirection(ToolStand.sqrMagnitude > 1e-6f ? ToolStand.normalized : Vector3.up);
            if (forearm.sqrMagnitude > 1e-8f && Vector3.Cross(stand, forearm).sqrMagnitude > 1e-6f)
            {
                // +Z(도구가 서는 쪽)를 ToolStand 에 정확히, +Y(손목→손가락)는 그에 수직인 평면에서 아래팔에 가장 가깝게.
                // 휘두름은 그 위에 카메라 축으로 돈다 — 앞뒤 기울기는 카메라 오른쪽 축, 좌우 돌림은 카메라 위 축.
                Quaternion rest = Quaternion.LookRotation(stand, forearm.normalized) * Quaternion.Euler(RightHandEuler);
                _fpRightHand.rotation = Quaternion.AngleAxis(swingYaw, eye.up) * Quaternion.AngleAxis(swingPitch, eye.right)
                                        * Quaternion.AngleAxis(swingRoll, eye.forward) * rest;
            }

            Vector3 leftTarget = _fpLeftUpperArm.position
                                 - eye.up * (LeftArmDropLength * armLength)
                                 - eye.forward * (LeftArmDropBack * armLength);
            Vector3 leftHint = _fpLeftUpperArm.position - eye.up * armLength - eye.right * (0.4f * armLength);
            PlaceArm(_fpLeftUpperArm, _fpLeftLowerArm, _fpLeftHand, leftTarget, leftHint);
        }

        // 2본 IK — 어깨(a)·팔꿈치(b)·손(c)을 목표에 닿게 <b>자세를 새로 짓는다.</b>
        //
        // HeldItemHandView 의 해법을 안 쓰는 이유: 그쪽은 「지금 각도에서의 차이만큼」 돌리는 증분식이라
        // 팔이 이미 구부러져 있어야(애니메이션 위에서 돌아야) 맞게 푼다. 여기는 바인드 자세 — 팔이
        // 완전히 곧게 펴져 있어 굽는 쪽이 정해지지 않고, 실측에서 손이 목표보다 12cm 아래에 섰다
        // (2026-09-17). 그래서 팔꿈치가 갈 자리를 코사인 법칙으로 직접 구해 어깨→팔꿈치, 팔꿈치→손을
        // 차례로 맞춘다. 시작 자세와 무관하게 같은 답이 나온다.
        //
        // pole 은 팔꿈치가 향할 쪽이다. 어깨→목표 축에 수직인 성분만 쓴다.
        private static void PlaceArm(Transform a, Transform b, Transform c, Vector3 target, Vector3 pole)
        {
            Vector3 pa = a.position;
            float lab = Vector3.Distance(pa, b.position);
            float lcb = Vector3.Distance(b.position, c.position);
            if (lab < 1e-5f || lcb < 1e-5f)
            {
                return;
            }
            Vector3 toTarget = target - pa;
            float lat = Mathf.Clamp(toTarget.magnitude, 1e-4f, lab + lcb - 1e-4f);
            Vector3 dir = toTarget.sqrMagnitude > 1e-10f ? toTarget.normalized : a.forward;

            Vector3 poleDir = pole - pa;
            poleDir -= dir * Vector3.Dot(poleDir, dir);
            if (poleDir.sqrMagnitude < 1e-8f)
            {
                poleDir = Vector3.Cross(dir, Vector3.up);
                if (poleDir.sqrMagnitude < 1e-8f)
                {
                    poleDir = Vector3.Cross(dir, Vector3.right);
                }
            }
            poleDir.Normalize();

            float cosA = Mathf.Clamp((lab * lab + lat * lat - lcb * lcb) / (2f * lab * lat), -1f, 1f);
            float angA = Mathf.Acos(cosA);
            Vector3 elbow = pa + (Mathf.Cos(angA) * dir + Mathf.Sin(angA) * poleDir) * lab;

            a.rotation = Quaternion.FromToRotation(b.position - pa, elbow - pa) * a.rotation;
            Vector3 pb = b.position;
            b.rotation = Quaternion.FromToRotation(c.position - pb, target - pb) * b.rotation;
        }

        // 공격 승인 순번이 오르면 무기에 따라 갈린다 — 총은 반동, 근접은 휘두름 키프레임 시작.
        private void TrackAttack()
        {
            if (_state == null)
            {
                return;
            }
            byte now = _state.AttackSequence;
            if (!_hasAttackSequence)
            {
                _lastAttackSequence = now;
                _hasAttackSequence = true;
            }
            else if (now != _lastAttackSequence)
            {
                _lastAttackSequence = now;
                HeldItemKind weapon = _state.AttackWeapon;
                if (weapon == HeldItemKind.TranquilizerGun || weapon == HeldItemKind.TaserGun)
                {
                    _recoil = 1f;
                }
                else if (weapon == HeldItemKind.FryingPan || weapon == HeldItemKind.BaseballBat)
                {
                    _swingStartedAt = Time.time;
                    _swingSeconds = Mathf.Clamp(_state.AttackRecoverySeconds, SwingMinSeconds, SwingMaxSeconds);
                }
            }
            if (_recoil > 0f)
            {
                _recoil = Mathf.MoveTowards(_recoil, 0f, Time.deltaTime / RecoilRecoverSeconds);
            }
        }

        // 원본을 따라간다 — 꺼짐/켜짐을.
        //
        // <b>옷이 갈리는 길은 지금 없다</b>(2026-09-20 확인: 런타임에 아바타 메시를 갈아 끼우는 코드가
        // 프로젝트에 하나도 없다). 예전에는 매 프레임 원본 메시를 견주고 갈렸으면 골격 사본을 다시
        // 떴는데, 그 갈래는 한 번도 타지 않는 죽은 길이었다. 상점이나 커스터마이징으로 <b>런타임 교체가
        // 생기면</b> 그때 다시 넣어야 한다 — 뼈 배열과 bindposes 는 메시마다 달라서, 메시만 갈아 끼우면
        // 정점이 엉뚱한 뼈를 따라간다(그때는 RebuildRig 로 통째로 다시 세우는 것이 답이다).
        private void MirrorSourceState()
        {
            for (int i = _pairs.Count - 1; i >= 0; i--)
            {
                Pair pair = _pairs[i];
                if (pair.Source == null || pair.Arms == null)
                {
                    if (pair.Arms != null)
                    {
                        Destroy(pair.Arms.gameObject);
                    }
                    _pairs.RemoveAt(i);
                    continue;
                }
                // <b>3인칭으로 보는 동안에는 통째로 감춘다.</b>
                //
                // 1인칭 팔은 카메라 밑 뼈를 따라간다. 기절·속박으로 시점이 몸에서 떨어지면 팔도 같이
                // 따라가 <b>허공에 뜬 팔</b>이 화면에 남는다(2026-09-20, Player 의 기절 3인칭 작업).
                //
                // <b>신호는 몸의 그림자 설정에서 읽는다.</b> 새 계약을 만들지 않으려고 그렇게 한다 —
                // Interaction 은 Player 를 참조하지 않고, IInteractionStateQuery 에 기절 항목도 없다.
                // 그런데 그 상태가 이미 몸에 적혀 있다: 1인칭이면 <b>ShadowsOnly</b>(그림자만, 안 그려짐)고,
                // 3인칭으로 보여 주려면 그려져야 하니 <b>다른 값</b>이 된다. 즉 「몸이 그려지고 있다」와
                // 「1인칭 팔을 감춰야 한다」가 같은 말이다.
                //
                // Player 가 3인칭을 아직 안 넣은 빌드에서는 몸이 늘 ShadowsOnly 라 예전과 똑같이 돈다.
                bool bodyDrawn = pair.Source.shadowCastingMode != ShadowCastingMode.ShadowsOnly;
                // 숨은 러너(에디터 멀티피어)의 팔은 안 그린다 — HeldItemHandView.ApplyRunnerVisibility 와 같은 이유.
                bool runnerVisible = _networkObject == null || _networkObject.Runner == null || _networkObject.Runner.GetVisible();
                bool on = pair.Source.enabled && pair.Source.gameObject.activeInHierarchy
                          && pair.Arms.sharedMesh != null && ShouldShow && !bodyDrawn && runnerVisible;
                if (pair.Arms.enabled != on)
                {
                    pair.Arms.enabled = on;
                }
                // <b>그림자 설정은 매 프레임 되돌린다.</b> Create 에서 Off 로 두지만 그것만으로는 못 지킨다 —
                // 1인칭 팔 렌더러는 <b>카메라 밑이 아니라 원본 몸 렌더러의 부모 밑</b>에 산다(Create 의
                // SetParent). 그래서 아바타 모델 아래를 훑어 그림자 설정을 바꾸는 코드가 있으면 이것까지
                // 같이 잡는다 — Player 가 기절 3인칭을 넣으며 복귀 때 모델 아래를 ShadowsOnly 로 되돌리자
                // <b>깨어난 뒤 팔이 영영 안 보였다</b>(2026-09-20 Player 보고).
                //
                // 예전에는 그 순회가 Spawned 에서 한 번만 돌아 걸리지 않았다 — 팔이 그 뒤에 만들어지기
                // 때문이다. 이제는 복귀마다 도니 한 번 맞춰 두는 것으로는 부족하다.
                //
                // 역할은 그대로다: 진짜 몸이 ShadowsOnly 로 그림자를 만들고, 1인칭 팔은 Off 로 <b>그려지되
                // 그림자를 만들지 않는다.</b> 둘이 겹쳐 그림자가 두 벌 지지 않게 하는 짝이다.
                if (pair.Arms.shadowCastingMode != ShadowCastingMode.Off)
                {
                    pair.Arms.shadowCastingMode = ShadowCastingMode.Off;
                }
            }
            if (_pairs.Count == 0)
            {
                // 아바타 모델이 통째로 갈렸다 — 다시 세운다.
                _built = false;
            }
        }

        // <b>든 것이 있으면 언제나, 빈손이면 땅에 서 있을 때만 내보낸다.</b>
        //
        // 09-17 낮에는 빈손을 통째로 감췄다 — 자세가 고정이라 "들고 있는 것도 없는데 팔만 화면에 떠 있다"가
        // 됐기 때문이다. 그 이유는 <b>고정 자세</b>에 있었지 빈손에 있지 않았다. 빈손이 3인칭 애니메이션을
        // 따라가면(-455) 걷고 뛸 때 팔이 함께 흔들리므로 감출 이유가 사라진다.
        //
        // 다만 <b>공중은 예외다</b>(사용자 요청 2026-09-18). 점프 클립은 팔을 위로 올려서, 따라가면 화면 가운데를
        // 팔이 덮는다. 빈손이라 지킬 도구도 없으니 그동안은 아무것도 안 그리는 편이 낫다. 도구를 들었으면
        // 공중에서도 그대로 보인다 — 손에 든 것이 사라지면 그게 더 이상하다.
        // <b>세우거나 손이 바뀐 직후 잠깐은 아무것도 안 그린다</b>(사용자 제안 2026-09-20:
        // "그냥 2번 누르고 0.몇 초는 안 그려지게 하면 안 될까").
        //
        // 실측으로 확정한 그림이다(2026-09-20): 경기 입장 두 번째 프레임에 화면 세 지점을 모두
        // FirstPersonArms_* 가 덮고 있었고 카메라가 그 경계 <b>안</b>이었다(-0.29m). 크기는 0.54~0.58m 로
        // <b>정상</b> — 늘어난 메시가 아니라 <b>자세를 잡기 전의 팔이 눈 자리에 서 있던 것</b>이다.
        // 몇 프레임만 넘기면 뼈가 제자리를 잡는다. 그동안 안 그리면 그 그림이 화면에 들 일이 없다.
        //
        // 값은 넉넉하게 잡지 않는다 — 이만큼은 팔이 안 보이므로, 눈에 띄지 않을 만큼만 준다.
        public static float SettleSeconds = 0.3f;

        // <b>프레임으로도 센다.</b> 실측(2026-09-20): 스폰 순간에는 씬 로딩 때문에 <b>한 프레임이 0.3초</b>다 —
        // 초로만 재면 창이 프레임 하나로 끝나고, 그 다음 프레임(아직 자세가 안 잡힌 팔)이 그대로 화면에 뜬다.
        // 둘 다 지나야 그린다: 시간도 프레임도.
        public static int SettleFrames = 4;

        private float _settleUntil;
        private int _settleUntilFrame;
        private HeldItemKind _settleKind = (HeldItemKind)255;

        // 다음 0.3초 동안 팔을 접는다. 세우기·다시 세우기·손 갈림이 부른다.
        // 창이 열려 있는가 — 손에 든 것도 이 창 동안 같이 감춘다(HeldItemHandView 가 읽는다,
        // 사용자 결정 2026-09-20: 팔만 감추면 총이 허공에 뜬다).
        private bool Settling => Time.time < _settleUntil || Time.frameCount < _settleUntilFrame;

        public static bool IsSettlingOn(GameObject avatar)
        {
            FirstPersonArmsView view = avatar != null ? avatar.GetComponent<FirstPersonArmsView>() : null;
            return view != null && view.Settling;
        }

        private void Settle()
        {
            _settleUntil = Time.time + SettleSeconds;
            _settleUntilFrame = Time.frameCount + SettleFrames;
        }

        private bool ShouldShow
        {
            get
            {
                if (_state == null)
                {
                    return false;
                }
                // 손이 갈렸으면 창을 다시 연다 — <b>맨손으로 갈 때만</b>이다.
                //
                // 도구·무기로 갈 때도 열었더니 <b>총만 허공에 뜬 채로 0.3초</b> 가 흘렀다(사용자 지적
                // 2026-09-20). 손에 든 것은 이 뷰가 아니라 HeldItemHandView 가 그리므로 창을 열어도
                // 그것은 그대로 보이고, 그 사이 팔만 없어서 총이 떠 보인다.
                //
                // 깨진 그림이 보고된 것도 <b>맨손</b> 쪽이다 — 들었다 놓는 순간 메시가 갈리는 갈래라서다.
                HeldItemKind shown = HeldItemHandView.DisplayKindOf(_state);
                if (shown != _settleKind)
                {
                    _settleKind = shown;
                    if (shown == HeldItemKind.None)
                    {
                        Settle();
                    }
                }
                if (Settling)
                {
                    return false;
                }
                if (_state.HeldItem != HeldItemKind.None)
                {
                    return true;
                }
                if (!FollowBodyWhenEmpty && !ShowEmptyHands)
                {
                    return false;
                }
                // 「공중」이 아니라 「스스로 뛰어올랐다」로 가린다 — 감추는 이유가 점프 클립이기
                // 때문이다. 밀려서 뜬 것(넉백)은 그 클립을 타지 않으므로 감출 이유가 없다.
                return !HideEmptyWhenAirborne || !_jumpLatched || _airborneFor <= AirborneGraceSeconds;
            }
        }

        private bool IsOurs(SkinnedMeshRenderer renderer)
        {
            for (int i = 0; i < _pairs.Count; i++)
            {
                if (_pairs[i].Arms == renderer)
                {
                    return true;
                }
            }
            return renderer.gameObject.name.StartsWith("FirstPersonArms_");
        }
    }
}
