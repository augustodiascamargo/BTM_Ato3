using UnityEngine;

public class A1DreamSceneBootstrap : MonoBehaviour
{
    private Transform content;
    private Texture2D windowSky;

    private void Start() => Build();

#if UNITY_EDITOR
    public void BuildPreviewInEditor() => Build();
#endif

    private void Build()
    {
        var camera = Camera.main;
        foreach (var root in gameObject.scene.GetRootGameObjects())
        {
            if (root == gameObject || (camera != null && root == camera.gameObject))
                continue;
            root.SetActive(false);
            Remove(root);
        }

        foreach (var renderer in GetComponents<Renderer>()) renderer.enabled = false;
        foreach (var collider in GetComponents<Collider>()) collider.enabled = false;
        transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        transform.localScale = Vector3.one;
        camera = PrepareCamera(camera);

        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            var child = transform.GetChild(i);
            if (child.name is not ("Cinematica_Sonho" or "Cenario_Onirico_Fabrica" or "Quarto_de_Ethan" or "Canvas_Cutscene")) continue;
            child.gameObject.SetActive(false);
            Remove(child.gameObject);
        }
        if (windowSky != null) Remove(windowSky);
        content = new GameObject("Cinematica_Sonho").transform;
        content.SetParent(transform, false);

        var previous = GetComponent<OpeningDreamCutscene>();
        if (previous != null)
        {
            previous.enabled = false;
            Remove(previous);
        }

        var cutscene = gameObject.AddComponent<OpeningDreamCutscene>();
        var world = BuildFactory(out var factory, out var machinery, out var worker, out var workerExit,
            out var woman, out var necklace);
        var morning = BuildMorning(out var wakingView, out var wakingFocus);

        Vector3 first = Point(factory, "Guarda1");
        Vector3 last = Point(factory, "Guarda2");
        Vector3 aisle = (last - first).normalized;
        Vector3 mill = Point(factory, "Fiadeira");
        Vector3 look = Vector3.Lerp(mill, Point(factory, "Operario3"), .20f) + Vector3.up * 1.08f;
        var factoryView = new OpeningDreamCutscene.Shot(first - aisle * 1.22f + Vector3.up * 1.71f, look, .43f);
        var mirrorView = new OpeningDreamCutscene.Shot(first + aisle * .06f + Vector3.up * 1.64f, look, .17f);
        Vector3 womanView = first + aisle * .67f + Vector3.up * 1.56f;
        var ladyShot = new OpeningDreamCutscene.Shot(womanView, woman.transform.position + Vector3.up * 1.44f, .13f);
        var morningShot = new OpeningDreamCutscene.Shot(wakingView, wakingFocus, .14f);

        cutscene.Configure(camera, world, morning, worker, workerExit, machinery, woman, necklace,
            factoryView, mirrorView, ladyShot, morningShot);
        if (Application.isPlaying)
            SceneVisualPolish.Apply(gameObject, true, true);
    }

    private GameObject BuildFactory(out Transform factory, out Transform machinery, out Animator walker,
        out Vector3 workerExit, out GameObject woman, out GameObject necklace)
    {
        var world = new GameObject("Cenario_Onirico_Fabrica");
        world.transform.SetParent(content, false);
        var model = Resources.Load<GameObject>("OfficialFactory/FabricaTextil");
        factory = Instantiate(model, world.transform).transform;
        factory.name = "Fabrica_Oficial_Sonho";
        var movement = Resources.Load<AnimatorOverrideController>("CombatFemale");
        Vector3 mill = Point(factory, "Fiadeira");
        Vector3 first = Point(factory, "Guarda1");
        Vector3 last = Point(factory, "Guarda2");
        Vector3 aisle = (last - first).normalized;
        Vector3 across = Vector3.ProjectOnPlane(mill - Vector3.Lerp(first, last, .5f), aisle).normalized;
        Vector3 workerStart = Vector3.Lerp(first, last, .27f) + across * .36f;
        workerExit = last + across * .36f;
        walker = Actor(world.transform, "Opéraria atravessando", "FactoryStoryArt/OperariaTextil", workerStart, workerExit, movement, .11f);
        Actor(world.transform, "Trabalhadora da fiadeira", "FactoryStoryArt/OperariaFabrica", mill, Point(factory, "Metalurgico1"), movement, .68f);
        Actor(world.transform, "Metalúrgico", "FactoryStoryArt/GuardaFabrica2", Point(factory, "Metalurgico2"), mill,
            movement.runtimeAnimatorController, .37f);
        Actor(world.transform, "Trabalhadora da linha", "FactoryStoryArt/OperariaTextil", Point(factory, "Operario3"), mill, movement, .9f);
        machinery = factory.Find("Block_pTorus15");

        var lady = Actor(world.transform, "Senhora_do_Sonho", "OfficialMuseum/Personagens/Faxineira",
            Vector3.Lerp(first, last, .59f), first, movement, .34f);
        woman = lady.gameObject;
        ShadeWoman(woman);
        woman.SetActive(false);
        necklace = A1OfficialItems.Create(A1OfficialItems.Necklace, world.transform);
        necklace.name = "Colar_Oferecido";
        necklace.SetActive(false);

        var key = new Color(1f, .76f, .52f);
        Spot(world.transform, "Luz da fiadeira", Point(factory, "LuzLinha") + Vector3.up * 2.95f, mill + Vector3.up * .35f, 9.4f, 8.1f, 105f, key);
        Spot(world.transform, "Luz dos operários", last + Vector3.up * 2.75f, mill + Vector3.up * 1.1f, 7.6f, 5.5f, 88f, key);
        Spot(world.transform, "Luz fria da passagem", first + Vector3.up * 2.35f - aisle * 1.35f, mill + Vector3.up * .95f,
            9.3f, 3.7f, 91f, new Color(.57f, .77f, .91f));
        Spot(world.transform, "Recorte âmbar", last + Vector3.up * 2.16f, woman.transform.position + Vector3.up * 1.32f,
            4.4f, 3.1f, 61f, new Color(1f, .63f, .36f));
        return world;
    }

    private GameObject BuildMorning(out Vector3 view, out Vector3 focus)
    {
        var room = new GameObject("Quarto_de_Ethan");
        room.transform.SetParent(content, false);
        room.transform.position = new Vector3(0, 0, -80);
        var props = room.AddComponent<A1SceneProps>();
        props.Initialize();
        var plaster = props.Mat("Reboco_Quarto", new Color(.44f, .40f, .33f));
        var curtain = props.Mat("Cortina_Quarto", new Color(.32f, .35f, .33f));
        var window = props.Mat("Luz_Manha", new Color(.89f, .78f, .6f));
        window.shader = Shader.Find("Universal Render Pipeline/Unlit");
        window.color = Color.white;
        window.SetTexture("_BaseMap", PaintDawn());
        props.Shape("Parede", new Vector3(0, 2.35f, 2.1f), new Vector3(9f, 4.8f, .17f), plaster, false);
        props.Shape("Janela", new Vector3(.38f, 2.03f, 1.99f), new Vector3(1.44f, 1.74f, .04f), window, false);
        props.Shape("Batente vertical", new Vector3(.38f, 2.03f, 1.94f), new Vector3(.046f, 1.78f, .06f), props.Wood, false);
        props.Shape("Batente horizontal", new Vector3(.38f, 2.03f, 1.94f), new Vector3(1.48f, .042f, .06f), props.Wood, false);
        props.Shape("Peitoril", new Vector3(.38f, 1.14f, 1.89f), new Vector3(1.58f, .09f, .24f), props.Wood, false);
        for (int edge = -1; edge <= 1; edge += 2)
            for (int fold = 0; fold < 5; fold++)
                props.Shape("Dobra da cortina", new Vector3(.38f + edge * (.57f + fold * .088f), 1.89f, 1.86f - (fold % 2) * .025f),
                    new Vector3(.132f, .995f + fold * .01f, .135f), curtain, false, PrimitiveType.Cylinder);
        props.Shape("Mesa de cabeceira", new Vector3(-.61f, .48f, 1.26f), new Vector3(.82f, .96f, .63f), props.Wood, false);
        var book = props.Shape("Caderno na mesa", new Vector3(-.36f, .998f, 1.19f), new Vector3(.29f, .062f, .34f),
            props.Mat("Capa do caderno", GamePalette.MirrorGreen), false);
        book.transform.localRotation = Quaternion.Euler(0f, -16f, 0f);
        var pages = props.Mat("Páginas do caderno", GamePalette.Paper);
        var bookBlock = props.Shape("Páginas na borda", book.transform.localPosition, new Vector3(.295f, .038f, .305f), pages, false);
        bookBlock.transform.localRotation = book.transform.localRotation;
        props.Shape("Abajur", new Vector3(-.7f, 1.37f, 1.25f), new Vector3(.39f, .22f, .39f), props.Cloth, false, PrimitiveType.Cylinder);
        props.Shape("Haste do abajur", new Vector3(-.7f, 1.13f, 1.25f), new Vector3(.055f, .18f, .055f), props.Brass, false, PrimitiveType.Cylinder);
        props.Shape("Piso", new Vector3(0, -.082f, 0), new Vector3(6f, .16f, 5f), props.Wood, false);
        view = room.transform.TransformPoint(new Vector3(-.14f, 1.52f, -1.48f));
        focus = room.transform.TransformPoint(new Vector3(.23f, 1.93f, 1.96f));
        Spot(room.transform, "Luz da manhã", room.transform.TransformPoint(new Vector3(.43f, 2.65f, 1.92f)),
            room.transform.TransformPoint(new Vector3(-1.15f, 1.25f, .65f)), 7f, 5.2f, 105f, new Color(1f, .8f, .59f));
        Spot(room.transform, "Preenchimento do quarto", view + Vector3.up, focus, 8f, 2.6f, 97f, new Color(.73f, .82f, .91f));
        room.SetActive(false);
        return room;
    }

    private Texture2D PaintDawn()
    {
        windowSky = new Texture2D(48, 64, TextureFormat.RGBA32, false)
        {
            name = "Luz do céu pela janela",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        for (int y = 0; y < windowSky.height; y++)
        for (int x = 0; x < windowSky.width; x++)
        {
            Vector2 uv = new Vector2(x / 47f, 1f - y / 63f);
            Color sky = Color.Lerp(new Color(1f, .78f, .49f), new Color(.55f, .70f, .81f), Mathf.SmoothStep(0f, 1f, uv.y));
            float glow = 1f - Mathf.SmoothStep(0f, 1f, Vector2.Distance(uv, new Vector2(.72f, .36f)) / .34f);
            windowSky.SetPixel(x, y, Color.Lerp(sky, new Color(1f, .93f, .72f), glow));
        }
        windowSky.Apply(false, true);
        return windowSky;
    }

    private void OnDestroy()
    {
        if (windowSky != null) Remove(windowSky);
    }

    private static void ShadeWoman(GameObject woman)
    {
        var shadow = new MaterialPropertyBlock();
        foreach (var renderer in woman.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var materials = renderer.sharedMaterials;
            for (int slot = 0; slot < materials.Length; slot++)
            {
                if (materials[slot] == null) continue;
                string material = materials[slot].name;
                if (material != "oldlady_skin" && material != "Elisa_eye") continue;
                shadow.SetColor("_BaseColor", material == "Elisa_eye" ? new Color(.10f, .13f, .15f) : new Color(.25f, .29f, .34f));
                renderer.SetPropertyBlock(shadow, slot);
            }
        }
    }

    private static Vector3 Point(Transform model, string name) => model.Find("P_" + name).position;

    private static Animator Actor(Transform parent, string name, string asset, Vector3 position, Vector3 focus,
        RuntimeAnimatorController controller, float phase)
    {
        var go = Instantiate(Resources.Load<GameObject>(asset), parent);
        go.name = name;
        go.transform.SetPositionAndRotation(position, Quaternion.LookRotation(Vector3.ProjectOnPlane(focus - position, Vector3.up)));
        var animator = go.GetComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        if (Application.isPlaying)
            animator.Play("Base Layer.Movement", 0, phase);
        return animator;
    }

    private static Camera PrepareCamera(Camera camera)
    {
        if (camera == null)
        {
            camera = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
            camera.tag = "MainCamera";
        }

        if (camera.TryGetComponent(out A1CameraController orbit)) orbit.enabled = false;
        if (camera.TryGetComponent(out A1ThirdPersonCamera thirdPerson)) thirdPerson.enabled = false;
        if (camera.GetComponent<AudioListener>() == null) camera.gameObject.AddComponent<AudioListener>();
        camera.fieldOfView = 53f;
        camera.nearClipPlane = .045f;
        return camera;
    }

    private static void Spot(Transform parent, string name, Vector3 position, Vector3 focus, float range, float intensity, float angle, Color color)
    {
        var lamp = new GameObject(name, typeof(Light)).GetComponent<Light>();
        lamp.transform.SetParent(parent, false);
        lamp.transform.SetPositionAndRotation(position, Quaternion.LookRotation(focus - position));
        lamp.type = LightType.Spot;
        lamp.range = range;
        lamp.intensity = intensity;
        lamp.spotAngle = angle;
        lamp.innerSpotAngle = angle * .64f;
        lamp.color = color;
        lamp.shadows = LightShadows.Soft;
        lamp.shadowStrength = .6f;
    }

    private static void Remove(Object target)
    {
        if (Application.isPlaying) Destroy(target);
        else DestroyImmediate(target);
    }
}
