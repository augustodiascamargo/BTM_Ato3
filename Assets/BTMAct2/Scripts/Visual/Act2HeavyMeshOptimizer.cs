using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Jogo completo: alivia as peças pesadíssimas do mapa do museu do Ato 2 (SegundoAtoReformulado.fbx).
/// As vitrines de vidro "DisplayCase" do modelo têm ~108 mil vértices cada (11 delas somam 1,2 dos 1,5 milhão
/// de vértices do mapa) e travavam o jogo perto delas:
/// - deixam de projetar sombra (cada luz com sombra redesenhava a malha inteira, até 6 vezes por luz pontual);
/// - o MeshCollider da malha cheia vira uma BoxCollider do mesmo tamanho (vitrine é um bloco sólido).
/// Não mexe nos arquivos do time; a busca se repete porque o Ato 2 cria colisores do mapa durante o jogo.
/// </summary>
public sealed class Act2HeavyMeshOptimizer : MonoBehaviour
{
    static readonly string[] Scenes = { "Primeira Parte" };
    const int HeavyVertexCount = 40000;

    readonly HashSet<MeshFilter> seen = new HashSet<MeshFilter>();
    readonly List<MeshFilter> heavy = new List<MeshFilter>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (System.Array.IndexOf(Scenes, scene.name) < 0) return;
        var go = new GameObject("Otimizacao_Malhas_Pesadas");
        SceneManager.MoveGameObjectToScene(go, scene);
        go.AddComponent<Act2HeavyMeshOptimizer>();
    }

    IEnumerator Start()
    {
        int optimized = 0;
        float logAt = Time.realtimeSinceStartup + 3f;
        while (true)
        {
            optimized += Collect();
            foreach (MeshFilter filter in heavy)
                Lighten(filter);
            if (optimized > 0 && Time.realtimeSinceStartup >= logAt)
            {
                Debug.Log("Ato 2: " + optimized + " malhas pesadas do museu sem sombra e com colisor de caixa.");
                optimized = 0;
                logAt = float.MaxValue;
            }
            yield return new WaitForSecondsRealtime(1f);
        }
    }

    int Collect()
    {
        int added = 0;
        foreach (MeshFilter filter in FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude))
        {
            if (!seen.Add(filter)) continue;
            Mesh mesh = filter.sharedMesh;
            if (mesh == null || mesh.vertexCount < HeavyVertexCount) continue;
            // Só peças do cenário (sem personagens e objetos com Rigidbody).
            if (filter.GetComponentInParent<Animator>() != null || filter.GetComponentInParent<Rigidbody>() != null) continue;
            heavy.Add(filter);
            added++;
        }
        return added;
    }

    static void Lighten(MeshFilter filter)
    {
        if (filter == null) return;
        Renderer renderer = filter.GetComponent<Renderer>();
        if (renderer != null && renderer.shadowCastingMode != ShadowCastingMode.Off)
            renderer.shadowCastingMode = ShadowCastingMode.Off;

        MeshCollider meshCollider = filter.GetComponent<MeshCollider>();
        if (meshCollider == null || !meshCollider.enabled || meshCollider.isTrigger) return;
        BoxCollider box = filter.GetComponent<BoxCollider>();
        if (box == null)
        {
            box = filter.gameObject.AddComponent<BoxCollider>();
            Bounds bounds = filter.sharedMesh.bounds;
            box.center = bounds.center;
            box.size = bounds.size;
        }
        box.enabled = true;
        meshCollider.enabled = false;
    }
}
