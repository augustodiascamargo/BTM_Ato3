using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Cria a forma "Falar" (blend shape) nos personagens que falam na cutscene: abaixa o queixo e o lábio de
/// baixo. Os modelos do time não têm blend shapes nem osso de mandíbula, e as bocas são pintadas na textura.
/// A posição da boca de cada um foi achada pelo script ModelosParaRig/Ferramentas/achar_boca.py (Blender),
/// que procura os lábios pintados na textura do rosto. Chamado pelo Act3CharacterImporter ao montar o prefab.
/// </summary>
public static class Act3MouthBuilder
{
    struct Mouth
    {
        public float up, front, size; // relativo ao osso da cabeça, em frações do tamanho da cabeça
    }

    // Saída do achar_boca.py: boca = (lado, frente, cima) / tamanho da cabeça. Frente no Blender é -Y.
    static readonly Dictionary<string, Mouth> Table = new Dictionary<string, Mouth>
    {
        ["Ethan"] = new Mouth { up = 0.042f, front = 0.546f, size = 0.216f },        // Ethan.fbx de 09/11 (rig_auto)
        ["GuardaMuseu1"] = new Mouth { up = 0.119f, front = 0.541f, size = 0.213f },
        ["GuardaMuseu2"] = new Mouth { up = -0.007f, front = 0.405f, size = 0.216f }, // guarda-museu-2-refeito de 03/12 (rig_auto)
        ["GuardaMuseu3"] = new Mouth { up = 0.219f, front = 0.523f, size = 0.352f },
        ["Faxineira"] = new Mouth { up = -0.017f, front = 0.410f, size = 0.216f },   // faxineira de 01/12 (rig_auto)
    };

    public static bool Has(string name) => Table.ContainsKey(name);

    /// <summary>Adiciona "Falar" às malhas do rosto (instância em pose T, na origem). Retorna quantas malhas mudaram.</summary>
    public static int Add(GameObject instance, string name, string folder)
    {
        if (!Table.TryGetValue(name, out Mouth m))
            return 0;
        Animator a = instance.GetComponent<Animator>();
        Transform head = a != null && a.isHuman ? a.GetBoneTransform(HumanBodyBones.Head) : null;
        if (head == null)
            return 0;

        Vector3 up = Vector3.up, fwd = instance.transform.forward, right = instance.transform.right;
        float s = m.size;
        Vector3 mouth = head.position + up * (m.up * s) + fwd * (m.front * s);
        Vector3 drop = -up * (0.12f * s) - fwd * (0.025f * s);
        AddOpening(head, mouth, fwd, s);

        int changed = 0;
        foreach (SkinnedMeshRenderer smr in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            Mesh mesh = smr.sharedMesh;
            if (mesh == null || mesh.GetBlendShapeIndex(CutsceneActor.MouthShape) >= 0)
                continue;
            Vector3[] verts = mesh.vertices;
            var deltas = new Vector3[verts.Length];
            // Posição de cada vértice pelos ossos (skinning): alguns modelos do Mixamo têm malhas com escala
            // e espelhamento estranhos, e a transform da malha não diz onde o vértice está.
            Transform[] bones = smr.bones;
            Matrix4x4[] bind = mesh.bindposes;
            BoneWeight[] weights = mesh.boneWeights;
            bool skinned = bones != null && bones.Length == bind.Length && weights.Length == verts.Length && bind.Length > 0;
            var boneMatrix = new Matrix4x4[skinned ? bind.Length : 0];
            for (int j = 0; j < boneMatrix.Length; j++)
                boneMatrix[j] = bones[j] != null ? bones[j].localToWorldMatrix * bind[j] : smr.transform.localToWorldMatrix;
            // Cada exportação guarda a pose de repouso de um jeito: usa o método (ossos ou transform da malha)
            // que põe algum vértice mais perto da boca detectada.
            if (skinned)
            {
                float byBones = float.MaxValue, byTransform = float.MaxValue;
                Matrix4x4 l2w = smr.transform.localToWorldMatrix;
                for (int i = 0; i < verts.Length; i++)
                {
                    byBones = Mathf.Min(byBones, (Blend(boneMatrix, weights[i]).MultiplyPoint3x4(verts[i]) - mouth).sqrMagnitude);
                    byTransform = Mathf.Min(byTransform, (l2w.MultiplyPoint3x4(verts[i]) - mouth).sqrMagnitude);
                }
                skinned = byBones <= byTransform;
            }
            int moved = 0;
            for (int i = 0; i < verts.Length; i++)
            {
                Matrix4x4 skin = skinned ? Blend(boneMatrix, weights[i]) : smr.transform.localToWorldMatrix;
                Vector3 d = skin.MultiplyPoint3x4(verts[i]) - mouth;
                float dx = Vector3.Dot(d, right), dy = Vector3.Dot(d, up), dz = Vector3.Dot(d, fwd);
                if (dz < -0.35f * s || Mathf.Abs(dx) > 0.5f * s || dy > 0.08f * s || dy < -0.85f * s)
                    continue;
                float fx = 1f - Smooth(0.25f * s, 0.5f * s, Mathf.Abs(dx));      // cantos da boca mexem menos
                float fz = Smooth(-0.35f * s, -0.1f * s, dz);                    // só a frente do rosto
                float amount;
                if (dy >= 0f)
                    amount = -0.15f * (1f - Smooth(0f, 0.07f * s, dy));        // lábio de cima sobe um pouco
                else
                    amount = Smooth(0f, 0.035f * s, -dy) *                         // abre a partir da linha da boca
                             (1f - Smooth(0.6f * s, 0.85f * s, -dy));             // some no pescoço
                float k = amount * fx * fz;
                if (Mathf.Abs(k) < 0.001f)
                    continue;
                deltas[i] = skin.inverse.MultiplyVector(drop * k);
                moved++;
            }
            if (moved == 0)
                continue;

            Mesh copy = Object.Instantiate(mesh);
            copy.name = mesh.name + "_Falar";
            copy.AddBlendShapeFrame(CutsceneActor.MouthShape, 100f, deltas, null, null);
            string path = folder + "/" + name + "_" + Safe(mesh.name) + "_Falar.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(copy, path);
            // Importa já: sem isso o prefab salvo logo depois guardava a malha como vazia (NULL).
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            smr.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            changed++;
        }
        return changed;
    }

    const string OpeningMaterial = "Assets/BTMAct3/Materials/Boca_Interior.mat";

    /// <summary>
    /// Abertura escura da boca, presa ao osso da cabeça, logo à frente dos lábios pintados. O CutsceneActor
    /// abre (escala vertical) junto com a forma "Falar"; fechada, fica com altura zero (invisível).
    /// </summary>
    static void AddOpening(Transform head, Vector3 mouth, Vector3 fwd, float s)
    {
        Transform old = head.Find(CutsceneActor.MouthOpening);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(OpeningMaterial);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "Boca_Interior" };
            mat.SetColor("_BaseColor", new Color(0.12f, 0.03f, 0.03f));
            AssetDatabase.CreateAsset(mat, OpeningMaterial);
        }
        GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Mesh sphere = temp.GetComponent<MeshFilter>().sharedMesh;
        Object.DestroyImmediate(temp);

        var go = new GameObject(CutsceneActor.MouthOpening);
        go.transform.SetParent(head, false);
        // Um pouco abaixo da linha dos lábios e à frente da pele, olhando para a frente do personagem.
        go.transform.position = mouth - Vector3.up * (0.01f * s) + fwd * (0.02f * s);
        go.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);
        Vector3 world = new Vector3(0.24f * s, 0.11f * s, 0.035f * s);   // largura, altura aberta, espessura
        Vector3 parent = head.lossyScale;
        go.transform.localScale = new Vector3(world.x / parent.x, 0f, world.z / parent.z);
        go.AddComponent<MeshFilter>().sharedMesh = sphere;
        MeshRenderer r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var info = go.AddComponent<MouthOpening>();
        info.openHeight = world.y / parent.y;
    }

    static Matrix4x4 Blend(Matrix4x4[] m, BoneWeight w)
    {
        Matrix4x4 r = new Matrix4x4();
        Add(ref r, m[w.boneIndex0], w.weight0);
        if (w.weight1 > 0f) Add(ref r, m[w.boneIndex1], w.weight1);
        if (w.weight2 > 0f) Add(ref r, m[w.boneIndex2], w.weight2);
        if (w.weight3 > 0f) Add(ref r, m[w.boneIndex3], w.weight3);
        return r;
    }

    static void Add(ref Matrix4x4 r, Matrix4x4 m, float w)
    {
        for (int i = 0; i < 16; i++)
            r[i] += m[i] * w;
    }

    static float Smooth(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));

    static string Safe(string n) => string.Join("_", n.Split(System.IO.Path.GetInvalidFileNameChars()));
}
