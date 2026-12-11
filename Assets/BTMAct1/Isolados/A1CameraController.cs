using System.Collections.Generic;
using UnityEngine;

public class A1CameraController : MonoBehaviour
{
    [Header("Alvo e Distância")]
    public Transform target;
    public float distance = 5f;
    public float heightOffset = 1.5f;
    [Header("Sensibilidade e Limites")]
    public float mouseSensitivity = 3f;
    public float minPitch = -20f;
    public float maxPitch = 60f;
    [Header("Acabamento da câmera")]
    [SerializeField, Min(.01f)]
    private float orbitSmoothTime = .055f;
    [SerializeField, Min(.1f)]
    private float collisionRadius = .3f;
    [SerializeField]
    private LayerMask obstructionLayers = ~0;
    private readonly RaycastHit[] obstructionHits = new RaycastHit[32];
    private float smoothYaw, smoothPitch, yawVelocity, pitchVelocity;
    private float currentDistance, distanceVelocity, currentHeight, heightVelocity;
    private Camera viewCamera;
    private A1PlayerController player;
    private float baseFieldOfView;
    private Transform cachedTarget;
    private float acceptInputAfter;
    private A1CombatLockOn combatLock;
    private bool wasLocked;
    private bool useInteriorClearance;
    private readonly List<Renderer> closeHiddenMeshes = new List<Renderer>();
    private float yaw = 0f;
    private float pitch = 0f;

    public void ConfigureInterior(float radius)
    {
        collisionRadius = radius;
        useInteriorClearance = true;
    }

    public void SyncOrbitToCurrentTransform()
    {
        Vector3 angles = transform.eulerAngles;
        yaw = angles.y;
        pitch = angles.x > 180f ? angles.x - 360f : angles.x;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        smoothYaw = yaw;
        smoothPitch = pitch;
        yawVelocity = pitchVelocity = distanceVelocity = heightVelocity = 0;
        currentDistance = distance;
        currentHeight = heightOffset;
        acceptInputAfter = Time.unscaledTime + .2f;
    }

    void Start()
    {
        mouseSensitivity *= PlayerPrefs.GetFloat("BM.MouseSensitivity", 1f);
        SyncOrbitToCurrentTransform();
        viewCamera = GetComponent<Camera>();
        if (viewCamera != null)
            baseFieldOfView = viewCamera.fieldOfView;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void LateUpdate()
    {
        if (cachedTarget != target) RestoreCloseMeshes();
        if (target == null)
            return;
        // Se o jornal estiver aberto, libera o cursor do mouse e congela a câmera
        if (A1PlayerController.IsGameplayBlocked)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            return;
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        if (cachedTarget != target)
        {
            cachedTarget = target;
            player = target.GetComponent<A1PlayerController>();
            combatLock = target.GetComponent<A1CombatLockOn>();
        }

        if (combatLock == null)
            combatLock = target.GetComponent<A1CombatLockOn>();
        A1EnemyHealth lockedTarget = combatLock != null ? combatLock.Target : null;
        bool locked = lockedTarget != null;
        if (wasLocked && !locked)
        {
            // Continue from the displayed orbit without snapping on release.
            yaw = smoothYaw;
            pitch = smoothPitch;
            yawVelocity = pitchVelocity = 0;
            acceptInputAfter = Time.unscaledTime + 0.12f;
        }

        wasLocked = locked;
        float desiredDistance = distance;
        if (locked)
        {
            Vector3 toEnemy = lockedTarget.AimPoint - (target.position + Vector3.up * heightOffset);
            float planarDistance = new Vector2(toEnemy.x, toEnemy.z).magnitude;
            if (planarDistance > 0.01f)
                yaw = Mathf.Atan2(toEnemy.x, toEnemy.z) * Mathf.Rad2Deg;
            pitch = 11f - Mathf.Atan2(toEnemy.y, Mathf.Max(0.1f, planarDistance)) * Mathf.Rad2Deg;
            desiredDistance += Mathf.Clamp(planarDistance * 0.2f, 0f, useInteriorClearance ? .9f : 2f);
        }
        else if (Time.unscaledTime >= acceptInputAfter)
        {
            yaw += Input.GetAxis("Mouse X") * mouseSensitivity;
            pitch -= Input.GetAxis("Mouse Y") * mouseSensitivity;
        }

        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        float smoothTime = locked ? Mathf.Max(0.12f, orbitSmoothTime) : orbitSmoothTime;
        smoothYaw = Mathf.SmoothDampAngle(smoothYaw, yaw, ref yawVelocity, smoothTime);
        smoothPitch = Mathf.SmoothDampAngle(smoothPitch, pitch, ref pitchVelocity, smoothTime);
        Quaternion rotation = Quaternion.Euler(smoothPitch, smoothYaw, 0);
        float crouchOffset = player != null && player.IsCrouching ? .5f : 0f;
        currentHeight = Mathf.SmoothDamp(currentHeight, heightOffset - crouchOffset, ref heightVelocity, .12f);
        Vector3 targetPosition = target.position + Vector3.up * currentHeight;
        Vector3 backwards = -(rotation * Vector3.forward);
        float safeDistance = desiredDistance;
        int count = Physics.SphereCastNonAlloc(targetPosition, collisionRadius, backwards, obstructionHits, desiredDistance, obstructionLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            var hit = obstructionHits[i];
            if (hit.transform == target || hit.transform.IsChildOf(target))
                continue;
            // A released item is no longer under the player hierarchy. Small
            // throwable props must not collapse the camera boom as they pass it.
            // Check the owning body so untagged child colliders are covered too.
            var body = hit.collider.attachedRigidbody;
            if (body != null && body.CompareTag("Throwable"))
                continue;
            safeDistance = Mathf.Min(safeDistance, Mathf.Max(.08f, hit.distance - .08f));
        }

        // Retract immediately at walls; ease back out after the obstruction clears.
        if (safeDistance < currentDistance)
        {
            currentDistance = safeDistance;
            distanceVelocity = 0f;
        }
        else
            currentDistance = Mathf.SmoothDamp(currentDistance, safeDistance, ref distanceVelocity, .18f);
        if (useInteriorClearance) UpdateCloseVisibility();
        Vector3 finalPosition = targetPosition + backwards * currentDistance;
        if (viewCamera != null)
        {
            bool running = player != null && player.IsMoving() && !player.IsCrouching && Input.GetKey(KeyCode.LeftShift);
            viewCamera.fieldOfView = Mathf.Lerp(viewCamera.fieldOfView, baseFieldOfView + (running ? 3f : 0f), 1f - Mathf.Exp(-5f * Time.deltaTime));
        }

        transform.rotation = rotation;
        transform.position = finalPosition;
    }

    private void UpdateCloseVisibility()
    {
        if (currentDistance > .65f)
        {
            RestoreCloseMeshes();
            return;
        }
        if (currentDistance >= .46f || closeHiddenMeshes.Count != 0) return;
        foreach (var mesh in target.GetComponentsInChildren<Renderer>())
        {
            if (mesh is not (SkinnedMeshRenderer or MeshRenderer) || !mesh.enabled || mesh.forceRenderingOff) continue;
            mesh.forceRenderingOff = true;
            closeHiddenMeshes.Add(mesh);
        }
    }

    private void RestoreCloseMeshes()
    {
        foreach (var mesh in closeHiddenMeshes)
            if (mesh != null) mesh.forceRenderingOff = false;
        closeHiddenMeshes.Clear();
    }

    private void OnDisable() => RestoreCloseMeshes();

    private void OnApplicationFocus(bool focused)
    {
        if (focused)
            acceptInputAfter = Time.unscaledTime + .2f;
    }
}
