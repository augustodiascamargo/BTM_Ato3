using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class A1SceneProps : MonoBehaviour
{
    private readonly List<Material> owned = new List<Material>();
    public Material Iron, Brass, Wall, Wood, Cloth, Glass, Skin;

    public void Initialize()
    {
        Iron = Mat("Ferro", new Color(.13f, .17f, .19f));
        Brass = Mat("Latao", new Color(.68f, .49f, .24f), .5f);
        Wall = Mat("Reboco", new Color(.62f, .58f, .49f));
        Wood = Mat("Madeira", new Color(.27f, .15f, .09f));
        Cloth = Mat("Tecido", new Color(.66f, .59f, .44f));
        Glass = Mat("Espelho", new Color(.24f, .51f, .57f), .7f);
        Skin = Mat("Pele", new Color(.65f, .44f, .30f));
    }

    public Material Mat(string name, Color color, float metal = 0)
    {
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.name = "A1_" + name;
        material.color = color;
        material.SetFloat("_Metallic", metal);
        owned.Add(material);
        return material;
    }

    public GameObject Shape(string name, Vector3 pos, Vector3 size, Material mat, bool solid = true, PrimitiveType type = PrimitiveType.Cube, Transform parent = null)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent != null ? parent : transform, false);
        go.transform.localPosition = pos;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        go.GetComponent<Collider>().enabled = solid;
        return go;
    }

    public GameObject Point(string name, string id, string prompt, Vector3 pos, Vector3 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.localPosition = pos;
        var collider = go.AddComponent<BoxCollider>();
        collider.size = size;
        collider.isTrigger = true;
        A1NarrativePoint.Bind(go, id, prompt);
        return go;
    }

    public void Sign(string text, Vector3 pos, float yaw, Vector2 size)
    {
        var root = new GameObject("Placa_" + text).transform;
        root.SetParent(transform, false);
        root.localPosition = pos;
        root.localRotation = Quaternion.Euler(0, yaw, 0);
        Shape("Moldura", Vector3.zero, new Vector3(size.x, size.y, .08f), Brass, false, parent: root);
        Shape("Fundo", new Vector3(0, 0, -.05f), new Vector3(size.x - .06f, size.y - .06f, .025f), Iron, false, parent: root);
        var label = new GameObject("Inscricao", typeof(TextMeshPro)).GetComponent<TextMeshPro>();
        label.transform.SetParent(root, false);
        label.transform.localPosition = new Vector3(0, 0, -.07f);
        label.text = text;
        label.color = new Color(.95f, .88f, .69f);
        WorldSignText.Fit(label, size - new Vector2(.18f, .12f));
    }

    public GameObject Actor(string name, Vector3 position, Color tint, float scale = 1)
    {
        var root = new GameObject(name);
        root.transform.SetParent(transform, false);
        root.transform.localPosition = position;
        var source = FindAnyObjectByType<A1PlayerController>();
        Transform visual = null;
        Avatar avatar = null;
        if (source != null && source.TryGetComponent<EthanCharacterVisual>(out var ethan))
        {
            visual = ethan.MuseumNpcTemplate;
            avatar = ethan.MuseumNpcAvatar;
        }
        else if (source != null)
        {
            avatar = source.GetComponent<Animator>().avatar;
            foreach (Transform child in source.transform)
                if (child.GetComponentInChildren<SkinnedMeshRenderer>(true) != null)
                {
                    visual = child;
                    break;
                }
        }

        if (visual != null)
        {
            var copy = Instantiate(visual.gameObject, root.transform);
            copy.name = "Modelo";
            copy.SetActive(true);
            var animator = root.AddComponent<Animator>();
            var original = source.GetComponent<Animator>();
            animator.avatar = avatar;
            animator.runtimeAnimatorController = original.runtimeAnimatorController;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            float bottom = float.PositiveInfinity;
            var costume = Mat(name + "_Roupa", tint);
            foreach (var renderer in copy.GetComponentsInChildren<Renderer>())
            {
                bottom = Mathf.Min(bottom, renderer.bounds.min.y);
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                    materials[i] = costume;
                renderer.sharedMaterials = materials;
            }

            if (!float.IsInfinity(bottom))
                copy.transform.position += Vector3.up * (root.transform.position.y - bottom);
            foreach (var collider in copy.GetComponentsInChildren<Collider>())
                collider.enabled = false;
        }
        else
        {
            Shape("Corpo", new Vector3(0, 1, 0), new Vector3(.6f, .8f, .5f), Cloth, false, PrimitiveType.Capsule, root.transform);
            Shape("Rosto", new Vector3(0, 1.85f, 0), Vector3.one * .4f, Skin, false, PrimitiveType.Sphere, root.transform);
        }

        var body = root.AddComponent<CapsuleCollider>();
        body.center = Vector3.up;
        body.height = 2;
        body.radius = .34f;
        root.transform.localScale = Vector3.one * scale;
        return root;
    }

    public GameObject HandMirror(string name, Vector3 position, Transform parent = null, bool portrait = false)
    {
        var root = new GameObject(name);
        root.transform.SetParent(parent != null ? parent : transform, false);
        root.transform.localPosition = position;
        var visual = A1OfficialItems.Create(A1OfficialItems.Mirror, root.transform);
        if (visual != null)
        {
            visual.transform.localPosition = Vector3.down * .33f;
            return root;
        }
        Shape("Moldura_Oval", Vector3.zero, new Vector3(.56f, .73f, .09f), Brass, false, PrimitiveType.Sphere, root.transform);
        Shape("Vidro", new Vector3(0, 0, -.055f), new Vector3(.47f, .63f, .025f), Glass, false, PrimitiveType.Sphere, root.transform);
        Shape("Cabo", new Vector3(0, -.51f, 0), new Vector3(.085f, .21f, .085f), Brass, false, PrimitiveType.Cylinder, root.transform);
        if (portrait)
        {
            Shape(
                "Reflexo_Cabelo",
                new Vector3(0, .02f, -.075f),
                new Vector3(.25f, .34f, .018f),
                Wood,
                false,
                PrimitiveType.Sphere,
                root.transform);
            Shape("Reflexo_Elisa", new Vector3(0, .02f, -.09f), new Vector3(.17f, .23f, .018f), Skin, false, PrimitiveType.Sphere, root.transform);
            Shape(
                "Reflexo_Vestido",
                new Vector3(0, -.20f, -.08f),
                new Vector3(.3f, .16f, .018f),
                Cloth,
                false,
                PrimitiveType.Sphere,
                root.transform);
            for (int side = -1; side <= 1; side += 2)
                Shape(
                    "Olho",
                    new Vector3(side * .037f, .05f, -.105f),
                    new Vector3(.018f, .018f, .01f),
                    Iron,
                    false,
                    PrimitiveType.Sphere,
                    root.transform);
        }

        return root;
    }

    public void Light(Vector3 position, bool shadow = false, bool showFixture = true)
    {
        if (showFixture) Shape("Luminaria", position, new Vector3(.6f, .15f, .6f), Brass, false);
        var go = new GameObject("Luz_Interior", typeof(Light));
        go.transform.SetParent(transform, false);
        go.transform.localPosition = position - Vector3.up * .2f;
        var light = go.GetComponent<Light>();
        light.type = LightType.Spot;
        light.range = 18;
        light.spotAngle = 105;
        light.intensity = 11;
        light.color = new Color(1, .86f, .66f);
        light.shadows = shadow ? LightShadows.Soft : LightShadows.None;
        go.transform.localRotation = Quaternion.Euler(90, 0, 0);
        var fill = new GameObject("Preenchimento", typeof(Light));
        fill.transform.SetParent(transform, false);
        fill.transform.localPosition = position - Vector3.up;
        var lamp = fill.GetComponent<Light>();
        lamp.type = LightType.Point;
        lamp.range = 16;
        lamp.intensity = 2;
        lamp.color = new Color(1, .89f, .73f);
    }

    private void OnDestroy()
    {
        foreach (var material in owned)
            if (material != null)
            {
                if (Application.isPlaying) Destroy(material);
                else DestroyImmediate(material);
            }
    }
}
