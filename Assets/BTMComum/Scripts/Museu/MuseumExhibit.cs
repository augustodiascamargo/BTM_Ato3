using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Peça exposta no museu: com o jogador perto, o selo "E · Ler descrição" aparece em cima dela e o E abre a
/// descrição (<see cref="MuseumExhibitUI"/>). Funciona pelo <see cref="Interactable"/> do time, então a
/// <see cref="PlayerInteraction"/> escolhe entre a peça e qualquer outra interação pela distância.
/// As peças são criadas em jogo, nas cenas de museu, a partir do <see cref="MuseumExhibitCatalog"/>.
/// </summary>
[RequireComponent(typeof(Interactable))]
public sealed class MuseumExhibit : MonoBehaviour
{
    public const string Prompt = "LER DESCRIÇÃO";

    public MuseumExhibitCatalog.Entry Entry { get; private set; }
    /// <summary>Onde o selo aparece: um pouco acima do topo da peça.</summary>
    public Vector3 MarkerPoint { get; private set; }

    public void Configure(MuseumExhibitCatalog.Entry entry, Bounds bounds)
    {
        Entry = entry;
        MarkerPoint = new Vector3(bounds.center.x, bounds.max.y + 0.3f, bounds.center.z);
        GetComponent<Interactable>().promptOverride = Prompt;
    }

    public void Open() => MuseumExhibitUI.Show(Entry);

    // ------------------------------------------------------------------ montagem nas cenas de museu
    static readonly string[] MuseumScenes = { "Primeira Parte", "A1_Museu_Turno", "A1_Museu_Infiltracao", "A1_Museu_Desfecho" };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (System.Array.IndexOf(MuseumScenes, scene.name) < 0) return;
        var go = new GameObject("Pecas_Do_Museu");
        SceneManager.MoveGameObjectToScene(go, scene);
        go.AddComponent<Builder>();
    }

    /// <summary>Procura as peças do catálogo no mapa (algumas cenas montam o mapa depois do primeiro quadro).</summary>
    sealed class Builder : MonoBehaviour
    {
        readonly HashSet<string> placed = new HashSet<string>();

        IEnumerator Start()
        {
            for (int attempt = 0; attempt < 4; attempt++)
            {
                yield return new WaitForSecondsRealtime(attempt == 0 ? 0.2f : 1f);
                Place();
            }
        }

        void Place()
        {
            var byName = new Dictionary<string, List<Transform>>();
            var all = new List<Transform>();
            foreach (Transform t in FindObjectsByType<Transform>(FindObjectsInactive.Exclude))
            {
                if (t.GetComponentInParent<MuseumExhibit>() != null) continue;
                all.Add(t);
                if (!byName.TryGetValue(t.name, out var list)) byName[t.name] = list = new List<Transform>();
                list.Add(t);
            }
            foreach (MuseumExhibitCatalog.Entry entry in MuseumExhibitCatalog.All)
            {
                if (placed.Contains(entry.Id) || entry.Objects == null || entry.Objects.Length == 0) continue;
                var parts = new List<Transform>();
                foreach (string key in entry.Objects)
                {
                    if (key.EndsWith("*"))
                    {
                        string prefix = key.Substring(0, key.Length - 1);
                        foreach (Transform t in all) if (t.name.StartsWith(prefix)) parts.Add(t);
                    }
                    else if (byName.TryGetValue(key, out var found)) parts.AddRange(found);
                }
                if (!TryBounds(parts, out Bounds bounds)) continue;
                Create(entry, bounds);
                placed.Add(entry.Id);
            }
        }

        static bool TryBounds(List<Transform> parts, out Bounds bounds)
        {
            bounds = default;
            bool any = false;
            foreach (Transform part in parts)
                foreach (Renderer r in part.GetComponentsInChildren<Renderer>())
                {
                    if (!r.enabled || r is ParticleSystemRenderer) continue;
                    if (!any) { bounds = r.bounds; any = true; } else bounds.Encapsulate(r.bounds);
                }
            return any && bounds.size.magnitude < 12f;
        }

        void Create(MuseumExhibitCatalog.Entry entry, Bounds bounds)
        {
            var go = new GameObject("Peca_" + entry.Id);
            go.transform.SetParent(transform, false);
            go.transform.position = bounds.center;
            // Área de interação: a peça com uma margem (a vitrine não deixa chegar tão perto).
            BoxCollider area = go.AddComponent<BoxCollider>();
            area.isTrigger = true;
            area.size = bounds.size + new Vector3(0.7f, 0.4f, 0.7f);
            // Camada padrão: a busca de interação do time não vê "Ignore Raycast". A câmera ignora gatilhos.
            go.AddComponent<Interactable>();
            go.AddComponent<MuseumExhibit>().Configure(entry, bounds);
        }
    }
}
