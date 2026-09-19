using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 탈출차 <b>운전석 NPC 가 핸들을 잡게</b> 두 팔만 덧쓴다(사용자 요청 2026-09-19).
    //
    // <b>왜 애니메이션으로 안 하나.</b> 앉은 자세는 클립 하나로 되지만(HumanM@SitHigh01), 그 클립의 팔은
    // 무릎 위에 있다. 운전 클립은 이 프로젝트에 없고, 클립을 새로 받는 것보다 <b>팔 두 개를 목표점으로
    // 푸는 편</b>이 싸다 — 핸들 자리는 차마다 하나뿐이고 움직이지도 않는다.
    //
    // <b>판정과 무관한 표시 전용이다.</b> 좌석 장부·출발 규칙은 이 컴포넌트를 보지 않는다.
    // NPC 는 콜라이더가 없으므로 플레이어와 부딪히지도 않는다.
    //
    // 자세는 <b>애니메이터가 뼈를 놓은 뒤</b>(LateUpdate) 덧쓴다. 앉은 자세의 몸통·다리는 그대로 두고
    // 위팔·아래팔·손만 다시 놓는다 — 클립을 갈아도 팔만 이 값을 따른다.
    [DisallowMultipleComponent]
    public sealed class EscapeCarDriverPose : MonoBehaviour
    {
        // 핸들 한가운데(이 오브젝트 기준 m). NPC 뿌리가 발밑이라 y 는 앉은 사람의 가슴 높이쯤이다.
        [SerializeField] private Vector3 _wheelCenter = new Vector3(0f, 0.62f, 0.32f);

        // 두 손이 핸들을 잡는 좌우 간격(반지름, m). 0.16 이면 두 손 사이가 32cm — 보통 핸들 지름이다.
        [SerializeField] private float _wheelGrip = 0.16f;

        // 팔꿈치가 향할 쪽(이 오브젝트 기준, 팔 길이 배수) — 바깥·아래. 안 주면 굽는 방향이 안 정해져
        // 팔꿈치가 몸을 뚫는다.
        [SerializeField] private Vector3 _elbowHint = new Vector3(1.1f, -0.8f, -0.2f);

        private Animator _animator;
        private Transform _rightUpper, _rightLower, _rightHand;
        private Transform _leftUpper, _leftLower, _leftHand;
        private bool _resolved;

        private void LateUpdate()
        {
            if (!_resolved)
            {
                _resolved = true;
                _animator = GetComponentInChildren<Animator>(true);
                if (_animator == null || !_animator.isHuman)
                {
                    enabled = false;
                    return;
                }
                _rightUpper = _animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
                _rightLower = _animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
                _rightHand = _animator.GetBoneTransform(HumanBodyBones.RightHand);
                _leftUpper = _animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                _leftLower = _animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
                _leftHand = _animator.GetBoneTransform(HumanBodyBones.LeftHand);
                if (_rightUpper == null || _rightLower == null || _rightHand == null
                    || _leftUpper == null || _leftLower == null || _leftHand == null)
                {
                    enabled = false;
                    return;
                }
            }

            Vector3 center = transform.TransformPoint(_wheelCenter);
            Vector3 side = transform.right * _wheelGrip;
            PlaceArm(_rightUpper, _rightLower, _rightHand, center + side, transform.TransformDirection(_elbowHint));
            PlaceArm(_leftUpper, _leftLower, _leftHand, center - side,
                transform.TransformDirection(new Vector3(-_elbowHint.x, _elbowHint.y, _elbowHint.z)));
        }

        // 2본 IK — 어깨(a)·팔꿈치(b)·손(c)을 목표에 닿게 푼다. 코사인 법칙으로 팔꿈치 자리를 직접 구하므로
        // 시작 자세와 무관하게 같은 답이 나온다(1인칭 팔이 쓰는 것과 같은 풀이).
        private static void PlaceArm(Transform a, Transform b, Transform c, Vector3 target, Vector3 poleDirection)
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

            Vector3 pole = poleDirection - dir * Vector3.Dot(poleDirection, dir);
            if (pole.sqrMagnitude < 1e-8f)
            {
                pole = Vector3.Cross(dir, Vector3.up);
                if (pole.sqrMagnitude < 1e-8f)
                {
                    pole = Vector3.Cross(dir, Vector3.right);
                }
            }
            pole.Normalize();

            float cosA = Mathf.Clamp((lab * lab + lat * lat - lcb * lcb) / (2f * lab * lat), -1f, 1f);
            float angA = Mathf.Acos(cosA);
            Vector3 elbow = pa + (Mathf.Cos(angA) * dir + Mathf.Sin(angA) * pole) * lab;

            a.rotation = Quaternion.FromToRotation(b.position - pa, elbow - pa) * a.rotation;
            Vector3 pb = b.position;
            b.rotation = Quaternion.FromToRotation(c.position - pb, target - pb) * b.rotation;
        }
    }
}
