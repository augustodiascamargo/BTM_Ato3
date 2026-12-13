using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.AI;

/// <summary>
/// Jogo completo: no Ato 2 os guardas, a faxineira, os trabalhadores e a Elisa eram bonecos de teste
/// (HumanM/HumanF) ou formas simples. Este instalador troca cada um pelo modelo do time usado no Ato 3
/// (TeamCharacterLibrary), sem mexer na IA nem nas animações do time. Como os NPCs da Segunda Parte só
/// nascem quando a fábrica começa, a busca se repete enquanto a cena estiver aberta.
/// </summary>
public sealed class Act2TeamCharacters : MonoBehaviour
{
    const string MuseumScene = "Primeira Parte";
    const string FactoryScene = "Segunda Parte";

    static readonly string[] MuseumGuards = { "GuardaMuseu1", "GuardaMuseu2", "GuardaMuseu3" };
    // Os mesmos seguranças do museu do Ato 1 (o museu é o mesmo; antes o Ato 2 usava outro modelo, mais caricato).
    const string ActOnePrefix = "Ato1:";
    static readonly string[] ActOneMuseumGuards = { "Guarda", "Guarda2" };
    static readonly string[] FactoryGuards = { "GuardaFabrica1", "GuardaFabrica2", "GuardaFabrica3" };

    int museumGuardIndex, factoryGuardIndex;
    bool factory;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != MuseumScene && scene.name != FactoryScene) return;
        if (TeamCharacterLibrary.Instance == null)
        {
            Debug.LogWarning("Act2TeamCharacters: falta Resources/TeamCharacterLibrary (rode '5. Importar personagens').");
            return;
        }
        var go = new GameObject("Personagens_Do_Time");
        SceneManager.MoveGameObjectToScene(go, scene);
        go.AddComponent<Act2TeamCharacters>().factory = scene.name == FactoryScene;
    }

    IEnumerator Start()
    {
        // Os scripts do Ato 2 criam guardas e a faxineira no carregamento; a fábrica cria tudo depois da introdução.
        yield return null;
        while (true)
        {
            Scan();
            yield return new WaitForSecondsRealtime(0.5f);
        }
    }

    void Scan()
    {
        foreach (Animator found in FindObjectsByType<Animator>(FindObjectsInactive.Exclude))
        {
            if (!TeamModelSwap.HasDummyModel(found)) continue;
            Animator animator = TeamModelSwap.Driver(found);
            if (TeamModelSwap.IsSwapped(animator) || !TeamModelSwap.HasDummyModel(animator)) continue;
            string model = Pick(animator, out float ratio);
            if (model != null) Swap(animator, model, ratio);
            // Trabalhadoras paradas da fábrica: longe de barris e caixotes (a saia atravessava os objetos).
            if (factory && model != null && model.StartsWith("Trabalhadora"))
                BTMNpcClearance.PushOutOfProps(animator.GetComponentInParent<NavMeshAgent>() != null
                    ? animator.GetComponentInParent<NavMeshAgent>().transform : animator.transform);
        }
        if (!factory) { ReplaceCleaner(); SwapEthan(); }
    }

    /// <summary>
    /// O Ethan do museu usava um rig antigo (ossos desproporcionais, corpo sumindo). Entra o mesmo Ethan do Ato 1
    /// (Act1EthanLook: mesmo rosto e texturas; antes entrava outro modelo e o rosto mudava de um ato para o outro).
    /// Sem ele, cai no modelo da biblioteca do time. Altura média dos guardas da cena e pés na base da cápsula.
    /// </summary>
    void SwapEthan()
    {
        PlayerController player = FindAnyObjectByType<PlayerController>();
        if (player == null) return;
        Animator animator = player.GetComponent<Animator>();
        if (animator == null || !animator.isHuman || TeamModelSwap.IsSwapped(animator)) return;
        GameObject template = Act1EthanLook.CreateTemplate(player.transform.position + Vector3.down * 500f);
        GameObject prefab = template != null ? template : TeamCharacterLibrary.Get("Ethan");
        if (prefab == null) return;
        float total = 0f; int count = 0;
        foreach (MuseumGuard guard in FindObjectsByType<MuseumGuard>(FindObjectsInactive.Exclude))
        {
            Animator body = guard.GetComponentInChildren<Animator>();
            if (body == null) continue;
            Transform model = body.transform.Find(TeamModelSwap.SwappedName);
            Animator measured = model != null ? model.GetComponent<Animator>() : body;
            if (TeamModelSwap.FeetAndHead(measured, out float f, out float h) && h - f > 0.5f) { total += h - f; count++; }
        }
        float height = count > 0 ? total / count * 1.03f : 1.36f;
        CharacterController cc = player.GetComponent<CharacterController>();
        float foot = cc != null ? cc.bounds.min.y : player.transform.position.y;
        GameObject swapped = TeamModelSwap.Apply(animator, prefab, 1f, height, foot);
        // A cópia temporária do Ato 1 só serviu de molde para o Apply.
        if (template != null) Destroy(template);
        if (swapped == null) return;
        foreach (Renderer r in swapped.GetComponentsInChildren<Renderer>()) r.SetPropertyBlock(null);
    }

    string Pick(Animator animator, out float ratio)
    {
        ratio = 1f;
        bool player = animator.GetComponentInParent<PlayerController>() != null;
        bool guard = animator.GetComponentInParent<MuseumGuard>() != null || animator.GetComponentInParent<MuseumPassiveGuard>() != null;
        if (factory)
        {
            if (player) { ratio = 0.92f; return "Elisa"; }
            if (guard) return FactoryGuards[factoryGuardIndex++ % FactoryGuards.Length];
            ratio = 0.94f;
            // Tecelagem (modelo do time de 03/12) na sala das linhas e no portão; a trabalhadora da
            // metalurgia (npc-fabrica) na sala das máquinas, para as três não ficarem iguais.
            return animator.name.Contains("máquinas") ? "TrabalhadoraFabrica" : "TrabalhadoraTextil";
        }
        if (guard)
        {
            int i = museumGuardIndex++;
            string actOne = ActOneMuseumGuards[i % ActOneMuseumGuards.Length];
            return ActOneModel(actOne) != null ? ActOnePrefix + actOne : MuseumGuards[i % MuseumGuards.Length];
        }
        return null; // o Ethan do museu já é o modelo do time (Act2EthanPlayerVisual)
    }

    /// <summary>Modelo do Ato 1 (Resources/OfficialMuseum/Personagens) com avatar humanoide válido, ou nulo.</summary>
    static GameObject ActOneModel(string name)
    {
        GameObject prefab = Resources.Load<GameObject>("OfficialMuseum/Personagens/" + name);
        return prefab != null && prefab.TryGetComponent<Animator>(out var a) && a.avatar != null &&
            a.avatar.isHuman && a.avatar.isValid ? prefab : null;
    }

    static void Swap(Animator animator, string model, float ratio)
    {
        GameObject prefab = model.StartsWith(ActOnePrefix)
            ? ActOneModel(model.Substring(ActOnePrefix.Length))
            : TeamCharacterLibrary.Get(model);
        GameObject swapped = prefab != null ? TeamModelSwap.Apply(animator, prefab, ratio) : null;
        if (swapped == null) return;
        // Tira o tom aplicado aos bonecos (MaterialPropertyBlock) das malhas novas.
        foreach (Renderer r in swapped.GetComponentsInChildren<Renderer>()) r.SetPropertyBlock(null);
    }

    /// <summary>A faxineira do museu era cápsula, esfera e cubo: entra o modelo do time, parado no lugar dela.</summary>
    void ReplaceCleaner()
    {
        GameObject cleaner = GameObject.Find("Faxineira_Final");
        if (cleaner == null || cleaner.transform.Find(TeamModelSwap.SwappedName) != null) return;
        GameObject library = TeamCharacterLibrary.Get("Faxineira");
        // A mesma faxineira do Ato 1 (texturas oldlady_*): a do Ato 3 aparecia escura, com textura quebrada,
        // e a personagem mudava de um ato para o outro. A do Ato 3 fica só como reserva.
        GameObject actOne = Resources.Load<GameObject>("OfficialMuseum/Personagens/Faxineira");
        bool useActOne = actOne != null && actOne.TryGetComponent<Animator>(out var actOneAnimator) &&
            actOneAnimator.avatar != null && actOneAnimator.avatar.isHuman;
        GameObject prefab = useActOne ? actOne : library;
        if (prefab == null) return;
        foreach (Renderer r in cleaner.GetComponentsInChildren<Renderer>()) r.enabled = false;
        var marker = new GameObject(TeamModelSwap.SwappedName);
        marker.transform.SetParent(cleaner.transform, false);
        GameObject model = Instantiate(prefab, cleaner.transform, false);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        foreach (var fit in model.GetComponentsInChildren<Act3CharacterFit>()) Destroy(fit);
        Animator animator = model.GetComponent<Animator>();
        if (animator.runtimeAnimatorController == null && library != null &&
            library.TryGetComponent<Animator>(out var libraryAnimator))
            animator.runtimeAnimatorController = libraryAnimator.runtimeAnimatorController; // parada (Idle) humanoide
        animator.applyRootMotion = false;
        animator.Update(0f);
        Bounds b = TeamModelSwap.VisualBounds(model.transform);
        if (b.size.y > 0.05f) model.transform.localScale *= 1.62f / b.size.y; // altura de uma pessoa no museu
        animator.Update(0f);
        // Pés no chão pelo osso do pé (a caixa da malha ainda está velha logo depois de escalar e afundava 40 cm).
        float ground = cleaner.transform.position.y;
        Vector3 from = cleaner.transform.position + Vector3.up * 1.5f;
        foreach (RaycastHit hit in Physics.RaycastAll(from, Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore))
            if (!hit.collider.transform.IsChildOf(cleaner.transform) && (ground == cleaner.transform.position.y || hit.point.y > ground))
                ground = hit.point.y;
        if (TeamModelSwap.FeetAndHead(animator, out float foot, out _))
            model.transform.position += Vector3.up * (ground + 0.08f - foot); // tornozelo ~8 cm acima do chão
    }
}
