using UnityEngine;

public class A1StoryPoint : MonoBehaviour
{
    public enum PointId
    {
        Colleague,
        IncidentReport,
        Mirror
    }

    [SerializeField]
    private PointId pointId;
    [SerializeField]
    private string prompt = "INTERAGIR";
    public PointId Id => pointId;
    public string Prompt => prompt;
    public bool IsAvailable => A1MuseumIntroFlow.Instance != null && A1MuseumIntroFlow.Instance.IsAvailable(pointId);

    public void Activate()
    {
        if (A1MuseumIntroFlow.Instance != null)
            A1MuseumIntroFlow.Instance.Activate(pointId);
    }

    public void Configure(PointId id, string interactionPrompt)
    {
        pointId = id;
        prompt = interactionPrompt;
    }
}
