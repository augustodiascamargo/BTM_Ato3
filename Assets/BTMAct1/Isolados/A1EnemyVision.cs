using UnityEngine;

public class A1EnemyVision : MonoBehaviour
{
    [Header("Alvo")]
    [SerializeField]
    private Transform player;
    [SerializeField]
    private float playerTargetHeight = 1f;
    [Header("Campo de visão")]
    [SerializeField]
    private float eyeHeight = 1.5f;
    [SerializeField, Range(1f, 360f)]
    private float viewAngle = 220f;
    [SerializeField]
    private float viewDistance = 9f;
    [SerializeField, Range(0.1f, 1f)]
    private float crouchingViewDistanceMultiplier = 0.55f;
    [SerializeField, Min(0.1f)]
    private float crouchedTargetHeight = 0.45f;
    [Tooltip("Deixe Everything para detectar o Player e paredes.")]
    [SerializeField]
    private LayerMask visionLayers = ~0;
    public bool CanSeePlayer { get; private set; }

    private bool sawPlayerLastFrame;
    private float nextPlayerSearchTime;

    private void Update()
    {
        if (player == null && Time.time >= nextPlayerSearchTime)
        {
            nextPlayerSearchTime = Time.time + 1f;
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
                player = playerObject.transform;
        }

        CanSeePlayer = CheckPlayerVisibility();
        if (CanSeePlayer && !sawPlayerLastFrame)
            Debug.Log("O inimigo viu o Player.", this);
        sawPlayerLastFrame = CanSeePlayer;
    }

    private bool CheckPlayerVisibility()
    {
        if (player == null)
            return false;
        Vector3 eyePosition = transform.position + Vector3.up * eyeHeight;
        A1PlayerController playerController = player.GetComponent<A1PlayerController>();
        bool playerIsCrouching = playerController != null && playerController.IsCrouching;
        float targetHeight = playerIsCrouching ? crouchedTargetHeight : playerTargetHeight;
        float effectiveViewDistance = playerIsCrouching ? viewDistance * crouchingViewDistanceMultiplier : viewDistance;
        Vector3 playerPosition = player.position + Vector3.up * targetHeight;
        Vector3 directionToPlayer = playerPosition - eyePosition;
        float distanceToPlayer = directionToPlayer.magnitude;
        // Player longe demais.
        if (distanceToPlayer > effectiveViewDistance)
            return false;
        // Verifica se está dentro do ângulo horizontal.
        Vector3 horizontalDirection = Vector3.ProjectOnPlane(directionToPlayer, Vector3.up).normalized;
        if (horizontalDirection.sqrMagnitude < 0.001f)
            return false;
        float angleToPlayer = Vector3.Angle(transform.forward, horizontalDirection);
        if (angleToPlayer > viewAngle * 0.5f)
            return false;
        // Uma parede bloqueia a visão.
        if (!Physics.Raycast(eyePosition, directionToPlayer.normalized, out RaycastHit hit, distanceToPlayer, visionLayers, QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        // Só enxerga se o primeiro collider atingido pertence ao Player.
        return hit.collider.transform == player || hit.collider.transform.IsChildOf(player);
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 eyePosition = transform.position + Vector3.up * eyeHeight;
        float halfAngle = viewAngle * 0.5f;
        Vector3 leftDirection = Quaternion.Euler(0f, -halfAngle, 0f) * transform.forward;
        Vector3 rightDirection = Quaternion.Euler(0f, halfAngle, 0f) * transform.forward;
        Gizmos.color = CanSeePlayer ? Color.red : Color.yellow;
        // A esfera mostra a distância máxima.
        Gizmos.DrawWireSphere(eyePosition, viewDistance);
        // As linhas mostram os limites esquerdo e direito da visão.
        Gizmos.DrawLine(eyePosition, eyePosition + leftDirection * viewDistance);
        Gizmos.DrawLine(eyePosition, eyePosition + rightDirection * viewDistance);
        Gizmos.DrawLine(eyePosition, eyePosition + transform.forward * viewDistance);
    }
}
