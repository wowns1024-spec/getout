using UnityEngine;

// 임시 레벨 확인용 자유 이동 카메라.
// WASD로 이동, Q/E로 상하 이동, 마우스 우클릭을 누른 채로 드래그하면 시점 회전, Shift로 이동 속도 증가.
// 확인이 끝나면 이 컴포넌트를 지우거나 비활성화하면 됩니다.
public class FreeFlyCamera : MonoBehaviour
{
    [Header("이동 설정")]
    public float moveSpeed = 10f;
    public float fastMoveMultiplier = 3f;

    [Header("시점 회전 설정 (마우스 우클릭 유지)")]
    public float lookSensitivity = 2f;

    private float _yaw;
    private float _pitch;

    private void Start()
    {
        Vector3 angles = transform.eulerAngles;
        _yaw = angles.y;
        _pitch = angles.x;
    }

    private void Update()
    {
        // 마우스 우클릭을 누르고 있을 때만 시점 회전
        if (Input.GetMouseButton(1))
        {
            _yaw += Input.GetAxis("Mouse X") * lookSensitivity;
            _pitch -= Input.GetAxis("Mouse Y") * lookSensitivity;
            _pitch = Mathf.Clamp(_pitch, -89f, 89f);
            transform.eulerAngles = new Vector3(_pitch, _yaw, 0f);

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        // WASD + Q/E 이동
        float speed = moveSpeed * (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? fastMoveMultiplier : 1f);

        Vector3 move = Vector3.zero;
        if (Input.GetKey(KeyCode.W)) move += transform.forward;
        if (Input.GetKey(KeyCode.S)) move -= transform.forward;
        if (Input.GetKey(KeyCode.A)) move -= transform.right;
        if (Input.GetKey(KeyCode.D)) move += transform.right;
        if (Input.GetKey(KeyCode.E)) move += transform.up;
        if (Input.GetKey(KeyCode.Q)) move -= transform.up;

        transform.position += move.normalized * speed * Time.deltaTime * (move.magnitude > 0 ? 1f : 0f);
    }
}
