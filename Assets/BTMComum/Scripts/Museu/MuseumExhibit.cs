using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Peça exposta no museu: com o jogador perto, o selo "E · Ler descrição" aparece em cima dela e o E abre a
/// descrição (<see cref="MuseumExhibitUI"/>). Funciona pelo Interactable de cada ato (o do time ou o A1Interactable),
/// então a busca de interação do jogador escolhe entre a peça e qualquer outra interação pela distância.
/// As peças são criadas em jogo, nas cenas de museu, a partir do <see cref="MuseumExhibitCatalog"/>.
/// </summary>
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
        Interactable team = GetComponent<Interactable>();
        if (team != null) team.promptOverride = Prompt;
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
        // O montador fica fora da cena: o museu do Ato 1 (A1MuseumSceneBootstrap) apaga, ao começar, os objetos-raiz
        // que não conhece. As peças só entram na cena depois disso.
        var go = new GameObject("Montador_Pecas_Do_Museu");
        DontDestroyOnLoad(go);
        go.AddComponent<Builder>().scene = scene;
    }

    /// <summary>Procura as peças do catálogo no mapa (algumas cenas montam o mapa depois do primeiro quadro).</summary>
    sealed class Builder : MonoBehaviour
    {
        readonly HashSet<string> placed = new HashSet<string>();
        public Scene scene;
        Transform root;

        IEnumerator Start()
        {
            for (int attempt = 0; attempt < 4; attempt++)
            {
                yield return new WaitForSecondsRealtime(attempt == 0 ? 0.3f : 1f);
                if (!scene.isLoaded || SceneManager.GetActiveScene() != scene) break;
                Place();
            }
            Destroy(gameObject);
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
                // Partes distantes (ex.: as duas engrenagens em totens diferentes) viram peças separadas.
                List<Bounds> groups = Cluster(parts);
                for (int i = 0; i < groups.Count; i++)
                    Create(entry, groups[i], i == 0 ? "" : "_" + (i + 1));
                if (groups.Count > 0) placed.Add(entry.Id);
            }
        }

        /// <summary>Junta as caixas das partes em grupos: partes a menos de 1,2 m uma da outra ficam na mesma peça.</summary>
        static List<Bounds> Cluster(List<Transform> parts)
        {
            var groups = new List<Bounds>();
            var seen = new HashSet<Renderer>();
            foreach (Transform part in parts)
                foreach (Renderer r in part.GetComponentsInChildren<Renderer>())
                {
                    if (!r.enabled || r is ParticleSystemRenderer || !seen.Add(r)) continue;
                    Bounds b = r.bounds;
                    int hit = -1;
                    for (int i = 0; i < groups.Count; i++)
                    {
                        Bounds near = groups[i];
                        near.Expand(1.2f);
                        if (near.Intersects(b)) { hit = i; break; }
                    }
                    if (hit < 0) { groups.Add(b); continue; }
                    Bounds g = groups[hit];
                    g.Encapsulate(b);
                    groups[hit] = g;
                    // A caixa cresceu: junta grupos que agora se tocam.
                    for (int i = groups.Count - 1; i >= 0; i--)
                    {
                        if (i == hit) continue;
                        Bounds near = groups[hit];
                        near.Expand(1.2f);
                        if (!near.Intersects(groups[i])) continue;
                        g = groups[hit]; g.Encapsulate(groups[i]); groups[hit] = g;
                        groups.RemoveAt(i);
                        if (i < hit) hit--;
                    }
                }
            groups.RemoveAll(g => g.size.magnitude >= 12f);
            return groups;
        }

        void Create(MuseumExhibitCatalog.Entry entry, Bounds bounds, string suffix)
        {
            if (root == null)
            {
                root = new GameObject("Pecas_Do_Museu").transform;
                SceneManager.MoveGameObjectToScene(root.gameObject, scene);
            }
            var go = new GameObject("Peca_" + entry.Id + suffix);
            go.transform.SetParent(root, false);
            go.transform.position = bounds.center;
            // Área de interação: a peça com uma margem (a vitrine não deixa chegar tão perto).
            BoxCollider area = go.AddComponent<BoxCollider>();
            area.isTrigger = true;
            area.size = bounds.size + new Vector3(0.7f, 0.4f, 0.7f);
            // Camada padrão: a busca de interação do time não vê "Ignore Raycast". A câmera ignora gatilhos.
            // O Ato 1 tem o próprio Interactable (A1Interactable); os Atos 2 e 3, o do time.
            if (FindAnyObjectByType<A1PlayerInteraction>() != null) go.AddComponent<A1Interactable>();
            else go.AddComponent<Interactable>();
            go.AddComponent<MuseumExhibit>().Configure(entry, bounds);
        }
    }
}
