using System;
using UnityEngine;

public static class Act3Noise
{
    public static event Action<Vector3, float> Made;

    public static void Emit(Vector3 position, float radius)
    {
        Made?.Invoke(position, radius);
    }
}
