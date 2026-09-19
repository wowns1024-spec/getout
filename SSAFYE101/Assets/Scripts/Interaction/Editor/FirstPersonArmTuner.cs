using GetOut.Interaction.Network;
using UnityEditor;
using UnityEngine;

namespace GetOut.Interaction.Editor
{
    // 1인칭 팔이 화면 어디에 오는지 <b>플레이 중에 끌어서</b> 맞추는 창.
    //
    // <b>왜 필요한가.</b> 팔 자리는 재서 정할 수 있는 값이 아니라 보고 정하는 값이다. 그런데 코드에
    // 상수로 박혀 있으면 한 번 고칠 때마다 컴파일 → 플레이 → 세션 → 촬영을 다 돌아야 해서, 숫자
    // 하나 바꾸는 데 몇 분이 든다(2026-09-16에 그렇게 여러 판을 돌렸다).
    //
    // 이 창은 살아 있는 리그를 직접 만진다. 값이 마음에 들면 아래 버튼으로 코드에 박을 문장을
    // 복사해 간다 — <b>플레이를 멈추면 사라지는 값</b>이라 그 과정이 꼭 필요하다.
    //
    // 리그는 이름으로 찾는다(카메라 자식 FirstPersonArmRig). 뷰의 속을 열지 않으려는 것이다 —
    // 맞추는 도구 때문에 런타임 쪽에 공개 구멍을 내면 그 구멍이 계속 남는다.
    public sealed class FirstPersonArmTuner : EditorWindow
    {
        private const string RigName = "FirstPersonArmRig";

        [MenuItem("GetOut/Interaction/1인칭 팔 자리 맞추기")]
        public static void Open()
        {
            GetWindow<FirstPersonArmTuner>(false, "1인칭 팔 자리").minSize = new Vector2(360f, 220f);
        }

        private void OnInspectorUpdate()
        {
            Repaint();   // 플레이 중에도 값이 살아 움직이게
        }

        private void OnGUI()
        {
            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("플레이 중에만 쓴다 — 살아 있는 리그를 직접 만지는 창이다.", MessageType.Info);
                return;
            }

            Transform rig = FindRig(out string where);
            if (rig == null)
            {
                EditorGUILayout.HelpBox(
                    "1인칭 팔 리그를 못 찾았다. 내 아바타가 서 있어야 하고, 구운 팔 메시가\n"
                    + "Resources/FirstPersonArms 에 있어야 선다.", MessageType.Warning);
                return;
            }

            EditorGUILayout.LabelField("리그", where, EditorStyles.miniLabel);
            EditorGUILayout.Space();

            EditorGUI.BeginChangeCheck();
            Vector3 position = EditorGUILayout.Vector3Field("자리(카메라 기준)", rig.localPosition);
            float scale = EditorGUILayout.Slider("축척", rig.localScale.x, 0.3f, 1.5f);
            if (EditorGUI.EndChangeCheck())
            {
                rig.localPosition = position;
                rig.localScale = new Vector3(scale, scale, scale);
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("y 를 내리면 팔이 아래로, z 를 키우면 앞으로 멀어진다.", EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.LabelField("너무 당기면 근평면에 잘려 파편처럼 깨진다.", EditorStyles.wordWrappedMiniLabel);

            // 한 손 도구의 손 자리·각도 — 리그가 아니라 뷰의 값이라 정적 필드를 직접 만진다.
            // 총은 3인칭과 같은 조준 계산이 자리를 정하므로 여기서 안 만진다.
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("한 손 도구 — 오른손", EditorStyles.boldLabel);
            FirstPersonArmsView.RightHandLocal = EditorGUILayout.Vector3Field("손 자리(카메라 기준 m)", FirstPersonArmsView.RightHandLocal);
            FirstPersonArmsView.ToolStand = EditorGUILayout.Vector3Field("도구가 서는 쪽(카메라 기준)", FirstPersonArmsView.ToolStand);
            FirstPersonArmsView.RightHandEuler = EditorGUILayout.Vector3Field("손목에서 더 꺾는 양(도)", FirstPersonArmsView.RightHandEuler);
            EditorGUILayout.LabelField("기본은 아래팔에 곧게 이어진 손이다. x 는 앞뒤 꺾임, z 는 도구 기울기.", EditorStyles.wordWrappedMiniLabel);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("총 — 두 손", EditorStyles.boldLabel);
            FirstPersonArmsView.RifleHandLocal = EditorGUILayout.Vector3Field("소총 오른손 자리(카메라 기준 m)", FirstPersonArmsView.RifleHandLocal);
            FirstPersonArmsView.PistolHandLocal = EditorGUILayout.Vector3Field("권총 오른손 자리(카메라 기준 m)", FirstPersonArmsView.PistolHandLocal);
            // 상한은 2.0 이다 — 1.5 로 두었더니 코드 값(1.50)이 슬라이더 끝에 걸려 더 뻗어 볼 수가 없었다.
            FirstPersonArmsView.RifleSupportStretch = EditorGUILayout.Slider("소총 왼손 뻗는 비율", FirstPersonArmsView.RifleSupportStretch, 0.2f, 2.0f);
            FirstPersonArmsView.GunGripInwardDegrees = EditorGUILayout.Slider("손가락 안쪽 꺾임(도)", FirstPersonArmsView.GunGripInwardDegrees, 0f, 90f);
            FirstPersonArmsView.RifleSupportDrop = EditorGUILayout.Slider("소총 왼손 내림(m)", FirstPersonArmsView.RifleSupportDrop, 0f, 0.15f);
            FirstPersonArmsView.GunLiftInHand = EditorGUILayout.Slider("총을 주먹 위로(m)", FirstPersonArmsView.GunLiftInHand, -0.05f, 0.15f);
            FirstPersonArmsView.GunHandSpread = EditorGUILayout.Slider("왼손 벌림(m)", FirstPersonArmsView.GunHandSpread, 0f, 0.15f);
            FirstPersonArmsView.GunSideGap = EditorGUILayout.Slider("오른손과 총 사이(m)", FirstPersonArmsView.GunSideGap, 0f, 0.15f);
            EditorGUILayout.LabelField("왼손은 총 기준 받침 자리를 따라온다(소총은 그 비율만큼). 겨누는 방향은 안 바뀐다.", EditorStyles.wordWrappedMiniLabel);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("반동", EditorStyles.boldLabel);
            FirstPersonArmsView.RecoilPitchDegrees = EditorGUILayout.Slider("젖히는 각도(도)", FirstPersonArmsView.RecoilPitchDegrees, 0f, 45f);
            FirstPersonArmsView.RecoilBackMeters = EditorGUILayout.Slider("뒤로 밀림(m)", FirstPersonArmsView.RecoilBackMeters, 0f, 0.25f);
            FirstPersonArmsView.RecoilUpMeters = EditorGUILayout.Slider("위로 들림(m)", FirstPersonArmsView.RecoilUpMeters, 0f, 0.15f);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("돈보따리 — 두 손", EditorStyles.boldLabel);
            FirstPersonArmsView.MoneyBagLocal = EditorGUILayout.Vector3Field("자루 자리(카메라 기준 m)", FirstPersonArmsView.MoneyBagLocal);
            FirstPersonArmsView.MoneyBagHandSpread = EditorGUILayout.Slider("두 손 벌림(m)", FirstPersonArmsView.MoneyBagHandSpread, 0.05f, 0.45f);
            FirstPersonArmsView.MoneyBagHandBack = EditorGUILayout.Slider("손을 자루보다 뒤로(m)", FirstPersonArmsView.MoneyBagHandBack, 0f, 0.15f);
            EditorGUILayout.LabelField("손은 자루 좌우 같은 거리에 선다. 자루 각도는 앞면이 눈을 보게 자동으로 돈다.", EditorStyles.wordWrappedMiniLabel);

            EditorGUILayout.Space();
            if (GUILayout.Button("이 값을 코드에 박을 문장으로 복사", GUILayout.Height(26f)))
            {
                Vector3 hand = FirstPersonArmsView.RightHandLocal;
                Vector3 euler = FirstPersonArmsView.RightHandEuler;
                Vector3 rifle = FirstPersonArmsView.RifleHandLocal;
                Vector3 pistol = FirstPersonArmsView.PistolHandLocal;
                Vector3 stand = FirstPersonArmsView.ToolStand;
                Vector3 bag = FirstPersonArmsView.MoneyBagLocal;
                EditorGUIUtility.systemCopyBuffer =
                    $"private static readonly Vector3 RigLocalPosition = new Vector3("
                    + $"{rig.localPosition.x:F2}f, {rig.localPosition.y:F2}f, {rig.localPosition.z:F2}f);\n"
                    + $"// 축척 {rig.localScale.x:F2} — FirstPersonArmsView 의 리그에 걸 것\n"
                    + $"public static Vector3 RightHandLocal = new Vector3({hand.x:F2}f, {hand.y:F2}f, {hand.z:F2}f);\n"
                    + $"public static Vector3 RightHandEuler = new Vector3({euler.x:F0}f, {euler.y:F0}f, {euler.z:F0}f);\n"
                    + $"public static Vector3 RifleHandLocal = new Vector3({rifle.x:F2}f, {rifle.y:F2}f, {rifle.z:F2}f);\n"
                    + $"public static Vector3 PistolHandLocal = new Vector3({pistol.x:F2}f, {pistol.y:F2}f, {pistol.z:F2}f);\n"
                    + $"public static float RifleSupportStretch = {FirstPersonArmsView.RifleSupportStretch:F2}f;\n"
                    + $"public static float GunGripInwardDegrees = {FirstPersonArmsView.GunGripInwardDegrees:F0}f;\n"
                    + $"public static float RifleSupportDrop = {FirstPersonArmsView.RifleSupportDrop:F2}f;\n"
                    + $"public static float GunLiftInHand = {FirstPersonArmsView.GunLiftInHand:F2}f;\n"
                    + $"public static float GunHandSpread = {FirstPersonArmsView.GunHandSpread:F2}f;\n"
                    + $"public static float GunSideGap = {FirstPersonArmsView.GunSideGap:F2}f;\n"
                    + $"public static Vector3 ToolStand = new Vector3({stand.x:F2}f, {stand.y:F2}f, {stand.z:F2}f);\n"
                    + $"public static float RecoilPitchDegrees = {FirstPersonArmsView.RecoilPitchDegrees:F0}f;\n"
                    + $"public static float RecoilBackMeters = {FirstPersonArmsView.RecoilBackMeters:F2}f;\n"
                    + $"public static float RecoilUpMeters = {FirstPersonArmsView.RecoilUpMeters:F2}f;\n"
                    + $"public static Vector3 MoneyBagLocal = new Vector3({bag.x:F2}f, {bag.y:F2}f, {bag.z:F2}f);\n"
                    + $"public static float MoneyBagHandSpread = {FirstPersonArmsView.MoneyBagHandSpread:F2}f;\n"
                    + $"public static float MoneyBagHandBack = {FirstPersonArmsView.MoneyBagHandBack:F2}f;";
                ShowNotification(new GUIContent("복사했다"));
            }
            EditorGUILayout.LabelField("FirstPersonArmsView 에 붙이면 다음 판부터 그 값으로 선다.",
                EditorStyles.wordWrappedMiniLabel);
        }

        // 내 아바타(입력 권한자)의 리그만 고른다 — 멀티피어 검증에서는 남의 사본이 같이 떠 있다.
        private static Transform FindRig(out string where)
        {
            where = string.Empty;
            foreach (Camera camera in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
            {
                Transform rig = camera.transform.Find(RigName);
                if (rig == null)
                {
                    continue;
                }
                where = camera.gameObject.scene.name;
                return rig;
            }
            return null;
        }
    }
}
