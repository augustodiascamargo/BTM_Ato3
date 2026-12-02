using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

/// <summary>
/// Ato 3, parte 2 e final: cutscene do museu.
/// Modo principal: Timeline 3D (PlayableDirector) com câmeras, atores e legendas
/// (menu "Beyond The Mirror/Ato 3/6. Criar cutscene 3D do museu").
/// Plano B: se não houver Timeline, mostra as falas abaixo em cartelas com a câmera girando.
/// As falas abaixo também são o texto de partida das legendas quando a cutscene 3D é recriada.
/// </summary>
public sealed class Act3Ending : MonoBehaviour
{
    [Header("Cutscene 3D (Timeline)")]
    [SerializeField] PlayableDirector director;
    [SerializeField] Act3CutsceneUI cutsceneUI;
    [Tooltip("Segundos segurando Espaço ou Esc para pular.")]
    [SerializeField] float skipHoldSeconds = 1f;

    [Header("Plano B (cartelas)")]
    [SerializeField] Camera cutsceneCamera;
    [SerializeField] Transform orbitCenter;
    [SerializeField] float orbitRadius = 3.5f;
    [SerializeField] float orbitHeight = 1.4f;
    [SerializeField] float orbitDegreesPerSecond = 5f;
    [Tooltip("Distância livre mínima até uma parede para a câmera usar aquele ângulo.")]
    [SerializeField] float minClearance = 1.6f;
    [SerializeField] float wallPadding = 0.35f;
    [SerializeField] string menuScene = "MenuInicial";

    [SerializeField, TextArea(2, 4)] string[] museumLines =
    {
        "Ethan abre os olhos. Está de volta ao museu, e ao próprio corpo.",
        "Na mão dele, o espelho de Elisa está partido ao meio.",
        "Guarda|O que você fez, Ethan?! Isso é peça do acervo!",
        "Guarda|Você vem com a gente. Agora.",
        "Ethan é levado para uma sala nos fundos. Os funcionários conferem o catálogo, peça por peça.",
        "Funcionária|Não está aqui. Nem o espelho, nem o colar. Nenhum dos dois é do museu.",
        "Funcionária|Os registros dizem que eles apareceram na vitrine no dia do roubo. Alguém levou uma peça... e deixou estas duas no lugar.",
        "Guarda|Sem provas, não temos como te segurar. Mas estamos de olho em você.",
        "Ethan é liberado. O espelho quebrado continua no bolso do casaco."
    };

    [SerializeField, TextArea(2, 4)] string[] finalLines =
    {
        "Dias depois, Ethan volta ao museu, agora como visitante.",
        "Na biblioteca de documentos, um caderno gasto chama a atenção dele: o diário de Elisa.",
        "Elisa (diário)|Quebramos as máquinas da metalurgia. Muitos foram presos, mas ninguém morreu naquela noite.",
        "Elisa (diário)|Não sei se ele ainda me ouve. Se ouvir: valeu a pena. A luta não foi em vão.",
        "Ethan fecha o diário. No vidro da vitrine, o reflexo é só o dele."
    };

    float angle;
    float arcStart, arcEnd;
    bool sweep;
    float currentDistance;

    bool timelineMode, timelineStarted, finished;
    float skipHeld;

    void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = false;
        if (cutsceneCamera == null)
            cutsceneCamera = Camera.main;
        if (cutsceneCamera != null)
            cutsceneCamera.nearClipPlane = 0.05f;

        if (director != null && director.playableAsset != null)
        {
            StartTimeline();
            return;
        }

        FindOpenArc();
        currentDistance = orbitRadius;
        Act3Cards.Play("NO MUSEU", museumLines, () =>
            Act3Cards.Play("", finalLines, () =>
                Act3Cards.Play("BEYOND THE MIRROR", new[] { "Fim." }, ReturnToMenu)), false);
    }

    void StartTimeline()
    {
        timelineMode = true;
        if (cutsceneUI == null)
            cutsceneUI = FindAnyObjectByType<Act3CutsceneUI>();
        if (cutsceneUI == null)
            cutsceneUI = new GameObject("Act3_CutsceneUI").AddComponent<Act3CutsceneUI>();
        cutsceneUI.ShowBars(true);
        cutsceneUI.SetFade(1f);
        director.playOnAwake = false;
        director.extrapolationMode = DirectorWrapMode.None;
        director.timeUpdateMode = DirectorUpdateMode.GameTime;
        director.time = 0.0;
        director.Play();
        timelineStarted = true;
    }

    void Update()
    {
        if (!timelineMode || finished)
            return;

        bool holding = Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.Escape);
        skipHeld = holding ? skipHeld + Time.unscaledDeltaTime : Mathf.Max(0f, skipHeld - Time.unscaledDeltaTime * 2f);
        cutsceneUI.SetSkip(skipHeld / Mathf.Max(0.1f, skipHoldSeconds), true);
        if (skipHeld >= skipHoldSeconds)
        {
            Debug.Log("ACT3_CUTSCENE: cutscene do museu pulada.");
            FinishTimeline();
            return;
        }

        if (timelineStarted && (director.state != PlayState.Playing || director.time >= director.duration - 0.02))
            FinishTimeline();
    }

    void FinishTimeline()
    {
        finished = true;
        if (director.state == PlayState.Playing)
            director.Pause(); // pausa (não Stop) para a última imagem não pular
        cutsceneUI.Clear();
        cutsceneUI.ShowBars(false);
        Act3Cards.Play("BEYOND THE MIRROR", new[] { "Fim." }, ReturnToMenu);
    }

    void LateUpdate()
    {
        if (timelineMode || cutsceneCamera == null || orbitCenter == null)
            return;

        // Vai e volta pelo maior trecho sem paredes; se não houver, fica quase parada.
        if (sweep)
        {
            float span = Mathf.Max(1f, arcEnd - arcStart);
            angle += orbitDegreesPerSecond * Time.unscaledDeltaTime;
            angle = Mathf.Repeat(angle, span * 2f);
            float t = Mathf.PingPong(angle, span) / span;
            t = t * t * (3f - 2f * t);
            Place(Mathf.Lerp(arcStart, arcEnd, t));
        }
        else
        {
            angle += Time.unscaledDeltaTime;
            Place(arcStart + Mathf.Sin(angle * 0.3f) * 6f);
        }
    }

    void Place(float yaw)
    {
        Vector3 pivot = Pivot();
        Vector3 direction = Quaternion.Euler(0f, yaw, 0f) * Vector3.back;
        float wanted = Mathf.Min(orbitRadius, FreeDistance(pivot, direction));
        currentDistance = Mathf.MoveTowards(currentDistance, wanted, 3f * Time.unscaledDeltaTime);
        if (currentDistance > wanted) currentDistance = wanted; // nunca atravessa a parede
        cutsceneCamera.transform.position = pivot + direction * currentDistance;
        cutsceneCamera.transform.LookAt(orbitCenter.position + Vector3.up * 0.8f);
    }

    Vector3 Pivot() => orbitCenter.position + Vector3.up * orbitHeight;

    float FreeDistance(Vector3 pivot, Vector3 direction)
    {
        if (Physics.SphereCast(pivot, 0.25f, direction, out RaycastHit hit, orbitRadius + wallPadding,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            return Mathf.Max(0.4f, hit.distance - wallPadding);
        return orbitRadius;
    }

    /// <summary>Procura o maior arco em volta do centro onde a câmera cabe longe das paredes.</summary>
    void FindOpenArc()
    {
        if (orbitCenter == null)
            return;
        const int steps = 72; // de 5 em 5 graus
        bool[] open = new bool[steps];
        float bestDistance = -1f;
        int bestIndex = 0;
        Vector3 pivot = Pivot();
        for (int i = 0; i < steps; i++)
        {
            float free = FreeDistance(pivot, Quaternion.Euler(0f, i * 5f, 0f) * Vector3.back);
            open[i] = free >= minClearance;
            if (free > bestDistance) { bestDistance = free; bestIndex = i; }
        }

        int bestStart = 0, bestLength = 0;
        bool allOpen = System.Array.TrueForAll(open, o => o);
        for (int start = 0; start < steps; start++)
        {
            // Só começa a contar no início de um trecho livre (o anterior está bloqueado).
            if (!open[start] || (!allOpen && open[(start - 1 + steps) % steps]))
                continue;
            int length = 0;
            while (length < steps && open[(start + length) % steps])
                length++;
            if (length > bestLength) { bestLength = length; bestStart = start; }
        }

        if (bestLength >= 4) // pelo menos 20 graus livres
        {
            sweep = true;
            arcStart = bestStart * 5f;
            arcEnd = arcStart + Mathf.Min(bestLength - 1, 24) * 5f; // até 120 graus de passeio
        }
        else
        {
            sweep = false;
            arcStart = bestIndex * 5f;
        }
        angle = 0f;
    }

    void ReturnToMenu()
    {
        Cursor.visible = true;
        if (Application.CanStreamedLevelBeLoaded(menuScene))
            SceneManager.LoadScene(menuScene);
        else
            Debug.Log("ACT3_END: fim do Ato 3. Adicione a cena '" + menuScene + "' ao Build para voltar ao menu.");
    }
}
