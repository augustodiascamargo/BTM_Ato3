using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Pinta íris e pupila nos olhos que vieram sem textura (os FBX mais novos do time chegam com o olho todo branco).
/// Não depende do UV de cada modelo: cada triângulo do olho é desenhado no espaço UV e cada ponto recebe a cor
/// pela distância ao eixo do olho, vista de frente, em proporção ao tamanho do olho (centro → pupila,
/// em volta → íris, resto → branco). Vale para olho esférico e para olho achatado (disco), como o do Ethan.
/// Chamado pelo Act3CharacterImporter com o personagem em pose T, olhando para a frente.
/// </summary>
public static class Act3EyeBuilder
{
    const int Size = 512;
    const float IrisRadius = 0.38f;   // fração do raio do olho visto de frente
    const float PupilRadius = 0.16f;
    static readonly Color White = new Color(0.9f, 0.89f, 0.86f);
    static readonly Color Iris = new Color(0.22f, 0.15f, 0.11f);
    static readonly Color Pupil = new Color(0.03f, 0.025f, 0.02f);

    public static bool IsEye(Material m)
    {
        if (m == null) return false;
        string n = m.name.ToLowerInvariant();
        return n.Contains("eye") && !n.Contains("lash") && !n.Contains("brow");
    }

    /// <summary>Gera e liga a textura dos olhos sem textura. Retorna quantos materiais de olho ganharam textura.</summary>
    public static int Apply(GameObject instance, string folder)
    {
        Animator a = instance.GetComponentInChildren<Animator>();
        Transform head = a != null && a.isHuman ? a.GetBoneTransform(HumanBodyBones.Head) : null;
        Vector3 forward = instance.transform.forward, right = instance.transform.right;
        float midX = head != null ? Vector3.Dot(head.position, right) : Vector3.Dot(instance.transform.position, right);

        // Triângulos de cada material de olho (posição no mundo + UV).
        var tris = new Dictionary<Material, List<(Vector3 p, Vector2 uv)>>();
        foreach (SkinnedMeshRenderer smr in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            Mesh mesh = smr.sharedMesh;
            if (mesh == null) continue;
            Material[] mats = smr.sharedMaterials;
            Vector2[] uv = mesh.uv;
            if (uv == null || uv.Length != mesh.vertexCount) continue;
            Mesh baked = null;
            Vector3[] world = null;
            for (int sub = 0; sub < mesh.subMeshCount && sub < mats.Length; sub++)
            {
                Material m = mats[sub];
                if (!IsEye(m) || m.GetTexture("_BaseMap") != null && !IsGenerated(m.GetTexture("_BaseMap")))
                    continue;
                if (world == null)
                {
                    baked = new Mesh();
                    smr.BakeMesh(baked, true);
                    Vector3[] local = baked.vertices;
                    world = new Vector3[local.Length];
                    for (int i = 0; i < local.Length; i++)
                        world[i] = smr.transform.position + smr.transform.rotation * local[i];
                    Object.DestroyImmediate(baked);
                }
                if (!tris.TryGetValue(m, out var list)) tris[m] = list = new List<(Vector3, Vector2)>();
                foreach (int index in mesh.GetTriangles(sub))
                    list.Add((world[index], uv[index]));
            }
        }

        int done = 0;
        foreach (var pair in tris)
        {
            List<(Vector3 p, Vector2 uv)> list = pair.Value;
            // Centro de cada olho (esquerdo/direito separados pelo meio da cabeça).
            Vector3 leftSum = Vector3.zero, rightSum = Vector3.zero;
            int leftCount = 0, rightCount = 0;
            foreach (var v in list)
            {
                if (Vector3.Dot(v.p, right) < midX) { leftSum += v.p; leftCount++; }
                else { rightSum += v.p; rightCount++; }
            }
            Vector3 leftCenter = leftCount > 0 ? leftSum / leftCount : Vector3.zero;
            Vector3 rightCenter = rightCount > 0 ? rightSum / rightCount : Vector3.zero;
            // Raio de cada olho visto de frente (maior distância ao eixo).
            float leftRadius = 1e-4f, rightRadius = 1e-4f;
            foreach (var v in list)
            {
                bool isLeft = Vector3.Dot(v.p, right) < midX;
                float lateral = Vector3.ProjectOnPlane(v.p - (isLeft ? leftCenter : rightCenter), forward).magnitude;
                if (isLeft) leftRadius = Mathf.Max(leftRadius, lateral); else rightRadius = Mathf.Max(rightRadius, lateral);
            }

            var pixels = new Color[Size * Size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = White;
            for (int t = 0; t + 2 < list.Count; t += 3)
            {
                bool isLeft = Vector3.Dot(list[t].p, right) < midX;
                Raster(pixels, list[t], list[t + 1], list[t + 2], isLeft ? leftCenter : rightCenter, forward,
                    isLeft ? leftRadius : rightRadius);
            }

            Texture2D texture = new Texture2D(Size, Size, TextureFormat.RGB24, false);
            texture.SetPixels(pixels);
            texture.Apply();
            string dir = folder + "/OlhosGerados";
            Directory.CreateDirectory(dir);
            string path = dir + "/Olho_" + Safe(pair.Key.name) + ".png";
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            Texture2D asset = AssetDatabase.LoadAssetAtPath<Texture2D>(path);

            Material material = pair.Key;
            material.shader = Shader.Find("Universal Render Pipeline/Lit");
            material.SetTexture("_BaseMap", asset);
            material.SetTexture("_MainTex", asset);
            material.SetColor("_BaseColor", Color.white);
            material.SetColor("_Color", Color.white);
            material.SetFloat("_Smoothness", 0.55f);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Cull", 0f);
            EditorUtility.SetDirty(material);
            done++;
        }
        AssetDatabase.SaveAssets();
        return done;
    }

    static bool IsGenerated(Texture t) => t != null && AssetDatabase.GetAssetPath(t).Contains("/OlhosGerados/");

    /// <summary>Desenha um triângulo no espaço UV, colorindo pela distância do ponto (3D) ao eixo do olho.</summary>
    static void Raster(Color[] pixels, (Vector3 p, Vector2 uv) a, (Vector3 p, Vector2 uv) b, (Vector3 p, Vector2 uv) c,
        Vector3 center, Vector3 forward, float radius)
    {
        Vector2 A = Wrap(a.uv) * Size, B = Wrap(b.uv) * Size, C = Wrap(c.uv) * Size;
        // Triângulo que atravessa a costura do UV (salto grande): ignora.
        if ((A - B).sqrMagnitude > Size * Size * 0.25f || (A - C).sqrMagnitude > Size * Size * 0.25f)
            return;
        int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(A.x, Mathf.Min(B.x, C.x))) - 1);
        int x1 = Mathf.Min(Size - 1, Mathf.CeilToInt(Mathf.Max(A.x, Mathf.Max(B.x, C.x))) + 1);
        int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(A.y, Mathf.Min(B.y, C.y))) - 1);
        int y1 = Mathf.Min(Size - 1, Mathf.CeilToInt(Mathf.Max(A.y, Mathf.Max(B.y, C.y))) + 1);
        float area = (B.x - A.x) * (C.y - A.y) - (C.x - A.x) * (B.y - A.y);
        if (Mathf.Abs(area) < 1e-6f)
            return;
        const float edge = -0.02f; // um pouco além das bordas, para não sobrar fresta branca entre triângulos
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                Vector2 q = new Vector2(x + 0.5f, y + 0.5f);
                float w0 = ((B.x - q.x) * (C.y - q.y) - (C.x - q.x) * (B.y - q.y)) / area;
                float w1 = ((C.x - q.x) * (A.y - q.y) - (A.x - q.x) * (C.y - q.y)) / area;
                float w2 = 1f - w0 - w1;
                if (w0 < edge || w1 < edge || w2 < edge)
                    continue;
                Vector3 p = a.p * w0 + b.p * w1 + c.p * w2;
                Vector3 dir = p - center;
                if (Vector3.Dot(dir, forward) < -0.25f * radius) continue; // parte de trás do olho fica branca
                pixels[y * Size + x] = Shade(Vector3.ProjectOnPlane(dir, forward).magnitude / radius);
            }
    }

    static Color Shade(float r)
    {
        const float soft = 0.025f;
        if (r <= PupilRadius) return Pupil;
        if (r <= PupilRadius + soft) return Color.Lerp(Pupil, Iris, (r - PupilRadius) / soft);
        if (r <= IrisRadius - soft)
        {
            // Íris um pouco mais clara perto da borda.
            float k = (r - PupilRadius) / (IrisRadius - PupilRadius);
            return Color.Lerp(Iris, Iris * 1.6f, k * k);
        }
        if (r <= IrisRadius + soft) return Color.Lerp(Iris * 0.6f, White, (r - (IrisRadius - soft)) / (2f * soft));
        return White;
    }

    static Vector2 Wrap(Vector2 uv) => new Vector2(uv.x - Mathf.Floor(uv.x), uv.y - Mathf.Floor(uv.y));

    static string Safe(string s)
    {
        foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
        return s.Replace(':', '_');
    }
}
