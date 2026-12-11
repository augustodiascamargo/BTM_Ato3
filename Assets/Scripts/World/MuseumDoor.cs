using UnityEngine;

public class MuseumDoor : MonoBehaviour
{
    [SerializeField]
    private float openAngle = -100f;
    [SerializeField, Min(30f)]
    private float turnSpeed = 150f;
    [SerializeField]
    private Transform mountedLeaf;
    [SerializeField]
    private Quaternion closedRotation = Quaternion.identity;
    [SerializeField]
    private BoxCollider doorway;
    [SerializeField] private Transform secondLeaf;
    [SerializeField] private Quaternion secondClosedRotation = Quaternion.identity;
    [SerializeField] private float secondOpenAngle;
    [SerializeField] private GameObject closedBlocker;
    [SerializeField] private bool locked;
    [SerializeField] private bool startsOpen;
    private float lockedNoticeUntil;

    public bool IsOpen { get; private set; }
    public bool IsLocked => locked;
    public bool StartsOpen => startsOpen;
    public Transform MountedLeaf => mountedLeaf;
    public bool CanInteract => locked || closedBlocker == null || !IsOpen;
    internal bool ShowsLockedNotice => locked && Time.unscaledTime < lockedNoticeUntil;

    private void Start()
    {
        if (startsOpen && !locked) SetImmediateOpen(true);
    }

    public void ConfigureMountedLeaf(Transform leaf, float angle, BoxCollider passage = null)
    {
        mountedLeaf = leaf;
        closedRotation = leaf.localRotation;
        openAngle = angle;
        doorway = passage;
    }

    public void ConfigureDoubleLeaves(Transform first, float firstAngle, Transform second, float secondAngle,
        GameObject blocker, BoxCollider passage = null)
    {
        ConfigureMountedLeaf(first, firstAngle, passage);
        secondLeaf = second;
        secondClosedRotation = second.localRotation;
        secondOpenAngle = secondAngle;
        closedBlocker = blocker;
    }

    public void ConfigureAccess(bool isLocked, bool initiallyOpen)
    {
        locked = isLocked;
        startsOpen = initiallyOpen;
    }

    public bool OwnsObstruction(Transform obstruction) =>
        obstruction.IsChildOf(transform) || (mountedLeaf != null && obstruction.IsChildOf(mountedLeaf)) ||
        (secondLeaf != null && obstruction.IsChildOf(secondLeaf));

    internal bool TryGetPromptPosition(Vector3 viewerPosition, out Vector3 position)
    {
        position = default;
        if (doorway == null) return false;

        var frame = doorway.transform;
        Vector3 anchor = doorway.center;
        float viewerSide = frame.InverseTransformPoint(viewerPosition).z < anchor.z ? -1f : 1f;
        anchor.y += doorway.size.y * .5f + .15f;
        anchor.z += viewerSide * (doorway.size.z * .5f + .22f);
        position = frame.TransformPoint(anchor);
        return true;
    }

    public void Toggle()
    {
        if (locked)
        {
            lockedNoticeUntil = Time.unscaledTime + 2.4f;
            return;
        }
        if (!CanInteract) return;
        if (IsOpen && doorway != null)
        {
            var player = FindAnyObjectByType<A1PlayerController>();
            if (player != null && player.TryGetComponent<CharacterController>(out var body) && doorway.bounds.Intersects(body.bounds))
                return;
        }
        IsOpen = !IsOpen;
    }

    internal void SetImmediateOpen(bool open)
    {
        IsOpen = open && !locked;
        GetFirstLeaf().localRotation = TargetRotation(closedRotation, openAngle);
        if (secondLeaf != null) secondLeaf.localRotation = TargetRotation(secondClosedRotation, secondOpenAngle);
        if (closedBlocker != null) closedBlocker.SetActive(!IsOpen);
    }

    private Transform GetFirstLeaf() => mountedLeaf != null ? mountedLeaf : transform;

    private Quaternion TargetRotation(Quaternion closed, float angle) =>
        Quaternion.Euler(0f, IsOpen ? angle : 0f, 0f) * closed;

    private bool Animate(Transform leaf, Quaternion target)
    {
        leaf.localRotation = Quaternion.RotateTowards(leaf.localRotation, target, turnSpeed * Time.deltaTime);
        return Quaternion.Angle(leaf.localRotation, target) < .1f;
    }

    private void Update()
    {
        bool firstReady = Animate(GetFirstLeaf(), TargetRotation(closedRotation, openAngle));
        bool secondReady = secondLeaf == null || Animate(secondLeaf, TargetRotation(secondClosedRotation, secondOpenAngle));
        if (closedBlocker != null && closedBlocker.activeSelf && IsOpen && firstReady && secondReady)
            closedBlocker.SetActive(false);
    }
}
