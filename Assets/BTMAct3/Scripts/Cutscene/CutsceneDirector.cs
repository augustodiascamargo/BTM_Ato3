using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Playables;

/// <summary>
/// Toca uma cutscene feita na Timeline (PlayableDirector no mesmo objeto):
/// - escurece/clareia no começo e no fim e abre as barras de cinema;
/// - pausa a jogabilidade (controle do jogador, câmera, interação) e esconde o cursor;
/// - deixa pular segurando Espaço ou Esc (com aviso e progresso no canto da tela);
/// - no fim (ou ao pular), avisa quem chamou (evento "Ao terminar" / Finished).
/// Para editar: falas na trilha de Legendas, câmeras na trilha do Cinemachine, atores nas trilhas
/// "Mover ator", "Olhar" e Animation. Nada disso precisa de código.
/// </summary>
[RequireComponent(typeof(PlayableDirector))]
public sealed class CutsceneDirector : MonoBehaviour
{
    public static bool IsPlaying { get; private set; }

    [SerializeField] CutsceneUI ui;
    [Tooltip("Toca sozinho ao entrar na cena. Desligue quando outro script decide a hora (ex.: Act3Ending).")]
    [SerializeField] bool playOnStart = true;
    [SerializeField] float fadeInSeconds = 1.2f;
    [SerializeField] float fadeOutSeconds = 1.2f;
    [SerializeField] float letterboxSeconds = 0.8f;

    [Header("Pular")]
    [SerializeField] bool canSkip = true;
    [SerializeField] float holdToSkipSeconds = 1f;
    [Tooltip("Por quanto tempo o aviso de pular aparece no começo.")]
    [SerializeField] float showSkipHintSeconds = 4f;

    [Header("Fim")]
    [SerializeField] UnityEvent onFinished = new UnityEvent();

    /// <summary>Chamado quando a cutscene termina (inteira ou pulada), já com a tela preta.</summary>
    public event Action Finished;

    PlayableDirector director;
    readonly List<Behaviour> paused = new List<Behaviour>();
    float hold;
    bool skipRequested, running;

    public PlayableDirector Director => director != null ? director : director = GetComponent<PlayableDirector>();
    public bool HasTimeline => Director != null && Director.playableAsset != null;
    public CutsceneUI UI => ui;

    void Awake()
    {
        Director.playOnAwake = false;
        if (ui == null) ui = GetComponentInChildren<CutsceneUI>();
        if (ui == null) ui = gameObject.AddComponent<CutsceneUI>();
    }

    void Start()
    {
        if (playOnStart)
            Play();
    }

    void OnDestroy()
    {
        if (running)
            IsPlaying = false;
    }

    public void Play()
    {
        if (running || !HasTimeline)
            return;
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        running = true;
        IsPlaying = true;
        skipRequested = false;
        hold = 0f;
        Time.timeScale = 1f;
        PauseGameplay();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        ui.Fade = 1f;
        ui.Letterbox = 0f;
        ui.ClearSubtitle();
        Director.time = 0;
        Director.Evaluate();

        // Tela preta até os materiais estarem prontos. No Editor a Unity compila os shaders do museu na
        // primeira vez e, enquanto isso, desenha tudo em ciano (a "cutscene azul"). Na build já vêm prontos.
        yield return null;
#if UNITY_EDITOR
        for (float wait = 0f; wait < 25f && UnityEditor.ShaderUtil.anythingCompiling; wait += Time.unscaledDeltaTime)
            yield return null;
#endif
        yield return null;
        Director.Play();

        // Entrada: clareia e abre as barras.
        for (float t = 0f; t < Mathf.Max(fadeInSeconds, letterboxSeconds); t += Time.unscaledDeltaTime)
        {
            ui.Fade = 1f - Mathf.Clamp01(t / Mathf.Max(0.01f, fadeInSeconds));
            ui.Letterbox = Mathf.SmoothStep(0f, 1f, t / Mathf.Max(0.01f, letterboxSeconds));
            if (skipRequested) break;
            yield return null;
        }
        ui.Fade = 0f;
        ui.Letterbox = 1f;

        // Meio: até faltar o tempo do fade de saída (ou o jogador pular).
        double end = Director.duration;
        while (!skipRequested && Director.state == PlayState.Playing && Director.time < end - fadeOutSeconds)
            yield return null;

        // Saída: escurece (rápido se pulou).
        float seconds = skipRequested ? 0.5f : fadeOutSeconds;
        float from = ui.Fade;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            ui.Fade = Mathf.Lerp(from, 1f, t / seconds);
            yield return null;
        }
        ui.Fade = 1f;
        ui.SetSkip(false, 0f);
        ui.ClearSubtitle();
        Director.Stop();

        ResumeGameplay();
        running = false;
        IsPlaying = false;
        onFinished?.Invoke();
        Finished?.Invoke();
    }

    void Update()
    {
        if (!running)
            return;
        bool held = canSkip && (Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.Escape));
        hold = held ? hold + Time.unscaledDeltaTime : Mathf.Max(0f, hold - Time.unscaledDeltaTime * 2f);
        if (hold >= holdToSkipSeconds)
            skipRequested = true;
        // Tempo da própria cutscene: o relógio do jogo já anda durante o carregamento da cena.
        bool showHint = canSkip && !skipRequested && (hold > 0f || Director.time < showSkipHintSeconds);
        ui.SetSkip(showHint, hold / Mathf.Max(0.01f, holdToSkipSeconds));
    }

    /// <summary>Desliga controle do jogador, câmera e interação enquanto a cutscene toca (como as cartelas).</summary>
    void PauseGameplay()
    {
        paused.Clear();
        foreach (Behaviour behaviour in FindObjectsByType<Behaviour>())
        {
            if (!behaviour.enabled)
                continue;
            if (behaviour is PlayerController || behaviour is PlayerPickup || behaviour is CameraController ||
                behaviour is Act3Dodge || behaviour is PlayerInteraction || behaviour is Act3Combat ||
                behaviour is Act3AimFacing || behaviour is Act3LockOn)
            {
                behaviour.enabled = false;
                paused.Add(behaviour);
            }
        }
    }

    void ResumeGameplay()
    {
        foreach (Behaviour behaviour in paused)
            if (behaviour != null)
                behaviour.enabled = true;
        paused.Clear();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
