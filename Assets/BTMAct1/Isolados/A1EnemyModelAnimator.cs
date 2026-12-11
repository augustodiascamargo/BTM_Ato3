using UnityEngine;
using UnityEngine.AI;

public class A1EnemyModelAnimator : MonoBehaviour
{
    [SerializeField]
    private RuntimeAnimatorController locomotionController;
    [SerializeField]
    private float runBlendSpeed = 3.5f;
    [SerializeField]
    private float animationDampTime = 0.18f;
    private NavMeshAgent agent;
    private Animator animator;
    private bool visualAlignedToGround;
    private Transform visualRoot;
    private Vector3 visualBasePosition;
    private Quaternion visualBaseRotation;
    private Vector3 visualBaseScale;
    private static readonly int SpeedHash = Animator.StringToHash("Speed");

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            Debug.LogError("O inimigo não tem uma malha filha. O visual de segurança foi mantido.", this);
            return;
        }

        foreach (Renderer modelRenderer in renderers)
        {
            if (modelRenderer.gameObject == gameObject)
                continue;
            modelRenderer.enabled = true;
            modelRenderer.gameObject.SetActive(true);
        }

        // Esconde o cubo de teste somente depois de confirmar que o modelo tem malhas para exibir.
        MeshRenderer placeholderRenderer = GetComponent<MeshRenderer>();
        bool hasChildRenderer = false;
        foreach (Renderer modelRenderer in renderers)
        {
            if (modelRenderer.gameObject != gameObject)
            {
                hasChildRenderer = true;
                break;
            }
        }

        if (placeholderRenderer != null && hasChildRenderer)
            placeholderRenderer.enabled = false;
        animator = GetComponentInChildren<Animator>(true);
        if (animator != null)
        {
            if (locomotionController != null)
                animator.runtimeAnimatorController = locomotionController;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            CombatAnimationDriver.Ensure(gameObject);
        }
        else
        {
            Debug.LogWarning("A malha do inimigo não contém um Animator.", this);
        }
    }

    private void Update()
    {
        if (animator == null || agent == null || !agent.enabled || !agent.isOnNavMesh)
            return;
        float blend = runBlendSpeed > 0f ? Mathf.Clamp01(agent.velocity.magnitude / runBlendSpeed) : 0f;
        animator.SetFloat(SpeedHash, blend, animationDampTime, Time.deltaTime);
    }

    private void LateUpdate()
    {
        if (visualRoot == null)
            visualRoot = FindVisualRoot();
        if (visualRoot == null)
            return;
        if (!visualAlignedToGround)
        {
            AlignVisualToGround();
            if (!visualAlignedToGround)
                return;
            visualBasePosition = visualRoot.localPosition;
            visualBaseRotation = visualRoot.localRotation;
            visualBaseScale = visualRoot.localScale;
        }

        AnimateVisual();
    }

    private Transform FindVisualRoot()
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        foreach (Renderer modelRenderer in renderers)
        {
            if (modelRenderer.transform == transform)
                continue;
            Transform current = modelRenderer.transform;
            while (current.parent != null && current.parent != transform)
                current = current.parent;
            if (current.parent == transform)
                return current;
        }

        return null;
    }

    private void AlignVisualToGround()
    {
        Bounds visualBounds = default;
        bool hasVisualBounds = false;
        Renderer[] renderers = visualRoot.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer modelRenderer in renderers)
        {
            if (!modelRenderer.enabled)
                continue;
            if (!hasVisualBounds)
            {
                visualBounds = modelRenderer.bounds;
                hasVisualBounds = true;
            }
            else
            {
                visualBounds.Encapsulate(modelRenderer.bounds);
            }
        }

        if (!hasVisualBounds)
            return;
        Collider groundReference = GetComponent<Collider>();
        float groundY = groundReference != null ? groundReference.bounds.min.y : transform.position.y - (agent != null ? agent.baseOffset : 0f);
        Vector3 localPosition = visualRoot.localPosition;
        float parentScaleY = visualRoot.parent.lossyScale.y;
        if (Mathf.Abs(parentScaleY) > 0.0001f)
            localPosition.y += (groundY - visualBounds.min.y) / parentScaleY;
        visualRoot.localPosition = localPosition;
        visualAlignedToGround = true;
    }

    private void AnimateVisual()
    {
        // Skeletal clips already contain breathing and foot motion. Extra root bobbing
        // made grounded guards float and distorted their silhouette.
        if (animator != null && animator.isHuman && animator.runtimeAnimatorController != null)
            return;
        float speed = agent != null ? agent.velocity.magnitude : 0f;
        float moveAmount = runBlendSpeed > 0f ? Mathf.Clamp01(speed / runBlendSpeed) : 0f;
        float phase = Time.time * (2.2f + moveAmount * 6f);
        Vector3 localVelocity = agent != null ? transform.InverseTransformDirection(agent.velocity) : Vector3.zero;
        float forwardLean = runBlendSpeed > 0f ? Mathf.Clamp(localVelocity.z / runBlendSpeed, -1f, 1f) * 3f : 0f;
        float sideLean = runBlendSpeed > 0f ? Mathf.Clamp(localVelocity.x / runBlendSpeed, -1f, 1f) * -4f : 0f;
        Vector3 position = visualBasePosition;
        position.y += Mathf.Sin(phase) * Mathf.Lerp(0.008f, 0.022f, moveAmount);
        visualRoot.localPosition = position;
        visualRoot.localRotation = visualBaseRotation * Quaternion.Euler(-forwardLean, 0f, sideLean);
        Vector3 scale = visualBaseScale;
        scale.y *= 1f + Mathf.Sin(Time.time * 2.2f) * 0.006f;
        visualRoot.localScale = scale;
    }
}
