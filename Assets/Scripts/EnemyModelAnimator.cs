using UnityEngine;
using UnityEngine.AI;

/// <summary>Configura a malha do inimigo presente na cena e sincroniza o blend de locomoção com a NavMesh.</summary>
public class EnemyModelAnimator : MonoBehaviour
{
    [SerializeField] private RuntimeAnimatorController locomotionController;
    [SerializeField] private float runBlendSpeed = 3.5f;
    [SerializeField] private float animationDampTime = 0.18f;

    private NavMeshAgent agent;
    private Animator animator;
    private bool visualAlignedToGround;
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
        }
        else
        {
            Debug.LogWarning("A malha do inimigo não contém um Animator.", this);
        }
    }

    private void Update()
    {
        if (animator == null || agent == null)
            return;

        float blend = runBlendSpeed > 0f
            ? Mathf.Clamp01(agent.velocity.magnitude / runBlendSpeed)
            : 0f;

        animator.SetFloat(SpeedHash, blend, animationDampTime, Time.deltaTime);
    }

    private void LateUpdate()
    {
        if (visualAlignedToGround)
            return;

        Transform visualRoot = null;
        Bounds visualBounds = default;
        bool hasVisualBounds = false;

        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        foreach (Renderer modelRenderer in renderers)
        {
            if (modelRenderer.transform == transform || !modelRenderer.enabled)
                continue;

            Transform current = modelRenderer.transform;
            while (current.parent != null && current.parent != transform)
                current = current.parent;

            if (current.parent != transform)
                continue;

            if (visualRoot == null)
                visualRoot = current;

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

        if (visualRoot == null || !hasVisualBounds)
            return;

        Collider groundReference = GetComponent<Collider>();
        float groundY = groundReference != null
            ? groundReference.bounds.min.y
            : transform.position.y - (agent != null ? agent.baseOffset : 0f);

        Vector3 localPosition = visualRoot.localPosition;
        float parentScaleY = visualRoot.parent.lossyScale.y;
        if (Mathf.Abs(parentScaleY) > 0.0001f)
            localPosition.y += (groundY - visualBounds.min.y) / parentScaleY;

        visualRoot.localPosition = localPosition;
        visualAlignedToGround = true;
    }
}
