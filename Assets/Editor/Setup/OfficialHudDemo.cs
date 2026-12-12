using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Visible, editor-only sandbox using the real HUD and gameplay meters.</summary>
[InitializeOnLoad]
public static class OfficialHudDemo
{
    private const string Key = "BTM.OfficialHudDemo";
    [Serializable]
    private class SceneList
    {
        public SceneSetup[] scenes;
    }

    static OfficialHudDemo() => EditorApplication.playModeStateChanged += OnMode;

    [MenuItem("Beyond The Mirror/Demonstrar HUD (vida, furia e furtividade)")]
    public static void StartDemo()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Encerre o Play Mode antes de iniciar a demonstração isolada do HUD.");
            return;
        }

        for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)
            {
                Debug.LogWarning("Salve a cena antes da demonstração do HUD.");
                return;
            }

        SessionState.SetString(Key + ".Scenes", JsonUtility.ToJson(new SceneList { scenes = EditorSceneManager.GetSceneManagerSetup() }));
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SessionState.SetBool(Key, true);
        EditorApplication.EnterPlaymode();
    }

    private static void OnMode(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(Key, false))
            return;
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            new GameObject("DemonstracaoHUD").AddComponent<OfficialHudDemoRunner>();
            var view = EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor"));
            view.maximized = true;
            view.Focus();
        }

        if (state == PlayModeStateChange.EnteredEditMode)
        {
            SessionState.SetBool(Key, false);
            var previous = JsonUtility.FromJson<SceneList>(SessionState.GetString(Key + ".Scenes", ""));
            if (previous != null && previous.scenes != null && previous.scenes.Length > 0 && !string.IsNullOrEmpty(previous.scenes[0].path))
                EditorSceneManager.RestoreSceneManagerSetup(previous.scenes);
        }
    }
}

public sealed class OfficialHudDemoRunner : MonoBehaviour
{
    private const string Output = "Logs/OfficialHudDemo";
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private GameObject actor;
    private A1PlayerController player;
    private A1PlayerHealth health;
    private FuryMeter fury;
    private EthanStealthMeter stealth;
    private float exposure;
    private string stage = "Preparando a demonstração";
    private Coroutine automatic;
    private int cycle;
    private GUIStyle title, body, button, small;

    private void Start()
    {
        Directory.CreateDirectory(Output);
        File.WriteAllText(Output + "/report.txt", "Visible HUD demonstration — real damage and fury, simulated exposure input.\n");
        var camera = new GameObject("CameraDemonstracaoHUD").AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.115f, .13f, .14f);
        camera.tag = "MainCamera";
        Application.runInBackground = true;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        automatic = StartCoroutine(Demonstrate());
    }

    private void ResetActor(A1PlayerCharacterRole role)
    {
        Time.timeScale = 1;
        if (actor != null)
            DestroyImmediate(actor);
        var oldInventory = GameObject.Find("InventarioDoJogador");
        if (oldInventory != null)
            DestroyImmediate(oldInventory);
        actor = new GameObject("JogadorDemonstracao");
        player = actor.AddComponent<A1PlayerController>();
        player.enabled = false;
        player.SetCharacterRole(role);
        health = actor.AddComponent<A1PlayerHealth>();
        health.ApplyCharacterRole();
        fury = actor.GetComponent<FuryMeter>();
        // Demo pacing only; normal game configuration is untouched.
        Set(fury, "secondsToFill", 100000f);
        Set(fury, "fullChargeHoldSeconds", 2f);
        Set(fury, "furyBuffDuration", 6f);
        stealth = actor.GetComponent<EthanStealthMeter>();
        exposure = 0;
        if (stealth != null)
            stealth.enabled = false;
    }

    private static void Set(object owner, string name, object value) => owner.GetType().GetField(name, Private).SetValue(owner, value);

    private void Update()
    {
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        if (stealth != null && !health.IsDead)
        {
            // Only the sensor input is simulated. The same runtime HUD reads the actual meter.
            stealth.enabled = false;
            typeof(EthanStealthMeter).GetProperty("Exposure").SetValue(stealth, exposure);
        }
    }

    private void Damage()
    {
        if (!player.CanFight)
        {
            CaptureEthan();
            return;
        }

        health.TakeDamage(health.MaxHealth * .25f);
        // Hold the empty bar for inspection instead of ending the demo with a defeat overlay.
        health.StopAllCoroutines();
        stage = "ELISA · recebeu dano: vida " + Mathf.RoundToInt(health.CurrentHealth / health.MaxHealth * 100) + "%";
    }

    private void CaptureEthan()
    {
        exposure = 1;
        health.HandleSecurityDetection();
        health.StopAllCoroutines();
        stage = "ETHAN · capturado: furtividade 100%, vida zerada de uma vez";
        Record("Ethan capture empties health", health.IsDead && health.CurrentHealth == 0);
    }

    private void StopAutomatic()
    {
        if (automatic != null)
            StopCoroutine(automatic);
        automatic = null;
    }

    private IEnumerator Demonstrate()
    {
        while (true)
        {
            cycle++;
            ResetActor(A1PlayerCharacterRole.Elisa);
            stage = "1/4 · VIDA — observe o encaixe com o círculo e o flash ao receber dano";
            yield return new WaitForSecondsRealtime(3);
            for (int i = 1; i <= 4; i++)
            {
                Damage();
                Record("Damage step " + i, Mathf.Approximately(health.CurrentHealth / health.MaxHealth, 1 - i * .25f));
                if (i == 1)
                    ScreenCapture.CaptureScreenshot(Output + "/Flash.png");
                yield return new WaitForSecondsRealtime(1.6f);
            }

            ResetActor(A1PlayerCharacterRole.Elisa);
            stage = "2/4 · FÚRIA — carregando o círculo vermelho";
            yield return new WaitForSecondsRealtime(1);
            for (int i = 1; i <= 4; i++)
            {
                fury.AddStealthBonus(.25f);
                Record("Fury charge step " + i, fury.Charge >= i * .25f);
                yield return new WaitForSecondsRealtime(1.2f);
            }

            ScreenCapture.CaptureScreenshot(Output + "/FuriaCheia.png");
            // A fúria cheia espera o R (como no Ato 3); a demonstração aciona por código.
            fury.TryActivate();
            stage = "FÚRIA ATIVA — o bônus entra e a carga diminui até esvaziar";
            yield return new WaitForSecondsRealtime(8);
            Record("Fury activates and expires", !fury.IsEmpowered && fury.Charge < .01f);
            ResetActor(A1PlayerCharacterRole.Ethan);
            stage = "3/4 · FURTIVIDADE — entrada de detecção simulada, somente cinza/azulada";
            yield return new WaitForSecondsRealtime(2);
            for (int i = 1; i <= 3; i++)
            {
                exposure = i * .25f;
                yield return new WaitForSecondsRealtime(1.4f);
            }

            ScreenCapture.CaptureScreenshot(Output + "/Furtividade.png");
            stage = "FORA DE VISTA — o medidor recua ao sair da detecção";
            for (int i = 2; i >= 0; i--)
            {
                exposure = i * .25f;
                yield return new WaitForSecondsRealtime(.9f);
            }

            stage = "4/4 · CAPTURA — o segurança pega Ethan e zera toda a vida";
            yield return new WaitForSecondsRealtime(2);
            CaptureEthan();
            yield return new WaitForSecondsRealtime(.3f);
            ScreenCapture.CaptureScreenshot(Output + "/EthanCapturado.png");
            yield return new WaitForSecondsRealtime(3);
            stage = "CICLO CONCLUÍDO · todas as barras demonstradas · repetindo em instantes";
            File.AppendAllText(Output + "/report.txt", "CYCLE COMPLETE: " + cycle + "\n");
            yield return new WaitForSecondsRealtime(3);
        }
    }

    private static void Record(string message, bool pass) => File.AppendAllText(Output + "/report.txt", (pass ? "PASS: " : "FAIL: ") + message + "\n");

    private void OnGUI()
    {
        if (health == null)
            return;
        if (title == null)
        {
            title = new GUIStyle(GUI.skin.label)
            {
                fontSize = 32,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            body = new GUIStyle(GUI.skin.label)
            {
                fontSize = 22,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
            small = new GUIStyle(body)
            {
                fontSize = 17
            };
            button = new GUIStyle(GUI.skin.button)
            {
                fontSize = 19
            };
        }

        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(Screen.width / 1920f, Screen.height / 1080f, 1));
        GUI.Label(new Rect(260, 380, 1400, 55), "DEMONSTRAÇÃO DO HUD", title);
        GUI.Label(new Rect(230, 455, 1460, 85), stage, body);
        string detail = player.CanFight ? "Vida " + Mathf.RoundToInt(health.CurrentHealth / health.MaxHealth * 100) + "%   ·   Fúria " + Mathf.RoundToInt(fury.Charge * 100) + "%" : "Vida " + Mathf.RoundToInt(health.CurrentHealth / health.MaxHealth * 100) + "%   ·   Detecção " + Mathf.RoundToInt(exposure * 100) + "%";
        GUI.Label(new Rect(300, 552, 1320, 45), detail, body);
        GUI.Label(
            new Rect(300, 615, 1320, 42),
            automatic != null ? "Ciclo automático em andamento. Use os botões para assumir o teste." : "Modo manual. Clique em Automático para repetir a demonstração completa.",
            small);
        if (GUI.Button(new Rect(300, 710, 210, 54), "Elisa / reiniciar", button))
        {
            StopAutomatic();
            ResetActor(A1PlayerCharacterRole.Elisa);
            stage = "ELISA · teste manual";
        }

        if (GUI.Button(new Rect(525, 710, 210, 54), "Tomar dano", button))
        {
            StopAutomatic();
            Damage();
        }

        if (GUI.Button(new Rect(750, 710, 210, 54), "Fúria +25%", button))
        {
            StopAutomatic();
            if (!player.CanFight || health.IsDead)
                ResetActor(A1PlayerCharacterRole.Elisa);
            fury.AddStealthBonus(.25f);
            stage = "ELISA · carregando fúria";
        }

        if (GUI.Button(new Rect(975, 710, 210, 54), "Ethan / reiniciar", button))
        {
            StopAutomatic();
            ResetActor(A1PlayerCharacterRole.Ethan);
            stage = "ETHAN · teste manual";
        }

        if (GUI.Button(new Rect(1200, 710, 210, 54), "Detecção +25%", button))
        {
            StopAutomatic();
            if (player.CanFight)
                ResetActor(A1PlayerCharacterRole.Ethan);
            exposure = Mathf.Min(1, exposure + .25f);
            if (exposure >= 1)
                CaptureEthan();
            else
                stage = "ETHAN · exposição simulada";
        }

        if (GUI.Button(new Rect(660, 800, 280, 54), "Automático", button))
        {
            StopAutomatic();
            automatic = StartCoroutine(Demonstrate());
        }

        if (GUI.Button(new Rect(980, 800, 280, 54), "Encerrar demonstração", button))
            EditorApplication.ExitPlaymode();
        GUI.Label(
            new Rect(330, 900, 1260, 65),
            "Teste isolado no Unity · sem alterar o progresso da campanha\nEspelho sem silhueta, conforme combinado.",
            small);
    }

    private void OnDestroy() => Time.timeScale = 1;
}
