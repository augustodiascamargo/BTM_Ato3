using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

/// <summary>
/// Roteiro jogável do Ato 3, parte 1 (metalurgia):
/// abertura → sabotagem (Elisa, 4 máquinas) → alarme e troca para Ethan →
/// 2 ondas de guardas (3 e 4) → escolta de 3 trabalhadores → espelho → cena do museu.
/// As falas ficam no Inspector para o time editar.
/// </summary>
public sealed class Act3Mission : MonoBehaviour
{
    enum Stage { Intro, Sabotage, Alarm, Wave1, Wave2, Escort, Mirror, Done }

    [Header("Sabotagem")]
    [SerializeField] BreakableMachine[] machines;
    [SerializeField] FactoryGuardAI[] stealthGuards;

    [Header("Ondas")]
    [SerializeField] GameObject guardPrefab;
    [Tooltip("Outros modelos de guarda (opcional): reforços e brigas alternam entre o guardPrefab e estes.")]
    [SerializeField] GameObject[] guardVariants;
    [SerializeField] Transform[] waveSpawns;
    [SerializeField] int wave1Count = 3;
    [SerializeField] int wave2Count = 4;
    [SerializeField] int escortInterceptors = 2;
    [Tooltip("Apresentação de entrada em combate no começo de cada onda.")]
    [SerializeField] bool presentCombat = true;

    [Header("Escolta")]
    [SerializeField] EscortWorker[] workers;
    [SerializeField] Transform exitPoint;
    [SerializeField] Transform exitBeyond;
    [SerializeField] float exitRadius = 2.5f;
    [SerializeField] GameObject exitGate;

    [Header("Brigas de fundo (clima do ataque)")]
    [Tooltip("Onde trabalhadores e guardas brigam depois do alarme. Vazio = posições padrão da metalurgia.")]
    [SerializeField] Transform[] brawlSpots;

    [Header("Final da fase")]
    [SerializeField] Act3MirrorPoint mirror;
    [SerializeField] Light[] alarmLights;
    [SerializeField] string nextScene = "Act3_Museu_Cutscene";

    [Header("Falas (\"Personagem|Fala\" ou só narração)")]
    [SerializeField, TextArea(2, 4)] string[] introLines =
    {
        "Sete dias depois. A fábrica está escura, mas os trabalhadores não dormem.",
        "Um grupo segue para a ala têxtil para quebrar os teares.",
        "Elisa|Nós ficamos com a metalurgia. Sem as máquinas, eles não podem nos obrigar a nada.",
        "Elisa|Se os guardas me virem, acabou. Preciso ser rápida e silenciosa."
    };
    [SerializeField, TextArea(2, 4)] string[] alarmLines =
    {
        "O sino de alarme corta o silêncio das máquinas paradas.",
        "Elisa|Eles estão vindo... muitos. Eu não consigo lutar contra todos.",
        "Uma tontura. O medalhão queima contra o peito.",
        "Ethan|Elisa? ...Estou no seu corpo de novo. Tudo bem. Deixa essa parte comigo."
    };
    [SerializeField, TextArea(2, 4)] string[] escortLines =
    {
        "Ethan|Acabou por aqui. Agora, todo mundo para fora!",
        "Trabalhador|Fecharam o portão principal. A porta dos fundos, do lado dos armazéns!"
    };
    [SerializeField, TextArea(2, 4)] string[] mirrorLines =
    {
        "Ethan|Elisa, conseguimos. Os trabalhadores estão a salvo. ...Elisa?",
        "No espelho, só o rosto dela. Ninguém do outro lado.",
        "Ethan|Elisa, responde. Por favor.",
        "Uma rachadura atravessa o vidro."
    };

    Stage stage = Stage.Intro;
    readonly List<Act3Brawl> brawls = new List<Act3Brawl>();
    readonly List<FactoryGuardAI> wave = new List<FactoryGuardAI>();
    PlayerHealth playerHealth;
    bool waveSpawning; // entre o aviso e o nascimento da onda: não conta como "onda vencida"
    int rescued;
    bool restartHintShown;

    void OnEnable()
    {
        BreakableMachine.Broken += OnMachineBroken;
        EscortWorker.Rescued += OnWorkerRescued;
        if (mirror != null) mirror.Used += OnMirrorUsed;
    }

    void OnDisable()
    {
        BreakableMachine.Broken -= OnMachineBroken;
        EscortWorker.Rescued -= OnWorkerRescued;
        if (mirror != null) mirror.Used -= OnMirrorUsed;
    }

    void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
            playerHealth = player.GetComponentInParent<PlayerHealth>();

        foreach (Light l in alarmLights) if (l != null) l.enabled = false;
        if (mirror != null)
        {
            // O espelho é cenário desde o começo, encostado na parede ao lado da porta dos fundos
            // (antes surgia do nada no meio do caminho dos trabalhadores).
            mirror.gameObject.SetActive(true);
            Vector3 door = exitGate != null ? exitGate.transform.position : (exitBeyond != null ? exitBeyond.position : mirror.transform.position);
            Vector3 outward = exitPoint != null && exitBeyond != null ? exitBeyond.position - exitPoint.position
                : exitPoint != null ? door - exitPoint.position : Vector3.zero;
            mirror.PlaceBesideDoor(door, outward);
            mirror.SetReady(false);
        }
        if (exitGate != null) exitGate.SetActive(true);

        Act3Hud.SetObjective("");
        Act3Cards.Play("ATO 3 — A NOITE DO ATAQUE", introLines, BeginSabotage);
    }

    int shownAlive = -1;
    Stage shownWaveStage;

    void Update()
    {
        if (playerHealth != null && playerHealth.IsDead)
        {
            if (!restartHintShown)
            {
                restartHintShown = true;
                // A tela de derrota comum (BTMDefeatScreen, aberta pelo PlayerHealth) já tem "Tentar novamente";
                // R continua funcionando como atalho, sem repetir o aviso no objetivo.
                Act3Hud.SetObjective("");
            }
            if (Input.GetKeyDown(KeyCode.R))
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
            return;
        }

        if (stage == Stage.Alarm || stage == Stage.Wave1 || stage == Stage.Wave2 || stage == Stage.Escort)
            PulseAlarm();

        UpdateWaypoint();

        if (stage == Stage.Wave1 || stage == Stage.Wave2)
        {
            int alive = 0;
            foreach (FactoryGuardAI guard in wave)
                if (guard != null && !guard.IsDead)
                    alive++;
            // Só reescreve o objetivo quando o número muda (antes criava o texto todo quadro).
            if (alive != shownAlive || stage != shownWaveStage)
            {
                shownAlive = alive;
                shownWaveStage = stage;
                Act3Hud.SetObjective((stage == Stage.Wave1 ? "Onda 1/2" : "Onda 2/2") +
                    " — Derrote os guardas  (restantes: " + alive + ")\n" +
                    "Clique: soco • Botão direito: defender • Q: esquiva • R: fúria (cheia) • Botão do meio: travar mira (mouse troca o alvo)");
            }
            if (alive == 0 && !Act3Cards.IsPlaying && !waveSpawning)
            {
                if (stage == Stage.Wave1) StartCoroutine(NextWave());
                else BeginEscort();
            }
        }
    }

    // ---------- Etapas ----------
    void BeginSabotage()
    {
        stage = Stage.Sabotage;
        UpdateSabotageObjective();
    }

    void UpdateSabotageObjective()
    {
        int broken = 0;
        foreach (BreakableMachine m in machines) if (m != null && m.IsBroken) broken++;
        Act3Hud.SetObjective("Sabote as máquinas da metalurgia (" + broken + "/" + machines.Length + ")\n" +
            "Segure E perto de uma máquina • Arremesse objetos (botão direito) • Ctrl: agachar");
    }

    void OnMachineBroken(BreakableMachine machine)
    {
        if (stage != Stage.Sabotage)
            return;
        UpdateSabotageObjective();
        foreach (BreakableMachine m in machines)
            if (m != null && !m.IsBroken)
                return;
        StartCoroutine(Alarm());
    }

    IEnumerator Alarm()
    {
        stage = Stage.Alarm;
        foreach (Light l in alarmLights) if (l != null) l.enabled = true;
        Act3Hud.Flash("O alarme disparou!", 2f);
        yield return new WaitForSeconds(1.5f);

        waveSpawning = true;
        bool done = false;
        Act3Cards.Play("", alarmLines, () => done = true);
        while (!done) yield return null;

        if (Act3Character.Instance != null)
            Act3Character.Instance.Apply(Act3Character.Who.Ethan, true);
        StartBrawls();

        stage = Stage.Wave1;
        wave.Clear();
        foreach (FactoryGuardAI guard in stealthGuards)
        {
            if (guard == null || guard.IsDead) continue;
            guard.MakeAggressive();
            wave.Add(guard);
        }
        Spawn(Mathf.Max(0, wave1Count - wave.Count), wave);
        yield return Present("Guardas da Metalurgia", "Onda 1 de 2");
        // Primeiro combate do Ato 3: mesmo cartão de comandos do Ato 1 (antes não havia instrução nenhuma).
        BTMCombatControls.ShowFor(7f, "Comandos de combate", BTMCombatControls.Act3);
        waveSpawning = false;
    }

    IEnumerator NextWave()
    {
        stage = Stage.Wave2;
        wave.Clear();
        waveSpawning = true;
        Act3Hud.Flash("Mais guardas chegando!", 2.5f);
        yield return new WaitForSeconds(2.5f);
        Spawn(wave2Count, wave);
        yield return Present("Reforços da Fábrica", "Onda 2 de 2");
        waveSpawning = false;
    }

    /// <summary>Apresentação de entrada em combate (inimigos → herói → "LUTE!"). Espera terminar.</summary>
    IEnumerator Present(string enemyName, string waveLabel)
    {
        if (!presentCombat || playerHealth == null)
            yield break;
        // Um quadro para os guardas recém-criados se posicionarem no NavMesh.
        yield return null;
        int alive = 0;
        foreach (FactoryGuardAI g in wave) if (g != null && !g.IsDead) alive++;
        bool ethan = Act3Character.Instance == null || Act3Character.Instance.Current == Act3Character.Who.Ethan;
        Act3CombatIntro.Play(playerHealth.transform, wave,
            ethan ? "Ethan" : "Elisa", ethan ? "no corpo de Elisa" : "a operária",
            enemyName, waveLabel + "  —  " + alive + (alive == 1 ? " guarda" : " guardas"));
        yield return null;
        while (Act3CombatIntro.IsPlaying)
            yield return null;
    }

    void BeginEscort()
    {
        stage = Stage.Escort;
        Vector3 escape = exitBeyond != null ? exitBeyond.position : exitPoint.position;
        foreach (Act3Brawl brawl in brawls)
            if (brawl != null) brawl.Finish(escape);
        Act3Cards.Play("", escortLines, () =>
        {
            if (exitGate != null) exitGate.SetActive(false);
            foreach (EscortWorker worker in workers)
                if (worker != null)
                    worker.Activate(exitPoint.position, exitBeyond != null ? exitBeyond.position : exitPoint.position, exitRadius);
            var interceptors = new List<FactoryGuardAI>();
            Spawn(escortInterceptors, interceptors);
            UpdateEscortObjective();
        });
    }

    void UpdateEscortObjective()
    {
        Act3Hud.SetObjective("Leve os trabalhadores até a saída dos fundos (" + rescued + "/" + workers.Length + ")\n" +
            "Siga o marcador azul: busque os trabalhadores e leve-os à saída");
    }

    void OnWorkerRescued(EscortWorker worker)
    {
        if (stage != Stage.Escort)
            return;
        rescued++;
        UpdateEscortObjective();
        if (rescued < workers.Length)
            return;
        stage = Stage.Mirror;
        foreach (Light l in alarmLights) if (l != null) l.enabled = false;
        if (mirror != null) mirror.SetReady(true);
        Act3Hud.SetObjective("Chame Elisa pelo espelho ao lado da porta dos fundos (E)");
    }

    void OnMirrorUsed()
    {
        if (stage != Stage.Mirror)
            return;
        stage = Stage.Done;
        Act3Hud.SetObjective("");
        Act3Cards.Play("", mirrorLines, () =>
        {
            if (Application.CanStreamedLevelBeLoaded(nextScene))
                BTMLoadingScreen.Load(nextScene, "Beyond The Mirror", "O museu");
            else
                Debug.LogError("Cena '" + nextScene + "' não está no Build. Rode 'Beyond The Mirror/Ato 3/2. Criar cena do museu'.");
        });
    }

    void StartBrawls()
    {
        GameObject workerTemplate = null;
        foreach (EscortWorker w in workers)
            if (w != null) { workerTemplate = w.gameObject; break; }
        if (workerTemplate == null || guardPrefab == null)
            return;

        if (brawlSpots != null && brawlSpots.Length > 0)
        {
            foreach (Transform spot in brawlSpots)
                if (spot != null)
                    brawls.Add(Act3Brawl.Spawn(workerTemplate, GuardModel(brawls.Count + 1), spot.position, spot.eulerAngles.y));
            return;
        }
        // Posições padrão da metalurgia: perto dos fornos, da bancada e do armazenamento de peças.
        brawls.Add(Act3Brawl.Spawn(workerTemplate, guardPrefab, new Vector3(-1.5f, 0f, 8.4f), 90f));
        brawls.Add(Act3Brawl.Spawn(workerTemplate, guardPrefab, new Vector3(9f, 0f, -8.6f), 0f));
        brawls.Add(Act3Brawl.Spawn(workerTemplate, guardPrefab, new Vector3(-12.6f, 0f, -6.4f), 90f));
    }

    // ---------- Marcador de objetivo ----------
    /// <summary>
    /// Escolta: aponta o trabalhador mais perto que ainda não está seguindo; quando todos seguem, aponta a saída.
    /// Espelho: aponta o espelho.
    /// </summary>
    void UpdateWaypoint()
    {
        if (stage == Stage.Escort && !Act3Cards.IsPlaying && exitPoint != null)
        {
            Transform player = playerHealth != null ? playerHealth.transform : null;
            EscortWorker nearest = null;
            float best = float.MaxValue;
            foreach (EscortWorker w in workers)
            {
                if (w == null || w.IsFollowing || w.IsSafe) continue;
                float d = player != null ? (w.transform.position - player.position).sqrMagnitude : 0f;
                if (d < best) { best = d; nearest = w; }
            }
            if (nearest != null) Act3Waypoint.Show(nearest.transform, "TRABALHADOR");
            else Act3Waypoint.Show(exitPoint.position, "SAÍDA DOS FUNDOS");
        }
        else if (stage == Stage.Mirror && mirror != null)
            Act3Waypoint.Show(mirror.transform.position, "ESPELHO", false);
        else
            Act3Waypoint.Hide();
    }

    // ---------- Utilidades ----------
    /// <summary>Alterna os modelos de guarda (guardPrefab e guardVariants) para a turma não ser igual.</summary>
    GameObject GuardModel(int index)
    {
        int count = 1 + (guardVariants != null ? guardVariants.Length : 0);
        int k = ((index % count) + count) % count;
        GameObject g = k == 0 ? guardPrefab : guardVariants[k - 1];
        return g != null ? g : guardPrefab;
    }

    void Spawn(int count, List<FactoryGuardAI> into)
    {
        if (guardPrefab == null || waveSpawns == null || waveSpawns.Length == 0)
            return;
        for (int i = 0; i < count; i++)
        {
            Transform spawn = waveSpawns[i % waveSpawns.Length];
            Vector3 position = spawn.position + new Vector3((i / waveSpawns.Length) * 1.2f, 0f, 0f);
            if (NavMesh.SamplePosition(position, out NavMeshHit hit, 3f, NavMesh.AllAreas))
                position = hit.position;
            GameObject guard = Instantiate(GuardModel(into.Count), position, spawn.rotation);
            guard.name = "Guarda_Reforco_" + (into.Count + 1);
            FactoryGuardAI ai = guard.GetComponent<FactoryGuardAI>();
            ai.MakeAggressive();
            into.Add(ai);
        }
    }

    void PulseAlarm()
    {
        float t = 0.5f + 0.5f * Mathf.Sin(Time.time * 6f);
        foreach (Light l in alarmLights)
            if (l != null && l.enabled)
                l.intensity = Mathf.Lerp(1f, 6f, t);
    }
}
