using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-100)]
public class A1MuseumSceneBootstrap : MonoBehaviour
{
    void Start()
    {
        bool infiltration = SceneManager.GetActiveScene().name == "A1_Museu_Infiltracao";
        bool ending = SceneManager.GetActiveScene().name == "A1_Museu_Desfecho";
        CleanScene();
        HideBootstrapMesh();
        var museum = OfficialMuseumLayout.Build();
        if (museum == null) return;
        ConfigurePlayer(infiltration, ending);
        ConfigureCamera();
        A1MuseumStorySet.Build(museum.transform, infiltration, ending);
        museum.PrepareNavigation();
        if (ending)
            gameObject.AddComponent<A1MuseumEnding>();
        else if (infiltration)
        {
            A1SecurityCamera.ResetForNewRun();
            AddSecurityCamera(museum.transform, "Camera_Corredor_3", "pasted__Camera", OfficialMuseumLayout.P(1.55f, 1, 7.8f));
            AddSecurityCamera(museum.transform, "Camera_Galeria_RI", "pasted__Camera3", OfficialMuseumLayout.P(-13, 1, 8));
            AddSecurityCamera(museum.transform, "Camera_Rotunda", "pasted__Camera7", OfficialMuseumLayout.P(4, 1, -8));
            gameObject.AddComponent<A1MuseumInfiltrationFlow>();
        }
        else if (GetComponent<A1MuseumIntroFlow>() == null)
            gameObject.AddComponent<A1MuseumIntroFlow>();
        AddMuseumLighting(museum, infiltration);
        SceneVisualPolish.ApplyInterior(gameObject, museum: true);
    }

#if UNITY_EDITOR
    public void BuildPreviewInEditor()
    {
        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            if (root != gameObject && !Keep(root)) DestroyImmediate(root);
        HideBootstrapMesh();
        var museum = OfficialMuseumLayout.Build();
        if (museum == null) return;
        bool ending = SceneManager.GetActiveScene().name == "A1_Museu_Desfecho";
        bool infiltration = SceneManager.GetActiveScene().name == "A1_Museu_Infiltracao";
        ConfigurePlayer(infiltration, ending);
        ConfigureCamera();
        AddMuseumLighting(museum, infiltration);
    }
#endif

    static bool Keep(GameObject root) => root.CompareTag("Player") || root.CompareTag("MainCamera") || root.name == "Canvas" || root.name == "EventSystem" || root.name == "InventarioDoJogador";

    void CleanScene()
    {
        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (root == gameObject || Keep(root)) continue;
            if (A1JournalUI.Instance != null && A1JournalUI.Instance.journalPanel != null && root == A1JournalUI.Instance.journalPanel.transform.root.gameObject) continue;
            root.SetActive(false);
            Destroy(root);
        }
    }

    void HideBootstrapMesh()
    {
        if (TryGetComponent<Renderer>(out var renderer)) renderer.enabled = false;
        if (TryGetComponent<Collider>(out var collider)) collider.enabled = false;
        transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        transform.localScale = Vector3.one;
        gameObject.name = "Bootstrap_Museu";
    }

    static void ConfigurePlayer(bool infiltration, bool ending)
    {
        Vector3 position = ending ? OfficialMuseumLayout.BathroomArrival : infiltration ? OfficialMuseumLayout.InfiltrationArrival : OfficialMuseumLayout.Arrival;
        float heading = ending ? A1MuseumServiceRooms.BathroomFacing + 180f : infiltration ? 270f : 180f;
        var player = GameObject.FindWithTag("Player");
        if (player == null) return;
        var body = player.GetComponent<CharacterController>();
        if (body != null)
        {
            body.enabled = false;
            body.height = 1.80f;
            body.radius = .30f;
            body.center = new Vector3(0, -.60f, 0);
            body.skinWidth = .035f;
        }
        player.transform.SetPositionAndRotation(position, Quaternion.Euler(0, heading, 0));
        if (body != null && player.TryGetComponent<EthanCharacterVisual>(out var ethan))
        {
            ethan.AlignToCapsule(body);
        }
        else
        {
            foreach (Transform child in player.transform)
            {
                var visual = child.GetComponentInChildren<SkinnedMeshRenderer>();
                if (visual == null || !visual.enabled) continue;
                child.localScale = Vector3.one * .91f;
                child.position += Vector3.up * (position.y - 1.5f - visual.bounds.min.y);
                break;
            }
        }
        if (body != null) body.enabled = true;
        if (player.TryGetComponent<A1PlayerController>(out var controller))
        {
            controller.standingHeight = 1.80f;
            controller.crouchingHeight = 1.12f;
            controller.SetCharacterRole(A1PlayerCharacterRole.Ethan);
        }
        var demo = player.GetComponent<A1CollectibleDemoSpawner>();
        if (demo != null)
        {
            demo.enabled = false;
            if (Application.isPlaying) Destroy(demo); else DestroyImmediate(demo);
        }
    }

    static void ConfigureCamera()
    {
        var player = GameObject.FindWithTag("Player");
        var camera = Camera.main;
        if (player == null || camera == null) return;
        var orbit = camera.GetComponent<A1CameraController>();
        if (orbit != null)
        {
            orbit.target = player.transform;
            orbit.distance = 3.05f;
            orbit.heightOffset = .23f;
            camera.transform.SetPositionAndRotation(player.transform.position - player.transform.forward * orbit.distance + Vector3.up * .9f,
                Quaternion.Euler(10, player.transform.eulerAngles.y, 0));
            orbit.SyncOrbitToCurrentTransform();
        }
        player.GetComponent<A1PlayerPickup>()?.ConfigureSceneReferences(camera, player.transform);
        player.GetComponent<A1PlayerInteraction>()?.ConfigureInteractionUI(GameObject.Find("InteractionPrompt"));
    }

    static void AddMuseumLighting(OfficialMuseumLayout museum, bool infiltration)
    {
        var sun = new GameObject("Luz_Ambiente_Museu", typeof(Light)).GetComponent<Light>();
        sun.transform.SetParent(museum.transform, false);
        sun.type = LightType.Directional;
        sun.color = new Color(.74f, .85f, 1f);
        sun.intensity = infiltration ? .38f : .47f;
        sun.transform.rotation = Quaternion.Euler(48, -31, 0);
        RenderSettings.sun = sun;

        foreach (var light in museum.GetComponentsInChildren<Light>())
        {
            if (light.name == "Luz_Interior")
            {
                light.range = 11f;
                light.spotAngle = 102f;
                light.innerSpotAngle = 62f;
                light.intensity = infiltration ? 6.8f : 7.8f;
                light.color = new Color(1f, .84f, .66f);
                light.shadows = LightShadows.Soft;
                light.shadowStrength = .52f;
                light.shadowNormalBias = .22f;
            }
            else if (light.name == "Preenchimento")
            {
                light.range = 6.5f;
                light.intensity = 1.1f;
                light.color = new Color(.67f, .78f, 1f);
            }
        }

        Vector3 entrance = OfficialMuseumLayout.P(1.9f, 1.0f, 11.1f);
        AddAccent(museum.transform, "Luz_Recepcao", entrance + new Vector3(-1.8f, 2.4f, 1.8f), entrance, 8f, 4.5f);
        var necklaceCase = museum.NecklaceDisplayCase != null
            ? museum.NecklaceDisplayCase.bounds.center
            : OfficialMuseumLayout.P(-15.9f, 1.58f, 9.3f);
        necklaceCase.y = OfficialMuseumLayout.NecklaceShelfHeight + .1f;
        AddAccent(museum.transform, "Luz_Vitrine_Colar", necklaceCase + new Vector3(1.7f, 2.05f, -.85f), necklaceCase, 5.5f, 5.7f);
        var rotunda = OfficialMuseumLayout.P(4.1f, .35f, -9.15f);
        AddAccent(museum.transform, "Luz_Rotunda", rotunda + new Vector3(-1f, 3.55f, 1.25f), rotunda, 9f, 6f);
    }

    static void AddAccent(Transform parent, string name, Vector3 position, Vector3 focus, float range, float intensity)
    {
        var spot = new GameObject(name, typeof(Light)).GetComponent<Light>();
        spot.transform.SetParent(parent, false);
        spot.transform.SetPositionAndRotation(position, Quaternion.LookRotation(focus - position));
        spot.type = LightType.Spot;
        spot.range = range;
        spot.spotAngle = 67f;
        spot.innerSpotAngle = 45f;
        spot.color = new Color(1f, .85f, .65f);
        spot.intensity = intensity;
    }

    static void AddSecurityCamera(Transform root, string name, string model, Vector3 target)
    {
        var authored = root.GetComponent<OfficialMuseumLayout>().FindReformulatedPiece(model)
            ?? root.Find("Museu_Oficial_FBX/Part1/Camera/pasted__Holder/" + model);
        if (authored == null || !authored.TryGetComponent<Renderer>(out var renderer)) return;
        Vector3 position = renderer.bounds.center;
        var mount = new GameObject(name);
        mount.transform.SetParent(root, false);
        mount.transform.SetPositionAndRotation(position, Quaternion.LookRotation(target - position));
        mount.AddComponent<A1SecurityCamera>().Configure(12, 48, 2.7f);
        BTMCameraModelAim.Attach(authored, mount.transform);
    }
}
