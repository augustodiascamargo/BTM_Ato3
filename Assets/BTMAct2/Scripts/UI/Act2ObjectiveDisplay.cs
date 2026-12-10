using TMPro;
using UnityEngine;
public sealed class Act2ObjectiveDisplay : MonoBehaviour
{
    private TMP_Text text;
    private CanvasGroup group;
    private string previous;
    private float remaining;
    private PlayerController player;
    public void Configure(TMP_Text source)
    {
        text = source; group = GetComponent<CanvasGroup>();
        if (group == null) group = gameObject.AddComponent<CanvasGroup>();
    }
    private void LateUpdate()
    {
        if (text == null) return;
        if (text.text != previous) { previous = text.text; remaining = 5; }
        if (Act2Inventory.Instance != null) Act2Inventory.Instance.SetObjective(previous);
        if (player == null) player = FindFirstObjectByType<PlayerController>();
        bool playing = player != null && player.enabled && !PickupToastUI.IsOpen && !Act2Inventory.IsOpen;
        if (playing) remaining -= Time.unscaledDeltaTime;
        group.alpha = playing ? Mathf.Clamp01(remaining / 0.35f) : 0;
        group.blocksRaycasts = false;
    }
}
