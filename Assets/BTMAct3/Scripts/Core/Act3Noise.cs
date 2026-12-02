using System;
using UnityEngine;

/// <summary>Barulhos do Ato 3 (sabotagem, passos do Ethan) que os guardas da fábrica escutam.</summary>
public static class Act3Noise
{
    public static event Action<Vector3, float> Made;

    public static void Emit(Vector3 position, float radius)
    {
        Made?.Invoke(position, radius);
    }
}
