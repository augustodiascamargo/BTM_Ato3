using UnityEngine;

/// <summary>Guarda temporário da abertura do Ato 2: conversa e reage ao jogador.</summary>
public sealed class MuseumGuard : MonoBehaviour
{
    [SerializeField] private string guardName = "Guarda do museu";
    [TextArea(2, 5)]
    [SerializeField] private string firstLine = "Bom dia, Ethan. O museu reabriu, mas a equipe ainda está atenta depois do roubo.";
    [SerializeField] private float viewDistance = 7f;
    [SerializeField, Range(1f, 180f)] private float viewAngle = 95f;
    private bool hasSpoken;

    public string GuardName => guardName;

    public void Interact()
    {
        string line = hasSpoken
            ? "Aguarde aqui, Ethan. Ainda estamos verificando o que aconteceu com o artefato desaparecido."
            : firstLine;
        hasSpoken = true;
        if (PickupToastUI.IsOpen) return;
        PickupToastUI.Show(guardName, line);
    }

    private void Update()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) return;
        Vector3 origin = transform.position + Vector3.up * 1.55f;
        Vector3 target = player.transform.position + Vector3.up;
        Vector3 delta = target - origin;
        if (delta.magnitude > viewDistance || Vector3.Angle(transform.forward, delta) > viewAngle * 0.5f) return;
        if (Physics.Raycast(origin, delta.normalized, out RaycastHit hit, viewDistance, ~0, QueryTriggerInteraction.Ignore) &&
            (hit.transform == player.transform || hit.transform.IsChildOf(player.transform)))
            Debug.DrawRay(origin, delta, Color.yellow);
    }
}
