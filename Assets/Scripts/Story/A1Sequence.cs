using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Cada cena salva seu início; conversas em andamento não são checkpoints.
public abstract class A1Sequence : MonoBehaviour
{
    public sealed class Beat
    {
        public readonly string Id, Objective, Speaker;
        public readonly bool InPerson;
        public readonly string[] Lines;
        public Beat(string id, string objective, string speaker, params string[] lines)
            : this(id, objective, speaker, false, lines)
        {
        }

        public Beat(string id, string objective, string speaker, bool inPerson, params string[] lines)
        {
            Id = id;
            Objective = objective;
            Speaker = speaker;
            InPerson = inPerson;
            Lines = lines;
        }
    }

    public static A1Sequence Active { get; private set; }

    protected Beat[] beats;
    protected MuseumDialogueUI dialogue;
    protected int step;
    protected bool busy;
    private TMP_Text objective;
    private GameObject hud;
    public string CurrentId => beats != null && step < beats.Length ? beats[step].Id : "complete";
    public bool IsBusy => busy;
    public string CurrentObjective => objective != null ? objective.text : string.Empty;
    protected Transform Hud => hud.transform;

    protected abstract Beat[] CreateBeats();
    protected virtual string Identity => "ETHAN · MUSEU · PRESENTE";

    protected virtual void Awake()
    {
        Active = this;
        beats = CreateBeats();
        dialogue = GetComponent<MuseumDialogueUI>();
        if (dialogue == null)
            dialogue = gameObject.AddComponent<MuseumDialogueUI>();
        BuildHud();
    }

    protected virtual void Start()
    {
        StoryProgression.SetCurrentScene(SceneManager.GetActiveScene().name);
        EnterBeat();
    }

    protected virtual void Update()
    {
        var player = FindAnyObjectByType<A1PlayerHealth>();
        if (player != null && player.IsDead && Input.GetKeyDown(KeyCode.R))
        {
            Time.timeScale = 1;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }

    public bool IsAvailable(string id) => !busy && CurrentId == id && id != "combat" && id != "complete";

    public void Activate(string id)
    {
        if (!IsAvailable(id) || MuseumDialogueUI.IsOpen)
            return;
        busy = true;
        ObjectiveMarker.Clear();
        BeforeDialogue(id);
        Beat beat = beats[step];
        dialogue.Open(
            beat.Speaker,
            beat.Lines,
            () =>
        {
            OnCompleted(id);
            step++;
            busy = false;
            EnterBeat();
        }, id switch
        {
            "hand_mirror" => MuseumDialogueUI.SceneArt.FirstMirror,
            "factory_mirror" => MuseumDialogueUI.SceneArt.FactoryMirror,
            "necklace" => MuseumDialogueUI.SceneArt.MuseumSwap,
            "sabotage" => MuseumDialogueUI.SceneArt.FactorySwap,
            "bathroom" => MuseumDialogueUI.SceneArt.Bathroom,
            _ => MuseumDialogueUI.SceneArt.None
        }, beat.InPerson);
    }

    protected void AdvanceAutomatic()
    {
        if (busy)
            return;
        OnCompleted(CurrentId);
        step++;
        EnterBeat();
    }

    protected virtual void BeforeDialogue(string id)
    {
    }

    protected virtual void OnCompleted(string id)
    {
    }

    protected virtual void OnEnter(string id)
    {
    }

    protected virtual void Finish()
    {
    }

    private void EnterBeat()
    {
        ObjectiveMarker.Clear();
        if (step >= beats.Length)
        {
            objective.text = "Etapa concluída.";
            Finish();
            return;
        }

        objective.text = beats[step].Objective;
        OnEnter(CurrentId);
        foreach (var point in FindObjectsByType<A1NarrativePoint>())
            if (point.Id == CurrentId)
            {
                ObjectiveMarker.ShowFor(point.gameObject);
                break;
            }
    }

    protected void SetObjective(string text) => objective.text = text;

    protected void GoTo(string scene)
    {
        busy = true;
        StoryProgression.SetCurrentScene(scene);
        A1SceneTransitionController.LoadWithIntro(scene);
    }

    protected virtual void OnDestroy()
    {
        if (Active == this)
        {
            Active = null;
            ObjectiveMarker.Clear();
        }

        if (hud != null)
            Destroy(hud);
    }

    private void BuildHud()
    {
        hud = new GameObject("HUD_Ato1", typeof(Canvas), typeof(CanvasScaler));
        var canvas = hud.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 90;
        var scaler = hud.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = .5f;
        objective = ObjectiveCardPolish.CreatePopup(hud.transform, "PopupObjetivoCampanha");
    }
}
