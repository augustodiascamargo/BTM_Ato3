using UnityEngine;

/// <summary>
/// Controla uma câmera em terceira pessoa independente da rotação do personagem.
/// </summary>
public class ThirdPersonCamera : MonoBehaviour
{
    [Header("Configurações do Mouse")]
    [SerializeField] private float mouseSensitivity = 180f;
    [SerializeField] private float minPitch = -35f;
    [SerializeField] private float maxPitch = 60f;
    [Tooltip("Personagem que a câmera acompanha.")]
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 followOffset = new Vector3(0f, 1.4f, -5f);

    private float pitch;
    private float yaw;

    private void Awake()
    {
        var primary = GetComponent<CameraController>();
        if (primary != null && primary.enabled) { enabled = false; return; }
        mouseSensitivity *= PlayerPrefs.GetFloat("BM.MouseSensitivity", 1f);
        if (target == null)
        {
            GameObject player = GameObject.FindWithTag("Player");
            target = player != null ? player.transform : null;
        }

        Vector3 initialAngles = transform.eulerAngles;
        yaw = initialAngles.y;
        pitch = NormalizeAngle(initialAngles.x);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        if ((JournalUI.Instance != null && JournalUI.Instance.IsReading) || PickupToastUI.IsOpen || Act2Inventory.IsOpen)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else if (Input.GetMouseButtonDown(0))
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity * Time.deltaTime;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity * Time.deltaTime;

        yaw += mouseX;
        pitch = Mathf.Clamp(pitch - mouseY, minPitch, maxPitch);
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            return;
        }

        Quaternion orbitRotation = Quaternion.Euler(0f, yaw, 0f);
        transform.position = target.position + orbitRotation * followOffset;
        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    private static float NormalizeAngle(float angle)
    {
        return angle > 180f ? angle - 360f : angle;
    }
}
