using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Text;
using UnityEngine.InputSystem;

/// <summary>Progressão configurável da primeira missão de Ethan no Ato 2.</summary>
public sealed class Act2MissionFlow : MonoBehaviour
{
    [Serializable]
    private sealed class StepDefinition
    {
        public string id;
        public string objective;
        [Min(1)] public int requiredInteractions = 1;
    }

    public static Act2MissionFlow Instance { get; private set; }
    public static event Action<string> StepChanged;
    public const string GuardBelonging = "Objeto pessoal do guarda";

    [SerializeField] private List<StepDefinition> firstDaySteps = new List<StepDefinition>();
    private readonly HashSet<string> completedInteractions = new HashSet<string>();
    private int currentStepIndex;
    private string pendingStepId;
    private string pendingInteractionId;
    private string pendingInventoryReward;
    private Canvas missionCanvas;
    private TMP_Text missionTitle;
    private TMP_Text objectiveText;
    private TMP_Text progressText;
    private Image progressFill;
    private Act2StealthMeter stealthMeter;
    private bool elisaControlsEthan;
    public bool ElisaControlsEthan => elisaControlsEthan;
    private Act2MissionInteractable pendingNode;
    private bool examining;
    private PlayerController player;
    private readonly HashSet<string> completedAll = new HashSet<string>();
    private float noticeUntil;
    private bool endingShown;
    private int detectionCount;
    private string failureReason;
    private readonly HashSet<MuseumGuard> swapWitnesses = new HashSet<MuseumGuard>();
    private readonly HashSet<MuseumGuard> mirrorWitnesses = new HashSet<MuseumGuard>();
    public bool IsFailed => failureReason != null;
    public int DetectionCount => detectionCount;
    public bool IsPerformingSuspiciousAction => examining || MirrorConversationPending;

    public void RegisterDetection(MuseumGuard guard, string incident)
    {
        if (IsFailed || IsComplete) return;
        if (incident == "swap") swapWitnesses.Add(guard);
        if (incident == "mirror") mirrorWitnesses.Add(guard);
        detectionCount++;
        if (guard != null && swapWitnesses.Contains(guard) && mirrorWitnesses.Contains(guard))
            failureReason = "O mesmo guarda percebeu seu comportamento estranho e flagrou a conversa pelo espelho.";
        else if (detectionCount >= 3)
            failureReason = "Você foi flagrado três vezes durante o turno.";
        else Notify("FLAGRANTES: " + detectionCount + "/3 — procure cobertura e evite novas suspeitas.");
    }
    private bool mirrorInterrupted;
    private bool MirrorConversationPending => pendingStepId == "conversar_elisa_pistas" || pendingStepId == "conversar_elisa_fim_dia";

    public string CurrentStepId => currentStepIndex < firstDaySteps.Count ? firstDaySteps[currentStepIndex].id : string.Empty;
    public bool IsComplete => currentStepIndex >= firstDaySteps.Count;
    public string CurrentObjective => IsComplete ? "O turno foi concluído." : firstDaySteps[currentStepIndex].objective;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterSceneHook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "Primeira Parte") return;
        if (Instance != null) { Destroy(Instance.gameObject); Instance = null; }
        new GameObject("Act2_MissionFlow").AddComponent<Act2MissionFlow>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        if (firstDaySteps.Count == 0)
            LoadFirstDaySteps();
        stealthMeter = gameObject.AddComponent<Act2StealthMeter>();
        BuildMissionCard();
        RefreshMissionCard();
    }

    private void Update()
    {
        if (Act2BodySwapTransition.IsPlaying) return;
        if (IsFailed)
        {
            if (!endingShown)
            {
                StopAllCoroutines();
                PickupToastUI.DismissImmediately();
                ShowEnding();
                Time.timeScale = 0f;
            }
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().path);
            }
            return;
        }
        if (player == null) player = FindFirstObjectByType<PlayerController>();
        if (IsComplete)
        {
            if (endingShown && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                SceneManager.LoadScene(SceneManager.GetActiveScene().path);
            return;
        }
        if (!examining && Time.unscaledTime >= noticeUntil) RefreshMissionCard();
        if (player != null && player.enabled && !examining && !PickupToastUI.IsOpen && !Act2Inventory.IsOpen &&
            (JournalUI.Instance == null || !JournalUI.Instance.IsReading) &&
            Keyboard.current != null && Keyboard.current.tKey.wasPressedThisFrame)
            ShowChecklist();
        if (MirrorConversationPending && player != null)
        {
            MuseumGuard listener = null;
            foreach (var guard in MuseumGuard.Guards)
            {
                if (guard == null || !guard.isActiveAndEnabled || !guard.CanHearMirrorConversation(player.transform)) continue;
                listener = guard;
                if (swapWitnesses.Contains(guard)) break;
            }
            if (listener != null)
            {
                StartCoroutine(InterruptMirror(listener));
                return;
            }
        }
        // A interação só conta depois que o jogador fecha a resposta com E.
        if (string.IsNullOrEmpty(pendingInteractionId) || PickupToastUI.IsOpen) return;
        string stepId = pendingStepId;
        string interactionId = pendingInteractionId;
        string inventoryReward = pendingInventoryReward;
        pendingStepId = null;
        pendingInteractionId = null;
        pendingInventoryReward = null;
        if (stepId == "entregar_objeto_faxineira" &&
            (Act2Inventory.Instance == null || !Act2Inventory.Instance.Remove(GuardBelonging)))
        {
            pendingNode = null;
            Notify("Pegue o objeto do guarda antes de voltar à faxineira.");
            return;
        }
        if (!string.IsNullOrWhiteSpace(inventoryReward))
        {
            if (Act2Inventory.Instance == null) { pendingNode = null; Notify("Não foi possível guardar o objeto. Tente novamente."); return; }
            if (!Act2Inventory.Instance.TryAdd(inventoryReward, false)) { pendingNode = null; return; }
        }
        if (pendingNode != null)
        {
            Act2Inventory.Instance?.RecordInvestigationNote(pendingNode.InvestigationNote);
            pendingNode.MarkCollected();
        }
        pendingNode = null;
        CompleteInteraction(stepId, interactionId);
    }

    private void OnDestroy()
    {
        if (IsFailed && endingShown) Time.timeScale = 1f;
        if (Instance == this) Instance = null;
        if (missionCanvas != null) Destroy(missionCanvas.gameObject);
    }

    public bool CanInteract(string stepId, string interactionId)
    {
        if (IsFailed || Act2BodySwapTransition.IsPlaying || IsComplete || examining || mirrorInterrupted || !string.IsNullOrEmpty(pendingInteractionId)) return false;
        StepDefinition step = firstDaySteps[currentStepIndex];
        return step.id == stepId && !completedInteractions.Contains(stepId + ":" + interactionId);
    }

    public bool BeginInteraction(Act2MissionInteractable node)
    {
        if (node == null || !CanInteract(node.StepId, node.InteractionId)) return false;
        if (PickupToastUI.IsOpen || player == null || !player.enabled) return false;
        if (CaughtTakingBelonging(node)) return false;
        if (node.RequiresDiscretion)
        {
            if (stealthMeter != null && stealthMeter.BlocksInvestigation)
            {
                Notify("A suspeita ainda está alta. Procure cobertura e espere antes de investigar.");
                return false;
            }
            StartCoroutine(Examine(node));
            return true;
        }
        OpenResponse(node);
        return true;
    }

    private void OpenResponse(Act2MissionInteractable node)
    {
        pendingStepId = node.StepId;
        pendingInteractionId = node.InteractionId;
        pendingInventoryReward = node.InventoryReward;
        pendingNode = node;
        if (MirrorConversationPending)
        {
            string response = node.ResponseText;
            if (node.StepId == "conversar_elisa_pistas" && Act2Inventory.Instance != null)
            {
                var notes = Act2Inventory.Instance.InvestigationNotes;
                if (notes.Count > 0)
                    response += "\n\nNa lista de Ethan:\n• " + string.Join("\n• ", notes);
            }
            PickupToastUI.ShowLiveConversation(node.ResponseTitle, response);
        }
        else if (IsSpeaker(node.ResponseTitle))
            // Fala ou narração de um personagem: balão de diálogo com a aba do nome, como nos Atos 1 e 3.
            PickupToastUI.ShowSpeech(SpeakerName(node.ResponseTitle), node.ResponseText);
        else
            PickupToastUI.Show(node.ResponseTitle, node.ResponseText);
    }

    private static bool IsSpeaker(string title) =>
        title == "ETHAN" || title == "ELISA" || title == "FAXINEIRA" || title == "FIM DO TURNO";

    private static string SpeakerName(string title) =>
        title == "FIM DO TURNO" ? "" : char.ToUpperInvariant(title[0]) + title.Substring(1).ToLowerInvariant();

    private IEnumerator InterruptMirror(MuseumGuard witness)
    {
        RegisterDetection(witness, "mirror");
        if (IsFailed) yield break;
        mirrorInterrupted = true;
        pendingStepId = null;
        pendingInteractionId = null;
        pendingInventoryReward = null;
        pendingNode = null;
        PickupToastUI.DismissImmediately();
        Notify("Um guarda ouviu você! Guarde o espelho; ele vem conferir.");
        var patrol = witness.GetComponent<MuseumPassiveGuard>();
        if (patrol != null && patrol.InvestigateMirror(player.transform.position))
            while (patrol != null && patrol.isActiveAndEnabled && patrol.IsCheckingMirror) yield return null;
        // Fala provisória de abordagem; a conversa com Elisa não conclui a tarefa.
        if (witness != null)
            PickupToastUI.ShowSpeech(witness.GuardName, "Ethan, com quem você estava falando? Mantenha a atenção no seu turno.");
        while (PickupToastUI.IsOpen) yield return null;
        mirrorInterrupted = false;
        Notify("Conversa interrompida. Espere o guarda se afastar para falar com Elisa novamente.");
    }

    private IEnumerator Examine(Act2MissionInteractable node)
    {
        examining = true;
        const float duration = 4f;
        float elapsed = 0;
        while (elapsed < duration)
        {
            if (node == null || player == null) break;
            if (IsFailed || CaughtTakingBelonging(node))
            {
                examining = false;
                yield break;
            }
            var interaction = player.GetComponent<PlayerInteraction>();
            float range = interaction != null ? interaction.interactionDistance : 1.5f;
            Vector3 origin = player.GetComponent<CharacterController>().bounds.center;
            if (Vector3.Distance(origin, node.transform.position) > range || Act2HidingSpot.IsHidden ||
                PickupToastUI.IsOpen || Act2Inventory.IsOpen)
            {
                examining = false;
                Notify("Busca interrompida. Aproxime-se e tente novamente sem ser visto.");
                yield break;
            }
            if (stealthMeter != null && stealthMeter.HasActiveAlert)
            {
                examining = false;
                if (!IsFailed) Notify("Você foi flagrado. Procure cobertura antes de tentar de novo.");
                yield break;
            }
            elapsed += Time.deltaTime;
            objectiveText.text = "Examinando… " + Mathf.RoundToInt(Mathf.Clamp01(elapsed / duration) * 100) + "%\nFique perto e fora da vista dos guardas e das câmeras.";
            yield return null;
        }
        examining = false;
        if (node != null && player != null && !IsFailed && !CaughtTakingBelonging(node)) OpenResponse(node);
    }

    private bool CaughtTakingBelonging(Act2MissionInteractable node)
    {
        if (node == null || node.StepId != "conseguir_objeto_guarda" || player == null) return false;
        foreach (MuseumGuard guard in MuseumGuard.Guards)
        {
            if (guard == null || !guard.isActiveAndEnabled ||
                !guard.GuardName.ToLowerInvariant().Contains("revoltas") || !guard.CanSee(player.transform)) continue;
            failureReason = "Um guarda da Sala das Revoltas viu você pegar o objeto pessoal.";
            return true;
        }
        return false;
    }

    private void Notify(string message)
    {
        objectiveText.text = message;
        noticeUntil = Time.unscaledTime + 3f;
    }

    private void ShowChecklist()
    {
        StringBuilder text = new StringBuilder();
        string[] titles = { "Assumir o posto", "Iniciar a conexão no espelho", "Ler a lista como Elisa", "Examinar os três expositores", "Retornar ao espelho como Elisa", "Conversar pelo espelho", "Ouvir a faxineira", "Conversar com os três guardas", "Buscar o objeto na segunda R.I.", "Entregar o pertence à faxineira", "Conversa final com Elisa", "Encerrar o dia no Corredor 3" };
        for (int i = 0; i < firstDaySteps.Count; i++)
            text.Append(i < currentStepIndex ? "✓ " : i == currentStepIndex ? "→ " : "• ")
                .Append(i < titles.Length ? titles[i] : firstDaySteps[i].objective).Append('\n');
        if (CurrentStepId == "investigar_sala_revoltas")
            foreach (var node in Act2MissionInteractable.Nodes)
                if (node != null && node.StepId == CurrentStepId)
                    text.Append(completedAll.Contains(node.StepId + ":" + node.InteractionId) ? "✓ " : "□ ").Append(node.DisplayName).Append('\n');
        if (CurrentStepId == "conversar_guardas")
            foreach (var guard in MuseumGuard.Guards)
                if (guard != null)
                    text.Append(completedAll.Contains(CurrentStepId + ":" + guard.GuardName) ? "✓ " : "□ ").Append(guard.GuardName).Append('\n');
        PickupToastUI.Show("Tarefas do dia", text.ToString());
    }

    public void RegisterGuardConversation(string guardId)
    {
        const string stepId = "conversar_guardas";
        if (!CanInteract(stepId, guardId)) return;
        pendingStepId = stepId;
        pendingInteractionId = guardId;
        pendingInventoryReward = null;
    }

    private void CompleteInteraction(string stepId, string interactionId)
    {
        if (IsComplete || CurrentStepId != stepId) return;
        completedInteractions.Add(stepId + ":" + interactionId);
        completedAll.Add(stepId + ":" + interactionId);
        StepDefinition step = firstDaySteps[currentStepIndex];
        int completedForStep = 0;
        foreach (string completed in completedInteractions)
            if (completed.StartsWith(step.id + ":", StringComparison.Ordinal)) completedForStep++;

        if (completedForStep >= Mathf.Max(1, step.requiredInteractions))
        {
            currentStepIndex++;
            completedInteractions.Clear();
            if (stepId == "ativar_conexao_espelho") BeginElisaInvestigation();
            else if (stepId == "retornar_ethan_espelho") EndElisaInvestigation();
            if (stealthMeter != null)
                stealthMeter.SetActive(CurrentStepId == "investigar_sala_revoltas" || CurrentStepId == "conseguir_objeto_guarda");
            StepChanged?.Invoke(CurrentStepId);
            if (IsComplete)
            {
                Time.timeScale = 1f;
                // Tela de carregamento entre as partes (a fábrica é pesada e o jogo parecia travar).
                BTMLoadingScreen.Load(Act2ElisaIntroduction.ScenePath, "Ato 2", "Elisa · A fábrica têxtil");
                return;
            }
        }
        RefreshMissionCard();
    }

    private void BeginElisaInvestigation()
    {
        elisaControlsEthan = true;
        Act2BodySwapTransition.Play(player, true);
    }

    private void EndElisaInvestigation()
    {
        elisaControlsEthan = false;
        if (stealthMeter != null) stealthMeter.SetActive(false);
        Act2BodySwapTransition.Play(player, false);
    }
    private void LoadFirstDaySteps()
    {
        firstDaySteps.Add(new StepDefinition
        {
            id = "assumir_posto",
            objective = "Vá até a mesa do posto na entrada da Sala das Revoltas e pressione E para assumir o turno.",
            requiredInteractions = 1
        });
        firstDaySteps.Add(new StepDefinition
        {
            id = "ativar_conexao_espelho",
            objective = "Aproxime-se do espelho de mão na Sala das Revoltas e pressione E. Ethan está com o colar; espere o guarda se afastar antes de iniciar a conexão.",
            requiredInteractions = 1
        });
        firstDaySteps.Add(new StepDefinition
        {
            id = "ler_lista_ethan",
            objective = "Elisa está no corpo de Ethan. Aproxime-se da lista sobre a mesa e pressione E para ler o plano de investigação.",
            requiredInteractions = 1
        });
        firstDaySteps.Add(new StepDefinition
        {
            id = "investigar_sala_revoltas",
            objective = "Como Elisa, investigue os 3 expositores marcados na Sala das Revoltas. Fique fora da visão do guarda e conclua cada busca.",
            requiredInteractions = 3
        });
        firstDaySteps.Add(new StepDefinition
        {
            id = "retornar_ethan_espelho",
            objective = "As três pistas foram anotadas. Volte ao espelho indicado e pressione E para acompanhar o retorno de Ethan ao próprio corpo.",
            requiredInteractions = 1
        });
        firstDaySteps.Add(new StepDefinition
        {
            id = "conversar_elisa_pistas",
            objective = "Volte ao espelho de mão indicado e pressione E para conversar com Elisa sobre as pistas encontradas.",
            requiredInteractions = 1
        });
        firstDaySteps.Add(new StepDefinition
        {
            id = "ouvir_faxineira",
            objective = "Encontre a faxineira na passagem entre o Corredor 5 e a segunda sala da R.I. Pressione E para ouvir o favor que ela está cobrando.",
            requiredInteractions = 1
        });
        firstDaySteps.Add(new StepDefinition
        {
            id = "conversar_guardas",
            objective = "Converse com os 3 guardas indicados: Corredor 3, Sala das Revoltas e segunda sala da R.I. Pressione E em cada um.",
            requiredInteractions = 3
        });
        firstDaySteps.Add(new StepDefinition
        {
            id = "conseguir_objeto_guarda",
            objective = "Pegue o objeto pessoal na Sala das Revoltas. Espere os dois guardas se afastarem: ser visto durante a coleta causa game over.",
            requiredInteractions = 1
        });
        firstDaySteps.Add(new StepDefinition
        {
            id = "entregar_objeto_faxineira",
            objective = "Volte à faxineira na passagem entre o Corredor 5 e a segunda sala da R.I. Pressione E para entregar o pertence."
        });
        firstDaySteps.Add(new StepDefinition
        {
            id = "conversar_elisa_fim_dia",
            objective = "Volte ao espelho de mão e pressione E para conversar com Elisa sobre o medo de Ethan e o plano das cartas.",
            requiredInteractions = 1
        });
        firstDaySteps.Add(new StepDefinition
        {
            id = "encerrar_dia",
            objective = "Depois da conversa, retorne ao Corredor 3 e pressione E no ponto do posto para encerrar o dia.",
            requiredInteractions = 1
        });
    }

    private void ShowEnding()
    {
        if (IsFailed)
        {
            if (player == null) player = FindFirstObjectByType<PlayerController>();
            if (player != null) player.GetComponent<PlayerHealth>()?.CaptureForAct2();
        }
        if (player != null)
        {
            player.enabled = false;
            var interaction = player.GetComponent<PlayerInteraction>();
            if (interaction != null) { interaction.HideInteractionPrompt(); interaction.enabled = false; }
            var pickup = player.GetComponent<PlayerPickup>();
            if (pickup != null) pickup.enabled = false;
        }
        if (Act2Inventory.Instance != null) Act2Inventory.Instance.enabled = false;
        var camera = FindFirstObjectByType<CameraController>();
        if (camera != null) camera.enabled = false;
        if (IsFailed)
        {
            // Mesma tela de derrota dos outros atos (moldura do inventário, Tentar novamente / Menu inicial).
            BTMDefeatScreen.Show("Flagrado", failureReason, () => SceneManager.LoadScene(SceneManager.GetActiveScene().path));
            endingShown = true;
            return;
        }
        GameObject end = new GameObject("Fim_Primeira_Parte", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        end.transform.SetParent(transform, false);
        end.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        end.GetComponent<Canvas>().sortingOrder = 2000;
        var scaler = end.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        var background = new GameObject("Fundo", typeof(RectTransform), typeof(Image));
        background.transform.SetParent(end.transform, false);
        var rect = background.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        background.GetComponent<Image>().color = new Color(0.04f, 0.05f, 0.08f, 0.98f);
        var title = CreateText("Conclusao", end.transform,
            IsFailed ? "GAME OVER\n\n" + failureReason + "\n\n[R] REINICIAR A FASE" :
            "PRIMEIRA PARTE CONCLUÍDA\n\nEthan encerra o dia no museu.\nElisa vai preparar as cartas para os trabalhadores.\n\n[R] JOGAR ESTA PARTE NOVAMENTE", 32, FontStyles.Normal, Color.white);
        title.alignment = TextAlignmentOptions.Center;
        title.rectTransform.sizeDelta = new Vector2(1300, 500);
        endingShown = true;
        Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
    }

    private void BuildMissionCard()
    {
        GameObject root = new GameObject("HUD_Missao_Ato2", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        missionCanvas = root.GetComponent<Canvas>();
        missionCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        missionCanvas.sortingOrder = 85;
        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // Cartão no estilo da HUD dos Atos 1 e 3: caixa de madeira da arte do time (HUD/Caixa_Grande, 9-slice),
        // com margem interna para os textos e a barra não encostarem na moldura.
        // Sem a arte (projeto sem o Ato 3), volta ao painel escuro antigo.
        Sprite wood = Resources.Load<Sprite>("HUD/Caixa_Grande");
        GameObject card = new GameObject("CartaoMissao", typeof(RectTransform), typeof(Image));
        card.transform.SetParent(root.transform, false);
        RectTransform cardRect = card.GetComponent<RectTransform>();
        cardRect.anchorMin = cardRect.anchorMax = new Vector2(1f, 1f);
        cardRect.pivot = new Vector2(1f, 1f);
        // Margem maior da borda direita: o cartão aparecia cortado em algumas proporções de tela.
        cardRect.anchoredPosition = new Vector2(-40f, -250f);
        cardRect.sizeDelta = new Vector2(600f, 210f);
        Image cardImage = card.GetComponent<Image>();
        cardImage.raycastTarget = false;
        float pad = 22f;
        if (wood != null)
        {
            cardImage.sprite = wood;
            cardImage.type = Image.Type.Sliced;
            cardImage.pixelsPerUnitMultiplier = 4.5f;
            cardImage.color = Color.white;
            pad = 46f;
        }
        else
        {
            cardImage.color = new Color(0.035f, 0.045f, 0.08f, 0.99f);
            Outline outline = card.AddComponent<Outline>();
            outline.effectColor = new Color(0.84f, 0.75f, 0.57f, 0.72f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
        }

        missionTitle = CreateText("Missao", card.transform, "PRIMEIRO DIA — ETHAN", 21f, FontStyles.Bold,
            new Color(0.91f, 0.79f, 0.55f, 1f));
        SetRect(missionTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(0f, 1f), new Vector2(pad, -pad + 8f), new Vector2(-pad * 2f, 28f));
        missionTitle.characterSpacing = 1.2f;
        missionTitle.enableAutoSizing = true;
        missionTitle.fontSizeMin = 15f;
        missionTitle.fontSizeMax = 21f;
        missionTitle.outlineWidth = 0.18f;
        missionTitle.outlineColor = new Color32(0, 0, 0, 200);

        objectiveText = CreateText("Objetivo", card.transform, string.Empty, 28f, FontStyles.Bold,
            Color.white);
        SetRect(objectiveText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f),
            new Vector2(0f, 0.5f), new Vector2(pad, -2f), new Vector2(-pad * 2f, -pad * 2f - 44f));
        objectiveText.textWrappingMode = TextWrappingModes.Normal;
        card.AddComponent<Act2ObjectiveDisplay>().Configure(objectiveText);
        objectiveText.enableAutoSizing = true;
        objectiveText.fontSizeMin = 18f;
        objectiveText.fontSizeMax = 28f;
        objectiveText.overflowMode = TextOverflowModes.Ellipsis;
        objectiveText.outlineWidth = 0.18f;
        objectiveText.alignment = TextAlignmentOptions.MidlineLeft;

        progressText = CreateText("Progresso", card.transform, string.Empty, 18f, FontStyles.Bold,
            new Color(0.9f, 0.91f, 0.94f, 1f));
        SetRect(progressText.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f),
            new Vector2(1f, 0f), new Vector2(-pad + 4f, pad - 14f), new Vector2(130f, 22f));
        progressText.alignment = TextAlignmentOptions.Right;
        progressText.outlineWidth = 0.18f;
        progressText.outlineColor = new Color32(0, 0, 0, 200);

        GameObject track = new GameObject("TrilhoProgresso", typeof(RectTransform), typeof(Image));
        track.transform.SetParent(card.transform, false);
        SetRect(track.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(1f, 0f),
            new Vector2(0f, 0f), new Vector2(pad, pad - 6f), new Vector2(-pad * 2f - 140f, 5f));
        track.GetComponent<Image>().color = new Color(0.1f, 0.07f, 0.05f, 0.85f);
        GameObject fill = new GameObject("ProgressoConcluido", typeof(RectTransform), typeof(Image));
        fill.transform.SetParent(track.transform, false);
        RectTransform fillRect = fill.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = new Vector2(0f, 1f);
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        progressFill = fill.GetComponent<Image>();
        progressFill.color = new Color(0.84f, 0.75f, 0.57f, 1f);
    }

    private void RefreshMissionCard()
    {
        if (objectiveText == null) return;
        missionTitle.text = elisaControlsEthan ? "ELISA NO CORPO DE ETHAN" : "PRIMEIRO DIA — ETHAN";
        missionTitle.text += "  |  FLAGRANTES " + detectionCount + "/3";
        if (IsComplete)
        {
            objectiveText.text = "Primeiro dia concluído.";
            progressText.text = firstDaySteps.Count + " / " + firstDaySteps.Count;
            progressFill.rectTransform.anchorMax = Vector2.one;
            return;
        }

        StepDefinition step = firstDaySteps[currentStepIndex];
        objectiveText.text = step.objective;
        int done = 0;
        foreach (string completed in completedInteractions)
            if (completed.StartsWith(step.id + ":", StringComparison.Ordinal)) done++;
        progressText.text = done + "/" + step.requiredInteractions + "  [TAB]";
        progressFill.rectTransform.anchorMax = new Vector2((float)currentStepIndex / firstDaySteps.Count, 1f);
    }

    private static TMP_Text CreateText(string objectName, Transform parent, string value, float size,
        FontStyles style, Color color)
    {
        GameObject child = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        child.transform.SetParent(parent, false);
        TMP_Text text = child.GetComponent<TMP_Text>();
        text.font = ProjectFonts.DisplayBold != null ? ProjectFonts.DisplayBold : TMP_Settings.defaultFontAsset;
        text.text = value;
        text.fontSize = size;
        text.fontStyle = style;
        text.color = color;
        text.raycastTarget = false;
        return text;
    }

    private static void SetRect(RectTransform rect, Vector2 min, Vector2 max, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}
