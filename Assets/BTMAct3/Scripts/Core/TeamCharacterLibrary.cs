using System;
using UnityEngine;

/// <summary>
/// Lista dos personagens do time (prefabs gerados por "5. Importar personagens") acessível em tempo de jogo,
/// para os outros atos usarem os mesmos modelos do Ato 3. Fica em Resources/TeamCharacterLibrary.
/// </summary>
[CreateAssetMenu(menuName = "Beyond The Mirror/Biblioteca de personagens")]
public sealed class TeamCharacterLibrary : ScriptableObject
{
    [Serializable]
    public struct Entry
    {
        public string name;
        public GameObject prefab;
    }

    public Entry[] characters = Array.Empty<Entry>();

    static TeamCharacterLibrary cached;

    public static TeamCharacterLibrary Instance =>
        cached != null ? cached : (cached = Resources.Load<TeamCharacterLibrary>("TeamCharacterLibrary"));

    public static GameObject Get(string name)
    {
        TeamCharacterLibrary library = Instance;
        if (library == null) return null;
        foreach (Entry entry in library.characters)
            if (entry.name == name) return entry.prefab;
        return null;
    }
}
