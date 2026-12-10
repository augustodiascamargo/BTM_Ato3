using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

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
        }
        if (!factory) ReplaceCleaner();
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
            return "TrabalhadoraFabrica";
        }
        if (guard) return MuseumGuards[museumGuardIndex++ % MuseumGuards.Length];
        return null; // o Ethan do museu já é o modelo do time (Act2EthanPlayerVisual)
    }

    static void Swap(Animator animator, string model, float ratio)
    {
        GameObject prefab = TeamCharacterLibrary.Get(model);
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
        GameObject prefab = TeamCharacterLibrary.Get("Faxineira");
        if (prefab == null) return;
        foreach (Renderer r in cleaner.GetComponentsInChildren<Renderer>()) r.enabled = false;
        var marker = new GameObject(TeamModelSwap.SwappedName);
        marker.transform.SetParent(cleaner.transform, false);
        GameObject model = Instantiate(prefab, cleaner.transform, false);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        foreach (var fit in model.GetComponentsInChildren<Act3CharacterFit>()) Destroy(fit);
        Animator animator = model.GetComponent<Animator>();
        animator.Update(0f);
        Bounds b = TeamModelSwap.VisualBounds(model.transform);
        if (b.size.y > 0.05f) model.transform.localScale *= 1.62f / b.size.y; // altura de uma pessoa no museu
        animator.Update(0f);
        b = TeamModelSwap.VisualBounds(model.transform);
        model.transform.position += Vector3.up * (cleaner.transform.position.y - b.min.y);
    }
}
