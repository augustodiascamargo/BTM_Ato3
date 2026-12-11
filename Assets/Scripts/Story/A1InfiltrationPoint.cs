using UnityEngine;

public class A1InfiltrationPoint : MonoBehaviour
{
    public enum PointId
    {
        SecurityArchive,
        Mirror
    }

    [SerializeField]
    private PointId pointId;
    [SerializeField]
    private string prompt = "INVESTIGAR";
    public PointId Id => pointId;
    public string Prompt => prompt;

    public void Configure(PointId id, string interactionPrompt)
    {
        pointId = id;
        prompt = interactionPrompt;
    }

    public void Activate()
    {
        if (A1MuseumInfiltrationFlow.Instance != null)
            A1MuseumInfiltrationFlow.Instance.Activate(pointId);
    }
}
