using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class BTMRoomCaptions : MonoBehaviour
{
    static readonly string[] MuseumScenes = { "A1_Museu_Turno", "A1_Museu_Infiltracao", "A1_Museu_Desfecho" };
    const string ActOneFactory = "A1_Fabrica_Turno";
    const string ActThreeFactory = "Act3_Fabrica_Metalurgia";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return;
        bool museum = System.Array.IndexOf(MuseumScenes, scene.name) >= 0;
        if (!museum && scene.name != ActOneFactory && scene.name != ActThreeFactory) return;
        var go = new GameObject("Legendas_dos_Locais");
        DontDestroyOnLoad(go);
        go.AddComponent<BTMRoomCaptions>().sceneName = scene.name;
    }

    string sceneName;

    IEnumerator Start()
    {
        yield return new WaitForSecondsRealtime(1.5f);
        Scene scene = SceneManager.GetActiveScene();
        if (scene.name != sceneName) { Destroy(gameObject); yield break; }
        SceneManager.MoveGameObjectToScene(gameObject, scene);
        if (sceneName == ActThreeFactory)
        {
            float wait = 0f;
            while (Object.FindAnyObjectByType<BreakableMachine>() == null && wait < 10f)
            {
                wait += Time.unscaledDeltaTime;
                yield return null;
            }
        }
        var caption = gameObject.AddComponent<Act2LocationCaption>();
        if (sceneName == ActOneFactory) ActOneFactoryRooms(caption);
        else if (sceneName == ActThreeFactory) ActThreeRooms(caption);
        else MuseumRooms(caption);
    }

    static void Box(Act2LocationCaption caption, string label, float minX, float maxX, float minZ, float maxZ, float y = 1f)
    {
        caption.AddRoom(label, new Bounds(new Vector3((minX + maxX) * .5f, y, (minZ + maxZ) * .5f),
            new Vector3(maxX - minX, 6f, maxZ - minZ)));
    }

    static void Around(Act2LocationCaption caption, string label, GameObject target, float padding)
    {
        if (target == null) return;
        Renderer[] renderers = target.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;
        Bounds b = renderers[0].bounds;
        foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
        b.Expand(new Vector3(padding * 2f, 0f, padding * 2f));
        b.size = new Vector3(b.size.x, Mathf.Max(b.size.y, 4f), b.size.z);
        caption.AddRoom(label, b);
    }

    static void MuseumRooms(Act2LocationCaption caption)
    {
        Around(caption, "SALA DE SEGURANÇA", GameObject.Find("Sala_Seguranca"), -0.2f);
        Around(caption, "BANHEIRO", GameObject.Find("Arquitetura_Banheiro"), -0.2f);
        Box(caption, "GALERIA DA PRIMEIRA ERA", -15.95f, -10.43f, -6.03f, 6.93f);
        Box(caption, "CORREDOR 3", -28.07f, -7.67f, -12.15f, -6.15f);
        Box(caption, "SEGUNDA PARTE DA R.I.", -20.99f, -7.79f, 6.81f, 18.09f);
        Box(caption, "ENTRADA DO MUSEU", -7.79f, 4.45f, 10.41f, 15.33f);
        Box(caption, "ENTRADA DO MUSEU", 0.01f, 4.45f, 2.61f, 10.41f);
        caption.AddCircularRoom("SALA DAS REVOLTAS DA REVOLUÇÃO INDUSTRIAL", new Vector3(3.2f, 1f, -7.42f), 10.3f, 6f);
    }

    static void ActOneFactoryRooms(Act2LocationCaption caption)
    {
        caption.AddRoom("ENTRADA DA FÁBRICA", new Bounds(new Vector3(-4.62f, 1f, -10.83f), new Vector3(5f, 4f, 5f)));
        caption.AddRoom("SALA DAS LINHAS", new Bounds(new Vector3(-8.52f, 1f, 0.37f), new Vector3(7.2f, 4f, 8.8f)));
        caption.AddRoom("SALA DAS MÁQUINAS", new Bounds(new Vector3(-1.52f, 1f, -0.53f), new Vector3(5.6f, 4f, 7.2f)));
        caption.AddRoom("ÁREA DE BATER PONTO", new Bounds(new Vector3(4.29f, 1f, 0.17f), new Vector3(4.6f, 4f, 9.5f)));
        caption.AddRoom("PORTÃO DE CARGA", new Bounds(new Vector3(-4.12f, 1f, 7.27f), new Vector3(21.5f, 4f, 4.4f)));
    }

    static void ActThreeRooms(Act2LocationCaption caption)
    {
        Act3MirrorPoint mirror = Object.FindAnyObjectByType<Act3MirrorPoint>(FindObjectsInactive.Include);
        GameObject door = GameObject.Find("Porta_dos_Fundos");
        if (mirror != null || door != null)
        {
            Bounds exit = new Bounds(mirror != null ? mirror.transform.position : door.transform.position, new Vector3(5f, 6f, 5f));
            if (mirror != null && door != null) exit.Encapsulate(door.transform.position);
            exit.Expand(new Vector3(1.5f, 0f, 1.5f));
            caption.AddRoom("PORTA DOS FUNDOS", exit);
        }
        EscortWorker[] workers = Object.FindObjectsByType<EscortWorker>(FindObjectsInactive.Include);
        if (workers.Length > 0)
        {
            Bounds forge = new Bounds(workers[0].transform.position, Vector3.zero);
            foreach (EscortWorker worker in workers) forge.Encapsulate(worker.transform.position);
            forge.Expand(new Vector3(5f, 6f, 5f));
            caption.AddRoom("FORJAS DOS OPERÁRIOS", forge);
        }
        Around(caption, "SALÃO DOS MARTELOS A VAPOR", GameObject.Find("Martelos_a_Vapor"), 3f);
    }
}
