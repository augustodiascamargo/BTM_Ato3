using UnityEngine;

public class A1PropMotion : MonoBehaviour
{
    public Vector3 axis = Vector3.up;
    public float speed = 55;

    private void Update() => transform.Rotate(axis, speed * Time.deltaTime, Space.Self);
}
