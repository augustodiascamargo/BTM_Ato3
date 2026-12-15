using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class A1GameFlowManager : MonoBehaviour
{
    public static A1GameFlowManager Instance { get; private set; }

    private static readonly string[] Objectives =
    {
        "Leia o registro perto da entrada do pátio.",
        "Encontre o bilhete sobre uma caixa de carga.",
        "Recupere a chave com o vigia que a carrega.",
        "Use a chave para abrir o galpão.",
        "Aproxime-se do espelho antigo e atravesse-o.",
        "Leia o catálogo na sala dos reflexos."
    };
    private static readonly string[] FactoryObjectives =
    {
        "Leia o registro do turno perto da entrada da fábrica.",
        "Encontre o bilhete deixado junto às caixas de carga.",
        "Pegue a chave do vigia que patrulha o galpão.",
        "Abra o galpão e investigue as máquinas paradas.",
        "Encontre o espelho antigo e atravesse-o.",
        "Leia o catálogo do museu para identificar o medalhão."
    };
    private readonly bool[] completed = new bool[Objectives.Length];
    private TMP_Text objectiveText;
    private Canvas objectiveCanvas;
    public string CurrentObjective => objectiveText != null ? objectiveText.text : string.Empty;

    public static void CreateForCurrentRun()
    {
        if (Instance != null)
        {
            Destroy(Instance.gameObject);
            Instance = null;
        }

        new GameObject("GameFlowManager").AddComponent<A1GameFlowManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        BuildObjectiveCard();
        RefreshObjectiveCard();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
        if (objectiveCanvas != null)
            Destroy(objectiveCanvas.gameObject);
    }

    public static void MarkJournalRead() => Mark(0);

    public static void MarkNoteFound() => Mark(1);

    public static void MarkKeyFound() => Mark(2);

    public static void MarkWarehouseOpened() => Mark(3);

    public static void MarkMirrorEntered() => Mark(4);

    public static void MarkMuseumCatalogRead() => Mark(5);

    public static void RefreshCurrentObjectiveMarker()
    {
        if (Instance != null)
            Instance.RefreshObjectiveMarker();
    }

    private static void Mark(int index)
    {
        if (Instance == null || index < 0 || index >= Instance.completed.Length || Instance.completed[index])
            return;
        Instance.completed[index] = true;
        Instance.RefreshObjectiveCard();
    }

    private void BuildObjectiveCard()
    {
        GameObject canvasObject = new GameObject("HUDObjetivos", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        objectiveCanvas = canvas;
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 90;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        objectiveText = ObjectiveCardPolish.CreatePopup(canvasObject.transform, "PopupObjetivoPrototipo");
    }

    private void RefreshObjectiveCard()
    {
        if (objectiveText == null)
            return;
        int finished = 0;
        while (finished < completed.Length && completed[finished])
            finished++;
        string[] activeObjectives = GetActiveObjectives();
        if (finished >= activeObjectives.Length)
        {
            objectiveText.text = "Investigação concluída. A última resposta ficou para trás do espelho.";
        }
        else
        {
            objectiveText.text = activeObjectives[finished];
        }

        RefreshObjectiveMarker(finished);
    }

    private void RefreshObjectiveMarker()
    {
        int finished = 0;
        while (finished < completed.Length && completed[finished])
            finished++;
        RefreshObjectiveMarker(finished);
    }

    private void RefreshObjectiveMarker(int finished)
    {
        ObjectiveMarker.Clear();
        if (finished >= completed.Length)
            return;
        GameObject target = null;
        switch (finished)
        {
            case 0:
                target = GameObject.Find("InteractionsTest");
                break;
            case 1:
                A1CollectibleItem note = FindAnyObjectByType<A1CollectibleItem>();
                target = note != null ? note.gameObject : null;
                break;
            case 2:
                A1KeyPickup key = FindAnyObjectByType<A1KeyPickup>();
                if (key != null)
                    target = key.gameObject;
                else
                {
                    A1EnemyKeyCarrier guard = FindAnyObjectByType<A1EnemyKeyCarrier>();
                    target = guard != null ? guard.gameObject : null;
                }

                break;
            case 3:
                A1WarehouseDoor[] doors = FindObjectsByType<A1WarehouseDoor>();
                foreach (A1WarehouseDoor door in doors)
                    if (door != null && !door.IsOpen)
                    {
                        target = door.gameObject;
                        break;
                    }

                break;
            case 4:
                foreach (A1Interactable interactable in FindObjectsByType<A1Interactable>())
                    if (interactable != null && interactable.HasMirrorTransition)
                    {
                        target = interactable.gameObject;
                        break;
                    }

                break;
            case 5:
                foreach (A1Interactable interactable in FindObjectsByType<A1Interactable>())
                    if (interactable != null && interactable.isMuseumEpilogue)
                    {
                        target = interactable.gameObject;
                        break;
                    }

                break;
        }

        ObjectiveMarker.ShowFor(target);
    }

    private static string[] GetActiveObjectives() => UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "A1_Fabrica_Turno" ? FactoryObjectives : Objectives;
}
