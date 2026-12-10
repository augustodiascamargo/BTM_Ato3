using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Alguns FBX do time (Ethan, guardas, GuardaMuseu2...) trazem o olho sem UV: todos os vértices em (0,0),
/// então nenhuma textura aparece nele. Na importação dos personagens do Ato 3, o olho ganha uma projeção
/// de frente: cada olho vira um disco centrado no quadrado UV (frente do rosto = +Z do modelo).
/// O Act3EyeBuilder depois pinta íris e pupila nesse UV.
/// Também vira para fora as normais do olho que vieram invertidas (olho espelhado no Maya): sem isso
/// a luz bate "por trás" e o olho fica azul-escuro (GuardaFabrica2, TrabalhadoraFabrica).
/// </summary>
public sealed class Act3EyeUvFix : AssetPostprocessor
{
    const string Folder = "Assets/BTMAct3/Modelos/Personagens/";

    void OnPostprocessModel(GameObject root)
    {
        if (!assetPath.StartsWith(Folder))
            return;
        foreach (SkinnedMeshRenderer smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            Mesh mesh = smr.sharedMesh;
            Material[] mats = smr.sharedMaterials;
            if (mesh == null) continue;
            Vector2[] uv = mesh.uv;
            if (uv == null || uv.Length != mesh.vertexCount) continue;
            Vector3[] vertices = mesh.vertices;
            Vector3[] normals = mesh.normals;
            bool hasNormals = normals != null && normals.Length == vertices.Length;
            Matrix4x4 toRoot = root.transform.worldToLocalMatrix * smr.transform.localToWorldMatrix;
            Matrix4x4 fromRoot = toRoot.inverse;
            bool normalsChanged = false;
            bool changed = false;
            for (int sub = 0; sub < mesh.subMeshCount && sub < mats.Length; sub++)
            {
                if (!Act3EyeBuilder.IsEye(mats[sub])) continue;
                int[] tris = mesh.GetTriangles(sub);
                bool noUv = Degenerate(uv, tris);

                var used = new HashSet<int>(tris);
                var p = new Dictionary<int, Vector3>();
                float minX = float.MaxValue, maxX = float.MinValue;
                foreach (int i in used)
                {
                    Vector3 q = toRoot.MultiplyPoint3x4(vertices[i]);
                    p[i] = q;
                    minX = Mathf.Min(minX, q.x); maxX = Mathf.Max(maxX, q.x);
                }
                float mid = (minX + maxX) * 0.5f;
                // Centro e raio (visto de frente) de cada olho.
                Vector3[] sum = new Vector3[2]; int[] count = new int[2];
                foreach (var kv in p) { int s = kv.Value.x < mid ? 0 : 1; sum[s] += kv.Value; count[s]++; }
                Vector3[] center = { count[0] > 0 ? sum[0] / count[0] : Vector3.zero, count[1] > 0 ? sum[1] / count[1] : Vector3.zero };
                float[] radius = { 1e-4f, 1e-4f };
                foreach (var kv in p)
                {
                    int s = kv.Value.x < mid ? 0 : 1;
                    Vector3 d = kv.Value - center[s];
                    radius[s] = Mathf.Max(radius[s], new Vector2(d.x, d.y).magnitude);
                }
                // Normais: se boa parte aponta para dentro do olho, refaz todas para fora (e para a frente).
                if (hasNormals)
                {
                    int inward = 0;
                    foreach (var kv in p)
                    {
                        int s = kv.Value.x < mid ? 0 : 1;
                        Vector3 outward = (kv.Value - center[s]) / radius[s] + Vector3.forward;
                        if (Vector3.Dot(toRoot.MultiplyVector(normals[kv.Key]), outward) < 0f) inward++;
                    }
                    if (inward > p.Count / 5)
                    {
                        foreach (var kv in p)
                        {
                            int s = kv.Value.x < mid ? 0 : 1;
                            Vector3 outward = ((kv.Value - center[s]) / radius[s] + Vector3.forward).normalized;
                            normals[kv.Key] = fromRoot.MultiplyVector(outward).normalized;
                        }
                        normalsChanged = true;
                    }
                }
                if (!noUv) continue;
                foreach (var kv in p)
                {
                    int s = kv.Value.x < mid ? 0 : 1;
                    Vector3 d = kv.Value - center[s];
                    // A parte de trás do olho vai para um canto (fica branca).
                    uv[kv.Key] = d.z < -0.25f * radius[s]
                        ? new Vector2(0.03f, 0.03f)
                        : new Vector2(0.5f + 0.48f * d.x / radius[s], 0.5f + 0.48f * d.y / radius[s]);
                }
                changed = true;
            }
            if (changed)
                mesh.uv = uv;
            if (normalsChanged)
                mesh.normals = normals;
        }
    }

    static bool Degenerate(Vector2[] uv, int[] tris)
    {
        if (tris.Length == 0) return false;
        Vector2 first = uv[tris[0]];
        foreach (int i in tris)
            if ((uv[i] - first).sqrMagnitude > 1e-8f) return false;
        return true;
    }
}
