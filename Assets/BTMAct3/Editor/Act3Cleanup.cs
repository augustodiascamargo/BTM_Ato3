using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class Act3Cleanup
{
    static readonly string[] Candidates =
    {
        "Assets/TutorialInfo",
        "Assets/Readme.asset",
        "Assets/Kevin Iglesias/Human Animations/Unity Demo Scenes/Human Basic Motions",
        "Assets/aee6cb45-2341-4429-b62c-5f81bb1d31ff.png",
        "Assets/aee6cb45-2341-4429-b62c-5f81bb1d31ff 1.png",
    };

    static readonly string[] Protected =
    {
        "Assets/Scenes/SampleScene.unity",
        "Assets/Kevin Iglesias/Human Animations/Unity Demo Scenes/Human Melee Animations",
        "Assets/Resources",
        "Assets/BTMAct2",
        "Assets/BTMAct3",
    };

    [MenuItem("Beyond The Mirror/Ato 3/Limpar assets não usados...", priority = 50)]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("Saia do Play Mode antes de limpar.");
            return;
        }

        var files = new List<string>();
        foreach (string candidate in Candidates)
        {
            if (AssetDatabase.IsValidFolder(candidate))
                files.AddRange(AssetDatabase.FindAssets("", new[] { candidate })
                    .Select(AssetDatabase.GUIDToAssetPath)
                    .Where(p => !AssetDatabase.IsValidFolder(p)));
            else if (File.Exists(candidate))
                files.Add(candidate);
        }
        files = files.Distinct().Where(p => !Protected.Any(p.StartsWith)).ToList();

        var candidateSet = new HashSet<string>(files);
        string[] roots = AssetDatabase.GetAllAssetPaths()
            .Where(p => p.StartsWith("Assets/") && (p.EndsWith(".unity") || p.EndsWith(".prefab")) && !candidateSet.Contains(p))
            .ToArray();
        var used = new HashSet<string>(AssetDatabase.GetDependencies(roots, true));
        string[] removable = files.Where(p => !used.Contains(p)).OrderBy(p => p).ToArray();
        string[] kept = files.Where(p => used.Contains(p)).ToArray();

        if (removable.Length == 0)
        {
            EditorUtility.DisplayDialog("Ato 3 — Limpeza", "Nada para remover: as sobras já foram apagadas ou ainda são usadas.", "OK");
            return;
        }

        string preview = string.Join("\n", removable.Take(25)) + (removable.Length > 25 ? "\n... e mais " + (removable.Length - 25) : "");
        if (!EditorUtility.DisplayDialog("Ato 3 — Limpeza",
                removable.Length + " arquivo(s) sem uso vão para a Lixeira:\n\n" + preview +
                (kept.Length > 0 ? "\n\nMantidos por ainda serem usados: " + kept.Length : ""),
                "Mover para a Lixeira", "Cancelar"))
            return;

        var failed = new List<string>();
        AssetDatabase.MoveAssetsToTrash(removable, failed);
        RemoveEmptyFolders();
        AssetDatabase.Refresh();
        Debug.Log("ACT3_CLEANUP_OK: " + (removable.Length - failed.Count) + " arquivo(s) na Lixeira; " +
                  kept.Length + " mantido(s) por uso; falhas: " + failed.Count +
                  (failed.Count > 0 ? "\n" + string.Join("\n", failed) : ""));
    }

    static void RemoveEmptyFolders()
    {
        foreach (string candidate in Candidates.Where(AssetDatabase.IsValidFolder))
        {
            string[] folders = Directory.GetDirectories(candidate, "*", SearchOption.AllDirectories)
                .Select(d => d.Replace('\\', '/'))
                .OrderByDescending(d => d.Length)
                .Append(candidate)
                .ToArray();
            foreach (string folder in folders)
                if (AssetDatabase.IsValidFolder(folder) && AssetDatabase.FindAssets("", new[] { folder }).Length == 0)
                    AssetDatabase.DeleteAsset(folder);
        }
    }
}
