using System;
using UnityEngine;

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
