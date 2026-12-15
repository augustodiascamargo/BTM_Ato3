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
    private float firstSwing;
    private float secondSwing;
    private bool swingsChosen;
    private readonly System.Collections.Generic.List<Collider> leafColliders = new System.Collections.Generic.List<Collider>();
    private readonly System.Collections.Generic.List<Collider> resting = new System.Collections.Generic.List<Collider>();
    private bool collidersCollected;
    private static CharacterController player;
    private static float nextPlayerSearch;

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
        var body = FindPlayer();
        if (IsOpen && doorway != null && body != null && doorway.bounds.Intersects(body.bounds))
            return;
        if (!IsOpen && body != null)
        {
            Vector3 from = body.transform.position;
            firstSwing = ChooseSwing(GetFirstLeaf(), closedRotation, openAngle, from);
            if (secondLeaf != null) secondSwing = ChooseSwing(secondLeaf, secondClosedRotation, secondOpenAngle, from);
            swingsChosen = true;
        }
        IsOpen = !IsOpen;
    }

    private static CharacterController FindPlayer()
    {
        if (player != null && player.enabled && player.gameObject.activeInHierarchy) return player;
        if (Time.unscaledTime < nextPlayerSearch) return player;
        nextPlayerSearch = Time.unscaledTime + 1f;
        GameObject tagged = GameObject.FindGameObjectWithTag("Player");
        if (tagged != null)
        {
            player = tagged.GetComponentInParent<CharacterController>();
            if (player == null) player = tagged.GetComponentInChildren<CharacterController>();
        }
        if (player == null)
        {
            var actOne = FindAnyObjectByType<A1PlayerController>();
            if (actOne != null) player = actOne.GetComponent<CharacterController>();
        }
        return player;
    }

    private float ChooseSwing(Transform leaf, Quaternion closed, float angle, Vector3 viewer)
    {
        if (Mathf.Abs(angle) < 1f || !LeafOffset(leaf, closed, out Vector3 offset)) return angle;
        Vector3 normal = Vector3.Cross(Vector3.up, offset);
        Vector3 local = ParentPoint(leaf, viewer) - leaf.localPosition;
        local.y = 0f;
        float viewerSide = Vector3.Dot(local, normal);
        float swingSide = Vector3.Dot(Quaternion.Euler(0f, angle, 0f) * offset, normal);
        float away = Mathf.Abs(viewerSide) < .02f || viewerSide * swingSide < 0f ? angle : -angle;
        if (Blocked(leaf, offset, away) && !Blocked(leaf, offset, -away)) away = -away;
        return away;
    }

    private bool LeafOffset(Transform leaf, Quaternion closed, out Vector3 offset)
    {
        offset = Vector3.zero;
        var renderers = leaf.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return false;
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        Vector3 current = ParentPoint(leaf, bounds.center) - leaf.localPosition;
        offset = closed * Quaternion.Inverse(leaf.localRotation) * current;
        offset.y = 0f;
        return offset.sqrMagnitude > .0025f;
    }

    private static Vector3 ParentPoint(Transform leaf, Vector3 world) =>
        leaf.parent != null ? leaf.parent.InverseTransformPoint(world) : world;

    private bool Blocked(Transform leaf, Vector3 offset, float angle)
    {
        Vector3 swung = Quaternion.Euler(0f, angle, 0f) * offset;
        foreach (float reach in new[] { 1.1f, 1.9f })
        {
            Vector3 local = leaf.localPosition + swung * reach;
            Vector3 world = leaf.parent != null ? leaf.parent.TransformPoint(local) : local;
            world.y = (player != null ? player.bounds.min.y : world.y) + 1.1f;
            foreach (Collider hit in Physics.OverlapSphere(world, .09f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform.IsChildOf(transform) || hit.transform.IsChildOf(leaf) ||
                    (secondLeaf != null && hit.transform.IsChildOf(secondLeaf)) ||
                    (mountedLeaf != null && hit.transform.IsChildOf(mountedLeaf)) ||
                    (player != null && hit.transform.IsChildOf(player.transform)) ||
                    (hit.attachedRigidbody != null && !hit.attachedRigidbody.isKinematic))
                    continue;
                return true;
            }
        }
        return false;
    }

    private void CollectColliders()
    {
        if (collidersCollected) return;
        collidersCollected = true;
        foreach (Transform leaf in new[] { GetFirstLeaf(), secondLeaf })
        {
            if (leaf == null) continue;
            foreach (Collider collider in leaf.GetComponentsInChildren<Collider>(true))
                if (!collider.isTrigger && collider.enabled && !leafColliders.Contains(collider))
                    leafColliders.Add(collider);
        }
    }

    private void ReleaseColliders(bool moving)
    {
        CollectColliders();
        if (leafColliders.Count == 0) return;
        if (moving)
        {
            foreach (Collider collider in leafColliders)
                if (collider != null && collider.enabled)
                {
                    collider.enabled = false;
                    resting.Add(collider);
                }
            return;
        }
        if (resting.Count == 0) return;
        var body = FindPlayer();
        if (body != null && LeavesTouch(body.bounds)) return;
        foreach (Collider collider in resting)
            if (collider != null) collider.enabled = true;
        resting.Clear();
    }

    private bool LeavesTouch(Bounds body)
    {
        body.Expand(.12f);
        foreach (Transform leaf in new[] { GetFirstLeaf(), secondLeaf })
        {
            if (leaf == null) continue;
            foreach (Renderer renderer in leaf.GetComponentsInChildren<Renderer>())
                if (renderer.bounds.Intersects(body)) return true;
        }
        return false;
    }

    internal void SetImmediateOpen(bool open)
    {
        IsOpen = open && !locked;
        swingsChosen = false;
        GetFirstLeaf().localRotation = TargetRotation(closedRotation, FirstAngle);
        if (secondLeaf != null) secondLeaf.localRotation = TargetRotation(secondClosedRotation, SecondAngle);
        if (closedBlocker != null) closedBlocker.SetActive(!IsOpen);
    }

    private Transform GetFirstLeaf() => mountedLeaf != null ? mountedLeaf : transform;
    private float FirstAngle => swingsChosen ? firstSwing : openAngle;
    private float SecondAngle => swingsChosen ? secondSwing : secondOpenAngle;

    private Quaternion TargetRotation(Quaternion closed, float angle) =>
        Quaternion.Euler(0f, IsOpen ? angle : 0f, 0f) * closed;

    private bool Animate(Transform leaf, Quaternion target)
    {
        leaf.localRotation = Quaternion.RotateTowards(leaf.localRotation, target, turnSpeed * Time.deltaTime);
        return Quaternion.Angle(leaf.localRotation, target) < .1f;
    }

    private void Update()
    {
        bool firstReady = Animate(GetFirstLeaf(), TargetRotation(closedRotation, FirstAngle));
        bool secondReady = secondLeaf == null || Animate(secondLeaf, TargetRotation(secondClosedRotation, SecondAngle));
        ReleaseColliders(!(firstReady && secondReady));
        if (closedBlocker != null && closedBlocker.activeSelf && IsOpen && firstReady && secondReady)
            closedBlocker.SetActive(false);
    }
}
