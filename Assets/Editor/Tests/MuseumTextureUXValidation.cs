#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static class MuseumTextureUXValidation
{
    const string Key = "BTM.TextureUXReview";
    public const string Output = "Logs/TextureUXReview";
    static MuseumTextureUXValidation() => EditorApplication.playModeStateChanged += Mode;

    [MenuItem("Beyond The Mirror/Museu oficial/Validar texturas e interface %#F8")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty)) return;
        SessionState.SetString(Key + "Scene", SceneManager.GetActiveScene().path);
        foreach (string pref in new[] { "BM.StoryScene", "BM.ActOneComplete", "BM.HasSave" })
        {
            SessionState.SetBool(Key + pref + "Exists", PlayerPrefs.HasKey(pref));
            if (pref == "BM.StoryScene") SessionState.SetString(Key + pref, PlayerPrefs.GetString(pref));
            else SessionState.SetInt(Key + pref, PlayerPrefs.GetInt(pref));
        }
        if (Resources.Load<GameObject>("OfficialMuseum/MuseuCompletoFonte") == null) MuseumTextureSetup.Apply();
        MirrorMenuValidation.Run();
        Directory.CreateDirectory(Output);
        File.WriteAllText(Output + "/validation.txt", "Texturas e interface — " + DateTime.Now.ToString("s") + "\n");
        SessionState.SetBool(Key, true);
        EditorSceneManager.OpenScene("Assets/Scenes/A1_Museu_Turno.unity");
        EditorApplication.EnterPlaymode();
    }

    static void Mode(PlayModeStateChange mode)
    {
        if (!SessionState.GetBool(Key, false)) return;
        if (mode == PlayModeStateChange.EnteredPlayMode) new GameObject("MuseumTextureUXProbe").AddComponent<MuseumTextureUXProbe>();
        if (mode != PlayModeStateChange.EnteredEditMode) return;
        SessionState.SetBool(Key, false);
        foreach (string pref in new[] { "BM.StoryScene", "BM.ActOneComplete", "BM.HasSave" })
        {
            if (!SessionState.GetBool(Key + pref + "Exists", false)) PlayerPrefs.DeleteKey(pref);
            else if (pref == "BM.StoryScene") PlayerPrefs.SetString(pref, SessionState.GetString(Key + pref, ""));
            else PlayerPrefs.SetInt(pref, SessionState.GetInt(Key + pref, 0));
        }
        PlayerPrefs.Save();
        string previous = SessionState.GetString(Key + "Scene", "Assets/Scenes/MenuInicial.unity");
        EditorApplication.delayCall += () => EditorSceneManager.OpenScene(previous);
    }
}

public sealed class MuseumTextureUXProbe : MonoBehaviour
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    bool failed, finished;
    Keyboard testKeyboard;
    float deadline;
    void Awake() { deadline = Time.realtimeSinceStartup + 120; Application.logMessageReceived += Log; }
    void OnDestroy()
    {
        Application.logMessageReceived -= Log;
        if (testKeyboard != null && testKeyboard.added) InputSystem.RemoveDevice(testKeyboard);
    }
    void Log(string message, string stack, LogType type)
    {
        if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)
            Check(false, message);
    }
    void Update() { if (!finished && Time.realtimeSinceStartup > deadline) { Check(false, "Timeout"); Finish(); } }
    void Check(bool pass, string message)
    {
        failed |= !pass;
        File.AppendAllText(MuseumTextureUXValidation.Output + "/validation.txt", (pass ? "PASS: " : "FAIL: ") + message + "\n");
    }
    IEnumerator Start()
    {
        yield return new WaitForSecondsRealtime(3);
        var camera = Camera.main;
        var player = FindAnyObjectByType<A1PlayerController>();
        player.enabled = false;
        var orbit = camera.GetComponent<A1CameraController>();
        if (orbit != null) orbit.enabled = false;
        var materials = FindAnyObjectByType<OfficialMuseumLayout>().GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m != null).Distinct().ToArray();
        bool delivered = Resources.Load<GameObject>("OfficialMuseum/MuseuCompletoFonte") != null;
        if (delivered) ValidateDeliveredTextures();
        string[] names = delivered ? Array.Empty<string>() : new[] { "papel_de_parede2", "chao4", "quadro2", "Material.026", "engrenagem4", "Solid_Gear_22_Teeth", "pano9", "pano11" };
        string[] textures = { "papel de parede 10", "chao 6", "Quadro 2", "Bin_Texture", "Solid_Gear_04_12_Teeth_BaseColor", "Solid_Gear_22_Teeth_BaseColor", "T_FabricCover_B_DIF", "T_FabricCover_B_DIF" };
        for (int i = 0; i < names.Length; i++)
        {
            var material = materials.FirstOrDefault(m => m.name == "Museu_" + names[i].Replace('.', '_'));
            Check(material != null && material.GetTexture("_BaseMap") != null && material.GetTexture("_BaseMap").name == textures[i], "Material original: " + names[i]);
            if (material != null) Check(material.GetTextureScale("_BaseMap") == Vector2.one && material.color == Color.white, "UV e cor preservados: " + names[i]);
        }
        Capture(camera, "04-museum-after", 1920, 1080);
        var inventory = player.GetComponent<PlayerInventory>();
        var open = typeof(PlayerInventory).GetMethod("SetOpen", Private);
        Time.timeScale = .7f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        open.Invoke(inventory, new object[] { true });
        yield return null;
        Check(PlayerInventory.IsOpen && Time.timeScale == 0 && Cursor.visible, "Inventário pausa e libera o cursor");
        Check(EventSystem.current.currentSelectedGameObject?.name == "FecharInventario", "Botão de voltar recebe foco");
        Check(FindAnyObjectByType<OfficialPlayerHud>().GetComponent<CanvasGroup>().alpha == 0, "HUD não compete com a leitura");
        foreach (var size in new[] { new Vector2Int(1920, 1080), new Vector2Int(1280, 720), new Vector2Int(1440, 1080) })
            Capture(camera, "05-inventory-empty-" + size.x, size.x, size.y, true);
        inventory.AddItem("Colar de Elisa");
        yield return null;
        Capture(camera, "06-inventory-item", 1920, 1080, true);
        for (int i = 0; i < 12; i++) inventory.AddItem("Registro de exploração " + (i + 1));
        yield return null;
        Canvas.ForceUpdateCanvases();
        var scroll = FindAnyObjectByType<ScrollRect>();
        Check(scroll.content.rect.height > scroll.viewport.rect.height, "Lista longa permite rolagem sem sair do painel");
        GameObject.Find("FecharInventario").GetComponent<Button>().onClick.Invoke();
        Check(!PlayerInventory.IsOpen && Mathf.Approximately(Time.timeScale, .7f) && !Cursor.visible && Cursor.lockState == CursorLockMode.Locked, "Fechar restaura tempo e cursor anteriores");
        yield return null;
        Check(FindAnyObjectByType<OfficialPlayerHud>().GetComponent<CanvasGroup>().alpha == 1, "HUD retorna ao jogo");
        var dialogue = FindAnyObjectByType<MuseumDialogueUI>();
        bool closed = false;
        dialogue.Open("Corredor 3", new[] { "Mateus — Ethan, venha aqui. Precisamos conversar sobre o turno de hoje.", "Ethan — O que aconteceu?" }, () => closed = true);
        yield return new WaitForSecondsRealtime(.3f);
        var hint = GameObject.Find("Instrucao");
        ExecuteEvents.Execute(hint, new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);
        Check(GameObject.Find("Fala").GetComponent<TMP_Text>().maxVisibleCharacters > 30, "Clique revela a fala");
        foreach (var size in new[] { new Vector2Int(1920, 1080), new Vector2Int(1280, 720), new Vector2Int(1440, 1080) })
            Capture(camera, "07-dialogue-" + size.x, size.x, size.y, true);
        dialogue.Advance(); dialogue.Advance(); dialogue.Advance();
        yield return new WaitForSecondsRealtime(.3f);
        Check(closed && !MuseumDialogueUI.IsOpen && Mathf.Approximately(Time.timeScale, .7f), "Conversa fecha e restaura a pausa");
        A1PickupToastUI.Show("Colar de Elisa", "Um objeto guardado entre os pertences do museu.");
        yield return new WaitForSecondsRealtime(.4f);
        Capture(camera, "09-item-palette", 1920, 1080);
        var reading = FindAnyObjectByType<A1PickupToastUI>();
        typeof(A1PickupToastUI).GetMethod("Close", Private).Invoke(reading, null);
        yield return new WaitForSecondsRealtime(.4f);
        if (A1JournalUI.Instance != null)
        {
            A1JournalUI.Instance.OpenJournal("Registro do museu", "Uma anotação preservada entre os registros do museu.");
            yield return new WaitForSecondsRealtime(.4f);
            Capture(camera, "10-journal-palette", 1920, 1080);
            A1JournalUI.Instance.CloseJournal();
            yield return new WaitForSecondsRealtime(.4f);
        }
        Time.timeScale = 1;
        DontDestroyOnLoad(gameObject);
        yield return SceneManager.LoadSceneAsync("MenuInicial");
        yield return new WaitForSecondsRealtime(2);
        var events = EventSystem.current;
        var menu = FindObjectsByType<A1BotaoJogar>(FindObjectsSortMode.None).First(a => a.name == "AcoesMenu");
        var panel = menu.transform.parent.Find("MenuPrincipal");
        menu.MostrarPainel("MenuPrincipal");
        Check(events.currentSelectedGameObject == panel.GetComponentsInChildren<Button>()[0].gameObject, "Menu inicia com foco na primeira ação");
        Check(!events.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().deselectOnBackgroundClick, "Clique no fundo preserva o foco do menu");
        testKeyboard = InputSystem.AddDevice<Keyboard>();
        var firstSelected = events.currentSelectedGameObject;
        yield return Press(Key.DownArrow);
        Check(events.currentSelectedGameObject != null && events.currentSelectedGameObject != firstSelected, "Seta para baixo move a seleção pelo Input System");
        events.SetSelectedGameObject(panel.Find("AbrirCreditos").gameObject);
        yield return Press(Key.Enter);
        Check(menu.transform.parent.Find("Creditos").gameObject.activeSelf, "Enter abre o painel selecionado pelo Input System");
        yield return Press(Key.Escape);
        Check(panel.gameObject.activeSelf, "Esc retorna ao menu pelo Input System");
        InputSystem.RemoveDevice(testKeyboard);
        testKeyboard = null;
        Finish();
    }

    void ValidateDeliveredTextures()
    {
        var layout = FindAnyObjectByType<OfficialMuseumLayout>();
        string manifest = layout.ReformulatedModel != null ? "reformulado.json" : "delivery.json";
        var delivery = JsonUtility.FromJson<MuseumDeliveryAssembly.Delivery>(File.ReadAllText(MuseumDeliveryAssembly.Folder + "/" + manifest));
        var museum = layout.transform.Find("Museu_Oficial_FBX");
        foreach (var part in delivery.parts.Where(p => p.id != "Door"))
        {
            var wing = museum.Find(part.id);
            Check(wing != null, "Ala recebida: " + part.id);
            if (wing == null) continue;
            var materials = wing.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m != null).Distinct().ToArray();
            foreach (var spec in part.materials)
            {
                var map = spec.maps.FirstOrDefault(m => !string.IsNullOrEmpty(m.path) &&
                    (m.slot.ToLowerInvariant().Contains("diffuse") || m.slot.ToLowerInvariant().Contains("basecolor")));
                if (map == null) continue; // Missing source files are recorded in the delivery manifest.
                var material = materials.FirstOrDefault(m => MuseumDeliveryAssembly.MatchesMaterial(spec.name, m.name));
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(map.path);
                Check(material != null && texture != null && material.GetTexture("_BaseMap") == texture,
                    "Textura recebida: " + part.id + "/" + spec.name);
                if (material != null) Check(material.GetTextureScale("_BaseMap") == Vector2.one && material.GetTextureOffset("_BaseMap") == Vector2.zero,
                    "UV original: " + part.id + "/" + spec.name);
            }
        }
    }

    IEnumerator Press(Key key)
    {
        InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(key));
        yield return null;
        yield return null;
        InputSystem.QueueStateEvent(testKeyboard, new KeyboardState());
        yield return null;
        yield return null;
    }

    void Capture(Camera camera, string name, int width, int height, bool checkText = false)
    {
        var target = new RenderTexture(width, height, 24);
        var previousTarget = camera.targetTexture;
        var previousActive = RenderTexture.active;
        var canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.renderMode == RenderMode.ScreenSpaceOverlay).ToArray();
        camera.targetTexture = target;
        foreach (var canvas in canvases)
        {
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = camera.nearClipPlane + .01f;
        }
        Canvas.ForceUpdateCanvases(); camera.Render();
        if (checkText)
        {
            foreach (var label in FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).Where(t => t is TextMeshProUGUI && t.gameObject.activeInHierarchy && (t.transform.IsChildOf(GameObject.Find("InventarioDoJogador").transform) || t.transform.root.name == "Canvas_Dialogo_Museu")))
            {
                label.ForceMeshUpdate();
                Check(!label.isTextOverflowing, name + ": texto cabe em " + label.name);
            }
        }
        camera.Render(); RenderTexture.active = target;
        var image = new Texture2D(width, height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, width, height), 0, 0); image.Apply();
        File.WriteAllBytes(MuseumTextureUXValidation.Output + "/" + name + ".png", image.EncodeToPNG());
        foreach (var canvas in canvases) { canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.worldCamera = null; }
        camera.targetTexture = previousTarget; RenderTexture.active = previousActive;
        DestroyImmediate(image); target.Release(); DestroyImmediate(target);
    }
    void Finish()
    {
        finished = true; StopAllCoroutines(); Time.timeScale = 1;
        File.AppendAllText(MuseumTextureUXValidation.Output + "/validation.txt", failed ? "RESULT: FAIL\n" : "RESULT: PASS\n");
        EditorApplication.ExitPlaymode();
    }
}
#endif
