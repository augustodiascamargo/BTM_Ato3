using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Sons dos Atos 2 e 3 no padrão do Ato 1: passos do jogador (concreto no museu, metal na fábrica),
/// murmúrio de visitantes no museu reaberto e o ambiente de máquinas nas fábricas. Antes só o Ato 1
/// tinha áudio (GameAudio reconhece apenas as cenas "A1_..."), e os outros atos ficavam em silêncio.
/// </summary>
public sealed class BTMActAudio : MonoBehaviour
{
    const string Act2Museum = "Primeira Parte";
    const string Act2Factory = "Segunda Parte";
    const string Act3Factory = "Act3_Fabrica_Metalurgia";

    bool industrial;
    PlayerController player;
    CharacterController body;
    PlayerFootstepAudio steps;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Additive) return;
        bool museum = scene.name == Act2Museum;
        bool factory = scene.name == Act2Factory || scene.name == Act3Factory;
        if (!museum && !factory) return;
        var go = new GameObject("Audio_Do_Ato");
        SceneManager.MoveGameObjectToScene(go, scene);
        go.AddComponent<BTMActAudio>().industrial = factory;
    }

    IEnumerator Start()
    {
        // Um quadro depois do GameAudio ter zerado os loops da cena anterior.
        yield return null;
        if (industrial)
            GameAudio.PlayActAmbience(true);
        else
            // Museu reaberto ao público: murmúrio baixo no salão central e na segunda sala da Revolução Industrial.
            GameAudio.PlayActAmbience(false, new Vector3(17f, 1.5f, 6f), new Vector3(2f, 1.5f, 8f));

        // O jogador (Ethan ou Elisa) pode nascer depois da introdução: procura até achar.
        while (player == null)
        {
            player = FindAnyObjectByType<PlayerController>();
            if (player == null) yield return new WaitForSeconds(0.5f);
        }
        body = player.GetComponent<CharacterController>();
        steps = player.GetComponent<PlayerFootstepAudio>();
        if (steps == null) steps = player.gameObject.AddComponent<PlayerFootstepAudio>();
        steps.UseSurface(industrial ? "MetalStep" : "ConcreteStep");
    }

    void Update()
    {
        if (steps == null || body == null) return;
        if (player == null || !player.isActiveAndEnabled || Time.timeScale <= 0f)
        {
            steps.Halt();
            return;
        }
        Vector3 v = body.velocity;
        v.y = 0f;
        steps.TickMovement(v.magnitude, body.isGrounded, player.IsCrouching, Time.deltaTime);
    }
}
