using UnityEngine;

public class EnemyVision : MonoBehaviour
{
    [Header("Alvo")]
    [SerializeField] private Transform player;
    [SerializeField] private float playerTargetHeight = 1f;

    [Header("Campo de visão")]
    [SerializeField] private float eyeHeight = 1.5f;
    [SerializeField, Range(1f, 360f)] private float viewAngle = 220f;
    [SerializeField] private float viewDistance = 9f;

    [Tooltip("Deixe Everything para detectar o Player e paredes.")]
    [SerializeField] private LayerMask visionLayers = ~0;

    public bool CanSeePlayer { get; private set; }

    private bool sawPlayerLastFrame;
    private CharacterController playerController;
    private Transform playerHead, playerChest;
    private Transform playerPartsOwner;
    private Transform ownHead;
    private bool ownHeadSearched;
    private readonly RaycastHit[] rayHits = new RaycastHit[16];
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
        if (Act2HidingSpot.IsHidden)
            return false;
        if (player == null)
            return false;

        if (playerPartsOwner != player)
            CachePlayerParts();

        Vector3 eyePosition = EyePosition();

        Vector3 chest, head;
        if (playerHead != null && playerChest != null)
        {
            head = playerHead.position;
            chest = playerChest.position;
        }
        else if (playerController != null)
        {
            Bounds body = playerController.bounds;
            chest = body.center;
            head = new Vector3(body.center.x, body.max.y - body.size.y * 0.12f, body.center.z);
        }
        else
        {
            chest = player.position + Vector3.up * playerTargetHeight;
            head = chest;
        }

        Vector3 directionToPlayer = chest - eyePosition;

        if (directionToPlayer.magnitude > viewDistance)
            return false;

        Vector3 horizontalDirection = Vector3.ProjectOnPlane(
            directionToPlayer,
            Vector3.up
        ).normalized;

        if (horizontalDirection.sqrMagnitude < 0.001f)
            return false;

        float angleToPlayer = Vector3.Angle(
            transform.forward,
            horizontalDirection
        );

        if (angleToPlayer > viewAngle * 0.5f)
            return false;

        return HasLineOfSight(eyePosition, chest) || HasLineOfSight(eyePosition, head);
    }

    private Vector3 EyePosition()
    {
        if (!ownHeadSearched)
        {
            ownHeadSearched = true;
            Animator own = GetComponentInChildren<Animator>();
            if (own != null && own.isHuman)
                ownHead = own.GetBoneTransform(HumanBodyBones.Head);
        }
        if (ownHead != null && ownHead.gameObject.activeInHierarchy)
            return ownHead.position + Vector3.up * 0.06f;
        return transform.position + Vector3.up * eyeHeight;
    }

    private void CachePlayerParts()
    {
        playerPartsOwner = player;
        playerController = player.GetComponent<CharacterController>();
        if (playerController == null)
            playerController = player.GetComponentInChildren<CharacterController>();

        playerHead = playerChest = null;
        Animator animator = player.GetComponent<Animator>();
        if (animator == null)
            animator = player.GetComponentInChildren<Animator>();
        if (animator != null && animator.isHuman)
        {
            playerHead = animator.GetBoneTransform(HumanBodyBones.Head);
            playerChest = animator.GetBoneTransform(HumanBodyBones.UpperChest);
            if (playerChest == null) playerChest = animator.GetBoneTransform(HumanBodyBones.Chest);
            if (playerChest == null) playerChest = animator.GetBoneTransform(HumanBodyBones.Spine);
        }
    }

    private bool HasLineOfSight(Vector3 from, Vector3 to)
    {
        Vector3 delta = to - from;
        float distance = delta.magnitude;
        if (distance < 0.01f)
            return true;
        Vector3 direction = delta / distance;
        return !Blocked(from, direction, distance) && !Blocked(to, -direction, distance);
    }

    private bool Blocked(Vector3 origin, Vector3 direction, float distance)
    {
        int count = Physics.RaycastNonAlloc(origin, direction, rayHits, distance, visionLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Transform hit = rayHits[i].collider.transform;
            if (hit == player || hit.IsChildOf(player) || hit == transform || hit.IsChildOf(transform))
                continue;
            if (hit.GetComponentInParent<EnemyVision>() != null || hit.GetComponentInParent<EnemyHealth>() != null)
                continue;
            return true;
        }
        return false;
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 eyePosition = Application.isPlaying ? EyePosition() : transform.position + Vector3.up * eyeHeight;
        float halfAngle = viewAngle * 0.5f;

        Vector3 leftDirection =
            Quaternion.Euler(0f, -halfAngle, 0f) * transform.forward;

        Vector3 rightDirection =
            Quaternion.Euler(0f, halfAngle, 0f) * transform.forward;

        Gizmos.color = CanSeePlayer ? Color.red : Color.yellow;

        Gizmos.DrawWireSphere(eyePosition, viewDistance);

        Gizmos.DrawLine(
            eyePosition,
            eyePosition + leftDirection * viewDistance
        );

        Gizmos.DrawLine(
            eyePosition,
            eyePosition + rightDirection * viewDistance
        );

        Gizmos.DrawLine(
            eyePosition,
            eyePosition + transform.forward * viewDistance
        );
    }
}
