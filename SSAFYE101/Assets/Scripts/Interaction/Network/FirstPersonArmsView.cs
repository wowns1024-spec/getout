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

        // <b>빈손이면 3인칭 애니메이션을 그대로 따라간다</b>(-455). <b>기본값은 꺼짐</b> — 이 캐릭터 비율에서는
        // 아직 쓸 수 없다(실측 2026-09-17 밤, 아래). 켜면 빈손에도 팔이 나오고 걷기·점프가 그대로 실린다.
        //
        // <b>왜 못 쓰는가.</b> 팔 길이가 0.25m 인데 카메라는 어깨보다 0.66m 위·0.26m 앞에 있다. 어깨를 진짜
        // 자리에 두면 손이 카메라 뒤·아래라 걸어도 화면에 한 픽셀도 안 든다(손 뷰포트 z −0.30). 보이게 어깨를
        // 올리면(눈 아래 0.35~0.40) 이번엔 팔 전체가 렌즈에서 0.2m 안에 들어와 <b>화면 좌우를 팔이 덮는다</b>.
        // 그 사이에 쓸 만한 높이가 없다 — 짧은 팔과 큰 머리의 비율 문제라 값으로 못 푼다.
        //
        // 쓰려면 둘 중 하나가 필요하다: ① 1인칭 전용으로 팔을 길게 구운 메시(FPS 뷰모델의 흔한 방법),
        // ② 자세는 IK 로 두고 걷기 흔들림만 손 목표에 더하는 방식(덧입히기의 확장).
        public static bool FollowBodyWhenEmpty = false;

        // <b>빈손 갈래의 어깨 자리</b>(눈 기준, 몸 방향). 도구를 들 때(RigLocalPosition, -0.75)보다 높이 단다 —
        // 애니메이션 자세는 팔이 <b>아래로</b> 내려가 있어서 같은 높이로 달면 손이 화면 한참 아래에 있다
        // (실측 2026-09-17 밤: -0.75 에서 손 뷰포트 y -0.54 ~ -1.84, 전부 화면 밖). 너무 올리면 어깨의 잘린
        // 단면이 화면 아래에 든다 — 그 사이를 실기로 맞춘다.
        public static Vector3 FollowRigLocal = new Vector3(0f, -0.45f, 0.10f);

        // <b>덧입히기 세기</b>(-455). 0 이면 흔들림 없음(예전 동작), 1 이면 진짜 위팔이 벗어난 각도를 그대로
        // 리그에 얹는다. 리그를 돌리는 값이라 크게 주면 어깨가 화면에 들어온다.
        public static float SwayWeight = 0.25f;

        // <b>흔들림의 상한과 따라가는 빠르기.</b> 둘 다 점프 때문에 있다(사용자 지적 2026-09-17 밤: "점프할 때
        // 부들부들 떨린다"). 점프 클립은 위팔이 한두 프레임 만에 크게 꺾여서, 그대로 얹으면 리그가 매 프레임
        // 튀어 떨림으로 보였다. 상한이 큰 각도를 자르고, 시간 상수가 급한 변화를 뭉갠다 — 걷기처럼 느리고
        // 반복되는 흔들림은 그대로 남는다(주기 0.5초 안팎이라 0.1초 상수에 거의 안 깎인다).
        public static float SwayMaxDegrees = 14f;
        public static float SwaySmoothSeconds = 0.10f;

        // <b>빈손에도 팔을 보여 준다 — 도구 없이 손만 놓는 자세로</b>(사용자 요청 2026-09-17 밤).
        //
        // 3인칭을 통째로 따라가는 길은 이 캐릭터 비율에서 막혔다(FollowBodyWhenEmpty 주석). 대신 도구를 들 때와
        // 같은 IK 로 <b>양손을 화면 아래 좌우에 놓고</b> 흔들림만 얹는다 — 크기·거리는 도구를 들 때와 같아
        // 렌즈를 덮지 않고, 걸으면 팔이 같이 움직인다.
        public static bool ShowEmptyHands = true;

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
        // 있어야 왼손이 그만큼 앞으로 나간다. 3인칭의 받침 자리(오른손 앞 37cm)는 이 팔로는 못 닿아 절반쯤(RifleSupportStretch)만
        // 쓴다. 권총은 두 손을 모아 앞으로 곧게 뻗는다(사용자 요청: 손을 0.5 까지, 양쪽 대칭으로 손잡이를 감쌈).
        // y -0.25: 오른손만 3cm 더 아래(사용자 요청 2026-09-17). 총과 왼손은 GunLiftInHand 3cm 로 되올려 제자리.
        public static Vector3 RifleHandLocal = new Vector3(0.12f, -0.25f, 0.40f);
        public static Vector3 PistolHandLocal = new Vector3(0.03f, -0.25f, 0.50f);
        public static float RifleSupportStretch = 0.90f;
        // 왼손을 총열보다 더 아래로(m) — 받침 자리 그대로면 왼 주먹이 총몸과 겹친다(사용자 지적 2026-09-17).
        public static float RifleSupportDrop = 0.03f;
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

        // <b>쏘면 뒤로 밀린다</b>(1인칭에만). 위로 젖히는 것은 총구가 들려 어색해서 안 넣는다.
        private const float RecoilBackMeters = 0.05f;
        private const float RecoilUpMeters = 0.015f;
        private const float RecoilRecoverSeconds = 0.18f;

        // 원본 렌더러와 그 짝으로 세운 팔 렌더러. 원본이 꺼지면 팔도 꺼져야 해서 짝을 들고 있는다.
        private readonly struct Pair
        {
            public readonly SkinnedMeshRenderer Source;
            public readonly SkinnedMeshRenderer Arms;
            // 이 짝을 세울 때 원본이 들고 있던 메시. 옷을 갈아입으면 이 값이 원본과 어긋난다.
            public readonly Mesh SourceMesh;

            public Pair(SkinnedMeshRenderer source, SkinnedMeshRenderer arms, Mesh sourceMesh)
            {
                Source = source;
                Arms = arms;
                SourceMesh = sourceMesh;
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

        // 덧입히기가 읽는 뼈 — 진짜 오른 위팔. 걷기·점프에서 가장 크게 움직이는 팔 뼈라 흔들림의 원천으로 쓴다.
        private BoneLink _swaySource;
        // 지금 얹혀 있는 흔들림 — 목표로 바로 튀지 않고 이 값이 따라간다.
        private Quaternion _sway = Quaternion.identity;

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
                return;
            }
            TrackAttack();
            Pose();
            MirrorSourceState();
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
                _pairs.Add(new Pair(source, Create(source, arms), source.sharedMesh));
            }
            // 짝이 하나도 없으면 아직 세운 게 아니다 — 다음 프레임에 다시 본다. 구운 메시가 통째로
            // 없는 프로젝트에서는 매 프레임 Resources 를 두드리게 되므로 한 번만 경고하고 접는다.
            if (_pairs.Count > 0)
            {
                _built = true;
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
            for (int i = 0; i < bones.Length; i++)
            {
                remapped[i] = bones[i] != null && _boneMap.TryGetValue(bones[i], out Transform copy) ? copy : bones[i];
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
        private bool TryBuildRig(SkinnedMeshRenderer[] sources)
        {
            Animator animator = GetComponentInChildren<Animator>(true);
            Camera eye = GetComponentInChildren<Camera>(true);
            if (animator == null || !animator.isHuman || eye == null)
            {
                return false;
            }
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
            for (int i = 0; i < _bones.Count; i++)
            {
                if (_bones[i].Copy == _fpRightUpperArm)
                {
                    _swaySource = _bones[i];
                    break;
                }
            }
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
            HeldItemKind kind = _state != null ? _state.HeldItem : HeldItemKind.None;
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
            ApplySway();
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
                // 골격 뿌리(사슬 뿌리)는 리그 밑 원점이 기본 — 총일 때만 앞으로.
                _bones[0].Copy.localPosition = twoHanded ? new Vector3(0f, 0f, GunRigForward) : Vector3.zero;
            }
            if (twoHanded)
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
            _rigRoot.position = _eye.transform.position + body * FollowRigLocal;
            _rigRoot.rotation = body;
            for (int i = 0; i < _bones.Count; i++)
            {
                BoneLink link = _bones[i];
                if (link.Real == null || link.Copy == null)
                {
                    continue;
                }
                // 사슬 뿌리는 리그가 자리를 정한다(세운 때와 같은 규칙) — 진짜 위치를 따라가면 몸으로 돌아간다.
                link.Copy.localPosition = i == 0 ? link.RestPosition : link.Real.localPosition;
                link.Copy.localRotation = link.Real.localRotation;
            }
        }

        // <b>빈손 자세 — 양손을 화면 아래 좌우에 늘어뜨린다.</b> 도구를 들 때와 같은 IK 라 팔 크기·거리가 같고,
        // 손 각도는 따로 정하지 않는다 — 아래팔에서 이어지는 대로 두는 것이 빈손에 맞다(도구를 쥘 때만 손을 돌린다).
        // 걷기·점프의 움직임은 덧입히기(ApplySway)가 리그를 돌려서 만든다.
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

        // <b>든 손에는 덧입히기 — 자세는 그대로 두고 리그만 흔든다</b>(사용자 요청 2026-09-17 밤).
        //
        // 3인칭 클립을 팔 뼈에 섞으면 손이 움직여 도구가 화면에서 춤춘다(09-17 낮에 버린 그것). 대신 진짜 위팔이
        // 기준 자세에서 벗어난 각도의 일부를 <b>리그 전체</b>에 얹는다 — 강체 회전이라 자세가 망가지지 않는다.
        //
        // 손은 그대로 있는다. IK 목표가 카메라 기준 세계 좌표라 리그가 돌아도 손은 같은 화면 자리에 놓이고,
        // 어깨만 움직여 팔의 굽힘이 바뀐다. 걸을 때 팔이 미세하게 접혔다 펴지는 것이 그 결과다.
        private void ApplySway()
        {
            if (_rigRoot == null)
            {
                return;
            }
            // 통째 따라가기 갈래가 리그를 세계 좌표로 박아 두고 지나가므로, 여기서는 카메라 기준 자리로 되돌린다.
            _rigRoot.localPosition = RigLocalPosition;
            Quaternion baseRotation = Quaternion.Euler(RigLocalEuler);
            Quaternion target = Quaternion.identity;
            if (SwayWeight > 0f && _swaySource.Real != null)
            {
                Quaternion delta = _swaySource.Real.localRotation * Quaternion.Inverse(_swaySource.RestRotation);
                float angle;
                Vector3 axis;
                delta.ToAngleAxis(out angle, out axis);
                if (angle > 180f)
                {
                    angle -= 360f;   // 짧은 쪽으로 — 안 그러면 350도가 큰 흔들림으로 읽힌다
                }
                if (axis.sqrMagnitude > 1e-6f && !float.IsNaN(angle))
                {
                    angle = Mathf.Clamp(angle * SwayWeight, -SwayMaxDegrees, SwayMaxDegrees);
                    target = Quaternion.AngleAxis(angle, axis.normalized);
                }
            }
            // <b>부드럽게 따라간다.</b> 매 프레임 목표로 바로 튀면 점프 클립의 급한 팔이 떨림이 된다.
            float follow = 1f - Mathf.Exp(-Time.deltaTime / Mathf.Max(0.01f, SwaySmoothSeconds));
            _sway = Quaternion.Slerp(_sway, target, follow);
            _rigRoot.localRotation = baseRotation * _sway;
        }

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
            rightHand += kick;
            leftHand += kick;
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

        // 원본을 따라간다 — 꺼짐/켜짐도, <b>옷이 갈렸는지도</b>.
        //
        // 상점에서 장갑이나 외투를 사면 파츠의 메시가 통째로 바뀐다(에셋에 팔에 걸리는 변형만
        // Gloves 12 · Outwear 56 · Body 16 · Outfit 9 · Costumes 51 종이 있다). 한 번 세우고 안 보면
        // 1인칭에만 옛날 옷이 남는다. 그래서 매 프레임 원본 메시를 견주고, 갈렸으면 구운 짝을
        // 다시 찾아 끼운다. 참조 비교 한 번이라 값은 사실상 없다.
        //
        // 그 변형의 팔 메시를 안 구워 뒀으면 <b>그 파츠만 끈다.</b> 옛날 옷을 남기거나 맨팔을
        // 드러내는 것보다 아무것도 안 그리는 편이 덜 틀린다.
        private void MirrorSourceState()
        {
            for (int i = _pairs.Count - 1; i >= 0; i--)
            {
                Pair pair = _pairs[i];
                if (pair.Source != null && pair.Arms != null && pair.Source.sharedMesh != pair.SourceMesh)
                {
                    Mesh swapped = pair.Source.sharedMesh != null
                        ? Resources.Load<Mesh>(ResourceFolder + pair.Source.sharedMesh.name)
                        : null;
                    pair.Arms.sharedMesh = swapped;
                    pair.Arms.sharedMaterials = pair.Source.sharedMaterials;
                    _pairs[i] = new Pair(pair.Source, pair.Arms, pair.Source.sharedMesh);
                    pair = _pairs[i];
                }
                if (pair.Source == null || pair.Arms == null)
                {
                    if (pair.Arms != null)
                    {
                        Destroy(pair.Arms.gameObject);
                    }
                    _pairs.RemoveAt(i);
                    continue;
                }
                bool on = pair.Source.enabled && pair.Source.gameObject.activeInHierarchy
                          && pair.Arms.sharedMesh != null && ShouldShow;
                if (pair.Arms.enabled != on)
                {
                    pair.Arms.enabled = on;
                }
            }
            if (_pairs.Count == 0)
            {
                // 아바타 모델이 통째로 갈렸다 — 다시 세운다.
                _built = false;
            }
        }

        // <b>든 것이 있으면 언제나, 빈손이면 3인칭을 따라갈 때만 내보낸다.</b>
        //
        // 09-17 낮에는 빈손을 통째로 감췄다 — 자세가 고정이라 "들고 있는 것도 없는데 팔만 화면에 떠 있다"가
        // 됐기 때문이다. 그 이유는 <b>고정 자세</b>에 있었지 빈손에 있지 않았다. 빈손이 3인칭 애니메이션을
        // 따라가면(-455) 걷고 뛸 때 팔이 함께 흔들리므로 감출 이유가 사라진다. 끄면(FollowBodyWhenEmpty=false)
        // 예전 동작으로 돌아간다.
        private bool ShouldShow => _state != null
                                   && (_state.HeldItem != HeldItemKind.None || FollowBodyWhenEmpty || ShowEmptyHands);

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
