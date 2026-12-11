using UnityEngine;

// As interações só ficam disponíveis na etapa correspondente da história.
public class A1NarrativePoint : MonoBehaviour
{
    public string Id { get; private set; }
    public string Prompt { get; private set; }
    public bool IsAvailable => A1Sequence.Active != null && A1Sequence.Active.IsAvailable(Id);

    public static A1NarrativePoint Bind(GameObject target, string id, string prompt)
    {
        var point = target.GetComponent<A1NarrativePoint>();
        if (point == null)
            point = target.AddComponent<A1NarrativePoint>();
        point.Id = id;
        point.Prompt = prompt;
        if (target.GetComponent<A1Interactable>() == null)
            target.AddComponent<A1Interactable>();
        return point;
    }

    public void Activate()
    {
        if (IsAvailable)
            A1Sequence.Active.Activate(Id);
    }
}
