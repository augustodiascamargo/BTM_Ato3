using UnityEngine;

public class CameraController : MonoBehaviour
{
    [Header("Alvo e Distância")]
    public Transform target;
    public float distance = 5f;
    public float heightOffset = 1.5f;

    [Header("Sensibilidade e Limites")]
    public float mouseSensitivity = 3f;
    public float minPitch = -20f;
    public float maxPitch = 60f;

    private float yaw = 0f;
    private float pitch = 0f;

    public void SyncOrbitToCurrentTransform()
    {
        Vector3 angles = transform.eulerAngles;
        yaw = angles.y;
        pitch = angles.x > 180f ? angles.x - 360f : angles.x;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
    }

    void Start()
    {
        mouseSensitivity *= PlayerPrefs.GetFloat("BM.MouseSensitivity", 1f);
        Vector3 angles = transform.eulerAngles;
        yaw = angles.y;
        pitch = angles.x;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void LateUpdate()
    {
        if (target == null) return;

        // Se o jornal estiver aberto, libera o cursor do mouse e congela a câmera
        if ((JournalUI.Instance != null && JournalUI.Instance.IsReading) || PickupToastUI.IsOpen)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            return;
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        yaw += Input.GetAxis("Mouse X") * mouseSensitivity;
        pitch -= Input.GetAxis("Mouse Y") * mouseSensitivity;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0);
        PlayerController playerController = target.GetComponent<PlayerController>();
        float crouchOffset = playerController != null && playerController.IsCrouching ? 0.5f : 0f;
        Vector3 targetPosition = target.position + Vector3.up * (heightOffset - crouchOffset);
        Vector3 finalPosition = targetPosition - (rotation * Vector3.forward * distance);

        transform.rotation = rotation;
        transform.position = finalPosition;
    }
}
