using System;
using UnityEngine;
using UnityEngine.SceneManagement;

// O áudio persiste entre cenas. A troca de ambiente substitui o loop anterior.
public sealed class GameAudio : MonoBehaviour
{
    [Serializable]
    public sealed class MixSettings
    {
        public float footsteps = .42f;
        public float factory = .13f;
        public float factoryCrowd = .11f;
        public float museumCrowd = .075f;
        public float menuClick = .55f;
        public float dialogueBlip = .12f;
    }

    public static GameAudio Instance { get; private set; }
    public MixSettings Mix { get; private set; }

    private AudioSource menu, dialogue, factory, crowdA, crowdB;
    private AudioClip clickClip, blipClip, factoryClip, crowdClip;
    private float factoryLevel, crowdLevel, nextBlip, nextAdjustment;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Instance = null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        if (Instance == null)
            new GameObject("Audio_Do_Jogo").AddComponent<GameAudio>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        var settings = Resources.Load<TextAsset>("Audio/Mix");
        Mix = settings != null ? JsonUtility.FromJson<MixSettings>(settings.text) : new MixSettings();
        AudioListener.volume = Mathf.Clamp01(PlayerPrefs.GetFloat("BM.Volume", .8f));
        menu = Source("Menu_Click", false);
        dialogue = Source("Dialogo_Blip", false);
        menu.ignoreListenerPause = dialogue.ignoreListenerPause = true;
        factory = Source("Fabrica_Atmosfera", true);
        crowdA = Source("Conversas_A", true, true);
        crowdB = Source("Conversas_B", true, true);
        clickClip = LoadClip("MenuClick");
        blipClip = LoadClip("DialogueBlip");
        factoryClip = LoadClip("FactoryAmbience");
        crowdClip = LoadClip("CrowdMurmur");
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    public static AudioClip LoadClip(string name)
    {
        var clip = Resources.Load<AudioClip>("Audio/" + name);
        if (clip == null)
            Debug.LogWarning("Áudio não encontrado: " + name);
        return clip;
    }

    private AudioSource Source(string label, bool loop, bool spatial = false)
    {
        var child = new GameObject(label);
        child.transform.SetParent(transform, false);
        var source = child.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = loop;
        source.volume = 0f;
        source.spatialBlend = spatial ? 1f : 0f;
        source.dopplerLevel = 0f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 2f;
        source.maxDistance = 15f;
        source.priority = loop ? 160 : 64;
        return source;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Additive)
            return;
        factory.Stop();
        crowdA.Stop();
        crowdB.Stop();
        dialogue.Stop();
        factory.clip = crowdA.clip = crowdB.clip = null;
        factoryLevel = crowdLevel = 0f;
        nextBlip = 0f;
        bool dream = scene.name == "A1_Sonho_Ethan";
        bool industrial = scene.name.StartsWith("A1_") && scene.name.Contains("Fabrica"); // os Atos 2 e 3 têm áudio próprio
        if (industrial || dream)
        {
            factoryLevel = Mathf.Clamp01(Mix.factory) * (dream ? .5f : 1f);
            StartLoop(factory, factoryClip, Vector3.zero);
        }

        if (industrial)
        {
            crowdLevel = Mathf.Clamp01(Mix.factoryCrowd);
            StartLoop(crowdA, crowdClip, new Vector3(13, 1.5f, 3));
            StartLoop(crowdB, crowdClip, new Vector3(-22, 1.5f, 3), .47f);
        }
        else if (scene.name == "A1_Museu_Turno")
        {
            // The museum is closed to the public: only a quiet murmur near the staff.
            crowdLevel = Mathf.Clamp01(Mix.museumCrowd);
            StartLoop(crowdA, crowdClip, OfficialMuseumLayout.Mateus + Vector3.up * 1.5f);
        }
    // Infiltration and the empty closing shift intentionally have no crowd loop.
    }

    private static void StartLoop(AudioSource source, AudioClip clip, Vector3 position, float offset = 0f)
    {
        source.transform.position = position;
        source.volume = 0f;
        source.clip = clip;
        if (clip == null)
            return;
        source.time = clip.length * offset;
        source.Play();
    }

    private void Update()
    {
        float duck = MuseumDialogueUI.IsOpen ? .25f : Time.timeScale <= 0f || PlayerInventory.IsOpen || A1PickupToastUI.IsOpen || (A1JournalUI.Instance != null && A1JournalUI.Instance.IsReading) ? .4f : 1f;
        float fade = Time.unscaledDeltaTime * .25f;
        factory.volume = Mathf.MoveTowards(factory.volume, factoryLevel * duck, fade);
        crowdA.volume = Mathf.MoveTowards(crowdA.volume, crowdLevel * duck, fade);
        crowdB.volume = Mathf.MoveTowards(crowdB.volume, crowdLevel * duck, fade);
    }

    /// <summary>
    /// Ambiente dos Atos 2 e 3 com os mesmos sons do Ato 1 (antes essas cenas ficavam mudas).
    /// Chamado pelo BTMActAudio depois do carregamento da cena, que zera os loops.
    /// </summary>
    public static void PlayActAmbience(bool industrial, Vector3? murmurA = null, Vector3? murmurB = null)
    {
        if (Instance == null)
            return;
        GameAudio a = Instance;
        if (industrial)
        {
            a.factoryLevel = Mathf.Clamp01(a.Mix.factory);
            if (!a.factory.isPlaying) StartLoop(a.factory, a.factoryClip, Vector3.zero);
        }
        if (murmurA.HasValue || murmurB.HasValue)
            a.crowdLevel = Mathf.Clamp01(industrial ? a.Mix.factoryCrowd : a.Mix.museumCrowd * 1.4f);
        if (murmurA.HasValue) StartLoop(a.crowdA, a.crowdClip, murmurA.Value);
        if (murmurB.HasValue) StartLoop(a.crowdB, a.crowdClip, murmurB.Value, .47f);
    }

    public static void PlayMenuClick()
    {
        if (Instance == null || Instance.clickClip == null)
            return;
        Instance.menu.volume = Mathf.Clamp01(Instance.Mix.menuClick);
        Instance.menu.PlayOneShot(Instance.clickClip);
    }

    public static void PlayMenuAdjustment()
    {
        if (Instance == null || Time.unscaledTime < Instance.nextAdjustment)
            return;
        Instance.nextAdjustment = Time.unscaledTime + .12f;
        PlayMenuClick();
    }

    public static void PlayDialogueBlip()
    {
        if (Instance == null || Instance.blipClip == null || Time.unscaledTime < Instance.nextBlip)
            return;
        Instance.nextBlip = Time.unscaledTime + .105f;
        Instance.dialogue.volume = Mathf.Clamp01(Instance.Mix.dialogueBlip);
        Instance.dialogue.clip = Instance.blipClip;
        Instance.dialogue.Play();
    }

    public static void StopDialogueBlip()
    {
        if (Instance == null)
            return;
        Instance.dialogue.Stop();
        Instance.nextBlip = 0f;
    }

    public static void LeaveFactoryDream()
    {
        if (Instance != null && SceneManager.GetActiveScene().name == "A1_Sonho_Ethan")
            Instance.factoryLevel = 0f;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (Instance == this)
            Instance = null;
    }
}
