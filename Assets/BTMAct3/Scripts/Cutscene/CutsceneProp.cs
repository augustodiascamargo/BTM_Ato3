using UnityEngine;

public sealed class CutsceneProp : MonoBehaviour
{
    [SerializeField] GameObject closed;
    [SerializeField] GameObject open;

    public void Setup(GameObject closedState, GameObject openState)
    {
        closed = closedState;
        open = openState;
        SetOpen(false);
    }

    public void SetOpen(bool value)
    {
        if (closed != null && closed.activeSelf == value) closed.SetActive(!value);
        if (open != null && open.activeSelf != value) open.SetActive(value);
    }
}
