using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class SimpleFPSController : MonoBehaviour
{
    [Header("Move")]
    [SerializeField] private float m_WalkSpeed = 4f;
    [SerializeField] private float m_RunSpeed = 8f;
    [SerializeField] private float m_JumpHeight = 1.2f;
    [SerializeField] private float m_Gravity = -20f;

    [Header("Look")]
    [SerializeField] private Transform m_CameraTransform;
    [SerializeField] private float m_MouseSensitivity = 2f;
    [SerializeField] private float m_MinPitch = -85f;
    [SerializeField] private float m_MaxPitch = 85f;

    private CharacterController m_Controller;
    private float m_Pitch;
    private float m_VerticalVelocity;

    private void Awake()
    {
        m_Controller = GetComponent<CharacterController>();
    }

    private void OnEnable()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            var locked = Cursor.lockState == CursorLockMode.Locked;
            Cursor.lockState = locked ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = locked;
        }

        Look();
        Move();
    }

    private void Look()
    {
        var mouseX = Input.GetAxis("Mouse X") * m_MouseSensitivity;
        var mouseY = Input.GetAxis("Mouse Y") * m_MouseSensitivity;

        transform.Rotate(Vector3.up, mouseX);

        m_Pitch = Mathf.Clamp(m_Pitch - mouseY, m_MinPitch, m_MaxPitch);
        if (m_CameraTransform != null)
        {
            m_CameraTransform.localRotation = Quaternion.Euler(m_Pitch, 0f, 0f);
        }
    }

    private void Move()
    {
        var isGrounded = m_Controller.isGrounded;
        if (isGrounded && m_VerticalVelocity < 0f)
        {
            m_VerticalVelocity = -2f;
        }

        var h = Input.GetAxisRaw("Horizontal");
        var v = Input.GetAxisRaw("Vertical");
        var move = (transform.right * h + transform.forward * v);
        move = Vector3.ClampMagnitude(move, 1f);

        var speed = Input.GetKey(KeyCode.LeftShift) ? m_RunSpeed : m_WalkSpeed;

        if (isGrounded && Input.GetKeyDown(KeyCode.Space))
        {
            m_VerticalVelocity = Mathf.Sqrt(m_JumpHeight * -2f * m_Gravity);
        }

        m_VerticalVelocity += m_Gravity * Time.deltaTime;

        var displacement = move * speed + Vector3.up * m_VerticalVelocity;
        m_Controller.Move(displacement * Time.deltaTime);
    }
}
