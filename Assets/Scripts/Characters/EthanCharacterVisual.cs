using UnityEngine;

public sealed class EthanCharacterVisual : MonoBehaviour
{
    [SerializeField] private Transform model;
    [SerializeField] private Transform museumNpcTemplate;
    [SerializeField] private Avatar museumNpcAvatar;

    public Transform Model => model;
    public Transform MuseumNpcTemplate => museumNpcTemplate;
    public Avatar MuseumNpcAvatar => museumNpcAvatar;

    public void Configure(Transform newModel, Transform npcTemplate, Avatar npcAvatar)
    {
        model = newModel;
        museumNpcTemplate = npcTemplate;
        museumNpcAvatar = npcAvatar;
    }

    public void AlignToCapsule(CharacterController capsule)
    {
        model.localPosition = capsule.center - Vector3.up * (capsule.height * .5f);
    }
}
