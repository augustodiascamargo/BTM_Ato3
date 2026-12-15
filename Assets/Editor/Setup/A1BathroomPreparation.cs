#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class A1BathroomPreparation
{
    public const string Folder = "Assets/Art/MuseumBathroom";

    public static void Prepare()
    {
        const string modelPath = Folder + "/BanheiroMuseu.fbx";
        if (AssetImporter.GetAtPath(modelPath) is ModelImporter importer && !importer.isReadable)
        {
            importer.isReadable = true;
            importer.SaveAndReimport();
        }
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        if (source == null) return;

        var preview = EditorSceneManager.NewPreviewScene();
        try
        {
            var room = new GameObject("Banheiro_1");
            SceneManager.MoveGameObjectToScene(room, preview);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(source, room.transform);
            model.name = "Modelos_Recebidos";
            var entry = model.transform.Find("Entrada_Referencia");
            var interior = model.transform.Find("Interior_Referencia");
            model.transform.localRotation = Quaternion.FromToRotation(interior.localPosition - entry.localPosition, Vector3.back);
            model.transform.localPosition = -(model.transform.localRotation * entry.localPosition);

            var materials = new Dictionary<string, Material>();
            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>())
            {
                var slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                {
                    string name = slots[i].name;
                    if (!materials.TryGetValue(name, out var material))
                    {
                        material = SaveMaterial(name);
                        materials.Add(name, material);
                    }
                    slots[i] = material;
                }
                renderer.sharedMaterials = slots;
            }

            foreach (string name in new[] { "Piso", "Parede_Fundo", "Parede_Direita", "Parede_Esquerda" })
            {
                var mesh = model.transform.Find(name).GetComponent<MeshFilter>();
                mesh.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh.sharedMesh;
            }

            var template = model.transform.Find("Pia_Modelo");
            var sinkMesh = template.GetComponent<MeshFilter>().sharedMesh;
            var sinkMaterials = template.GetComponent<MeshRenderer>().sharedMaterials;
            for (int i = 1; i <= 5; i++)
            {
                var marker = model.transform.Find("Pia_Referencia_" + i);
                var sink = new GameObject("Pia_" + i, typeof(MeshFilter), typeof(MeshRenderer));
                sink.transform.SetParent(model.transform, false);
                sink.transform.SetLocalPositionAndRotation(marker.localPosition, template.localRotation);
                sink.transform.localScale = template.localScale;
                sink.GetComponent<MeshFilter>().sharedMesh = sinkMesh;
                sink.GetComponent<MeshRenderer>().sharedMaterials = sinkMaterials;
            }
            template.gameObject.SetActive(false);

            string path = "Assets/Resources/" + A1MuseumServiceRooms.BathroomResource + ".prefab";
            if (!PrefabUtility.SaveAsPrefabAsset(room, path))
                throw new IOException("Não foi possível gravar o prefab do banheiro.");
        }
        finally { EditorSceneManager.ClosePreviewScene(preview); }
        AssetDatabase.SaveAssets();
    }

    static Material SaveMaterial(string name)
    {
        string path = Folder + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.color = name == "Piso_Ceramico" ? new Color(.41f, .49f, .46f) : new Color(.78f, .80f, .73f);
        material.SetFloat("_Smoothness", .34f);
        if (name.StartsWith("Pia_", StringComparison.Ordinal))
        {
            string texture = Folder + "/Textures/lavabo_" + name.Substring(4);
            material.color = Color.white;
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texture + "_BaseColor.png"));
            material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texture + "_Normal.png"));
            material.EnableKeyword("_NORMALMAP");
            material.SetFloat("_Metallic", name == "Pia_Lavabo" ? 0 : .7f);
            material.SetFloat("_Smoothness", name == "Pia_Lavabo" ? .55f : .72f);
        }
        EditorUtility.SetDirty(material);
        return material;
    }
}
#endif
