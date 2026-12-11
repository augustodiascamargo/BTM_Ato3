#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class A1SecurityRoomPreparation
{
    public const string Folder = "Assets/Art/SecurityRoom";

    [MenuItem("Beyond The Mirror/Museu oficial/Preparar sala de segurança")]
    public static void Prepare()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
            throw new InvalidOperationException("Salve as cenas e saia do Play antes de preparar a sala.");

        var part = JsonUtility.FromJson<MuseumDeliveryAssembly.Part>(File.ReadAllText(Folder + "/Materials.json"));
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(part.model);
        if (source == null) throw new FileNotFoundException("Malha da sala de segurança ausente.", part.model);

        var preview = EditorSceneManager.NewPreviewScene();
        try
        {
            var room = new GameObject("Sala_Seguranca");
            SceneManager.MoveGameObjectToScene(room, preview);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(source, room.transform);
            model.name = "Modelo_Recebido";
            var entrance = model.transform.Find("Entrada_Referencia");
            var rear = model.transform.Find("Fundo_Referencia");
            Vector3 forward = rear.localPosition - entrance.localPosition;
            model.transform.localRotation = Quaternion.FromToRotation(forward, Vector3.forward);
            model.transform.localPosition = -(model.transform.localRotation * entrance.localPosition);

            const string materialFolder = Folder + "/Materials";
            Directory.CreateDirectory(materialFolder);
            var materials = new Dictionary<string, Material>();
            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>())
            {
                renderer.sharedMaterials = renderer.sharedMaterials.Select(sourceMaterial =>
                {
                    string name = sourceMaterial.name;
                    if (!materials.TryGetValue(name, out var material))
                    {
                        var spec = part.materials.FirstOrDefault(item => item.name == name);
                        string path = materialFolder + "/" + name + ".mat";
                        material = AssetDatabase.LoadAssetAtPath<Material>(path);
                        if (material == null)
                        {
                            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                            AssetDatabase.CreateAsset(material, path);
                        }
                        ApplyMaterial(material, sourceMaterial, spec);
                        EditorUtility.SetDirty(material);
                        materials.Add(name, material);
                    }
                    return material;
                }).ToArray();
            }

            foreach (string name in new[] { "Floor", "Walls", "Ceiling" })
            {
                var mesh = model.transform.Find(name).GetComponent<MeshFilter>();
                mesh.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh.sharedMesh;
            }
            var floor = model.transform.Find("Floor").GetComponent<Renderer>().bounds;
            if (Mathf.Abs(floor.size.x - OfficialMuseumLayout.SecurityRoomSide) > .005f ||
                Mathf.Abs(floor.size.z - OfficialMuseumLayout.SecurityRoomSide) > .005f)
                throw new InvalidDataException($"O piso da sala precisa ser quadrado. Dimensões importadas {floor.size}.");

            foreach (string name in new[] { "Desk", "Chair", "ArmarioEletrico", "Cloner_1", "polySurface2", "polySurface3" })
            {
                var mesh = model.transform.Find(name).GetComponent<MeshFilter>();
                var collider = mesh.gameObject.AddComponent<BoxCollider>();
                collider.center = mesh.sharedMesh.bounds.center;
                collider.size = mesh.sharedMesh.bounds.size;
            }
            var monitor = model.transform.Find("Monitor").GetComponent<Renderer>().bounds;
            var console = new GameObject("Acionar_Console").transform;
            console.SetParent(room.transform, false);
            console.localPosition = new Vector3(monitor.center.x, monitor.center.y, monitor.min.z - .07f);

            var light = new GameObject("Luz_Sala_Seguranca", typeof(Light)).GetComponent<Light>();
            light.transform.SetParent(room.transform, false);
            light.transform.localPosition = new Vector3(0, 2.8f, 1.75f);
            light.type = LightType.Point;
            light.color = new Color(1, .94f, .85f);
            light.intensity = 2.3f;
            light.range = 5.5f;

            if (!PrefabUtility.SaveAsPrefabAsset(room, "Assets/Resources/" + OfficialMuseumLayout.SecurityRoomResource + ".prefab"))
                throw new IOException("Não foi possível gravar o prefab da sala.");
        }
        finally { EditorSceneManager.ClosePreviewScene(preview); }
        AssetDatabase.SaveAssets();
        OfficialMuseumPreparation.Prepare();
    }

    static void ApplyMaterial(Material target, Material source, MuseumDeliveryAssembly.MaterialSpec spec)
    {
        target.color = source.color;
        target.SetFloat("_Smoothness", .24f);
        if (spec == null) return;
        foreach (var map in spec.maps)
        {
            if (string.IsNullOrEmpty(map.path)) continue;
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(map.path);
            if (map.slot.EndsWith("baseColor", StringComparison.OrdinalIgnoreCase))
            {
                target.SetTexture("_BaseMap", texture);
                target.color = Color.white;
            }
            else if (map.slot.EndsWith("normalCamera", StringComparison.OrdinalIgnoreCase))
            {
                target.SetTexture("_BumpMap", texture);
                target.EnableKeyword("_NORMALMAP");
            }
        }
        if (spec.name == "parede1" && target.GetTexture("_BaseMap") == null)
            target.color = new Color(.68f, .64f, .53f);
        MuseumDeliveryMaterials.ApplyFinish(target, spec, Folder);
    }
}
#endif
