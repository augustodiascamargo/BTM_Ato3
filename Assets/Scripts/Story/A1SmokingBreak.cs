using UnityEngine;

public class A1SmokingBreak : MonoBehaviour
{
    private Vector3 exit;
    private bool configured;
    public void Configure(Vector3 destination) { exit = destination; configured = true; }
    private void Update()
    {
        if (configured ? Vector3.Distance(transform.position, exit) < .35f : transform.position.z < -26)
            gameObject.SetActive(false);
    }
}
