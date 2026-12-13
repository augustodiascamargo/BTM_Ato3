using System.Collections;
using UnityEngine;

/// <summary>
/// Ajusta guardas e trabalhadores ao jogador quando a cena começa:
/// 1) mesma altura do jogador (vezes heightRatio), medida pelos ossos do esqueleto;
/// 2) pés apoiados no chão (base da cápsula do personagem).
/// Roda depois do alinhamento do EnemyModelAnimator, que usa caixas de contorno e afundava o corpo.
/// </summary>
public sealed class Act3CharacterFit : MonoBehaviour
{
    [SerializeField] float heightRatio = 1f;
    [Tooltip("Ligado: mesma altura do jogador (× heightRatio), como os guardas da fábrica. " +
             "Desligado: usa fixedHeight (ou mantém o tamanho do modelo se fixedHeight = 0).")]
    [SerializeField] bool matchPlayerHeight = true;
    [Tooltip("Altura em metros quando matchPlayerHeight está desligado. 0 = tamanho original do modelo.")]
    [SerializeField] float fixedHeight = 0f;

    public float HeightRatio { get => heightRatio; set => heightRatio = value; }

    IEnumerator Start()
    {
        // Espera o Animator posar o esqueleto e o EnemyModelAnimator fazer o alinhamento dele.
        yield return null;
        yield return null;

        Animator own = GetComponentInChildren<Animator>();
        if (own == null)
            yield break;

        float target = matchPlayerHeight ? PlayerHeight() : fixedHeight;
        float current = Height(own);
        if (target > 0.05f && current > 0.05f)
        {
            transform.localScale *= target * heightRatio / current;
            Physics.SyncTransforms();
        }

        GroundFeet(own);
    }

    void GroundFeet(Animator own)
    {
        Collider body = GetComponent<Collider>();
        if (body == null)
            return;
        float groundY = body.bounds.min.y;
        float soleY = SoleY(own);
        if (float.IsNaN(soleY))
            return;
        own.transform.position += Vector3.up * (groundY - soleY);
    }

    // Altura do jogador medida no começo da cena (de pé). Quem nasce depois (brigas do alarme, reforços)
    // usa esse valor: medir na hora pegava a Elisa agachada e os personagens nasciam pequenos demais.
    static float standingHeight;
    static UnityEngine.SceneManagement.Scene standingScene; // compara a cena inteira (o handle virou SceneHandle no Unity 6.5)

    static float PlayerHeight()
    {
        UnityEngine.SceneManagement.Scene scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (standingScene == scene && standingHeight > 0.05f)
            return standingHeight;
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
            return 0f;
        Animator animator = player.GetComponentInChildren<Animator>();
        if (animator == null)
            animator = player.GetComponentInParent<Animator>();
        float h = animator != null && animator.isHuman ? Height(animator) : RendererHeight(player);
        if (h > 0.05f && !IsCrouching(player))
        {
            standingHeight = h;
            standingScene = scene;
        }
        return h;
    }

    static bool IsCrouching(GameObject player)
    {
        var controller = player.GetComponent<PlayerController>();
        return controller != null && controller.IsCrouching;
    }

    /// <summary>Altura aproximada: do solado até o topo da cabeça, pelos ossos humanoides.</summary>
    static float Height(Animator animator)
    {
        if (!animator.isHuman)
            return RendererHeight(animator.gameObject);
        Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
        float sole = SoleY(animator);
        if (head == null || float.IsNaN(sole))
            return RendererHeight(animator.gameObject);
        // Osso da cabeça fica perto do queixo/nuca; o topo fica ~12% acima.
        return (head.position.y - sole) * 1.12f;
    }

    static float SoleY(Animator animator)
    {
        if (!animator.isHuman)
            return float.NaN;
        Transform left = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
        Transform right = animator.GetBoneTransform(HumanBodyBones.RightFoot);
        Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
        if (left == null || right == null || head == null)
            return float.NaN;
        float ankle = Mathf.Min(left.position.y, right.position.y);
        // Tornozelo fica ~5% da altura acima do solado.
        float approxHeight = (head.position.y - ankle) * 1.17f;
        return ankle - approxHeight * 0.05f;
    }

    static float RendererHeight(GameObject root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<SkinnedMeshRenderer>();
        if (renderers.Length == 0)
            return 0f;
        Bounds b = renderers[0].bounds;
        foreach (Renderer r in renderers)
            b.Encapsulate(r.bounds);
        return b.size.y;
    }
}
