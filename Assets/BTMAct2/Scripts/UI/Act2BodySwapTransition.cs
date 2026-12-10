using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Troca de consciência no mesmo corpo; pose procedural sobre o rig humano existente.</summary>
[DefaultExecutionOrder(10000)]
public sealed class Act2BodySwapTransition : MonoBehaviour
{
    public static bool IsPlaying { get; private set; }
    private PlayerController player;
    private PlayerInteraction interaction;
    private PlayerPickup pickup;
    private Act2Inventory inventory;
    private CameraController orbit;
    private Camera sceneCamera;
    private Animator animator;
    private bool playerEnabled, interactionEnabled, pickupEnabled, inventoryEnabled;
    private float originalDistance, originalFov, originalSensitivity;
    private Transform head, upperArm, forearm, hand;
    private Quaternion headRotation, armRotation, forearmRotation;
    private bool poseApplied;
    private float poseWeight;
    private bool restored;
    private CanvasGroup overlay;
    private Image shade;
    private TMP_Text caption;
    private AudioClip sound;
    private bool witnessedByRevoltsGuard;
    private CanvasGroup guardDialogue;
    private float noticedAt = -1f;
    private MuseumGuard witness;

    public static void Play(PlayerController target, bool enteringElisa)
    {
        if (IsPlaying || target == null) return;
        var transition = new GameObject("Transicao_Consciencia").AddComponent<Act2BodySwapTransition>();
        transition.Begin(target, enteringElisa);
    }

    private void Begin(PlayerController target, bool enteringElisa)
    {
        IsPlaying = true;
        player = target;
        interaction = player.GetComponent<PlayerInteraction>();
        pickup = player.GetComponent<PlayerPickup>();
        inventory = player.GetComponent<Act2Inventory>();
        animator = ResolvePlayerAnimator(player);
        sceneCamera = Camera.main;
        orbit = sceneCamera != null ? sceneCamera.GetComponent<CameraController>() : null;
        playerEnabled = player.enabled;
        interactionEnabled = interaction != null && interaction.enabled;
        pickupEnabled = pickup != null && pickup.enabled;
        inventoryEnabled = inventory != null && inventory.enabled;
        player.enabled = false;
        if (interaction != null) { interaction.HideInteractionPrompt(); interaction.enabled = false; }
        if (pickup != null) pickup.enabled = false;
        if (inventory != null) inventory.enabled = false;
        if (orbit != null)
        {
            originalDistance = orbit.distance;
            originalSensitivity = orbit.mouseSensitivity;
            orbit.mouseSensitivity = 0;
        }
        if (sceneCamera != null) originalFov = sceneCamera.fieldOfView;
        if (animator != null)
        {
            animator.SetFloat("Speed", 0);
            if (animator.isHuman)
            {
                head = animator.GetBoneTransform(HumanBodyBones.Head);
                upperArm = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
                forearm = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
                hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            }
        }
        BuildOverlay(enteringElisa);
        PlaySound();
        StartCoroutine(Animate(enteringElisa ? 2.8f : 1.9f));
    }

    private static Animator ResolvePlayerAnimator(PlayerController target)
    {
        if (target == null) return null;
        Transform childVisual = target.transform.Find("EthanVisual");
        if (childVisual != null)
        {
            Animator childAnimator = childVisual.GetComponent<Animator>();
            if (childAnimator != null && childAnimator.isActiveAndEnabled && childAnimator.isHuman)
                return childAnimator;
        }
        return target.GetComponent<Animator>();
    }

    private IEnumerator Animate(float duration)
    {
        for (float elapsed = 0; elapsed < Mathf.Max(duration, noticedAt + 2.6f); elapsed += Time.unscaledDeltaTime)
        {
            if (!witnessedByRevoltsGuard && elapsed < duration) TryNoticeSwap(elapsed);
            if (witness != null && player != null)
            {
                Vector3 look = Vector3.ProjectOnPlane(player.transform.position - witness.transform.position, Vector3.up);
                if (look.sqrMagnitude > 0.01f)
                    witness.transform.rotation = Quaternion.RotateTowards(witness.transform.rotation, Quaternion.LookRotation(look), 110f * Time.unscaledDeltaTime);
            }
            float t = Mathf.Clamp01(elapsed / duration);
            poseWeight = Mathf.SmoothStep(0, 1, t / 0.22f) * (1 - Mathf.SmoothStep(0, 1, (t - 0.65f) / 0.35f));
            float pulse = Mathf.Sin(t * Mathf.PI);
            if (orbit != null) orbit.distance = Mathf.Lerp(originalDistance, originalDistance * 0.75f, pulse);
            if (sceneCamera != null) sceneCamera.fieldOfView = originalFov - 8f * pulse;
            shade.color = new Color(0.02f, 0.025f, 0.05f, pulse * 0.68f);
            caption.alpha = Mathf.SmoothStep(0, 1, (t - 0.25f) / 0.2f) * (1 - Mathf.SmoothStep(0, 1, (t - 0.78f) / 0.22f));
            if (guardDialogue != null)
                guardDialogue.alpha = Mathf.SmoothStep(0, 1, (elapsed - noticedAt) / 0.2f) *
                    (1 - Mathf.SmoothStep(0, 1, (elapsed - noticedAt - 2.3f) / 0.3f));
            yield return null;
        }
        Restore();
        Destroy(gameObject);
    }

    private void TryNoticeSwap(float elapsed)
    {
        foreach (var guard in MuseumGuard.Guards)
        {
            if (guard == null || !guard.isActiveAndEnabled ||
                guard.GuardName.IndexOf("Revoltas", System.StringComparison.OrdinalIgnoreCase) < 0 ||
                !guard.CanNoticeBodySwap(player.transform)) continue;
            witnessedByRevoltsGuard = true;
            noticedAt = elapsed;
            witness = guard;
            guard.NoticeBodySwap(player.transform);
            BuildGuardDialogue(overlay.transform);
            break;
        }
    }

    private void Update() { RestorePose(); }

    private void LateUpdate()
    {
        if (head == null || upperArm == null || forearm == null || hand == null || poseWeight <= 0) return;
        headRotation = head.localRotation;
        armRotation = upperArm.localRotation;
        forearmRotation = forearm.localRotation;
        poseApplied = true;
        head.localRotation *= Quaternion.Euler(10f * poseWeight, 0, -5f * poseWeight);

        // Resolve o braço em duas articulações, levando a mão à têmpora sem alterar o avatar.
        Vector3 shoulder = upperArm.position;
        float a = Vector3.Distance(shoulder, forearm.position);
        float b = Vector3.Distance(forearm.position, hand.position);
        if (a < 0.001f || b < 0.001f) return;
        Vector3 goal = Vector3.Lerp(hand.position, head.position + player.transform.right * 0.12f + player.transform.forward * 0.08f, poseWeight);
        Vector3 direction = (goal - shoulder).normalized;
        float distance = Mathf.Clamp(Vector3.Distance(shoulder, goal), Mathf.Abs(a - b) + 0.001f, a + b - 0.001f);
        Vector3 side = Vector3.ProjectOnPlane(player.transform.right + player.transform.forward * 0.35f, direction).normalized;
        float along = (a * a - b * b + distance * distance) / (2 * distance);
        Vector3 elbow = shoulder + direction * along + side * Mathf.Sqrt(Mathf.Max(0, a * a - along * along));
        upperArm.rotation = Quaternion.FromToRotation(forearm.position - shoulder, elbow - shoulder) * upperArm.rotation;
        forearm.rotation = Quaternion.FromToRotation(hand.position - forearm.position, shoulder + direction * distance - forearm.position) * forearm.rotation;
    }

    private void RestorePose()
    {
        if (!poseApplied) return;
        if (head != null) head.localRotation = headRotation;
        if (upperArm != null) upperArm.localRotation = armRotation;
        if (forearm != null) forearm.localRotation = forearmRotation;
        poseApplied = false;
    }

    private void Restore()
    {
        if (restored) return;
        restored = true;
        RestorePose();
        if (player != null) player.enabled = playerEnabled;
        if (interaction != null) interaction.enabled = interactionEnabled;
        if (pickup != null) pickup.enabled = pickupEnabled;
        if (inventory != null) inventory.enabled = inventoryEnabled;
        if (orbit != null) { orbit.distance = originalDistance; orbit.mouseSensitivity = originalSensitivity; }
        if (sceneCamera != null) sceneCamera.fieldOfView = originalFov;
        IsPlaying = false;
    }

    private void OnDestroy()
    {
        Restore();
        if (sound != null) Destroy(sound);
    }

    private void BuildOverlay(bool enteringElisa)
    {
        var ui = new GameObject("Troca_Overlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
        ui.transform.SetParent(transform, false);
        ui.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        ui.GetComponent<Canvas>().sortingOrder = 2500;
        var scaler = ui.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        overlay = ui.GetComponent<CanvasGroup>();
        overlay.blocksRaycasts = false;
        var bg = new GameObject("Escurecimento", typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(ui.transform, false);
        var rect = bg.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
        shade = bg.GetComponent<Image>(); shade.raycastTarget = false; shade.color = Color.clear;
        var label = new GameObject("Identidade", typeof(RectTransform), typeof(TextMeshProUGUI));
        label.transform.SetParent(ui.transform, false);
        var labelRect = label.GetComponent<RectTransform>();
        labelRect.anchorMin = labelRect.anchorMax = new Vector2(0.5f, 0.27f);
        labelRect.sizeDelta = new Vector2(1100, 150);
        caption = label.GetComponent<TMP_Text>();
        caption.font = ProjectFonts.DisplayBold != null ? ProjectFonts.DisplayBold : TMP_Settings.defaultFontAsset;
        caption.fontSize = 38; caption.alignment = TextAlignmentOptions.Center; caption.raycastTarget = false;
        caption.color = new Color(0.95f, 0.9f, 0.77f, 0);
        caption.text = enteringElisa ? "ELISA\n<size=25>NO CORPO DE ETHAN</size>" : "ETHAN\n<size=25>DE VOLTA AO PRÓPRIO CORPO</size>";
    }

    private void BuildGuardDialogue(Transform parent)
    {
        var box = new GameObject("Reacao_Guarda_Revoltas", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        box.transform.SetParent(parent, false);
        var rect = box.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.1f);
        rect.sizeDelta = new Vector2(620, 120);
        box.GetComponent<Image>().color = new Color(0.075f, 0.09f, 0.15f, 0.96f);
        box.GetComponent<Image>().raycastTarget = false;
        guardDialogue = box.GetComponent<CanvasGroup>();
        guardDialogue.alpha = 0;
        guardDialogue.blocksRaycasts = false;
        guardDialogue.interactable = false;
        var label = new GameObject("Fala", typeof(RectTransform), typeof(TextMeshProUGUI));
        label.transform.SetParent(box.transform, false);
        var textRect = label.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero; textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(24, 12); textRect.offsetMax = new Vector2(-24, -12);
        var text = label.GetComponent<TMP_Text>();
        text.font = ProjectFonts.DisplayBold != null ? ProjectFonts.DisplayBold : TMP_Settings.defaultFontAsset;
        text.fontSize = 34;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color(0.95f, 0.9f, 0.77f);
        text.raycastTarget = false;
        text.text = "<size=20>GUARDA DA SALA DAS REVOLTAS</size>\nEthan??";
    }

    private void PlaySound()
    {
        const int rate = 22050;
        float[] samples = new float[rate];
        for (int i = 0; i < samples.Length; i++)
        {
            float t = i / (float)rate;
            samples[i] = Mathf.Sin(Mathf.PI * t) * Mathf.Sin(2 * Mathf.PI * (100 * t - 30 * t * t)) * 0.13f;
        }
        sound = AudioClip.Create("Pulso_Troca", samples.Length, 1, rate, false);
        sound.SetData(samples, 0);
        var source = gameObject.AddComponent<AudioSource>();
        source.spatialBlend = 0; source.playOnAwake = false; source.clip = sound; source.Play();
    }
}
