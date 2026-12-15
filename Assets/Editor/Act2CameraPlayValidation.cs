using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class Act2CameraPlayValidation
{
    static Act2CameraPlayValidation()
    {
        EditorApplication.delayCall += () => {
            if (!File.Exists("Temp/CameraPlay.request") || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete("Temp/CameraPlay.request");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) { Debug.LogWarning("Validação cancelada: cena não salva."); return; }
            SessionState.SetString("CameraValidationScene", SceneManager.GetActiveScene().path);
            SessionState.SetBool("CameraValidation", true);
            EditorSceneManager.OpenScene("Assets/BTMAct2/Scenes/Primeira Parte.unity");
            EditorApplication.isPlaying = true;
        };
        EditorApplication.playModeStateChanged += state => {
            if (!SessionState.GetBool("CameraValidation", false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode) new GameObject("CameraValidation").AddComponent<Act2CameraPlayRunner>();
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.SetBool("CameraValidation", false);
                EditorSceneManager.OpenScene(SessionState.GetString("CameraValidationScene", ""));
            }
        };
    }
}

public sealed class Act2CameraPlayRunner : MonoBehaviour
{
    private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
    private void Check(bool ok, string message) => File.AppendAllText("Logs/CameraValidation.txt", (ok ? "PASS " : "FAIL ") + message + "\n");
    private void Awake() => DontDestroyOnLoad(gameObject);
    private IEnumerator Start()
    {
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/CameraValidation.txt", "Testes automatizados em Play nas cenas reais\n");
        yield return new WaitForSecondsRealtime(2);
        var intro = FindAnyObjectByType<Act2OpeningCutscene>();
        if (intro != null) typeof(Act2OpeningCutscene).GetMethod("Skip", Private).Invoke(intro, null);
        yield return null;
        var cameras = FindObjectsByType<SecurityCamera>();
        Check(cameras.Length == 4, "Quatro câmeras de segurança no museu");
        var orbit = FindAnyObjectByType<CameraController>();
        Check(orbit != null && orbit.enabled && orbit.lockOn != null, "Controlador de órbita e lock-on presentes");
        var legacy = FindObjectsByType<ThirdPersonCamera>();
        bool duplicate = false;
        foreach (var item in legacy) duplicate |= item.enabled;
        Check(!duplicate, "Nenhum controlador legado concorrente");
        var mission = Act2MissionFlow.Instance;
        Check(mission != null && !mission.IsPerformingSuspiciousAction, "Circular normalmente não é ação suspeita");
        var player = orbit.target;
        var cc = player.GetComponent<CharacterController>();
        Vector3 oldPosition = player.position;
        cc.enabled = false;
        player.position = new Vector3(1000, 1, 1000);
        Physics.SyncTransforms();
        var sensor = cameras[0];
        sensor.enabled = false;
        sensor.transform.position = player.position + new Vector3(0, 2, -5);
        sensor.transform.LookAt(player.position);
        typeof(SecurityCamera).GetField("player", Private).SetValue(sensor, player);
        var sight = typeof(SecurityCamera).GetMethod("CanSeePlayer", Private);
        cc.enabled = true;
        Physics.SyncTransforms();
        sensor.transform.LookAt(cc.bounds.center);
        Check((bool)sight.Invoke(sensor, null), "Câmera vê jogador desobstruído");
        typeof(SecurityCamera).GetField("scanCenterRotation", Private).SetValue(sensor, sensor.transform.rotation);
        typeof(SecurityCamera).GetField("sweepAngle", Private).SetValue(sensor, 0f);
        var sensorTick = typeof(SecurityCamera).GetMethod("Update", Private);
        sensor.enabled = true;
        var hud = player.GetComponent<Act2OfficialHUD>();
        var hudTick = typeof(Act2OfficialHUD).GetMethod("LateUpdate", Private);
        var icon = (UnityEngine.UI.Image)typeof(Act2OfficialHUD).GetField("surveillanceImage", Private).GetValue(hud);
        Check(icon != null, "Ícone oficial de vigilância instalado no HUD real");
        var meter = Act2StealthMeter.Instance;
        meter.SetActive(true);
        sensorTick.Invoke(sensor, null);
        hudTick.Invoke(hud, null);
        var cone = sensor.transform.Find("Campo de visão");
        var beam = cone != null ? cone.GetComponent<MeshRenderer>() : null;
        Check(beam != null && beam.enabled && beam.sharedMaterial.color.a > 0.08f && beam.sharedMaterial.color.a < 0.3f,
            "Feixe translúcido mostra o campo de visão no museu");
        bool sawOn = false;
        bool sawOff = false;
        float blinkDeadline = Time.unscaledTime + 0.7f;
        while (Time.unscaledTime < blinkDeadline)
        {
            sensorTick.Invoke(sensor, null);
            hudTick.Invoke(hud, null);
            sawOn |= icon.sprite.texture.name == "CameraOn";
            sawOff |= icon.sprite.texture.name == "CameraOff";
            yield return null;
        }
        Check(sawOn && sawOff, "Ícone pisca enquanto câmera vê Ethan");
        Vector2 iconSize = icon.rectTransform.sizeDelta;
        Vector2 iconPosition = icon.rectTransform.anchoredPosition;
        Check(meter.Suspicion == 0, "Vigilância não acumula suspeita sem ação suspeita");
        typeof(Act2MissionFlow).GetField("examining", Private).SetValue(mission, true);
        sensorTick.Invoke(sensor, null);
        Check(meter.Suspicion > 0, "Investigar diante da câmera alimenta medidor existente");
        typeof(Act2MissionFlow).GetField("examining", Private).SetValue(mission, false);
        meter.SetActive(false);
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.transform.position = (sensor.transform.position + player.position) * 0.5f;
        wall.transform.localScale = new Vector3(5, 5, 0.3f);
        Physics.SyncTransforms();
        Check(!(bool)sight.Invoke(sensor, null), "Parede bloqueia vigilância");
        foreach (var other in cameras) if (other != sensor) other.enabled = false;
        sensorTick.Invoke(sensor, null);
        hudTick.Invoke(hud, null);
        Check(icon.sprite.texture.name == "CameraOff", "Arte desligada quando parede bloqueia visão");
        Check(icon.rectTransform.sizeDelta == iconSize && icon.rectTransform.anchoredPosition == iconPosition,
            "Ícone mantém tamanho e posição na troca de estado");
        sensor.enabled = false;
        meter.SetActive(true);
        int flagsBefore = mission.DetectionCount;
        meter.ReportExposure(0.01f);
        hudTick.Invoke(hud, null);
        var dial = (UnityEngine.UI.Image)typeof(Act2OfficialHUD).GetField("stealthImage", Private).GetValue(hud);
        Check(dial.sprite.texture.name == "Stealth25", "Círculo avisa no início da exposição");
        meter.SetActive(false);
        meter.SetActive(true);
        meter.ReportCameraExposure(0.5f);
        hudTick.Invoke(hud, null);
        Check(Mathf.Approximately(meter.Suspicion, 0.5f) && !meter.HasActiveAlert && dial.sprite.texture.name == "Stealth50",
            "Círculo mostra a suspeita parcial sem disparar alerta antes do flagrante");
        meter.ReportCameraExposure(0.4f);
        Check(meter.Suspicion <= 0.5f, "Duas câmeras não somam exposição no mesmo quadro");
        meter.ReportExposure(1f);
        meter.ReportExposure(1f);
        hudTick.Invoke(hud, null);
        Check(meter.HasActiveAlert && mission.DetectionCount == flagsBefore + 1 && dial.sprite.texture.name == "Stealth100",
            "Círculo cheio registra um único flagrante por exposição");
        meter.SetActive(false);
        Destroy(wall);
        yield return null;
        var controller = player.GetComponent<PlayerController>();
        controller.enabled = false;
        orbit.transform.rotation = Quaternion.Euler(10, 0, 0);
        orbit.SyncOrbitToCurrentTransform();
        Cursor.lockState = CursorLockMode.Locked;
        var cameraTick = typeof(CameraController).GetMethod("LateUpdate", Private);
        for (int i = 0; i < 120; i++) cameraTick.Invoke(orbit, null);
        float standingHeight = (float)typeof(CameraController).GetField("currentHeight", Private).GetValue(orbit);
        typeof(PlayerController).GetField("isCrouching", Private).SetValue(controller, true);
        for (int i = 0; i < 120; i++) cameraTick.Invoke(orbit, null);
        float crouchedHeight = (float)typeof(CameraController).GetField("currentHeight", Private).GetValue(orbit);
        Check(crouchedHeight < standingHeight - 0.2f, "Altura de acompanhamento diminui ao agachar");
        typeof(PlayerController).GetField("isCrouching", Private).SetValue(controller, false);
        for (int i = 0; i < 120; i++) cameraTick.Invoke(orbit, null);
        Check(Mathf.Abs((float)typeof(CameraController).GetField("currentHeight", Private).GetValue(orbit) - standingHeight) < 0.05f, "Altura retorna ao levantar");
        var view = orbit.GetComponent<Camera>();
        float initialFov = view.fieldOfView;
        controller.enabled = true;
        typeof(PlayerController).GetField("sprintToggled", Private).SetValue(controller, true);
        typeof(PlayerController).GetField("currentMoveSpeed", Private).SetValue(controller, controller.sprintSpeed);
        for (int i = 0; i < 120; i++) cameraTick.Invoke(orbit, null);
        Check(Mathf.Abs(view.fieldOfView - initialFov - orbit.sprintFovIncrease) < 0.1f, "FOV aumenta 3 graus na corrida");
        controller.enabled = false;
        for (int i = 0; i < 120; i++) cameraTick.Invoke(orbit, null);
        Check(Mathf.Abs(view.fieldOfView - initialFov) < 0.1f, "FOV retorna ao parar");
        Vector3 pivot = player.position + Vector3.up * standingHeight;
        Vector3 direction = (orbit.transform.position - pivot).normalized;
        float freeDistance = Vector3.Distance(pivot, orbit.transform.position);
        var obstacle = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obstacle.transform.position = pivot + direction * (freeDistance * 0.5f);
        obstacle.transform.rotation = orbit.transform.rotation;
        obstacle.transform.localScale = new Vector3(4, 4, 0.2f);
        Physics.SyncTransforms();
        cameraTick.Invoke(orbit, null);
        Check(Vector3.Distance(pivot, orbit.transform.position) < freeDistance * 0.6f, "Parede aproxima a câmera imediatamente");
        obstacle.GetComponent<Collider>().enabled = false;
        Physics.SyncTransforms();
        cameraTick.Invoke(orbit, null);
        Check(Vector3.Distance(pivot, orbit.transform.position) < freeDistance - 0.1f, "Retorno não salta para distância total");
        Destroy(obstacle);
        var dummy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        dummy.transform.position = player.position + new Vector3(2, 0, 5);
        var enemy = dummy.AddComponent<EnemyHealth>();
        Physics.SyncTransforms();
        Check(orbit.lockOn.TryLock(enemy), "Adquire EnemyHealth existente como alvo");
        for (int i = 0; i < 120; i++) cameraTick.Invoke(orbit, null);
        Quaternion lockedRotation = orbit.transform.rotation;
        orbit.lockOn.Release();
        cameraTick.Invoke(orbit, null);
        Check(Quaternion.Angle(lockedRotation, orbit.transform.rotation) < 0.1f, "Soltar alvo preserva orientação exibida");
        orbit.lockOn.TryLock(enemy);
        dummy.SetActive(false);
        typeof(CombatLockOn).GetMethod("Update", Private).Invoke(orbit.lockOn, null);
        Check(orbit.lockOn.CurrentTarget == null, "Alvo desativado libera fixação");
        Destroy(dummy);
        Vector3 beforePause = orbit.transform.position;
        Time.timeScale = 0;
        cameraTick.Invoke(orbit, null);
        Check(orbit.transform.position == beforePause && Cursor.lockState == CursorLockMode.None, "Bloqueio de gameplay congela órbita e libera cursor");
        Time.timeScale = 1;
        cc.enabled = false; player.position = oldPosition; cc.enabled = true;
        Act2ElisaIntroduction.SkipOnNextLoad = true;
        SceneManager.LoadScene("Assets/BTMAct2/Scenes/Segunda Parte.unity");
        yield return new WaitForSecondsRealtime(3);
        orbit = FindAnyObjectByType<CameraController>();
        Check(orbit != null && orbit.enabled && orbit.lockOn != null, "Órbita e lock-on inicializados na fábrica");
        Check(FindObjectsByType<SecurityCamera>().Length == 0, "Fábrica histórica sem vigilância eletrônica");
        var factoryHud = orbit.target.GetComponent<Act2OfficialHUD>();
        Check(typeof(Act2OfficialHUD).GetField("surveillanceImage", Private).GetValue(factoryHud) == null,
            "Fábrica não exibe ícone de vigilância eletrônica");
        Check(orbit != null && !orbit.target.GetComponent<PlayerController>().combatEnabled, "Combate da fase permanece desativado");
        File.AppendAllText("Logs/CameraValidation.txt", "END\n");
        EditorApplication.isPlaying = false;
    }
}
