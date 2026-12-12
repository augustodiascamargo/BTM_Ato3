using UnityEngine;

/// <summary>
/// O Ethan "oficial" do Ato 1 (Assets/Characters/Ethan: EthanVisual + Avatar humanoide do Ethan-Rig.fbx),
/// acessível em tempo de jogo para os outros atos usarem o mesmo rosto e as mesmas texturas.
/// Fica em BTMComum/Resources/Act1EthanLook. Usado pelo Act2TeamCharacters (Ethan do museu no Ato 2).
/// </summary>
[CreateAssetMenu(menuName = "Beyond The Mirror/Ethan do Ato 1")]
public sealed class Act1EthanLook : ScriptableObject
{
    [Tooltip("Assets/Characters/Ethan/EthanVisual.prefab (malhas e ossos, sem Animator).")]
    public GameObject visual;
    [Tooltip("Avatar humanoide gerado em Ethan-Rig.fbx pelo menu Beyond The Mirror/Ethan/Integrar nas cenas do museu.")]
    public Avatar avatar;

    static Act1EthanLook cached;

    public static Act1EthanLook Instance =>
        cached != null ? cached : (cached = Resources.Load<Act1EthanLook>("Act1EthanLook"));

    /// <summary>
    /// Cria uma cópia do Ethan do Ato 1 com Animator e avatar, pronta para TeamModelSwap.Apply
    /// (que precisa de um modelo com Animator humanoide). Quem chama destrói a cópia depois.
    /// </summary>
    public static GameObject CreateTemplate(Vector3 position)
    {
        Act1EthanLook look = Instance;
        if (look == null || look.visual == null || look.avatar == null || !look.avatar.isValid || !look.avatar.isHuman)
            return null;
        GameObject template = Instantiate(look.visual, position, Quaternion.identity);
        template.name = "Ethan_Ato1_Modelo";
        Animator animator = template.GetComponent<Animator>();
        if (animator == null) animator = template.AddComponent<Animator>();
        animator.avatar = look.avatar;
        animator.applyRootMotion = false;
        animator.Rebind();
        return template;
    }
}
